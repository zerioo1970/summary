# 第 6 章 两个驱动：MySql.Data 和 MySqlConnector

> 第二部分 驱动的安装和使用

## 这一章学什么

在 NuGet 上搜 MySQL，会出来一长串包。这一章弄清楚：

- C# 连 MySQL 常用的两个驱动 MySql.Data 和 MySqlConnector 是谁开发的、有什么区别、该选哪个。
- 两个驱动的版本号、许可证、支持哪些 .NET 版本。
- 怎样查出一个项目实际用的是哪个驱动、哪个版本。

## 开始之前

- 上一章你已经用 NuGet 装了 MySql.Data，连上了 MySQL。
- 需要的环境：Visual Studio 2026，能访问 nuget.org 网站。

## 原理

### 6.1 驱动在程序里处在哪一层

![两个驱动的位置](images/ch06-01-两个驱动的位置.png)

*图 6-1 两个驱动做的是同一件事*

两个驱动都是用 C# 写的 dll，都实现了 MySQL 的网络协议，都按 ADO.NET 的规矩提供 `MySqlConnection` 这些类。你写的代码、服务器上的 MySQL 都不用为此改变。

它们的区别在于**谁写的、怎么写的**：

### 6.2 MySql.Data：Oracle 官方驱动

- MySQL 属于 Oracle 公司。Oracle 官方发布的 .NET 驱动正式名称叫 **MySQL Connector/NET**，NuGet 包名是 **MySql.Data**。
- 命名空间：`MySql.Data.MySqlClient`。
- 网上的教程、公司的老项目，大多数用的是它。你现有的发票代码也是。
- 源代码公开在 GitHub 的 `mysql/mysql-connector-net` 仓库，每个版本改了什么写在仓库的 `CHANGES` 文件里。

**版本号**：这几年的版本号变化比较大，看到不同的版本号不要奇怪：

| 版本 | 发布时间 | 说明 |
|---|---|---|
| 6.x | 2019 年以前（最后一版 6.10.9，2019-07） | 很多老项目还在用。**不支持 MySQL 8 默认的 caching_sha2_password 认证方式**，连 8.4 会失败（第 8 章） |
| 8.0.x | 2018-04 – 2023-04（8.0.11 到 8.0.33） | 版本号跟 MySQL 8.0 对齐 |
| 8.1 – 9.7 | 2023-07 – 2026-04 | 跟着 MySQL 服务器的版本号走，大约每季度一个版本 |
| 26.7.0、26.10.0 | 2026 年 7 月、10 月 | 改成了「年份.月份」的形式，26.7 就是 2026 年 7 月发布的（写作时没有找到官方对改版本号的说明，这是按发布日期对照得出的） |

版本号大，不代表要求的 MySQL 版本高。26.10.0 连 MySQL 8.4 没有问题，本书全部实测过。

**许可证**：GPL-2.0，附加 Universal FOSS Exception（通用自由开源软件例外）。安装时 NuGet 会弹出「接受许可证」窗口，就是因为这个包要求安装前确认许可证。

### 6.3 MySqlConnector：社区驱动

- 由社区开发者（主要作者 Bradley Grainger）从零重新写的驱动，不是 Oracle 的代码改出来的。
- NuGet 包名和命名空间都是 **MySqlConnector**。
- 许可证是 MIT，限制最少。
- 从一开始就按异步方式设计，`OpenAsync`、`ExecuteReaderAsync` 这些方法是真正的异步。这在 ASP.NET Core 这类大量并发的网站里有用；在 WebForm 里，本书仍然用同步写法（第 9 章解释原因）。
- 依赖的包比 MySql.Data 少。

### 6.4 对照

![两个驱动对照](images/ch06-02-两个驱动对照.png)

*图 6-2 两个驱动对照*

表里的版本、许可证、支持的 .NET 版本都取自 nuget.org 上两个包的信息。

## 功能和目的

| 情况 | 选哪个 | 理由 |
|---|---|---|
| 维护已有项目 | **项目原来用哪个就继续用哪个** | 换驱动要改代码、要重新测试，没有必要不要换 |
| 新项目，公司其他项目用 MySql.Data | MySql.Data | 大家的代码可以互相复制，出了问题好商量 |
| 新项目，对许可证有顾虑，或者需要高并发异步 | MySqlConnector | MIT 许可证，异步性能好 |
| 本书 | MySql.Data | 和你现有的代码一致。第 9、10 章讲 MySqlConnector 的用法和切换 |

**什么时候不该这样选**：不要因为「某某驱动更快」就把稳定运行的老项目换掉。在 WebForm 这种一次请求查几次数据库的场景里，两个驱动的速度差别你感觉不出来；换驱动带来的行为差异（第 10 章）反而可能引出新问题。

**一个项目里只用一个**。两个都装上时，同一个文件里写了两个驱动的 using，编译器不知道 `MySqlConnection` 指哪一个，会报「不明确的引用」；分别写在不同文件里虽然能编译，但项目里就有了两套驱动、两套连接池，出了问题很难查。

## 方法

### 6.5 许可证对公司内部系统意味着什么

这里只讲事实，是否合规请以公司法务的意见为准：

| 许可证 | 要点 |
|---|---|
| MIT（MySqlConnector） | 可以在任何软件里使用、修改、分发，保留原作者的版权声明即可 |
| GPL-2.0（MySql.Data） | 如果你把用了它的软件**分发**给别人（比如卖给客户安装），通常要求按 GPL 公开你的源代码。Universal FOSS Exception 放宽了它和其他开源软件一起使用时的限制。Oracle 另外出售商业许可证 |

公司内部自己开发、自己部署的网站，不涉及把软件分发给公司以外的人，一般不会碰到 GPL 的分发条款。要把软件卖给客户、装到客户的服务器上时，请先问法务。

### 6.6 怎样查一个项目用的是哪个驱动

三个办法，从简单到确定：

1. **看代码开头的 using**：`using MySql.Data.MySqlClient;` 是 MySql.Data，`using MySqlConnector;` 是 MySqlConnector。
2. **看 NuGet**：右键项目 →「管理 NuGet 程序包」→「已安装」，看有哪个包、什么版本；或者打开项目里的 `packages.config`。
3. **让程序自己说**：在程序里用反射打印 `MySqlConnection` 所在的 dll 和版本。这个办法最可靠，发布到服务器以后也能用，下面 6.7 节动手做。

## 操作步骤

### 6.7 写一个程序，打印驱动的名字和版本

**第 1 步**：新建「控制台应用(.NET Framework)」项目 `Ch06Demo`，用 NuGet 装 MySql.Data 26.10.0（做法同第 5 章）。

**第 2 步**：把 `Program.cs` 换成：

```csharp
// code/ch06/Ch06Demo/Program.cs
using System;
using System.Reflection;
using MySql.Data.MySqlClient;

namespace Ch06Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // MySqlConnection 这个类是从哪个 dll 加载的？用反射看它所在的程序集
            Assembly asm = typeof(MySqlConnection).Assembly;
            AssemblyName name = asm.GetName();

            Console.WriteLine("命名空间：" + typeof(MySqlConnection).Namespace);
            Console.WriteLine("程序集名：" + name.Name);
            Console.WriteLine("程序集版本：" + name.Version);

            // 文件版本和产品版本写在 dll 的「属性 → 详细信息」里
            AssemblyFileVersionAttribute fileVer = asm.GetCustomAttribute<AssemblyFileVersionAttribute>();
            AssemblyInformationalVersionAttribute infoVer = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            Console.WriteLine("文件版本：" + (fileVer == null ? "（没有）" : fileVer.Version));
            Console.WriteLine("产品版本：" + (infoVer == null ? "（没有）" : infoVer.InformationalVersion));
            Console.WriteLine("dll 位置：" + asm.Location);

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
```

代码说明：

| 代码 | 作用 |
|---|---|
| `typeof(MySqlConnection).Assembly` | 找到 `MySqlConnection` 这个类所在的程序集（dll） |
| `GetName().Version` | 程序集版本，.NET 加载 dll 时按它匹配，第 7、8 章的绑定重定向就是在改这个号 |
| `AssemblyFileVersionAttribute` | 文件版本，就是 dll 右键「属性 → 详细信息」里看到的那个 |
| `asm.Location` | dll 实际是从哪个路径加载的。排查「到底用的是哪个 dll」时最有用 |

这个程序不连数据库，不需要 MySQL 在运行。

**第 3 步**：Ctrl+F5 运行。实测输出（写作环境是 Linux，dll 位置显示的是 Linux 路径）：

```text
命名空间：MySql.Data.MySqlClient
程序集名：MySql.Data
程序集版本：26.10.0.0
文件版本：26.10.0.0
产品版本：26.10.0.0
dll 位置：/projects/sandbox/.tools/cs/Ch06Demo/out/MySql.Data.dll
按回车键退出
```

在你的电脑上，dll 位置会是 `D:\mysql-study\Ch06Demo\Ch06Demo\bin\Debug\MySql.Data.dll`。

**看到什么算做对**：程序集名是 `MySql.Data`，版本是 `26.10.0.0`，dll 位置在项目的 `bin\Debug` 下。

**改错一处试试**：把 `using MySql.Data.MySqlClient;` 删掉，生成项目，报 `CS0246: The type or namespace name 'MySqlConnection' could not be found`。驱动装着，但代码不知道 `MySqlConnection` 在哪个命名空间里。

### 6.8 在 nuget.org 上查看包的信息

用浏览器打开 `https://www.nuget.org/packages/MySql.Data`，页面上能看到：

| 位置 | 内容 |
|---|---|
| 标题下面 | 当前版本号 |
| 右侧「License」 | 许可证 |
| 「Dependencies」页 | 按 .NET 版本列出依赖的包。展开 `.NETFramework 4.8`，就是装进你项目时会连带装上的包 |
| 「Versions」页 | 所有历史版本和发布日期 |

MySqlConnector 的页面是 `https://www.nuget.org/packages/MySqlConnector`。（⚠ 网页界面未实机验证，以实际页面为准。）

**看到什么算做对**：能在 Dependencies 页找到 `.NETFramework 4.8` 下面列出的 5 个包：BouncyCastle.Cryptography、Google.Protobuf、K4os.Compression.LZ4.Streams、System.Configuration.ConfigurationManager、ZstdSharp.Port。第 5 章「预览更改」里是 14 个包，因为这 5 个包自己又依赖别的包。

## ⚠ 常见问题

### NuGet 上搜 MySQL 出来很多包，不知道装哪个

**现象**：搜索 mysql，结果里有 MySql.Data、MySql.Data.EntityFramework、MySql.EntityFrameworkCore、MySqlConnector、MySql.Web、Pomelo.EntityFrameworkCore.MySql 等。

**原因**：这些包各有用途，只有两个是本书讲的 ADO.NET 驱动，其余是在驱动之上给别的框架用的。

**处理步骤**：按用途对照：

| 包 | 是什么 | 本书用不用 |
|---|---|---|
| MySql.Data | Oracle 官方 ADO.NET 驱动 | 用 |
| MySqlConnector | 社区 ADO.NET 驱动 | 第 9、10 章 |
| MySql.Data.EntityFramework | 让 Entity Framework 6 能用 MySQL | 不用 |
| MySql.EntityFrameworkCore、Pomelo.EntityFrameworkCore.MySql | 让 EF Core 能用 MySQL | 不用 |
| MySql.Web | 让 ASP.NET 的会员、角色、Session 存到 MySQL | 不用 |

**怎样算处理好**：项目里只装了 MySql.Data。

**怎样预防**：装包时看清作者和包名，名字后面带别的字的都不是驱动本身。

### 同时装了两个驱动，报不明确的引用

**现象**：编译报（实测）：

```text
error CS0104: 'MySqlConnection' is an ambiguous reference between 'MySql.Data.MySqlClient.MySqlConnection' and 'MySqlConnector.MySqlConnection'
```

中文版 Visual Studio 显示「“MySqlConnection”是“MySql.Data.MySqlClient.MySqlConnection”和“MySqlConnector.MySqlConnection”之间的不明确的引用」。

**原因**：项目里两个驱动都装了，而且这个文件开头同时写了 `using MySql.Data.MySqlClient;` 和 `using MySqlConnector;`。两个驱动的类名完全相同，编译器不知道该用哪一个。

**处理步骤**：

1. 决定留哪一个（一般留项目原来用的那个）。
2. 「管理 NuGet 程序包」→「已安装」，卸载另一个。
3. 全项目搜索另一个驱动的 using（`Ctrl+Shift+F`），删掉或替换成要留的那个。

**怎样算处理好**：编译通过，「已安装」里只有一个驱动，6.7 节的程序打印出你要留的那个。

**怎样预防**：一个项目（包括它引用的类库项目）只用一个 MySQL 驱动。从网上复制代码时，先看它 using 的是哪个驱动。

## 🎯 动手练习

**练习 1**：在 nuget.org 上查出 MySql.Data 8.0.33 和 6.10.9 这两个旧版本的发布日期，说明你现有网站 `bin` 里的 MySql.Data.dll 大概是什么时候的版本。

验收标准：写出两个版本的发布年份，并对照第 1 章 1.6 节记下的版本号。

**练习 2**：修改 6.7 节的程序，再打印出 `MySqlCommand` 所在的程序集名。它和 `MySqlConnection` 在同一个 dll 里吗？

验收标准：程序输出两个类的程序集名，并回答是否相同。

卡住了看文末参考答案。

## 📌 一句话总结

两个驱动类名相同、只能选一个；老项目用原来那个，本书用 MySql.Data。

## 和 SqlClient 的对照

| 项 | SQL Server | MySQL | 要注意什么 |
|---|---|---|---|
| 驱动 | `System.Data.SqlClient`（.NET Framework 自带）、`Microsoft.Data.SqlClient`（新的 NuGet 包） | MySql.Data、MySqlConnector | SQL Server 也有两个驱动，道理相同 |
| 许可证 | 微软，随 .NET 提供 | GPL（MySql.Data）或 MIT（MySqlConnector） | 对外分发软件时要注意 GPL |
| 版本管理 | 随 .NET Framework 更新 | 自己用 NuGet 升级 | 升级要测试（第 8 章） |

## 下一章

下一章把 MySql.Data 的安装讲全：两种装法、装了哪些 dll、配置文件里多了什么、没有外网时怎么装。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

查 nuget.org 的 Versions 页（或者 NuGet 的接口 `https://api.nuget.org/v3/registration5-gz-semver2/mysql.data/index.json`）得到的发布时间：

| 版本 | 发布时间 |
|---|---|
| 6.10.9 | 2019-07-29 |
| 8.0.33 | 2023-04-18 |

你的 dll 如果是 6.x，说明是 2019 年以前的老版本，第 8 章要重点看；8.0.x 是 2018–2023 年的版本。

**练习 2**

在 `Main` 里加一行：

```csharp
Console.WriteLine("MySqlCommand 所在程序集：" + typeof(MySqlCommand).Assembly.GetName().Name);
```

输出 `MySqlCommand 所在程序集：MySql.Data`，和 `MySqlConnection` 在同一个 dll 里。驱动提供的所有类（Connection、Command、DataReader、DataAdapter、Parameter、Exception）都在 `MySql.Data.dll` 里；依赖的那些 dll 是驱动内部用的，你的代码不会直接用到它们。
