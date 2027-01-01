# 第 1 章 C# 程序是怎样和 MySQL 对话的

> 第一部分 原理和准备

## 这一章学什么

你手上有一段能用的代码：从 MySQL 里读出「未使用的发票」，显示在 DataGrid 上。学完这一章，你能说清楚这段代码每一行在和谁打交道：哪些是你的程序、哪些是驱动、哪些发生在 MySQL 服务器上，出了问题该往哪一层找。

这一章不写新代码，只看懂原理和现有代码。从第 2 章起动手。

## 开始之前

- 需要的知识：会写 C# WebForm + SQL Server 程序，用过 `SqlConnection`、`SqlCommand`、`SqlDataAdapter`。
- 需要的环境：这一章不需要。第 1.6 节会在你现有的网站项目里找几样东西，有项目就打开，没有也可以只看图。

## 原理

### 1.1 客户端和服务器

MySQL 和 SQL Server 一样，是一个**一直在服务器上运行的程序**，Linux 上叫 `mysqld`，Windows 上是名为 MySQL84 的服务。它在一个网络端口上等待别人来连接，MySQL 默认用 **3306** 端口（SQL Server 默认 1433）。

你的 C# 程序是**客户端**。它要通过网络连到「服务器 IP + 3306」，报上账号密码，再把 SQL 发过去。服务器执行完，把结果发回来。

![C# 程序读一张发票，数据要经过哪几层](images/ch01-01-程序和MySQL之间.png)

*图 1-1 C# 程序读一张发票，数据要经过的五层*

从图里能看出两件事：

1. 程序从来不直接读 MySQL 的数据文件。数据文件在服务器的硬盘上，只有 mysqld 能读写。
2. 中间隔着**驱动**和**网络**两层。程序连不上 MySQL，原因多半出在这两层：驱动没装好，或者网络不通、端口没放行。

### 1.2 驱动是什么

驱动（driver）是一个 dll 文件，作用是**翻译**：

- 往外：把你写的 `conn.Open()`、`cmd.ExecuteReader()` 翻译成 MySQL 协议规定格式的数据包，通过网络发给服务器。
- 往回：把服务器发回来的数据包翻译成 C# 的值，比如 `string`、`decimal`、`DateTime`。

每种数据库的网络协议都不一样。SQL Server 用的是 TDS 协议，MySQL 用的是 MySQL 自己的协议。所以：

- `System.Data.SqlClient` 只会说 TDS，连 MySQL 一定失败。第 4 章会实际试一次，看它报什么错。
- 连 MySQL 必须用 MySQL 的驱动。本书主线用 Oracle 官方的 **MySql.Data**，它就是你现有代码里 `MySqlConnection` 所在的 dll。另一个常用的驱动 MySqlConnector 在第 6、9、10 章介绍。

SQL Server 的驱动是 .NET Framework 自带的，所以你以前从来没有「装驱动」这一步。MySQL 的驱动不是 .NET 自带的，要用 NuGet 装进项目。这是从 SQL Server 换到 MySQL 最大的不同，第 5 章和第 7 章专门讲。

### 1.3 ADO.NET 的四个对象

.NET 访问数据库的那一套类叫 ADO.NET。不管连哪种数据库，都是这四个对象：

![ADO.NET 的四个对象](images/ch01-02-ADONET的四个对象.png)

*图 1-2 ADO.NET 的四个对象和 Command 的三种执行方式*

一次查询从头到尾是这样进行的：

![一次查询的全过程](images/ch01-03-一次查询的全过程.png)

*图 1-3 一次查询的全过程*

要注意第 ① 步：`new MySqlConnection(...)` 只是把连接字符串记下来，**这时还没有连网络**。所以连接字符串里写错了服务器地址，`new` 这一行不会报错，要到第 ② 步 `Open()` 才报错。

### 1.4 SqlClient 和 MySqlClient：同一套写法，换一套类名

两边的类名基本是一一对应的，只是前缀从 `Sql` 换成了 `MySql`：

![SqlClient 和 MySqlClient 对照](images/ch01-04-SqlClient和MySqlClient.png)

*图 1-4 SqlClient 和 MySqlClient 对照*

所以你的 SQL Server 经验大部分能直接用上。真正要重新学的是：

| 要重新学的 | 原因 | 在哪一章 |
|---|---|---|
| 装驱动和它依赖的 dll | SQL Server 驱动是自带的，MySQL 的要自己装 | 第 5–10 章 |
| 连接字符串的写法 | 参数名不同，还多了 SSL、认证方式相关的参数 | 第 11 章 |
| SQL 写法的差别 | 分页用 `LIMIT`，取自增 ID 用 `LAST_INSERT_ID()`，存储过程写法不同 | 第 20、21、24 章 |
| 返回值的类型 | `COUNT(*)` 返回 `long` 不是 `int`，`tinyint(1)` 会变成 `bool` | 第 15、27 章 |
| 中文和日期 | 字符集要用 utf8mb4，老数据里可能有 `0000-00-00` 这样的日期 | 第 28、29 章 |

## 功能和目的

把原理落到你现有的代码上。下面这段是你给的代码（加了行号注释，方便对照）：

```csharp
string mysqlConnectionString = ConfigurationManager.ConnectionStrings["inputivMySQLConnectionString"].ConnectionString; // ① 读连接字符串
using (MySqlConnection connection = new MySqlConnection(mysqlConnectionString))        // ② 准备连接（还没连）
{
    using (MySqlCommand command = new MySqlCommand("get_input_invoice_info", connection)) // ③ 准备命令
    {
        command.CommandType = CommandType.StoredProcedure;                             // ④ 告诉驱动这是存储过程名
        command.Parameters.AddWithValue("p_submit_by", User.Identity.Name.Substring(4)); // ⑤ 参数
        command.Parameters.AddWithValue("p_apply_status", 0);
        if (票夹.SelectedItem.Text == "全部")
        {
            command.Parameters.AddWithValue("p_folder_name", DBNull.Value);
        } else
        {
            command.Parameters.AddWithValue("p_folder_name", 票夹.SelectedItem.Text);
        }
        connection.Open();                                                             // ⑥ 这时才真正连网络
        using (MySqlDataAdapter myCommand = new MySqlDataAdapter(command))
        {
            DataTable myTable = new DataTable();
            myCommand.Fill(myTable);                                                   // ⑦ 执行，结果装进 DataTable
            MyDataGrid_UnselectInvoice.DataSource = myTable.DefaultView;               // ⑧ 以下和数据库无关
            MyDataGrid_UnselectInvoice.DataBind();
        }
    }
}                                                                                      // ⑨ using 结束，连接关闭
```

每一行在哪一层发生：

| 行 | 发生在哪一层 | 出错时的典型表现 | 详见 |
|---|---|---|---|
| ① | 你的程序读 `web.config` | 名字写错会报 `Object reference not set to an instance of an object` | 第 12 章 |
| ②③④⑤ | 你的程序 + 驱动，只在内存里准备 | 一般不出错；`MySqlConnection` 这个类找不到，说明驱动没装 | 第 5、7 章 |
| ⑥ | 驱动 → 网络 → 服务器 | 网络不通、账号密码错、认证方式不支持，都在这一行报错 | 第 14 章 |
| ⑦ | 服务器执行存储过程，结果经驱动传回 | 存储过程不存在、参数名不对、没有执行权限 | 第 25 章 |
| ⑧ | 只在你的程序里 | 和 MySQL 无关，是 WebForm 的问题 | 第 32 章 |
| ⑨ | 驱动把连接还给连接池 | 忘了关连接，时间长了会报连接池用完 | 第 13、37 章 |

这就是这一章要你掌握的东西：**报错时先看是哪一行报的，就知道该查哪一层。**

**什么时候不该用这套方法**：这本书讲的是 C# 程序直接连 MySQL。如果你只是偶尔在 SQL Server 存储过程里顺带读一点 MySQL 数据，用你已经在用的链接服务器（`EXECUTE (@sql) AT inputiv`）更省事，不用在网站里装驱动。两种做法怎么选，第 36 章专门比较。

## 方法

C# 访问 MySQL 有好几条路，本书只走一条：**C# 程序通过 MySql.Data 驱动直接连 MySQL**。你现有的代码走的就是这条路。

学习顺序是先在控制台程序里把每一步讲清楚，再把同样的代码放进 WebForm 网站：

![学习路线](images/ch01-05-学习路线.png)

*图 1-5 本书的学习路线*

为什么先用控制台程序：控制台程序只有一个 `Main` 方法，没有页面、回发（PostBack）、`web.config`、IIS 这些干扰，报错信息直接打印在窗口里。等你在控制台里把连接、查询、存储过程都跑通了，放进 WebForm 时就只需要关心页面本身的问题。

## 操作步骤

### 1.6 在现有网站里找出连 MySQL 的三样东西

> ⚠ 本节在你自己的电脑上操作，写作环境里没有你的项目，未实机验证。没有现成项目可以跳过本节。

连 MySQL 的程序一定有三样东西：**连接字符串**、**驱动 dll**、**使用驱动的代码**。在你现有的网站里把它们找出来，后面各章会经常回来对照。

**第 1 步：找连接字符串。**

在 Visual Studio 里打开网站项目，在「解决方案资源管理器」里双击 `web.config`，按 `Ctrl+F` 搜索 `inputivMySQLConnectionString`。你会看到类似这样的一行（密码和地址以你的实际内容为准）：

```xml
<add name="inputivMySQLConnectionString" connectionString="server=…;port=3306;database=…;uid=…;pwd=…;" providerName="MySql.Data.MySqlClient" />
```

**看到什么算做对**：找到了这一行，并且能认出里面的服务器地址、端口、库名、账号四项。把它们记下来，第 3 章测网络时要用。**密码不要抄到别处。**

**第 2 步：找驱动 dll。**

在文件资源管理器里打开网站目录下的 `bin` 文件夹，找 `MySql.Data.dll`。右键 →「属性」→「详细信息」，看「文件版本」。

**看到什么算做对**：找到了 `MySql.Data.dll` 并记下了版本号。版本是 6.x 的话要特别留意，第 8 章会讲旧版本连 MySQL 8.4 时的认证问题。

**第 3 步：看驱动是怎么装进来的。**

在「解决方案资源管理器」里看项目根目录有没有 `packages.config` 文件：

- 有，并且里面有 `<package id="MySql.Data" …>`：驱动是用 NuGet 装的。
- 没有，或者里面没有 MySql.Data：驱动可能是直接把 dll 复制进 `bin`、再手工添加引用的。这种做法升级和发布时容易出问题，第 31 章讲怎样改成 NuGet。

**看到什么算做对**：能说出你的项目用的是哪种方式。

**第 4 步：找使用驱动的代码。**

按 `Ctrl+Shift+F`（在文件中查找），搜索 `MySql.Data.MySqlClient`。

**看到什么算做对**：找到了文件开头有 `using MySql.Data.MySqlClient;` 的 `.cs` 文件，其中就包括上面那段发票查询代码所在的页面。

## ⚠ 常见问题

### 以为装了 MySQL 的客户端或图形工具，C# 程序就能连 MySQL

**现象**：电脑上装了 MySQL Workbench、DBeaver 或 `mysql` 命令行，能连上数据库；但在 C# 里写 `MySqlConnection`，编译报 `The type or namespace name 'MySqlConnection' could not be found`。

**原因**：图形工具和命令行是给人用的客户端，它们自带的驱动只给自己用。C# 程序要用的是 .NET 驱动，要装进**你的项目**里，跟电脑上装了什么工具无关。

**处理步骤**：

1. 在项目里用 NuGet 安装 MySql.Data（第 5 章有最简步骤）。
2. 在代码文件开头加 `using MySql.Data.MySqlClient;`。

**怎样算处理好**：`MySqlConnection` 不再标红，项目能编译通过。

**怎样预防**：记住「驱动是装在项目里的」。每个要连 MySQL 的项目都要装一次，换一台电脑打开项目时由 NuGet 自动还原。

### 以为「连数据库」只要 IP 和密码

**现象**：拿到了服务器 IP 和密码，程序还是连不上，报错信息各种各样。

**原因**：连上 MySQL 要过好几关，每一关都可能挡住：网络通不通、3306 端口有没有放行、账号是否允许从你这台电脑登录、密码对不对、库名对不对、驱动是否支持服务器的认证方式。IP 和密码只是其中两项。

**处理步骤**：

1. 先记下完整的五项信息：服务器、端口、库名、账号、密码。
2. 按第 3 章的顺序测：先测网络和端口，再用 `mysql` 命令行以同一个账号登录。
3. 命令行能登录了，再查程序。报错原文对照第 14 章。

**怎样算处理好**：能用命令行以程序账号登录，程序也能连上。

**怎样预防**：向管理员要数据库时，一次把五项都要全，同时问清楚这个账号允许从哪些电脑连接。

## 🎯 动手练习

**练习 1**：下面这段代码在执行到哪一行时才会真正连网络？如果连接字符串里的服务器地址写错了，哪一行会报错？

```csharp
MySqlConnection conn = new MySqlConnection("Server=192.168.1.61;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;");
MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM input_invoice", conn);
conn.Open();
object n = cmd.ExecuteScalar();
conn.Close();
```

验收标准：说出行号，并说明为什么前两行不报错。

**练习 2**：把下面五种报错分别归到「驱动」「网络」「账号」「服务器执行 SQL」四层中的某一层。

1. `The type or namespace name 'MySql' could not be found`
2. `Unable to connect to any of the specified MySQL hosts`
3. `Access denied for user 'app_invoice'@'192.168.1.23' (using password: YES)`
4. `Table 'invoice_demo.input_invoce' doesn't exist`
5. `Could not load file or assembly 'MySql.Data'`

验收标准：五条都归对层，并能各说一句理由。

卡住了看文末参考答案。

## 📌 一句话总结

驱动负责翻译，网络负责送达，报错时先看是哪一行报的，就知道查哪一层。

## 和 SqlClient 的对照

| 项 | SQL Server | MySQL | 要注意什么 |
|---|---|---|---|
| 驱动 | `System.Data.SqlClient`，.NET Framework 自带 | MySql.Data，要用 NuGet 装 | 每个项目都要装；发布时 dll 要一起带上 |
| 默认端口 | 1433 | 3306 | 防火墙要放行 3306 |
| 类名 | `SqlConnection`、`SqlCommand`…… | `MySqlConnection`、`MySqlCommand`…… | 只是前缀不同，用法基本一样 |
| 共用的类 | `DataTable`、`CommandType` 等在 `System.Data` | 相同 | 不需要换 |

## 下一章

下一章准备一台 MySQL 8.4，建好练习库 `invoice_demo` 和程序专用账号，后面所有例子都用它。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

第 3 行 `conn.Open()` 才真正连网络。服务器地址写错时，也是第 3 行报 `Unable to connect to any of the specified MySQL hosts`。

前两行不报错，是因为 `new MySqlConnection(...)` 只是把连接字符串保存起来（会检查格式，比如参数名是否认识），`new MySqlCommand(...)` 只是在内存里准备好 SQL。两者都不碰网络。

**练习 2**

| 报错 | 哪一层 | 理由 |
|---|---|---|
| 1 `The type or namespace name 'MySql' could not be found` | 驱动 | 编译时就报错，说明项目里没装驱动，或者没写 `using` |
| 2 `Unable to connect to any of the specified MySQL hosts` | 网络 | 驱动已经在工作，但连不到服务器的 3306 端口 |
| 3 `Access denied for user ...` | 账号 | 网络已经通了，服务器回答「账号或密码不对」，或者这个账号不允许从这台电脑登录 |
| 4 `Table ... doesn't exist` | 服务器执行 SQL | 连接和登录都成功了，是 SQL 里的表名写错了 |
| 5 `Could not load file or assembly 'MySql.Data'` | 驱动 | 编译通过了，但运行时找不到 dll，通常是发布时没把 dll 带上，第 8、35 章讲 |
