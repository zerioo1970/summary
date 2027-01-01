# 第 9 章 安装和使用 MySqlConnector

> 第二部分 驱动的安装和使用　📖 遇到时再看：本书主线用 MySql.Data。接手用 MySqlConnector 的项目、或者打算换驱动时再读。

## 这一章学什么

- 在 .NET Framework 4.8 项目里安装 MySqlConnector 3.1.1，看它带进了哪些依赖。
- 用 MySqlConnector 重写第 5 章的程序，比较两个驱动的报错信息。
- 认识异步方法 `OpenAsync`、`ExecuteScalarAsync`，知道什么时候用、为什么本书在 WebForm 里不用。

## 开始之前

- 第 6 章你已经知道 MySqlConnector 是社区开发的驱动，MIT 许可证，类名和 MySql.Data 相同。
- 本章新建两个项目：`Ch09Demo`、`Ch09Async`。**不要**在已经装了 MySql.Data 的项目里再装 MySqlConnector（第 6 章常见问题）。

## 原理

### 9.1 同样的类名，不同的命名空间

MySqlConnector 有意和 MySql.Data 保持相同的类名：`MySqlConnection`、`MySqlCommand`、`MySqlDataReader`、`MySqlDataAdapter`、`MySqlParameter`、`MySqlException`。区别只在命名空间：

| 驱动 | using |
|---|---|
| MySql.Data | `using MySql.Data.MySqlClient;` |
| MySqlConnector | `using MySqlConnector;` |

这样设计是为了让老项目换驱动时尽量少改代码。但「类名相同」不等于「行为完全相同」，有些默认设置和细节不一样，第 10 章专门对照。

### 9.2 异步方法是什么

数据库查询的大部分时间，程序是在**等**：等网络把 SQL 送到服务器，等服务器执行，等结果传回来。

- 同步方法（`Open()`、`ExecuteScalar()`）：等待期间，当前线程什么也不干，就停在那一行。
- 异步方法（`OpenAsync()`、`ExecuteScalarAsync()`）配合 `await`：等待期间把线程让出去做别的事，结果回来后再接着往下执行。

对一个同时处理几千个请求的网站，这能省下很多线程。对控制台程序或一般的 WebForm 页面，一次只查几次数据库，同步和异步在速度上没有区别。

两个驱动都有 `...Async` 方法。MySqlConnector 从一开始就按异步设计，它的异步方法是真正的异步；MySql.Data 的异步方法在老版本里有一部分其实是同步执行的（9.7.0 版的 CHANGES 里写着「把同步和异步的代码路径分开了」）。

## 功能和目的

| 做什么 | 目的 | 什么时候不该这样做 |
|---|---|---|
| 用 MySqlConnector | 依赖少、MIT 许可证、异步性能好 | 老项目已经用 MySql.Data 并且运行正常，没有必要换 |
| 用异步方法 | 高并发网站里省线程 | WebForm 页面里不要随手写：要改页面设置、换写法，出错更难查（9.6 节） |

## 方法

1. 新建 `Ch09Demo`，装 MySqlConnector，把第 5 章代码的 using 换掉，运行（9.3–9.4 节）。
2. 改错几处，和第 5 章 MySql.Data 的报错对比（9.5 节）。
3. 新建 `Ch09Async`，写一个异步的版本（9.6 节）。

## 操作步骤

> ⚠ Visual Studio 界面和 NuGet 命令输出未实机验证；依赖包列表、代码和运行结果已实测。

### 9.3 安装 MySqlConnector

新建「控制台应用(.NET Framework)」项目 `Ch09Demo`（4.8），打开「程序包管理器控制台」，默认项目选 `Ch09Demo`：

```text
PM> Install-Package MySqlConnector -Version 3.1.1
```

也可以用图形界面：「管理 NuGet 程序包」→ 搜索 `MySqlConnector`，选作者 Bradley Grainger 的那个。MySqlConnector 是 MIT 许可证，**不会**弹出「接受许可证」窗口。

写作环境为 .NET Framework 4.8 实际解析出的包（共 11 个，MySql.Data 是 14 个）：

| 包 | 版本 |
|---|---|
| MySqlConnector | 3.1.1 |
| Microsoft.Bcl.AsyncInterfaces | 10.0.16 |
| Microsoft.Bcl.Memory | 10.0.16 |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.16 |
| Microsoft.Extensions.Logging.Abstractions | 10.0.16 |
| System.Buffers | 4.6.1 |
| System.Diagnostics.DiagnosticSource | 10.0.16 |
| System.Memory | 4.6.3 |
| System.Numerics.Vectors | 4.6.1 |
| System.Runtime.CompilerServices.Unsafe | 6.1.2 |
| System.Threading.Tasks.Extensions | 4.6.3 |

除了 MySqlConnector 自己，都是微软的基础库，没有第三方的加密、压缩库。`Microsoft.Extensions.Logging.Abstractions` 用来输出日志（9.7 节）。

**看到什么算做对**：「引用」里有 `MySqlConnector`，`packages.config` 里有上面这些包。

### 9.4 用 MySqlConnector 重写第 5 章的程序

`Program.cs` 换成：

```csharp
// code/ch09/Ch09Demo/Program.cs
using System;
using MySqlConnector;

namespace Ch09Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // 和第 5 章的代码相比，只改了文件开头的 using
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

和第 5 章比，只有第 3 行的 using 不一样。Ctrl+F5 运行，实测输出：

```text
连接状态：Open
MySQL 版本：8.4.13
按回车键退出
```

生成后 `bin\Debug` 里的 dll（写作环境用 .NET Framework 4.8 编译的实际结果）：

```text
Microsoft.Bcl.AsyncInterfaces.dll
Microsoft.Bcl.Memory.dll
Microsoft.Extensions.DependencyInjection.Abstractions.dll
Microsoft.Extensions.Logging.Abstractions.dll
MySqlConnector.dll
System.Buffers.dll
System.Diagnostics.DiagnosticSource.dll
System.Memory.dll
System.Numerics.Vectors.dll
System.Runtime.CompilerServices.Unsafe.dll
System.Threading.Tasks.Extensions.dll
```

**看到什么算做对**：打印出版本号。

### 9.5 改错一处：和 MySql.Data 的报错对比

每次改一处，运行后看异常的第一行（实测，地址已换成读者环境）：

| 改法 | MySqlConnector | MySql.Data（第 5 章） |
|---|---|---|
| 密码写错 | `MySqlConnector.MySqlException (0x80004005): Access denied for user 'app_invoice'@'192.168.1.23' (using password: YES)` | 前面多一句 `Authentication to host ... using method 'caching_sha2_password' failed with message:` |
| 端口写成 3307 | `Unable to connect to any of the specified MySQL hosts.`（结尾有句号） | 同样的文字，没有句号 |
| 库名写错 | `Access denied for user 'app_invoice'@'%' to database 'invoice_dem'` | 同上，前面多一句认证失败的说明 |
| 加上 `Logging=true` | `System.ArgumentException: Option 'logging' not supported.` | 正常（第 8 章的跟踪日志开关） |

服务器返回的那部分文字（`Access denied ...`）两个驱动一样，因为那是 MySQL 服务器说的；驱动自己加的说明、异常的命名空间不一样。所以**判断错误时看服务器的原话和错误号**（第 14 章讲 `MySqlException.Number`），不要依赖驱动自己加的文字。

最后一行值得注意：MySql.Data 认识的连接字符串参数，MySqlConnector 不一定认识，不认识就在 `new MySqlConnection(...)` 时报 `Option '...' not supported.`。换驱动时要检查连接字符串，第 10 章列出常见的差异。

### 9.6 异步版本

新建项目 `Ch09Async`，装 MySqlConnector 3.1.1，`Program.cs` 换成：

```csharp
// code/ch09/Ch09Async/Program.cs
using System;
using System.Threading.Tasks;
using MySqlConnector;

namespace Ch09Async
{
    internal class Program
    {
        // async Task Main：C# 7.1 起控制台程序的 Main 可以写成异步的，C# 7.3 能用
        static async Task Main(string[] args)
        {
            string connStr = "Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                // await：等待打开连接，等待期间当前线程可以去做别的事
                await conn.OpenAsync();

                MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM input_invoice", conn);
                object count = await cmd.ExecuteScalarAsync();
                Console.WriteLine("发票张数：" + count);
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
```

| 代码 | 作用 |
|---|---|
| `static async Task Main` | Main 方法写成异步的。C# 7.1 开始支持，.NET Framework 4.8 默认的 C# 7.3 能用 |
| `await conn.OpenAsync()` | 异步打开连接，等打开完成后才执行下一行 |
| `await cmd.ExecuteScalarAsync()` | 异步执行，返回值和 `ExecuteScalar()` 一样 |

运行，实测输出：

```text
发票张数：10
按回车键退出
```

从结果看和同步版本没有区别。异步的好处只在「同时有很多请求在等数据库」时才体现出来。

**为什么本书在 WebForm 里不用异步**：WebForm 页面要用异步，需要在 `<%@ Page %>` 里加 `Async="true"`，再用 `RegisterAsyncTask` 注册异步任务，不能直接在 `Page_Load` 里 `await`；写错了会出现页面卡死、`An asynchronous operation cannot be started at this time` 之类的错误，新手很难查。你的网站一个页面一般只查几次数据库，同步写法完全够用。

**改错一处试试**：把 `static async Task Main` 改回 `static void Main`，生成项目，报：

```text
Program.cs(18,17): error CS4033: The 'await' operator can only be used within an async method. Consider marking this method with the 'async' modifier and changing its return type to 'Task'.
```

`await` 只能写在 `async` 方法里。

### 9.7 MySqlConnector 怎样看驱动日志

MySqlConnector 没有 MySql.Data 的 `MySqlTrace` 和 `Logging=true`。它通过 `Microsoft.Extensions.Logging` 输出日志，要自己接一个日志组件（比如 NLog、Serilog），配置比 MySql.Data 复杂，本书不展开。想看程序实际执行了什么 SQL，用第 23 章讲的服务器端 general_log，两个驱动都适用。

## ⚠ 常见问题

### 装了 MySqlConnector，代码里 MySql.Data.MySqlClient 报错

**现象**：从网上或老项目复制来的代码，装了 MySqlConnector 以后编译报（实测）：

```text
error CS0246: The type or namespace name 'MySql' could not be found (are you missing a using directive or an assembly reference?)
```

**原因**：代码里写的是 `using MySql.Data.MySqlClient;`，这是 MySql.Data 的命名空间；MySqlConnector 的命名空间是 `MySqlConnector`。

**处理步骤**：

1. 把 `using MySql.Data.MySqlClient;` 改成 `using MySqlConnector;`。
2. 代码里写了完整类名的（比如 `MySql.Data.MySqlClient.MySqlException`），也改成 `MySqlConnector.MySqlException`。
3. 全项目搜索 `MySql.Data`，确认没有漏掉的。

**怎样算处理好**：编译通过。

**怎样预防**：复制代码前先看它 using 的是哪个驱动。

### 连接字符串里的参数 MySqlConnector 不认识

**现象**：`new MySqlConnection(connStr)` 这一行报 `System.ArgumentException: Option 'xxx' not supported.`

**原因**：连接字符串里有 MySql.Data 才有的参数，比如 `Logging`（实测）。

**处理步骤**：

1. 看报错里引号中的参数名。
2. 查 MySqlConnector 的连接选项文档（mysqlconnector.net 网站的 Connection Options 页），看有没有同样作用的参数。
3. 没有对应参数的，删掉这一项。

**怎样算处理好**：能创建连接对象并打开连接。

**怎样预防**：换驱动前把连接字符串里的参数逐个核对一遍（第 10 章和附录 A）。

## 🎯 动手练习

**练习 1**：把 `Ch09Async` 改成异步查出 zhangsan 的未使用发票张数和合计金额（两条 SQL，都用 `ExecuteScalarAsync`）。

验收标准：输出 `7` 张和合计金额；Main 方法里至少有三个 `await`。

**练习 2**：在 `Ch09Demo` 的连接字符串里加上 `SslMode=Disabled`，运行；再用第 5 章的 MySql.Data 程序加上同样的参数运行。比较结果。

验收标准：说出两个驱动的结果是否相同。

卡住了看文末参考答案。

## 📌 一句话总结

MySqlConnector 只要换一行 using 就能用，但报错文字和连接参数和 MySql.Data 不完全一样。

## 和 SqlClient 的对照

| 项 | SQL Server | MySQL（MySqlConnector） | 要注意什么 |
|---|---|---|---|
| 新旧两个驱动 | `System.Data.SqlClient` → `Microsoft.Data.SqlClient` | MySql.Data / MySqlConnector | 都是「类名相同、命名空间不同」 |
| 异步方法 | `OpenAsync`、`ExecuteReaderAsync` | 同名 | 用法相同 |
| 未知的连接参数 | `Keyword not supported: 'xxx'.` | `Option 'xxx' not supported.` | 都在创建连接对象时报错 |

## 下一章

下一章对照两个驱动的行为差异，讲清楚从 MySql.Data 换成 MySqlConnector 要改哪些地方。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

```csharp
// code/ch09/Answer1/Program.cs
using System;
using System.Threading.Tasks;
using MySqlConnector;

namespace Ch09Async
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            string connStr = "Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                await conn.OpenAsync();

                MySqlCommand cmd1 = new MySqlCommand(
                    "SELECT COUNT(*) FROM input_invoice WHERE submit_by = @user AND apply_status = 0", conn);
                cmd1.Parameters.AddWithValue("@user", "zhangsan");
                object count = await cmd1.ExecuteScalarAsync();

                MySqlCommand cmd2 = new MySqlCommand(
                    "SELECT SUM(amount) FROM input_invoice WHERE submit_by = @user AND apply_status = 0", conn);
                cmd2.Parameters.AddWithValue("@user", "zhangsan");
                object total = await cmd2.ExecuteScalarAsync();

                Console.WriteLine("zhangsan 未使用的发票：" + count + " 张");
                Console.WriteLine("合计金额：" + total);
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
```

实测输出：

```text
zhangsan 未使用的发票：7 张
合计金额：1870.40
按回车键退出
```

思路：两条命令共用一个连接，一个 `await OpenAsync`、两个 `await ExecuteScalarAsync`。参数化的写法 `@user` 第 18 章详讲。

**练习 2**

实测结果不同：

| 驱动 | 加 `SslMode=Disabled` 后 |
|---|---|
| MySqlConnector 3.1.1 | 连接成功，`SHOW SESSION STATUS LIKE 'Ssl_cipher'` 为空，说明确实没加密 |
| MySql.Data 26.10.0 | 报 `Retrieval of the RSA public key is not enabled for insecure connections`，要再加 `AllowPublicKeyRetrieval=true` |

这正是第 10 章要讲的「同样的参数，两个驱动行为不同」的例子。（写作环境里 MySQL 和程序在同一台机器上；MySQL 在另一台服务器上时结果是否相同，未实机验证。）
