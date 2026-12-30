# 第 2 章 Minimal API 用 ADO.NET 读员工

## 这一章解决什么问题

第 1 章讲过，整个流程走到最后，后端手里有一个 userid（例如 `zhangsan`），要按它查 `HRDB.dbo.Employee`，再把结果交给网页。这一章先不碰企业微信，只把"按登录名查员工、返回 JSON"这一段做出来：在浏览器里打开 `http://localhost:5080/api/employees/zhangsan`，看到

```json
{"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}
```

查数据库用的还是你熟悉的 `SqlConnection`、`SqlCommand`、`SqlDataReader`。新东西只有"怎样用 ASP.NET Core Minimal API 把一个网址和一段 C# 代码接起来"。

本章引入 3 个新概念：

| 概念 | 一句话 |
|---|---|
| `MapGet` 和路由参数 | 把一个网址映射到一段代码，网址里的 `{loginName}` 自动传进代码 |
| `appsettings.json` 和 `GetConnectionString` | 连接串写在配置文件里，代码按名字读出来 |
| `Results.Ok` / `Results.NotFound` | 返回 200 或 404，匿名对象自动转成 JSON |

本章在完整流程（第 1 章 1.6 节，共 19 步）里的位置，橙色底的是本章负责的步骤：

```mermaid
sequenceDiagram
    autonumber
    participant P as 手机企业微信<br/>（App + 网页）
    participant S as 你的后台服务器<br/>（网站 + SQL Server）
    participant W as 企业微信服务器<br/>（腾讯）
    Note over P,W: 第一段：认人，拿到 code
    P->>S: 点开应用，打开应用主页 https://hr.abc.com/
    S-->>P: 返回网页 index.html
    P->>S: 网页发现没有 code，请求 /api/auth-url
    S-->>P: 返回授权链接 open.weixin.qq.com/...
    P->>W: 打开授权链接，App 同时带上登录身份
    Note over W: 认出员工<br/>生成 code
    W-->>P: 跳转：请去 https://hr.abc.com/?code=CODE&state=wecom
    P->>S: 浏览器自动打开带 code 的网址
    S-->>P: 再次返回 index.html
    Note over P,W: 第二段：后台用 code 换出身份
    P->>P: 网页先把 code 从地址栏去掉
    P->>S: 请求 /api/me?code=CODE
    S->>W: gettoken：CorpID + Secret
    W-->>S: access_token
    S->>W: auth/getuserinfo：access_token + code
    W-->>S: userid = zhangsan
    Note over P,W: 第三段：查部门、查数据库，返回结果
    S->>W: user/get：access_token + userid
    W-->>S: department = [2]（部门 ID）
    S->>W: department/get：access_token + 部门 ID
    W-->>S: name = 销售部
    rect rgb(255, 224, 178)
        Note over S: 查 HRDB.dbo.Employee<br/>得到姓名、手机号
        S-->>P: JSON：登录名、姓名、手机号、部门
    end
    Note over P: 网页显示员工信息
```

| 步骤 | 做什么 | 本章怎么做 |
|---|---|---|
| 查库（第 18、19 步之间的黄框） | 按 userid 查 `HRDB.dbo.Employee`，得到姓名、手机号 | 现在还没有 userid，先让登录名写在网址里：`/api/employees/zhangsan`（2.3–2.6 节） |
| 19 | 后台把员工信息作为 JSON 返回 | `Results.Ok(匿名对象)` 自动转成 JSON（2.5 节） |

现在还没有 userid，就先让登录名直接写在网址里。到第 5 章，登录名改成从企业微信问来的 userid，查库这段代码原样复用。

## 开始之前

- 上一章你已经知道：后端最终要按 userid 查 `dbo.Employee`，userid 就是表里的 `LoginName`。
- 需要的环境：

| 软件 | 说明 |
|---|---|
| Visual Studio 2026 | 安装时勾选"ASP.NET 和 Web 开发"工作负载，它会带上 .NET 10 SDK |
| SQL Server | 任意版本，和 SSMS（SQL Server Management Studio）装在你的开发电脑上 |

本章实测环境：.NET SDK 10.0.405、SQL Server 2022（16.0.4335.5）、Microsoft.Data.SqlClient 7.1.1。所有输出都来自实测；Visual Studio 和 SSMS 的界面操作沙箱里做不了，标"未实机验证"。

本书的文件都放在 `D:\wecom-login` 下：

```text
D:\wecom-login\
├── sql\01-create-hrdb.sql      ← 本章 2.1 节
└── WeComLogin\                 ← 本章 2.2 节建的项目，后面各章一直用它
```

---

## 2.1 准备数据库

### 2.1.1 打开 SQL Server 的"SQL 登录"

你的服务器上网站用 **SQL 登录**（用户名 + 密码）连数据库，开发电脑上也照这样做，免得到部署时才发现问题。SQL Server 默认只允许 Windows 身份验证，要先打开混合模式：

1. 打开 SSMS，用 Windows 身份验证连上本机。
2. 在"对象资源管理器"里右键最上面的服务器名 →「属性」→ 左侧「安全性」。
3. "服务器身份验证"选 **SQL Server 和 Windows 身份验证模式**，点「确定」。
4. 右键服务器名 →「重新启动」，让设置生效。

> ⚠ 本段未实机验证：SSMS 界面以你的版本为准。不重启的话，后面用 hr_reader 登录会报 18456。

### 2.1.2 建库、建表、建只读登录

把下面的脚本存成 `D:\wecom-login\sql\01-create-hrdb.sql`，在 SSMS 里打开，按 F5 执行（也在仓库 `code/sql/01-create-hrdb.sql`）：

```sql
-- D:\wecom-login\sql\01-create-hrdb.sql
-- 在 SSMS 里用管理员账号（Windows 身份验证或 sa）执行
-- 作用：建示例库 HRDB、员工表 dbo.Employee，以及网站专用的只读 SQL 登录 hr_reader
-- ⚠ 只在开发电脑（或专门的测试服务器）上执行：下面有 DROP TABLE，会删掉已有的 dbo.Employee
-- 正在使用的服务器上不要执行本脚本，用 02-server-reader.sql（第 9 章步骤 4）

IF DB_ID(N'HRDB') IS NULL
    CREATE DATABASE HRDB;
GO
USE HRDB;
GO

IF OBJECT_ID(N'dbo.Employee', N'U') IS NOT NULL
    DROP TABLE dbo.Employee;
GO
CREATE TABLE dbo.Employee (
    LoginName varchar(64)  NOT NULL PRIMARY KEY,  -- 登录名，必须和企业微信的 userid（成员"账号"）完全一致
    EmpName   nvarchar(50) NOT NULL,              -- 姓名
    Mobile    varchar(20)  NULL                   -- 手机号，允许为空
);
GO
INSERT INTO dbo.Employee (LoginName, EmpName, Mobile) VALUES
    ('zhangsan', N'张三', '13800000001'),
    ('lisi',     N'李四', '13800000002'),
    ('wangwu',   N'王五', NULL);                   -- 故意不填手机号，用来看 null 怎样显示
GO

-- ===== 只读登录：网站只用它连库，只能 SELECT 这一张表 =====
USE master;
GO
IF SUSER_ID(N'hr_reader') IS NULL
    CREATE LOGIN hr_reader WITH PASSWORD = N'Hr#Read2026', CHECK_POLICY = ON, DEFAULT_DATABASE = HRDB;
GO
USE HRDB;
GO
IF USER_ID(N'hr_reader') IS NULL
    CREATE USER hr_reader FOR LOGIN hr_reader;
GO
GRANT SELECT ON dbo.Employee TO hr_reader;
GO
```

"消息"窗口里看到下面这些就算成功（实测输出）：

```text
Changed database context to 'HRDB'.

(3 rows affected)
Changed database context to 'master'.
Changed database context to 'HRDB'.
```

中文版 SSMS 显示的是"已将数据库上下文更改为 'HRDB'"和"(3 行受影响)"，意思一样。

为什么要单独建 hr_reader，而不直接用 sa：网站只需要读这一张表。万一网站代码有漏洞或者连接串泄露，别人拿到的也只是"能读员工表"的权限，删不了库，也看不到别的表。

**检查一下**：在 SSMS 里「连接 → 数据库引擎」，身份验证选"SQL Server 身份验证"，登录名 `hr_reader`，密码 `Hr#Read2026`，连上后执行：

```sql
SELECT LoginName, EmpName, Mobile FROM HRDB.dbo.Employee;
```

能看到 3 行就说明登录和权限都对了。

**`LoginName` 要填什么**：填员工在企业微信里的"账号"，也就是接口里说的 userid。第 5 章企业微信告诉后端"打开页面的是 zhangsan"，后端就拿 `zhangsan` 来查这一列，两边写法不一样就查不到。在哪里看：

1. 管理员登录企业微信管理后台 <https://work.weixin.qq.com/>，点「通讯录」。
2. 点开一个成员，详情里有一项"账号"，例如 `ZhangSan`、`zhangsan`、`13800000001`。这就是他的 userid（⚠ 界面文字以后台为准，未实机验证）。

| 情况 | 怎么做 |
|---|---|
| 示例数据 | 本章用 `zhangsan`、`lisi`、`wangwu`。第 11 章手机实测时，要把**你自己的账号**也加进表里 |
| 你们正式的员工表 | 核对每个人的 `LoginName` 和企业微信账号是否一致。不一致的人打开页面会看到"系统里没有你的员工资料" |
| 账号大小写不同（`ZhangSan` 和 `zhangsan`） | SQL Server 默认排序规则不区分大小写，能查到（2.6.1 节实测）；改过排序规则的库要写成完全一样 |

---

## 2.2 用 Visual Studio 2026 建项目

### 2.2.1 新建"ASP.NET Core 空"项目

1. 打开 VS 2026 →「创建新项目」。
2. 搜索框输入"空"，选 **ASP.NET Core 空**（C#），点「下一步」。
3. 项目名称 `WeComLogin`，位置 `D:\wecom-login`，勾选"将解决方案和项目放在同一目录中"，点「下一步」。
4. 框架选 **.NET 10.0**；**取消勾选"配置 HTTPS"**，其余保持默认，点「创建」。

> ⚠ 本段未实机验证：界面文字以 VS 2026 实际为准。

为什么不勾 HTTPS：开发阶段用 http 就够了，省掉开发证书的信任提示。正式网站的 HTTPS 由 IIS 负责，第 10 章讲。

模板生成的 `Program.cs` 只有这几行（用同一模板 `dotnet new web` 实测生成）：

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.Run();
```

| 行 | 作用 |
|---|---|
| `WebApplication.CreateBuilder(args)` | 准备一个网站：读配置文件、准备日志、准备内置的 Web 服务器 Kestrel |
| `builder.Build()` | 按准备好的东西生成网站对象 `app` |
| `app.MapGet("/", ...)` | 规定：有人 GET 网站根地址 `/` 时，执行后面这段代码，把返回值发回浏览器 |
| `app.Run()` | 启动网站，开始等请求。这一行会一直运行，直到你关掉程序 |

你可能注意到：文件里没有 `class Program`，也没有 `static void Main`。这是 C# 9 起的**顶级语句**（top-level statements）：程序入口的代码直接写在文件里，编译器自动替你包上 `Main`，从第一行往下就是执行顺序。整个项目只能有一个文件这样写。

和 WebForm 不同，这里没有 `.aspx` 页面，也没有 `Global.asax`、`web.config` 里的模块配置。整个网站"有哪些网址、每个网址做什么"，都写在 `Program.cs` 里。

### 2.2.2 把端口固定成 5080

模板会随机分配一个端口（实测这次生成的是 5106）。后面各章的网址、配置（例如第 7 章的 `RedirectUri`）都按 `http://localhost:5080` 写，端口固定下来方便对照，所以改成 5080。打开「解决方案资源管理器 → Properties → launchSettings.json」，整个替换成：

```json
{
  "$schema": "https://json.schemastore.org/launchsettings.json",
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "launchUrl": "api/employees/zhangsan",
      "applicationUrl": "http://localhost:5080",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

| 字段 | 作用 |
|---|---|
| `applicationUrl` | 网站监听的地址和端口 |
| `launchUrl` | 按 F5 时浏览器自动打开哪个网址 |
| `ASPNETCORE_ENVIRONMENT` | `Development` 表示开发环境：出错时浏览器里会显示详细异常，第 8 章发布时会换成 `Production` |

这个文件只在 VS 里按 F5 运行时起作用。发布到 IIS 以后不用它（第 9 章）。

### 2.2.3 安装 NuGet 包

菜单「工具 → NuGet 包管理器 → 程序包管理器控制台」，依次执行：

```powershell
# 在程序包管理器控制台执行（默认项目选 WeComLogin）
Install-Package Microsoft.Data.SqlClient -Version 7.1.1
Install-Package System.Security.Cryptography.Pkcs -Version 10.0.14
```

`Microsoft.Data.SqlClient` 就是 ADO.NET 的 SQL Server 驱动。WebForm 时代用的 `System.Data.SqlClient` 已经不再更新，.NET 10 项目用这个新包，类名不变，还是 `SqlConnection`、`SqlCommand`。

为什么还要装第二个包：只装 SqlClient 7.1.1 时，它间接引用的 `System.Security.Cryptography.Pkcs 9.0.18` 有已知漏洞，实测会出现这两条警告：

```text
warn : NU1902: Package 'System.Security.Cryptography.Pkcs' 9.0.18 has a known moderate severity vulnerability, https://github.com/advisories/GHSA-2fmv-rv2c-59x7
warn : NU1903: Package 'System.Security.Cryptography.Pkcs' 9.0.18 has a known high severity vulnerability, https://github.com/advisories/GHSA-846f-f764-76mx
```

显式装 10.0.14 后，项目用的就是修复过的版本，实测两条警告都消失了。

装完后 `WeComLogin.csproj` 是这样（右键项目 →「编辑项目文件」可以看到）：

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Data.SqlClient" Version="7.1.1" />
    <PackageReference Include="System.Security.Cryptography.Pkcs" Version="10.0.14" />
  </ItemGroup>

</Project>
```

---

## 2.3 概念一：`MapGet` 和路由参数

**白话定义**：`app.MapGet("网址模板", 代码)` 规定"有人用 GET 方式访问这个网址时，执行这段代码"。网址模板里用大括号括起来的部分叫**路由参数**（route parameter），实际网址里这一段是什么，就作为同名参数传进代码。

**业务场景**：`/api/employees/zhangsan`、`/api/employees/lisi` 用同一段代码处理，只是登录名不同。

**反例（什么时候不这样写）**：接口多到几十个时，全堆在 `Program.cs` 里会很难找。那时要按功能拆到不同文件。本教程只有两三个接口，全写在 `Program.cs` 里最直观。

### 2.3.1 图解

```mermaid
graph TB
  A["浏览器请求<br/>GET /api/employees/zhangsan"] --> B["ASP.NET Core 逐个比对<br/>MapGet 登记的网址模板"]
  B --> C["匹配到 /api/employees/{loginName}<br/>取出 loginName = zhangsan"]
  C --> D["调用 lambda<br/>async (string loginName) => ..."]
  D --> E["返回值转成 HTTP 响应<br/>发回浏览器"]
```

### 2.3.2 和 WebForm 的写法对照

同样是"按登录名返回一个员工的 JSON"，WebForm 时代常用一般处理程序（`.ashx`）：

| 对比项 | WebForm `.ashx` | Minimal API |
|---|---|---|
| 网址 | `/GetEmployee.ashx?loginName=zhangsan` | `/api/employees/zhangsan` |
| 网址和代码怎么对应 | 文件名就是网址 | `MapGet` 里写的模板 |
| 取参数 | `context.Request.QueryString["loginName"]` | lambda 参数 `string loginName`，自动传入 |
| 返回 JSON | 自己序列化，再 `context.Response.Write(...)`，还要设 `ContentType` | `return Results.Ok(对象)`，自动序列化并设好 `application/json` |
| 返回 404 | `context.Response.StatusCode = 404` | `return Results.NotFound(...)` |

查数据库那一段两边完全一样，都是 ADO.NET。

### 2.3.3 最小可运行代码

先只改 `Program.cs` 里根地址那一行，确认网站能跑：

```csharp
app.MapGet("/", () => "WeComLogin 正在运行");
```

按 F5，浏览器打开的是 `launchUrl` 指向的 `/api/employees/zhangsan`。现在还没写这个接口，网站返回 404、没有内容，浏览器显示它自己的错误页（Edge、Chrome 上有"HTTP ERROR 404"字样）。把地址改成 `http://localhost:5080/`，就能看到：

```text
WeComLogin 正在运行
```

VS 同时会弹出一个控制台窗口，里面是网站的运行日志（实测）：

```text
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5080
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
info: Microsoft.Hosting.Lifetime[0]
      Hosting environment: Development
info: Microsoft.Hosting.Lifetime[0]
      Content root path: D:\wecom-login\WeComLogin
```

`Now listening on: http://localhost:5080` 说明端口改对了。最后一行路径是实测路径换成了你电脑上的路径。

完整的员工接口在 2.6 节一次写好，这里先看路由参数这一段：

```csharp
app.MapGet("/api/employees/{loginName}", async (string loginName) =>
{
    // loginName 的值就是网址最后一段
});
```

### 2.3.4 拆解

| 写法 | 含义 |
|---|---|
| `"/api/employees/{loginName}"` | 前两段必须一模一样，第三段任意，取出来叫 `loginName` |
| `(string loginName)` | lambda 的参数名和大括号里的名字相同，ASP.NET Core 就把那一段传进来 |
| `async` | 代码里要 `await` 数据库操作，所以 lambda 标成异步。等数据库的时候，线程可以去处理别的请求 |

网址只写到 `/api/employees`、没有第三段时，匹配不上这个模板，实测返回：

```text
HTTP/1.1 404 Not Found
Content-Length: 0
```

参数名和模板对不上会怎样，等 2.6 节写完完整代码后在 2.7.1 节试。

---

## 2.4 概念二：`appsettings.json` 和 `GetConnectionString`

**白话定义**：`appsettings.json` 是网站的配置文件，相当于 WebForm 的 `web.config` 里 `<connectionStrings>` 那一段。`builder.Configuration.GetConnectionString("HRDB")` 按名字读出连接串。

**业务场景**：开发电脑和服务器的数据库地址、密码不一样。代码不动，只换配置文件。

**反例**：正式服务器的密码不要写进开发用的 `appsettings.json` 再提交到代码库。第 8 章会把生产配置单独放在 `appsettings.Production.json`，只放在服务器上。

### 2.4.1 加上连接串

打开项目里的 `appsettings.json`，整个替换成：

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "HRDB": "Server=.;Database=HRDB;User ID=hr_reader;Password=Hr#Read2026;TrustServerCertificate=True;"
  }
}
```

| 连接串片段 | 含义 |
|---|---|
| `Server=.` | 本机默认实例。命名实例写 `.\SQLEXPRESS` 这样的形式 |
| `Database=HRDB` | 连哪个库 |
| `User ID=hr_reader;Password=...` | SQL 登录。WebForm 里常见的 `Integrated Security=True` 是 Windows 身份验证，这里不用 |
| `TrustServerCertificate=True` | 见下面说明 |

为什么要 `TrustServerCertificate=True`：`Microsoft.Data.SqlClient` 默认要求加密连接，并且要验证 SQL Server 的证书。本机 SQL Server 用的是自己生成的证书，验证不过（2.7.2 节实测）。加上这一项表示"加密，但信任这个证书"。

`Hr#Read2026` 里的 `#` 在连接串里不需要转义，实测能正常登录。

### 2.4.2 在代码里读出来

```csharp
string connStr = builder.Configuration.GetConnectionString("HRDB")!;
```

`GetConnectionString("HRDB")` 读的就是 `ConnectionStrings` 下名为 `HRDB` 的那一项。末尾的 `!` 告诉编译器"我确定这里不是 null"。项目开着可空检查（`<Nullable>enable</Nullable>`），不加 `!` 会有一条警告。

连接串写错会看到什么，在 2.7.2 节试。

---

## 2.5 概念三：`Results.Ok` / `Results.NotFound` 和自动转 JSON

**白话定义**：`Results.Ok(对象)` 返回 HTTP 200，并把对象转成 JSON；`Results.NotFound(对象)` 返回 404，同样把对象转成 JSON。对象可以是匿名对象 `new { ... }`，不用专门定义类。

**业务场景**：查到员工返回 200 加员工信息，查不到返回 404 加一句说明。第 3 章的前端按状态码决定显示员工信息还是"查无此人"。

**反例**：同一个对象结构要在很多接口里用，或者要给别人写接口文档时，匿名对象就不够清楚了，那时应当定义一个类。本教程每个结构只用一次，所以用匿名对象。

### 2.5.1 匿名对象和 JSON 的对应

```csharp
return Results.Ok(new
{
    loginName = reader.GetString(0),
    empName = reader.GetString(1),
    mobile = reader.IsDBNull(2) ? null : reader.GetString(2)
});
```

实测返回：

```json
{"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}
```

| C# | JSON |
|---|---|
| 属性名 `loginName` | 字段名 `"loginName"` |
| `string` | 字符串 `"zhangsan"` |
| `null` | `null`（王五没有手机号时就是 `"mobile":null`） |

属性名如果写成 `LoginName`（大写开头），输出也是 `"loginName"`。ASP.NET Core 默认把属性名转成小写开头（camelCase），这是前端 JavaScript 的习惯写法。本书直接写成小写开头，C# 代码和 JSON 看起来一致。

中文原样输出，没有变成 `\u5F20\u4E09` 这样的转义，实测 .NET 10 默认就是这样。

`return` 不用 `Results` 会怎样，在 2.7.3 节试。

---

## 2.6 完整代码

把 `Program.cs` 整个替换成下面的内容（仓库 `code/ch02/WeComLogin/Program.cs`）：

```csharp
// D:\wecom-login\WeComLogin\Program.cs
using System.Data;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// 从 appsettings.json 的 "ConnectionStrings": { "HRDB": ... } 读连接串
// 末尾的 ! 表示"我确定配置里有它"；真没配时，下面 OpenAsync 会报错
string connStr = builder.Configuration.GetConnectionString("HRDB")!;

app.MapGet("/", () => "WeComLogin 正在运行");

// {loginName} 是路由参数，会自动传给同名的 lambda 参数 loginName
app.MapGet("/api/employees/{loginName}", async (string loginName) =>
{
    // 写一行日志，运行时在 VS 的控制台窗口里能看到每次查的是谁
    app.Logger.LogInformation("查询员工：{LoginName}", loginName);

    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(
        "SELECT LoginName, EmpName, Mobile FROM dbo.Employee WHERE LoginName = @LoginName", conn);
    // 用参数传值，不拼接字符串：地址栏里输入什么都只会被当成一个登录名
    cmd.Parameters.Add("@LoginName", SqlDbType.VarChar, 64).Value = loginName;

    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        app.Logger.LogWarning("没有这个员工：{LoginName}", loginName);
        // 查不到返回 404，前端据此显示"没有这个员工"
        return Results.NotFound(new { message = $"找不到登录名为 {loginName} 的员工" });
    }

    // 匿名对象会被自动转成 JSON，属性名就是 JSON 的字段名
    return Results.Ok(new
    {
        loginName = reader.GetString(0),
        empName = reader.GetString(1),
        mobile = reader.IsDBNull(2) ? null : reader.GetString(2)
    });
});

app.Run();
```

和 2.3–2.5 节相比，多了两行 `app.Logger` 日志，2.6.3 节讲。ADO.NET 部分和你在 WebForm 里写的一样，只有两处不同：

| 写法 | 说明 |
|---|---|
| `await using var conn = ...` | 等于 `using (var conn = ...) { }`，离开这段代码时自动关闭连接，不用写 `conn.Close()` |
| `OpenAsync`、`ExecuteReaderAsync`、`ReadAsync` | 异步版本。等数据库返回时不占着线程，同时来很多请求时网站不容易卡住 |

`SqlDbType.VarChar, 64` 和表里 `LoginName varchar(64)` 对应，跟你写存储过程参数的习惯一样。

### 2.6.1 运行并验证

按 F5。浏览器自动打开 `http://localhost:5080/api/employees/zhangsan`，Edge 显示：

```json
{"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}
```

> ⚠ 浏览器里的显示未实机验证。Edge 和 Chrome 打开 JSON 时上方可能有"优质打印"复选框，勾上会分行显示，内容不变。下表的输出是用 curl 实测的。

再依次在地址栏试这几个网址：

| 网址 | 状态码 | 返回内容（实测） | 说明 |
|---|---|---|---|
| `/` | 200 | `WeComLogin 正在运行` | 根地址 |
| `/api/employees/zhangsan` | 200 | `{"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}` | 正常 |
| `/api/employees/ZHANGSAN` | 200 | 同上，`loginName` 仍是 `zhangsan` | SQL Server 默认排序规则不区分大小写，返回的是表里存的值 |
| `/api/employees/wangwu` | 200 | `{"loginName":"wangwu","empName":"王五","mobile":null}` | 手机号为空 |
| `/api/employees/nobody` | 404 | `{"message":"找不到登录名为 nobody 的员工"}` | 查不到 |
| `/api/employees/zhangsan' OR '1'='1` | 404 | `{"message":"找不到登录名为 zhangsan' OR '1'='1 的员工"}` | SQL 注入无效，整串只当成一个登录名 |
| `/api/employees` | 404 | 空 | 没有第三段，匹配不上模板 |

看到这几行和表里一致，本章就做对了。

### 2.6.2 从请求到结果的全过程

```mermaid
graph TB
  A["浏览器：GET /api/employees/zhangsan"] --> B["MapGet 匹配模板<br/>loginName = zhangsan"]
  B --> C["读 appsettings.json 里的连接串<br/>用 hr_reader 登录 SQL Server"]
  C --> D["SELECT ... WHERE LoginName = @LoginName"]
  D --> E{"查到了吗？"}
  E -->|"查到"| F["Results.Ok(匿名对象)<br/>200 + JSON"]
  E -->|"没有"| G["Results.NotFound(...)<br/>404 + JSON"]
```

第 5 章接入企业微信后，只是把 `zhangsan` 的来源从"网址最后一段"换成"用 code 向企业微信问出来的 userid"，查库这一段原样复用。

### 2.6.3 看懂 VS 的控制台窗口

按 F5 后弹出的黑色控制台窗口就是网站的日志。后面几章流程变长，出了问题先看这里。依次访问 `/api/employees/zhangsan` 和 `/api/employees/nobody`，窗口里实测是这样：

```text
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5080
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
info: Microsoft.Hosting.Lifetime[0]
      Hosting environment: Development
info: Microsoft.Hosting.Lifetime[0]
      Content root path: D:\wecom-login\WeComLogin
info: WeComLogin[0]
      查询员工：zhangsan
info: WeComLogin[0]
      查询员工：nobody
warn: WeComLogin[0]
      没有这个员工：nobody
```

| 写法 | 窗口里显示 | 用途 |
|---|---|---|
| `app.Logger.LogInformation("查询员工：{LoginName}", loginName)` | `info: WeComLogin[0]`，下一行 `查询员工：zhangsan` | 记录正常走到了哪一步 |
| `app.Logger.LogWarning(...)` | `warn: WeComLogin[0]` | 记录不正常、但不算出错的情况 |
| 程序抛出异常 | `fail: Microsoft.AspNetCore.Diagnostics.DeveloperExceptionPageMiddleware[1]`，后面是异常全文 | 出错时看这里，比浏览器里显示的更完整 |

`WeComLogin` 是项目名，`[0]` 是事件编号，这里用不到。`{LoginName}` 是占位符，运行时换成后面的参数值。

SQL Server 没启动时访问接口，窗口里实测出现：

```text
info: WeComLogin[0]
      查询员工：zhangsan
fail: Microsoft.AspNetCore.Diagnostics.DeveloperExceptionPageMiddleware[1]
      An unhandled exception has occurred while executing the request.
      Microsoft.Data.SqlClient.SqlException (0x80131904): A network-related or instance-specific error occurred while establishing a connection to SQL Server. ...
```

`查询员工：zhangsan` 打出来了，紧跟着就是 `fail`，说明问题出在连数据库这一步，而不是路由没匹配上。**先找最后一条正常日志，再看后面的 fail**，就能判断流程停在哪一步。

---

## 2.7 改坏试试

下面三个试验都在 2.6 节的完整代码上做：每次只改一处，看现象，再改回去。每一个都对应前面讲的一个概念。

### 2.7.1 参数名和模板对不上（2.3 节）

把 2.6 节代码里 lambda 的参数改名为 `name`（模板里还是 `{loginName}`）：

```csharp
app.MapGet("/api/employees/{loginName}", async (string name) =>
```

能编译通过，但访问 `/api/employees/zhangsan` 时，实测返回 400：

```text
HTTP/1.1 400 Bad Request
Content-Type: text/plain; charset=utf-8

Microsoft.AspNetCore.Http.BadHttpRequestException: Required parameter "string name" was not provided from query string.
```

原因：模板里没有叫 `name` 的路由参数，ASP.NET Core 就到查询字符串（`?name=...`）里找，也找不到，于是返回 400。**参数名必须和大括号里的名字一致**（不区分大小写）。

### 2.7.2 连接串写错（2.4 节）

每次只改一处，改完按 F5 打开 `/api/employees/zhangsan`，试完改回去。以下三种都是实测，浏览器里看到的是开发环境下的详细异常（只截前几行）。

**① 名字写错**：`GetConnectionString("HR")`，配置里没有 `HR`，`connStr` 实际是 null：

```text
HTTP/1.1 500 Internal Server Error

System.InvalidOperationException: The ConnectionString property has not been initialized.
```

**② 密码写错**：`Password=wrong`：

```text
HTTP/1.1 500 Internal Server Error

Microsoft.Data.SqlClient.SqlException (0x80131904): Login failed for user 'hr_reader'.
```

这就是 SQL Server 的 18456 错误。中文版 SQL Server 显示"用户 'hr_reader' 登录失败。"。没开混合模式、密码错、登录被禁用，都是这条消息。具体原因要看 SQL Server 错误日志里 18456 后面的 State 值。

**③ 去掉 `TrustServerCertificate=True`**：

```text
HTTP/1.1 500 Internal Server Error

Microsoft.Data.SqlClient.SqlException (0x80131904): A connection was successfully established with the server, but then an error occurred during the pre-login handshake. (provider: TCP Provider, error: 35 - An internal exception was caught)
 ---> System.Security.Authentication.AuthenticationException: Certificate failed chain validation. Error(s): 'self-signed certificate, [Status: UntrustedRoot]
```

> 这三条是在 Linux 上实测的。Windows 上异常类型和英文主句相同，内层的证书错误说明可能写法不同（⚠ 未在 Windows 上验证）。

### 2.7.3 两个 return 返回的类型不一样（2.5 节）

把 2.6 节代码里查到时的 `return Results.Ok(new { ... })` 改成直接返回匿名对象 `return (new { ... })`，查不到时仍然 `return Results.NotFound(...)`。实测编译报错：

```text
Program.cs(16,56): error CS1678: Parameter 1 is declared as type 'string' but should be 'Microsoft.AspNetCore.Http.HttpContext'
Program.cs(16,67): error CS1661: Cannot convert lambda expression to type 'RequestDelegate' because the parameter types do not match the delegate parameter types
```

报错看起来跟返回值毫无关系，这是这一章最容易让人摸不着头脑的地方。原因：两个 `return` 一个是 `IResult`，一个是匿名对象，编译器推断不出 lambda 的返回类型，就去试 `MapGet` 的另一个重载（参数必须是 `HttpContext`），结果报的是参数类型不对。中文版 VS 的错误号同样是 CS1678、CS1661。

**规则：一个 lambda 里所有的 `return` 都用 `Results.Xxx(...)`。**

---

## 🧱 类比

本章是后端主题，用你熟悉的 WebForm 一般处理程序做正式对照（2.3.2 节的表）：

| 你熟悉的 | 本章的 |
|---|---|
| 新建 `GetEmployee.ashx` 文件 | 在 `Program.cs` 里写一行 `app.MapGet("/api/employees/{loginName}", ...)` |
| `ProcessRequest(HttpContext context)` 方法体 | `MapGet` 后面的 lambda |
| `context.Request.QueryString["loginName"]` | lambda 参数 `string loginName` |
| `web.config` 的 `<connectionStrings>` | `appsettings.json` 的 `ConnectionStrings` |
| `ConfigurationManager.ConnectionStrings["HRDB"].ConnectionString` | `builder.Configuration.GetConnectionString("HRDB")` |
| 序列化 + `Response.Write` + 设 `ContentType` | `return Results.Ok(对象)` |

有一处对不上：`.ashx` 由 IIS 按文件找到，Minimal API 的网址全由程序自己登记。所以部署时 IIS 只负责把请求转给程序（第 9 章）。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 访问接口返回 500，异常是 `A network-related or instance-specific error occurred while establishing a connection to SQL Server ... error: 35`（实测：沙箱 Linux 上 SQL Server 没运行时。Windows 上括号里多是 `error: 26`（找不到指定的实例）或 `error: 40`（无法打开连接），⚠ 未在 Windows 上验证） | SQL Server 服务没启动；或者 `Server=` 写错，比如命名实例没写 `\实例名` | 在"服务"里确认 SQL Server 服务正在运行，核对实例名 |
| `Login failed for user 'hr_reader'`（实测） | 没开混合验证模式（开了还要重启服务）、密码错、登录被禁用 | 按 2.1.1 打开混合模式并重启服务；用 SSMS 以 hr_reader 登录试一次 |
| `Certificate failed chain validation`（实测） | 连接串少了 `TrustServerCertificate=True`，SqlClient 默认验证证书 | 加上这一项 |
| 编译报 CS1678 / CS1661，说参数应为 `HttpContext`（实测） | lambda 里有的 `return` 用 `Results.Xxx`，有的直接返回对象 | 所有 `return` 都用 `Results.Xxx(...)` |
| 返回 400，`Required parameter "string name" was not provided from query string`（实测） | lambda 参数名和网址模板里的 `{...}` 不一致 | 改成相同的名字 |
| 按 F5 打开的不是 5080 端口 | 改的不是项目里的 `Properties\launchSettings.json`，或者 VS 工具栏选的启动配置不是 `http` | 核对文件位置；VS 工具栏绿色三角旁边选 `http` |

## 🎯 动手练习

**练习 1：列出全部员工**

新增接口 `GET /api/employees`，返回全部员工，按登录名排序。

验收标准：访问 `http://localhost:5080/api/employees` 返回一个 JSON 数组，依次是 lisi、wangwu、zhangsan，王五的 `mobile` 是 `null`。`/api/employees/zhangsan` 仍然正常。

**练习 2：按手机号查**

新增接口 `GET /api/employees/by-mobile/{mobile}`。

验收标准：
- `/api/employees/by-mobile/13800000002` 返回李四；
- `/api/employees/by-mobile/139` 返回 404 和 `{"message":"找不到手机号为 139 的员工"}`。

卡住了看文末参考答案。

## 📌 一句话总结

`MapGet` 把网址接到代码，代码里照常用 ADO.NET 查库，`Results` 负责返回 JSON。

## 下一章

在 `wwwroot` 里放一个 `index.html`，用浏览器自带的 `fetch` 调用本章的 `/api/employees/zhangsan`，把登录名、姓名、手机号显示在页面上。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

思路：两个接口都照抄本章员工接口的写法。练习 1 用 `while (await reader.ReadAsync())` 把每行装进 `List<object>`，返回列表就是 JSON 数组。练习 2 的网址多了一段固定的 `by-mobile`，和 `/api/employees/{loginName}` 段数不同，不会冲突。

把下面两段加在 `app.Run();` 之前（完整文件在仓库 `code/ch02/answers/Program.cs`）：

```csharp
// 🟨 练习 1：列出全部员工，按登录名排序
app.MapGet("/api/employees", async () =>
{
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(
        "SELECT LoginName, EmpName, Mobile FROM dbo.Employee ORDER BY LoginName", conn);
    await using var reader = await cmd.ExecuteReaderAsync();

    // 用 List<object> 装匿名对象，转成 JSON 就是一个数组
    var list = new List<object>();
    while (await reader.ReadAsync())
    {
        list.Add(new
        {
            loginName = reader.GetString(0),
            empName = reader.GetString(1),
            mobile = reader.IsDBNull(2) ? null : reader.GetString(2)
        });
    }
    return Results.Ok(list);
});

// 🟨 练习 2：按手机号查员工，路由多了一段 by-mobile，不会和 {loginName} 冲突
app.MapGet("/api/employees/by-mobile/{mobile}", async (string mobile) =>
{
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(
        "SELECT LoginName, EmpName, Mobile FROM dbo.Employee WHERE Mobile = @Mobile", conn);
    cmd.Parameters.Add("@Mobile", SqlDbType.VarChar, 20).Value = mobile;

    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        return Results.NotFound(new { message = $"找不到手机号为 {mobile} 的员工" });
    }
    return Results.Ok(new
    {
        loginName = reader.GetString(0),
        empName = reader.GetString(1),
        mobile = reader.GetString(2)
    });
});
```

实测结果：

```text
GET /api/employees
200 [{"loginName":"lisi","empName":"李四","mobile":"13800000002"},{"loginName":"wangwu","empName":"王五","mobile":null},{"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}]

GET /api/employees/by-mobile/13800000002
200 {"loginName":"lisi","empName":"李四","mobile":"13800000002"}

GET /api/employees/by-mobile/139
404 {"message":"找不到手机号为 139 的员工"}

GET /api/employees/zhangsan
200 {"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}
```

练习 2 里 `mobile = reader.GetString(2)` 不用判断空值：能按手机号查到的行，手机号一定不是 null。
