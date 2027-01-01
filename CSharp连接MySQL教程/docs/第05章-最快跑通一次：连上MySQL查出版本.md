# 第 5 章 最快跑通一次：连上 MySQL 查出版本

> 第一部分 原理和准备

## 这一章学什么

用最少的步骤让 C# 程序连上 MySQL：装驱动、写十几行代码、运行，看到屏幕上打印出 `MySQL 版本：8.4.13`。

这一章只求先跑通。装驱动的细节（装了哪些 dll、配置文件里多了什么）在第 7 章讲，连接字符串的每个参数在第 11 章讲。

## 开始之前

- 上一章你已经会建「控制台应用(.NET Framework)」项目，知道 `SqlConnection` 连不了 MySQL。
- 第 3 章记下的五项信息：服务器 `192.168.1.60`、端口 `3306`、库名 `invoice_demo`、账号 `app_invoice`、密码 `Inv#App2027`。
- 电脑能访问 nuget.org（NuGet 要从网上下载驱动）。公司网络访问不了的话，先看第 7 章 7.6 节的离线安装。

## 原理

### 5.1 驱动是怎样装进项目的

MySQL 的 .NET 驱动以 **NuGet 包**的形式发布。NuGet 是 .NET 的包管理器，作用是：从 nuget.org 下载 dll，放进项目，并在项目里添加引用。

你以前连 SQL Server 不需要这一步，因为 `System.Data.SqlClient` 是 .NET Framework 自带的。MySql.Data 不是自带的，每个要连 MySQL 的项目都要装一次。

装一个 MySql.Data，NuGet 会连带装上它依赖的其他包。原因是 MySql.Data 自己也用到了别人写的库，比如加密用的 BouncyCastle、压缩用的 K4os.Compression.LZ4。这些依赖包会列在「预览更改」里，一起装进项目。

## 功能和目的

| 做什么 | 目的 | 什么时候不该这样做 |
|---|---|---|
| 用 NuGet 装 MySql.Data | 自动下载驱动和它依赖的所有 dll，版本配套 | 不要从别的项目 `bin` 里复制一个 `MySql.Data.dll` 过来引用：依赖的 dll 会缺，版本也对不上（第 7 章 7.7 节） |
| 连接字符串写在代码里 | 这一章只求最快跑通，看得最清楚 | 正式程序不要这样写，密码会留在代码里。第 12 章改为放进配置文件 |

## 方法

三步：

1. 新建项目 `Ch05Demo`（做法同第 4 章）。
2. 右键项目 →「管理 NuGet 程序包」，装 MySql.Data 26.10.0。
3. 在 `Program.cs` 里写连接代码，Ctrl+F5 运行。

## 操作步骤

> ⚠ 本章的 Visual Studio 界面无法在写作环境实测，图是示意图，以实际界面为准。代码和运行结果已实测。

### 5.2 新建项目

按第 4 章 4.4 节新建「控制台应用(.NET Framework)」，项目名 `Ch05Demo`，位置 `D:\mysql-study`，框架 .NET Framework 4.8。

### 5.3 用 NuGet 装 MySql.Data

**第 1 步**：在「解决方案资源管理器」里右键项目 `Ch05Demo` →「管理 NuGet 程序包」。

![NuGet 包管理器](images/ch05-01-NuGet包管理器.png)

*图 5-1 在 NuGet 包管理器里找到 MySql.Data*

**第 2 步**：点「安装」后，依次弹出两个窗口：

![预览更改和接受许可证](images/ch05-02-预览更改和许可证.png)

*图 5-2 预览更改和接受许可证*

「预览更改」里列出的 14 个包，是在写作环境里用 NuGet 为 .NET Framework 4.8 实际解析出来的结果。你看到的版本号可能略有不同，MySql.Data 是 26.10.0 就可以。

**第 3 步**：等「输出」窗口里出现 `已成功将“MySql.Data 26.10.0”安装到 Ch05Demo`（英文版是 `Successfully installed 'MySql.Data 26.10.0' to Ch05Demo`）。

**看到什么算做对**：「解决方案资源管理器」的「引用」下面出现了 `MySql.Data`，项目里多了一个 `packages.config` 文件。

### 5.4 写连接代码

把 `Program.cs` 的内容全部换成：

```csharp
// code/ch05/Ch05Demo/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch05Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // 连接 MySQL 需要的五项信息：服务器、端口、库名、账号、密码
            string connStr = "Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                Console.WriteLine("连接状态：" + conn.State);

                MySqlCommand cmd = new MySqlCommand("SELECT VERSION()", conn);
                object version = cmd.ExecuteScalar();
                Console.WriteLine("MySQL 版本：" + version);
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
```

逐行看：

| 代码 | 作用 |
|---|---|
| `using MySql.Data.MySqlClient;` | MySql.Data 驱动的命名空间，`MySqlConnection`、`MySqlCommand` 都在这里 |
| `string connStr = "..."` | 连接字符串：五项信息用 `键=值;` 连起来。`Uid` 是账号，`Pwd` 是密码 |
| `using (MySqlConnection conn = ...) { }` | 建一个连接对象。离开大括号时自动关闭连接，中间出了异常也会关 |
| `conn.Open();` | **这一行才真正连网络**：建立 TCP 连接、验证账号密码 |
| `conn.State` | 连接的状态，打开成功后是 `Open` |
| `new MySqlCommand("SELECT VERSION()", conn)` | 准备一条 SQL，挂在这个连接上 |
| `cmd.ExecuteScalar()` | 执行 SQL，返回结果第一行第一列的值。`SELECT VERSION()` 只有一个值，正好用它 |

除了类名前面多了 `My`，这段代码和你用 `SqlConnection` 查 `SELECT @@VERSION` 的写法完全一样。

### 5.5 运行

按 Ctrl+F5，实测输出：

```text
连接状态：Open
MySQL 版本：8.4.13
按回车键退出
```

**看到什么算做对**：打印出 `连接状态：Open` 和 8.4 开头的版本号。恭喜，C# 程序已经连上了 MySQL。

按回车退出后，再看一下 `bin\Debug` 目录：除了 `Ch05Demo.exe`，多了 `MySql.Data.dll`、`BouncyCastle.Cryptography.dll`、`Google.Protobuf.dll` 等十几个 dll。程序运行时要用它们，以后发布程序时必须一起带上。第 7 章逐个说明。

### 5.6 改错一处试试

每次只改一处，运行看报错，再改回来。报错时程序会弹出「未经处理的异常」，或者在控制台窗口里打印异常信息。下面只列异常的第一行，后面的堆栈跟踪（`at MySql.Data...` 那些行）先不用看。

**① 密码写错**：把 `Pwd=Inv#App2027` 改成 `Pwd=inv#app2027`（大小写不同）：

```text
Unhandled exception. MySql.Data.MySqlClient.MySqlException (0x80004005): Authentication to host '192.168.1.60' for user 'app_invoice' using method 'caching_sha2_password' failed with message: Access denied for user 'app_invoice'@'192.168.1.23' (using password: YES)
```

MySQL 的密码区分大小写。消息里先说「用 `caching_sha2_password` 方式认证失败」，冒号后面是服务器的原话 `Access denied`。

**② 端口写错**：把 `Port=3306` 改成 `Port=3307`：

```text
Unhandled exception. MySql.Data.MySqlClient.MySqlException (0x80004005): Unable to connect to any of the specified MySQL hosts
 ---> System.Net.Sockets.SocketException (111): Connection refused
```

`Unable to connect to any of the specified MySQL hosts` 是「连不上服务器」，网络层的问题。第二行 `--->` 开头的是内部异常，说明更具体的原因：`Connection refused`（连接被拒绝，那个端口上没有程序在监听）。

**③ 库名写错**：把 `Database=invoice_demo` 改成 `Database=invoice_dem`：

```text
Unhandled exception. MySql.Data.MySqlClient.MySqlException (0x80004005): Authentication to host '192.168.1.60' for user 'app_invoice' using method 'caching_sha2_password' failed with message: Access denied for user 'app_invoice'@'%' to database 'invoice_dem'
```

注意，这里报的不是「库不存在」，而是「没有权限访问 invoice_dem 这个库」。因为 app_invoice 只有 invoice_demo 的权限，MySQL 不会告诉一个没权限的账号「这个库存不存在」。用 root 连一个不存在的库，才会报 `Unknown database 'invoice_dem'`。

关于实测输出：写作环境的 MySQL 和程序在同一台机器上，原始输出里的地址是 `127.0.0.1` 和 `'app_invoice'@'localhost'`，上面已经换成了你的环境里会看到的 `192.168.1.60` 和你电脑的 IP（示例 `192.168.1.23`）。Unhandled exception 这一行在 .NET Framework 上显示为「未经处理的异常: ……」，后面的消息文字相同。

## ⚠ 常见问题

### 编译报 The type or namespace name 'MySql' could not be found

**现象**：生成项目时报错（实测，.NET Framework 4.8 编译）：

```text
Program.cs(3,7): error CS0246: The type or namespace name 'MySql' could not be found (are you missing a using directive or an assembly reference?)
```

中文版 Visual Studio 显示「未能找到类型或命名空间名“MySql”(是否缺少 using 指令或程序集引用?)」，错误号同样是 CS0246。

**原因**：项目里没有装 MySql.Data。常见的情况：新建了项目忘了装；装到了解决方案里的另一个项目；复制代码到新项目时只复制了 `.cs` 文件。

**处理步骤**：

1. 右键**当前这个项目**（不是解决方案）→「管理 NuGet 程序包」→「已安装」，看有没有 MySql.Data。
2. 没有就按 5.3 节安装。
3. 有的话，看「引用」下的 `MySql.Data` 前面有没有黄色感叹号。有感叹号说明包没有下载下来，右键解决方案 →「还原 NuGet 包」。

**怎样算处理好**：重新生成，没有 CS0246。

**怎样预防**：每建一个要连 MySQL 的项目，第一件事就是装 MySql.Data。

### 运行报 Unable to connect to any of the specified MySQL hosts

**现象**：`conn.Open()` 这一行报 `Unable to connect to any of the specified MySQL hosts`。

**原因**：连不到服务器的端口。看内部异常（`--->` 那一行）能知道具体原因：`Connection refused` 是端口上没有程序监听；`Timeout expired` 是等了很久没回应，一般是防火墙挡住了，或者服务器地址写错了，那台机器不存在。

**处理步骤**：

1. 核对连接字符串里的 `Server` 和 `Port`。
2. 在同一台电脑上运行 `Test-NetConnection 192.168.1.60 -Port 3306`（第 3 章 3.3 节）。
3. `TcpTestSucceeded` 是 False 时，按第 3 章去服务器上查服务、监听地址和防火墙。

**怎样算处理好**：`Test-NetConnection` 成功，程序能打印出版本号。

**怎样预防**：写连接代码之前，先用 `Test-NetConnection` 和 `mysql` 命令行测一遍。

### 运行报 Access denied for user

**现象**：报 `... failed with message: Access denied for user 'app_invoice'@'192.168.1.23' (using password: YES)`。

**原因**：网络通了，MySQL 拒绝了这个账号：密码不对，或者没有能匹配「这个用户名 + 你电脑 IP」的账号（第 2 章 2.2 节）。

**处理步骤**：

1. 用同样的账号、密码在 `mysql` 命令行里登录：`mysql -h 192.168.1.60 -u app_invoice -p`。
2. 命令行也失败：是账号问题，按第 2 章常见问题「密码明明是对的，登录还是 Access denied」处理。
3. 命令行能登录、程序不能：仔细核对连接字符串里的密码，尤其是大小写、全角半角、前后有没有空格。

**怎样算处理好**：程序能打印出版本号。

**怎样预防**：连接字符串里的密码从一个地方复制，不要手工重新输入。

## 🎯 动手练习

**练习 1**：修改程序，除了版本号，再查出并打印当前是哪个账号、连的是哪个库（提示：`SELECT CURRENT_USER()`、`SELECT DATABASE()`）。

验收标准：输出里有 `app_invoice@%` 和 `invoice_demo`。

**练习 2**：把连接字符串里的 `Server=192.168.1.60` 改成一个不存在的地址 `192.168.1.61`，运行，记下报错用了多长时间，并说明和端口写错时有什么不同。

验收标准：说出报错的第一行和内部异常，以及为什么这次要等很久。

卡住了看文末参考答案。

## 📌 一句话总结

装 MySql.Data、写 `MySqlConnection` 和 `Open()`，就能连上 MySQL；报错先看第一行说的是哪一层。

## 和 SqlClient 的对照

| 项 | SQL Server | MySQL | 要注意什么 |
|---|---|---|---|
| 命名空间 | `using System.Data.SqlClient;` | `using MySql.Data.MySqlClient;` | 要先装 NuGet 包 |
| 连接字符串 | `Server=地址;Database=库;User ID=账号;Password=密码;` | `Server=地址;Port=3306;Database=库;Uid=账号;Pwd=密码;` | MySql.Data 也认 `User ID`、`Password`，第 11 章讲 |
| 查版本 | `SELECT @@VERSION` | `SELECT VERSION()` | MySQL 也支持 `SELECT @@version` |
| 密码错误的报错 | `Login failed for user 'xxx'.` | `Access denied for user 'xxx'@'IP'` | MySQL 会告诉你它认为你从哪个 IP 来 |

## 下一章

已经连上了，下一章停下来认识一下 MySQL 的两个 .NET 驱动：MySql.Data 和 MySqlConnector，它们有什么区别，该怎么选。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

```csharp
// code/ch05/Answer1/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch05Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            string connStr = "Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                MySqlCommand cmd1 = new MySqlCommand("SELECT VERSION()", conn);
                Console.WriteLine("MySQL 版本：" + cmd1.ExecuteScalar());

                // CURRENT_USER() 是 MySQL 匹配到的账号，权限按它算
                MySqlCommand cmd2 = new MySqlCommand("SELECT CURRENT_USER()", conn);
                Console.WriteLine("当前账号：" + cmd2.ExecuteScalar());

                // DATABASE() 是当前所在的库，也就是连接字符串里 Database 的值
                MySqlCommand cmd3 = new MySqlCommand("SELECT DATABASE()", conn);
                Console.WriteLine("当前库：" + cmd3.ExecuteScalar());
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
```

实测输出：

```text
MySQL 版本：8.4.13
当前账号：app_invoice@%
当前库：invoice_demo
按回车键退出
```

思路：三次查询共用一个打开的连接，每次新建一个 `MySqlCommand`。连接只开一次，比每次查询都重新开连接快。

**练习 2**

实测（连接超时设为 3 秒时）：

```text
MySqlException: Unable to connect to any of the specified MySQL hosts
内部异常：Timeout expired.  The timeout period elapsed prior to completion of the operation or the server is not responding
```

第一行和端口写错时一样，都是「连不上服务器」。区别在内部异常：端口写错时对方机器立刻回复「这个端口没人」（Connection refused），所以马上报错；地址不存在时没有任何机器回应，驱动只能一直等，等到连接超时才报 `Timeout expired`。MySql.Data 默认的连接超时是 15 秒，所以不改设置时要等 15 秒左右。第 11 章讲怎样用 `Connection Timeout` 参数调整等待时间。
