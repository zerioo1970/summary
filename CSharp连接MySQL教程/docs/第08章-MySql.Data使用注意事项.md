# 第 8 章 MySql.Data 使用注意事项

> 第二部分 驱动的安装和使用　📖 遇到时再看：第一次学可以跳过，维护老项目、升级驱动、程序报找不到 dll 时回来读。

## 这一章学什么

新装的 MySql.Data 26.10.0 连 MySQL 8.4 没有问题。麻烦多出在**老项目**上：`bin` 里放着几年前的驱动，数据库升级到 8.4 以后突然报错；或者升级了驱动，原来的连接字符串不认了。这一章学会：

- 查出老项目用的驱动版本，知道哪些老版本连 MySQL 8.4 会出问题。
- 按步骤升级驱动，知道升级后要改哪些地方。
- 看懂 `Could not load file or assembly`，找出是缺了哪个 dll、版本哪里不对。
- 打开驱动的跟踪日志，看驱动实际发给服务器的 SQL。

## 开始之前

- 第 6 章你已经会用反射打印驱动的版本和 dll 位置；第 7 章知道了依赖 dll 和绑定重定向。
- 本章新建项目 `Ch08Demo`，装 MySql.Data 26.10.0。

## 原理

### 8.1 老驱动为什么连 MySQL 8.4 会出问题

驱动要认识服务器发回来的每一样东西：认证方式、字符集名字、数据类型。服务器升级后出现了新东西，老驱动不认识，就会出错。MySQL 8.x 和 5.7 相比有两个变化，老驱动最容易栽在这里：

| 服务器的变化 | 影响哪些老驱动 |
|---|---|
| 默认认证方式从 `mysql_native_password` 改成 `caching_sha2_password`；8.4 里 `mysql_native_password` **默认是关闭的** | 很老的驱动不支持新认证方式；支持的驱动在不加密连接时也需要额外设置 |
| 字符集 `utf8` 的正式名字改成了 `utf8mb3`，服务器在结果的元数据里使用这个名字 | 不认识 `utf8mb3` 这个名字的驱动，读字符串结果时报错 |

写作环境里用几个老版本的 MySql.Data 实际连 MySQL 8.4.13，执行第 5 章的程序（`SELECT VERSION()`）：

| 驱动版本 | 结果 |
|---|---|
| 6.10.9（2019 年） | 连接成功，读结果时报 `System.NotSupportedException: Character set 'utf8mb3' is not supported by .Net Framework.` |
| 8.0.11（2018 年） | 同上 |
| 8.0.33（2023 年） | 正常 |
| 26.10.0 | 正常 |

注意「连接成功，读结果时才报错」：`conn.Open()` 没问题，一执行查询、读字符串就出错。报错信息说的是「.Net Framework 不支持这个字符集」，容易让人以为是 .NET 的问题，其实是驱动太老。

在服务器上也能看到这两个变化：

```sql
mysql> CREATE USER 'old_app'@'%' IDENTIFIED WITH mysql_native_password BY 'Old#App2027';
ERROR 1524 (HY000): Plugin 'mysql_native_password' is not loaded
mysql> SELECT plugin_name, plugin_status FROM information_schema.plugins WHERE plugin_name LIKE '%password%';
+-----------------------+---------------+
| plugin_name           | plugin_status |
+-----------------------+---------------+
| sha256_password       | ACTIVE        |
| caching_sha2_password | ACTIVE        |
| mysql_native_password | DISABLED      |
+-----------------------+---------------+
3 rows in set (0.00 sec)

mysql> SHOW VARIABLES LIKE 'character_set_system';
+----------------------+---------+
| Variable_name        | Value   |
+----------------------+---------+
| character_set_system | utf8mb3 |
+----------------------+---------+
1 row in set (0.01 sec)
```

网上有「在 my.ini 里打开 mysql_native_password」的做法，能让很老的程序继续连。但这是把服务器退回到旧的、不那么安全的认证方式，而且解决不了 `utf8mb3` 的问题。正确的做法是升级驱动。

### 8.2 新驱动删掉了一些旧写法

反过来，驱动升级也可能让老的连接字符串失效。写作环境里对比了 `MySqlSslMode`（连接字符串 `SslMode` 参数的取值）在各版本里有哪些值：

| 驱动版本 | SslMode 可以写的值 |
|---|---|
| 8.0.33、9.4.0 | None、Disabled、Preferred、Prefered、Required、VerifyCA、VerifyFull |
| 26.10.0 | Disabled、Preferred、Required、VerifyCA、VerifyFull |

9.5.0 版删掉了 `None` 和拼错的 `Prefered`（驱动的 CHANGES 文件里有记录）。老的 `web.config` 里很常见 `SslMode=None`，升级到 26.10.0 后实测：

```text
Unhandled exception. System.ArgumentException: Requested value 'None' was not found.
```

`new MySqlConnection(...)` 这一行就报错，连网络都还没碰。改成 `SslMode=Disabled` 就好了（意思相同：不加密）。

## 功能和目的

| 做什么 | 目的 | 什么时候不该这样做 |
|---|---|---|
| 升级老驱动 | 能连 MySQL 8.4，修掉老版本的错误 | 不要直接在正式网站上升级：先在测试环境里把每个页面都测一遍 |
| 看懂加载 dll 的报错 | 发布后报错时能快速找到缺的是哪个文件 | |
| 打开驱动跟踪日志 | 看到驱动实际执行的 SQL 和参数值 | 不要在正式环境长期打开：日志里有明文密码，而且会拖慢程序 |

## 方法

### 8.3 升级的步骤

![升级步骤](images/ch08-01-升级步骤.png)

*图 8-1 升级 MySql.Data 的步骤*

第 ③ 步要检查的连接字符串参数：

| 老写法 | 改成 | 原因 |
|---|---|---|
| `SslMode=None` | `SslMode=Disabled` | 9.5.0 起删掉了 None |
| `SslMode=Prefered` | `SslMode=Preferred` | 9.5.0 起删掉了拼错的写法 |
| 没写 SslMode，服务器没开 SSL | 加 `SslMode=Disabled;AllowPublicKeyRetrieval=true` 或给服务器配 SSL | 8.4 的 caching_sha2_password 在不加密的连接上要向服务器要公钥（第 14 章） |

第 ④ 步重点测的地方：字符串（中文、utf8mb3 问题）、日期（第 29 章的零日期）、`COUNT(*)` 这类返回值的类型转换（第 15 章）、存储过程调用。

## 操作步骤

### 8.4 查出老项目用的驱动版本

三个办法，第 6 章讲过，这里按老项目的情况补充：

| 办法 | 老项目里的情况 |
|---|---|
| `packages.config` | 有这个文件并且里面有 MySql.Data：直接看版本 |
| 「引用」→ MySql.Data → F4 属性 | 看「版本」（程序集版本）和「路径」。路径在 `packages` 下是 NuGet 装的；在 `bin` 或别的目录是手工引用的；路径指向 `C:\Program Files (x86)\MySQL\...` 或看不出路径，可能是装了 Connector/NET 的 MSI |
| 服务器上的 `bin\MySql.Data.dll` | 右键 →「属性」→「详细信息」看文件版本。**以服务器上实际运行的为准**，开发电脑上的可能已经不一样 |

版本是 8.0.33 以下的，连 MySQL 8.4 很可能出 8.1 节的问题，建议升级。

### 8.5 看懂 Could not load file or assembly

程序报这个错，是 .NET 在加载某个 dll 时失败了。先看报错里的名字和版本：

```text
Could not load file or assembly 'MySql.Data, Version=26.10.0.0, Culture=neutral, PublicKeyToken=c5687fc88969c44d' or one of its dependencies. 系统找不到指定的文件。
```

中文版 .NET Framework 显示「未能加载文件或程序集“MySql.Data, Version=26.10.0.0, Culture=neutral, PublicKeyToken=c5687fc88969c44d”或它的某一个依赖项。系统找不到指定的文件。」（⚠ .NET Framework 上的原文未实机验证。）

![加载 dll 失败的三种情况](images/ch08-02-加载dll失败的三种情况.png)

*图 8-2 加载 dll 失败的三种常见情况*

要注意「**或它的某一个依赖项**」：报错里的名字是 MySql.Data，真正缺的可能是 MySql.Data 依赖的某个 dll。处理办法是把开发电脑 `bin` 里的所有 dll 和服务器上的对比，缺的补上；第 7 章 7.6 节列出了全部 14 个。

### 8.6 打开驱动的跟踪日志

想知道驱动到底发了什么 SQL 给服务器时，打开 MySql.Data 的跟踪。

**第 1 步**：新建 `Ch08Demo`，装 MySql.Data 26.10.0，`Program.cs` 换成：

```csharp
// code/ch08/Ch08Demo/Program.cs
using System;
using System.Diagnostics;
using MySql.Data.MySqlClient;

namespace Ch08Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // 把驱动的跟踪信息输出到控制台窗口。正式程序里不要打开，原因见 8.6 节
            MySqlTrace.Listeners.Add(new ConsoleTraceListener());
            MySqlTrace.Switch.Level = SourceLevels.All;

            // Logging=true：让这个连接把执行过的每条 SQL 写进跟踪信息
            string connStr = "Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;Logging=true;";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM input_invoice WHERE submit_by = @user", conn);
                cmd.Parameters.AddWithValue("@user", "zhangsan");
                Console.WriteLine("zhangsan 的发票张数：" + cmd.ExecuteScalar());
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
```

| 代码 | 作用 |
|---|---|
| `MySqlTrace.Listeners.Add(new ConsoleTraceListener())` | 驱动的跟踪信息输出到控制台 |
| `MySqlTrace.Switch.Level = SourceLevels.All` | 输出所有级别的信息 |
| 连接字符串里的 `Logging=true` | 让这个连接记录每条 SQL |

**第 2 步**：Ctrl+F5 运行。实测输出（很长，这里只保留开头和最后几行）：

```text
mysql Information: 1 : 1: Connection Opened: connection string = 'server=192.168.1.60;port=3306;database=invoice_demo;user id=app_invoice;password=Inv#App2027;logging=True'
mysql Information: 3 : 1: Query Opened: SELECT @@max_allowed_packet, @@character_set_client, 
        @@character_set_connection, @@license, @@sql_mode, @@lower_case_table_names, @@autocommit
……
mysql Information: 3 : 1: Query Opened: SET NAMES utf8mb4
……
mysql Information: 10 : 1: Set Database: invoice_demo
mysql Information: 3 : 1: Query Opened: SELECT COUNT(*) FROM input_invoice WHERE submit_by = 'zhangsan'
mysql Information: 4 : 1: Resultset Opened: field(s) = 1, affected rows = -1, inserted id = -1
mysql Information: 5 : 1: Resultset Closed. Total rows=1, skipped rows=0, size (bytes)=2
mysql Information: 6 : 1: Query Closed
zhangsan 的发票张数：8
按回车键退出
mysql Information: 2 : 1: Connection Closed
```

（写作环境的原始输出里服务器是 `127.0.0.1`，上面已换成 `192.168.1.60`。）

从日志里能看出三件事：

1. **`Open()` 时驱动自己执行了好几条 SQL**：查服务器变量、`SHOW COLLATION`、`SET NAMES utf8mb4` 等。这是它准备连接的过程，所以第一次打开连接要花一点时间（第 13 章的连接池解决这个问题）。
2. **参数被替换成了值**：代码里写的是 `submit_by = @user`，日志里是 `submit_by = 'zhangsan'`。MySql.Data 默认在客户端把参数值（加好引号、转义好）填进 SQL 再发送，第 18 章讲参数化查询时会再用到这一点。
3. **第一行有明文密码**。这就是为什么正式环境不能长期打开跟踪：日志文件落到谁手里，谁就有了数据库密码。

**看到什么算做对**：输出里有 `Query Opened: SELECT COUNT(*) ... = 'zhangsan'` 这一行。

**在 .NET Framework 里用配置文件打开跟踪**：不想改代码时，也可以在 `App.config` / `web.config` 的 `<configuration>` 里加：

```xml
<system.diagnostics>
  <sources>
    <source name="mysql" switchName="MySqlSwitch" switchType="System.Diagnostics.SourceSwitch">
      <listeners>
        <add name="file" type="System.Diagnostics.TextWriterTraceListener" initializeData="D:\mysql-study\mysql-trace.log" />
      </listeners>
    </source>
  </sources>
  <switches>
    <add name="MySqlSwitch" value="All" />
  </switches>
  <trace autoflush="true" />
</system.diagnostics>
```

再在连接字符串里加 `Logging=true`。源名称 `mysql` 和上面日志每行开头的 `mysql` 一致。（⚠ 配置文件方式未实机验证。）

### 8.7 一个解决方案里统一驱动版本

网站项目引用了几个类库项目、每个都装了 MySql.Data 时，版本必须一样，否则 `bin` 里只能留一个版本的 `MySql.Data.dll`，另一个项目运行时就会报 8.5 节的版本不匹配。

右键解决方案 →「管理解决方案的 NuGet 程序包」→「合并」页，列出的就是「多个项目装了不同版本」的包。选中 MySql.Data，勾选所有项目，选同一个版本，点「安装」。（⚠ 界面未实机验证。）

## ⚠ 常见问题

### 数据库升级到 8.4 后，老网站报 Character set 'utf8mb3' is not supported

**现象**：MySQL 从 5.7 升级到 8.4 以后，老网站能打开连接，但查询时报：

```text
System.NotSupportedException: Character set 'utf8mb3' is not supported by .Net Framework.
```

**原因**：网站用的 MySql.Data 太老（写作环境实测 6.10.9、8.0.11 都会这样），不认识 8.x 服务器使用的字符集名字 `utf8mb3`。

**处理步骤**：

1. 按 8.4 节查出网站用的驱动版本。
2. 在测试环境按 8.3 节升级到 26.10.0（或至少 8.0.33）。
3. 检查并修改连接字符串（8.2 节的表）。
4. 测试所有页面，再发布。

**怎样算处理好**：页面能正常查询、显示中文。

**怎样预防**：升级 MySQL 服务器之前，先把所有连它的程序的驱动版本查一遍、升到新版本。

### 升级驱动后报 Requested value 'None' was not found

**现象**：升级到 26.10.0 后，一运行就报（实测）：

```text
Unhandled exception. System.ArgumentException: Requested value 'None' was not found.
```

**原因**：连接字符串里有 `SslMode=None`，新版本已经没有这个值（8.2 节）。

**处理步骤**：

1. 在 `web.config` / `App.config` 和代码里搜索 `SslMode`（不区分大小写，也可能写成 `Ssl Mode`）。
2. `None` 改成 `Disabled`，`Prefered` 改成 `Preferred`。

**怎样算处理好**：程序能正常连接。

**怎样预防**：升级驱动前，先读 GitHub 上 `mysql/mysql-connector-net` 仓库的 CHANGES 文件，搜 Removed、Changed 这类字样。

### 开发电脑上正常，服务器上报找不到 dll

**现象**：本机运行正常，发布到服务器后报 `Could not load file or assembly 'xxx'`。

**原因**：发布时少带了 dll。最常见的是只复制了 `MySql.Data.dll`，没带它的 13 个依赖；第 7 章 7.6 节讲过，少了依赖不一定马上报错，可能在某个功能第一次用到时才报。

**处理步骤**：

1. 记下报错里的 dll 名字和版本。
2. 对比开发电脑 `bin` 和服务器 `bin`，把缺的 dll 全部复制过去。
3. 同时检查服务器上的 `web.config` 里有没有第 7 章 7.7 节的绑定重定向。

**怎样算处理好**：服务器上的 `bin` 和开发电脑上的一致，页面不再报错。

**怎样预防**：用 Visual Studio 的「发布」功能生成发布文件（第 35 章），不要手工挑 dll。

### 服务器上加载的是 GAC 里的旧版 MySql.Data

**现象**：`bin` 里明明是 26.10.0，报错里却出现旧版本号；或者第 6 章的程序打印的 dll 位置不在 `bin` 下，而是 `C:\Windows\Microsoft.NET\assembly\GAC_MSIL\MySql.Data\...`。

**原因**：服务器上以前装过 Connector/NET 的 MSI 安装包，把 MySql.Data 放进了 GAC（全局程序集缓存）。.NET Framework 加载 dll 时，如果 GAC 里有版本完全匹配的，会优先用 GAC 里的。配置文件里的绑定重定向或别的项目的引用，有时会让程序去找 GAC 里的那个版本。

**处理步骤**：

1. 用第 6 章的程序（或者在网站里临时输出 `typeof(MySqlConnection).Assembly.Location`）确认实际加载的是哪个文件。
2. 确认没有别的程序要用后，在服务器的「应用和功能」里卸载旧的「MySQL Connector/NET」。
3. 检查 `web.config` 里 MySql.Data 的 `bindingRedirect` 的 `newVersion` 是否是 26.10.0.0。

**怎样算处理好**：打印出的 dll 位置在网站的 `bin` 下，版本是 26.10.0.0。

**怎样预防**：服务器上不要装 Connector/NET 的 MSI，驱动一律随网站的 `bin` 发布。

## 🎯 动手练习

**练习 1**：在 `Ch08Demo` 的连接字符串里加上 `SslMode=None`，运行，看报错出现在哪一行；再改成 `SslMode=Disabled`，看会出现什么新的报错，并说明原因。

验收标准：说出两次报错的文字，以及第二次报错要怎么处理（提示：第 3 章 DBeaver 的同类问题）。

**练习 2**：把 8.6 节跟踪日志里 `Open()` 时驱动自己执行的 SQL 数出来，说说为什么第 13 章要讲连接池。

验收标准：说出至少 4 条驱动自己执行的语句，并用一句话说明连接池省掉了什么。

卡住了看文末参考答案。

## 📌 一句话总结

老驱动连 8.4 会栽在 utf8mb3 和认证方式上，升级驱动时顺带改掉 SslMode=None 这类老参数。

## 和 SqlClient 的对照

| 项 | SQL Server | MySQL | 要注意什么 |
|---|---|---|---|
| 驱动升级 | 随 Windows 更新，基本不用管 | 要自己跟进版本 | 数据库升级前先升驱动 |
| 跟踪 SQL | SQL Server Profiler / 扩展事件（在服务器上看） | `MySqlTrace` + `Logging=true`（在客户端看），或服务器的 general_log（第 23 章） | 客户端跟踪日志里有明文密码 |
| 参数怎么发送 | 参数和 SQL 分开发送（`sp_executesql`） | MySql.Data 默认在客户端把值填进 SQL | 驱动负责转义，照样能防 SQL 注入（第 18 章） |

## 下一章

下一章看另一个驱动 MySqlConnector：怎样安装，怎样用它重写第 5 章的程序。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

加 `SslMode=None`：`new MySqlConnection(connStr)` 这一行就报 `System.ArgumentException: Requested value 'None' was not found.`，连接还没开始打开。因为创建连接对象时驱动就会解析连接字符串，不认识的值当场报错。

改成 `SslMode=Disabled`：这次能创建连接对象，`conn.Open()` 时报（实测）：

```text
MySql.Data.MySqlClient.MySqlException (0x80004005): Retrieval of the RSA public key is not enabled for insecure connections
```

原因和第 3 章 DBeaver 的 `Public Key Retrieval is not allowed` 相同：app_invoice 用 caching_sha2_password 认证，连接不加密时驱动要向服务器要公钥，而驱动默认不允许。处理：能用 SSL 就不要写 `SslMode=Disabled`（默认的 Preferred 会自动加密）；确实要关掉加密时，再加 `AllowPublicKeyRetrieval=true`。第 14 章详细讲。

**练习 2**

驱动在 `Open()` 时自己执行的语句（实测日志里）：

1. `SELECT @@max_allowed_packet, @@character_set_client, ...`（读服务器设置）
2. `SELECT TIMEDIFF(NOW(), UTC_TIMESTAMP())`（读服务器时区）
3. `SHOW COLLATION`（读字符集排序规则，返回 286 行）
4. `SET NAMES utf8mb4`（设置连接字符集）
5. `SET character_set_results=NULL`

加上网络握手和密码认证，一次「真正的」打开连接要和服务器来回很多次。连接池把用过的连接留着，下次 `Open()` 直接拿来用，这些步骤就都省掉了。
