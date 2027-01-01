# 第 48 章 用 MySqlConnector 连接 MySQL

> 所属部分：第十三部分 用 C# 程序连接 MySQL　·　预计用时：60 分钟（阅读 35 分钟 + 动手 25 分钟）

## 这一章学什么

这一章把已经能在 `mysql` 客户端执行的查询放进 .NET 10 控制台程序。你会看清驱动、连接字符串与连接池各自负责什么，并用异步 API 取得一个真实结果。

- 建立 .NET 10 / C# 14 项目并固定 MySqlConnector 3.1.1。
- 用连接字符串打开连接，理解连接池复用边界。
- 用 `ExecuteScalarAsync` 取得产品数，并按错误号定位连接失败。

本章有三个新概念：数据库驱动、连接字符串、连接池。

## 开始之前

- 已完成第 40–41 章，知道程序不应使用 root；已完成第 47 章，MySQL 8.4 正常运行。
- 安装 .NET 10 SDK；Visual Studio 2026 新建项目时选择“.NET 10.0”。
- 先运行 `code/sql/00-reset-shop.sql`，再以管理员运行 `code/ch48/setup.sql` 创建只读账号。

本章代码在 .NET SDK 10.0.405、MySqlConnector 3.1.1、MySQL 8.4.13 上编译运行实测。

---

## 48.1 驱动把 ADO.NET 调用翻译成 MySQL 协议

**数据库驱动（database driver）**是程序与数据库网络协议之间的适配层。C# 代码调用 `MySqlConnection` 和 `MySqlCommand`；驱动负责认证、编码请求、读取结果与异常映射。

![驱动调用链](images/ch48-01-驱动调用链.png)

*图 48-1　业务代码不自己拼网络数据包，而是调用驱动提供的 ADO.NET API*

本书使用社区维护的 MySqlConnector 3.1.1。它提供真正的异步 I/O，并与熟悉的 ADO.NET 模型一致。Oracle 也提供 MySql.Data；已有项目若依赖其特有行为，不应只因教程选型就立即替换，迁移前要做兼容和性能测试。

在 `MySQL8.4新手教程/code/ch48` 执行：

```powershell
PS C:\Users\zhang> dotnet new console --framework net10.0
PS C:\Users\zhang> dotnet add package MySqlConnector --version 3.1.1
PS C:\Users\zhang> dotnet list package
```

仓库已经保存完整项目：

```xml
<!-- MySQL8.4新手教程/code/ch48/Ch48.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="MySqlConnector" Version="3.1.1" />
  </ItemGroup>
</Project>
```

![项目结构](images/ch48-02-项目结构.png)

*图 48-2　项目文件固定目标框架和包版本，Program.cs 只放本章连接逻辑*

`dotnet list package` 实测显示顶级包 MySqlConnector 3.1.1，`dotnet build` 为 0 警告、0 错误。

### 改坏一处试试：删掉 PackageReference

删除包引用后，`using MySqlConnector` 和 `MySqlConnection` 无法解析，编译报 CS0246。驱动不是 .NET 自带的 MySQL 实现，必须通过 NuGet 引用。

### 什么时候不该新加一个驱动

项目已经统一使用另一种经过验证的数据访问组件时，不要让每个模块自行引入不同驱动。连接池、事务和异常类型会分裂，排错更难。

---

## 48.2 连接字符串描述目标与策略

**连接字符串（connection string）**同时描述服务器、数据库、身份和连接行为。

![连接字符串](images/ch48-03-连接字符串.png)

*图 48-3　目标、身份和策略放在同一串配置中，但密码不应提交到源码仓库*

本章测试值为：

```text
Server=127.0.0.1;Port=3306;Database=shop;User ID=shop_reader;Password=Reader#2026;Pooling=true;Minimum Pool Size=0;Maximum Pool Size=20;Connection Timeout=5
```

| 项 | 作用 | 本章选择理由 |
|---|---|---|
| `Server` / `Port` | 找到 MySQL TCP 端点 | 明确使用 IPv4 与 3306 |
| `Database` | 连接后的默认库 | SQL 不必都写 `shop.` |
| `User ID` / `Password` | MySQL 身份 | 只读示例不用 root |
| `Connection Timeout` | 建连等待秒数 | 错误端点不会长时间卡住 |
| `Pooling` / 池大小 | 是否复用及容量边界 | 默认开启，示例显式写出上限 |

正式项目把连接字符串放环境变量、用户机密或密钥服务，不提交真实密码。本章代码先读 `MYSQL_CONNECTION_STRING`，没有时才使用仅供本机练习的固定账号。

```powershell
PS C:\Users\zhang> $env:MYSQL_CONNECTION_STRING='Server=127.0.0.1;Port=3306;Database=shop;User ID=shop_reader;Password=Reader#2026;Pooling=true;Maximum Pool Size=20'
PS C:\Users\zhang> dotnet run
```

### 改坏一处试试：把 Database 改成 shop_missing

服务器可达且账号正确时，会收到 MySQL 错误 1049（Unknown database）。这说明网络和认证已经通过，错误位于数据库名。

### 什么时候不该把连接字符串写进代码

共享仓库、日志、截图或发布包都不该包含生产密码。配置与代码分离，才能按环境轮换身份而不重新编译。

---

## 48.3 短时间打开，及时归还连接池

**连接池（connection pool）**按连接字符串保存可复用的物理连接。`OpenAsync` 通常从池中借用；`DisposeAsync` 通常归还，而不是每次都重新建立 TCP 和认证。

![连接池](images/ch48-04-连接池.png)

*图 48-4　using 控制逻辑借用期，连接池控制物理连接复用*

完整代码在 `code/ch48/Program.cs`。关键部分如下：

```csharp
// MySQL8.4新手教程/code/ch48/Program.cs
await using var connection = new MySqlConnection(connectionString);
await connection.OpenAsync();

await using var command = new MySqlCommand(
    "SELECT COUNT(*) FROM product", connection);
var productCount = Convert.ToInt32(await command.ExecuteScalarAsync());
Console.WriteLine($"产品数量：{productCount}");
```

![执行标量](images/ch48-05-执行标量.png)

*图 48-5　ExecuteScalarAsync 只取结果集第一行第一列，适合 COUNT 与单值查询*

实测完整程序输出：

```text
连接状态：Open
MySQL 版本：8.4.13
当前数据库：shop
匹配账号：shop_reader@127.0.0.1
产品数量：15
```

`await using` 即使遇到异常也会释放对象。不要把一个 `MySqlConnection` 存成全局单例给并发请求共用；连接对象不是并发命令调度器。正确做法是每次业务操作创建、打开、及时释放，由池复用底层连接。

池上限不是越大越好。10 个应用实例各设 100，理论上可占 1000 条连接；必须与 MySQL `max_connections`、其他应用和管理救援余量一起规划。

### 改坏一处试试：不释放连接

循环创建连接却不 `Dispose`，连接会逐渐占满池，后续 `OpenAsync` 等待并超时。用 `await using` 把归还动作固定在作用域结束处。

### 什么时候不该关闭连接池

普通 Web/API 和批处理通常受益于池。只有故障隔离测试、极少连接且驱动状态必须完全清空等明确场景，才考虑 `Pooling=false`；不要用关闭连接池掩盖连接泄漏。

---

## 48.4 连接错误按边界处理

驱动把服务器返回的错误映射为 `MySqlException`，`Number` 保留 MySQL 错误号。程序应记录错误号和必要上下文，但不能记录密码。

![错误边界](images/ch48-06-错误边界.png)

*图 48-6　先区分网络、认证与数据库名，再处理对应边界*

```csharp
// MySQL8.4新手教程/code/ch48/Program.cs
catch (MySqlException ex)
{
    Console.Error.WriteLine($"MySQL 错误 {ex.Number}：{ex.Message}");
    Environment.ExitCode = 1;
}
```

| 错误 | 常见边界 | 先检查 |
|---|---|---|
| 2003 | 服务、端口、监听、防火墙 | MySQL 是否运行，Server/Port 是否正确 |
| 1045 | 用户、来源主机、密码、权限 | `SHOW GRANTS` 与实际来源 |
| 1049 | 默认数据库 | `Database` 拼写与是否存在 |

本章把密码改错后实测捕获 1045，进程退出码为 1；恢复密码后重新输出产品数量 15。

### 改坏一处试试：catch Exception 后只写“失败”

这样会丢掉 1045、1049 等定位线索，也容易把程序错误误判为数据库错误。只在本层能采取动作时捕获具体异常；不能恢复时保留异常链交给上层统一记录。

### 什么时候不该自动重试

1045、1049 和 SQL 语法错误不会因等待而自行恢复。网络瞬断可按有限次数和退避策略重试，但写操作还必须先解决幂等问题。

---

## ⚠ 常见问题

### 程序报 1045，但命令行能登录

- **现象**：`mysql -u shop_reader -p` 成功，程序连接返回 1045。
- **原因**：命令行可能走 localhost/socket，程序走 127.0.0.1；MySQL 的账号还包含来源主机。
- **处理步骤**：查看 `CURRENT_USER()`；核对连接字符串 Server；执行 `SHOW GRANTS FOR 'shop_reader'@'127.0.0.1'`。
- **怎样算处理好**：程序输出 `shop_reader@127.0.0.1` 和产品数量 15。
- **怎样预防**：用与应用相同的协议、地址和账号做上线前连接测试。

### 运行一段时间后连接池超时

- **现象**：开始正常，随后 `OpenAsync` 等待并超时。
- **原因**：连接或 reader 没有释放，或者池上限小于实际并发持有量。
- **处理步骤**：检查所有连接、命令、reader 的 `await using`；观察 processlist；再按容量测试调整池上限。
- **怎样算处理好**：稳定并发下连接可归还，池等待与 MySQL 连接数保持在容量内。
- **怎样预防**：把数据库对象限制在最短业务作用域，并监控池等待和服务器连接数。

### 日志意外出现数据库密码

- **现象**：异常日志或启动日志打印完整连接字符串。
- **原因**：程序把原始配置当普通文本记录。
- **处理步骤**：停止继续传播；轮换泄露密码；删除或收紧日志；只记录服务器、库名和错误号。
- **怎样算处理好**：新凭据生效，旧凭据失效，日志不再含 Password。
- **怎样预防**：使用密钥配置源，日志结构化字段建立敏感信息过滤规则。

## 🎯 动手练习

### 练习 1：验证只读连接

运行完整项目，再把查询改成 `SELECT COUNT(*) FROM customer`。

**验收标准**：连接状态为 Open，产品数为 15；修改后客户数为 12，账号仍为 `shop_reader@127.0.0.1`。

### 练习 2：按错误号排错

依次把密码和数据库名改错，记录错误号，然后恢复配置。

**验收标准**：分别识别 1045 与 1049；日志没有打印密码；恢复后退出码为 0。

卡住了看文末参考答案。

## 📌 一句话总结

短时借用连接，按错误边界验证数据库结果。

## 和 SQL Server 不同的地方

| SQL Server / Microsoft.Data.SqlClient | MySQL 8.4 / MySqlConnector | 要注意什么 |
|---|---|---|
| `SqlConnection` | `MySqlConnection` | ADO.NET 生命周期相同，协议驱动不同 |
| `Server=...;Initial Catalog=...` | `Server=...;Database=...` | 常用关键字略有差异 |
| Windows 集成认证常见 | 示例使用 MySQL 用户与来源主机 | MySQL 身份是 `用户@来源` |
| `SqlException.Number` | `MySqlException.Number` | 错误号体系不同 |
| 两者默认都使用连接池 | MySqlConnector 默认 `Pooling=true` | 池按连接字符串区分，容量要统一规划 |

## 下一章

下一章用参数化命令安全查询，并完成插入、修改、删除与 NULL 处理。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->






























## 参考答案

### 练习 1

保持 `await using` 不变，把标量 SQL 改为 `SELECT COUNT(*) FROM customer`。重置后的 shop 实测返回 12；只读账号可以 SELECT，但不能 INSERT。

### 练习 2

错误密码实测为 1045；不存在的 `shop_missing` 实测为 1049。catch 只输出 `Number` 与驱动消息，不输出 `connectionString`，恢复后产品数为 15。
