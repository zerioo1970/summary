# 第 10 章 部署到 Windows Server + IIS

## 这一章做什么

把第 9 章的发布包放到公司的 Windows Server 上，用 IIS 运行。做完以后，在你电脑的浏览器里输入 `http://服务器IP/`，能看到网站在运行，并且确认服务器能连上数据库、能连上真实的企业微信。

| 本章做到 | 本章还做不到（第 11、12 章） |
|---|---|
| 网站在 IIS 上运行，页面和接口能访问 | 用域名和 HTTPS 访问 |
| 服务器能连上 SQL Server（只读登录 `hr_reader`） | 企业微信后台的可信域名、可信 IP |
| 服务器能连上 `qyapi.weixin.qq.com`，并且知道自己的公网出口 IP | 手机企业微信里打开，看到自己的信息 |

本章是部署章，按"准备 → 安装 → 建网站 → 放文件 → 验证 → 排错"的顺序写，每一步都标明在哪台电脑上做。

本章引入 3 个新概念：

| 概念 | 一句话 |
|---|---|
| ASP.NET Core 模块（Hosting Bundle） | IIS 本身不认识 .NET 10 程序，装了它，IIS 才知道把请求交给你的 `WeComLogin.exe` |
| 应用程序池选"无托管代码" | ASP.NET Core 程序自己带运行时，IIS 只负责转交请求，不需要它的 .NET Framework |
| stdout 日志 | 网站起不来时，把程序的控制台输出写进文件，原因就在里面 |

## 开始之前

- 第 9 章：你有 `D:\wecom-login\publish` 发布包，以及一份 `appsettings.Production.json`（真实的 CorpID、AgentId、Secret；域名可以先填示例值）。
- 一台 Windows Server（2019、2022 或 2025），你有管理员账号，能远程桌面登录。SQL Server 和网站装在同一台机器上。
- 服务器能上外网（要访问 `qyapi.weixin.qq.com`）。

> ⚠ 本章沙箱里没有 Windows Server 和 IIS，**所有 IIS 操作、界面文字都未实机验证**。下面这几项是实测或核对过的：Hosting Bundle 的版本和下载地址（来自微软官方的版本清单）、发布包里 `web.config` 的内容（第 9 章实测）、`02-server-reader.sql` 脚本（在 SQL Server 2022 上实测）、电脑浏览器打开企业微信授权链接看到的页面（实测）。

本章用到的示例值：

| 项目 | 示例值 |
|---|---|
| 服务器内网 IP | `192.168.1.20` |
| 网站文件夹 | `D:\sites\WeComLogin` |
| IIS 网站名 / 应用程序池名 | `WeComLogin` |

---

## 一、原理

### 10.1 IIS 和你的程序是什么关系

在 WebForm 时代，`.aspx` 页面就在 IIS 的进程里由 ASP.NET（.NET Framework）执行。ASP.NET Core 换了做法：

```mermaid
graph TB
  A["浏览器请求 http://192.168.1.20/api/me?code=..."] --> B["IIS 收到请求<br/>看 web.config：交给 AspNetCoreModuleV2"]
  B --> C["ASP.NET Core 模块<br/>启动并调用 WeComLogin.exe"]
  C --> D["你的程序（Kestrel + Program.cs）<br/>处理请求，查库、调企业微信"]
  D --> E["结果经 IIS 返回浏览器"]
```

| 对比项 | WebForm | 本书的网站 |
|---|---|---|
| 谁执行你的代码 | IIS 里的 ASP.NET（.NET Framework 4.x） | 你的程序 `WeComLogin.exe`，用的是 .NET 10 |
| IIS 需要装什么 | 「ASP.NET 4.x」角色功能 | **.NET 10 Hosting Bundle**（里面有 ASP.NET Core 模块和 .NET 10 运行时） |
| 应用程序池的 .NET CLR 版本 | v4.0 | **无托管代码** |
| `web.config` 里有什么 | 连接串、`<system.web>`、各种模块 | 只有"交给 AspNetCoreModuleV2"（第 9 章 9.4 节） |
| 连接串在哪 | `web.config` | `appsettings.json` + `appsettings.Production.json` |

为什么应用程序池选"无托管代码"：你的程序自己带着 .NET 10 运行，不用 IIS 加载 .NET Framework。选了 v4.0 也能工作，但会白白加载一个用不到的运行时（微软官方文档同样要求选"无托管代码"）。

### 10.2 部署后谁在访问什么

```mermaid
graph TB
  A["员工的浏览器"] -->|"80 端口"| B["IIS + WeComLogin<br/>D:\sites\WeComLogin"]
  B -->|"本机，SQL 登录 hr_reader"| C["SQL Server<br/>HRDB.dbo.Employee"]
  B -->|"HTTPS 出站"| D["qyapi.weixin.qq.com<br/>企业微信服务端接口"]
```

| 连接 | 需要什么 | 本章怎么检查 |
|---|---|---|
| 浏览器 → IIS | 防火墙放行 80 端口 | 10.8 节步骤 1 |
| IIS → SQL Server | 混合验证模式、`hr_reader` 登录、只读权限 | 10.8 节步骤 2 |
| IIS → 企业微信 | 服务器能上外网；第 12 章还要把服务器的公网出口 IP 填进企业可信 IP | 10.8 节步骤 3 |

---

## 二、实现思路

| 步骤 | 做什么 | 在哪台电脑 |
|---|---|---|
| 1 | 安装 IIS | 服务器 |
| 2 | 安装 .NET 10 Hosting Bundle，重启 IIS | 服务器 |
| 3 | SQL Server 开混合验证，建 `hr_reader` | 服务器 |
| 4 | 复制发布包，放 `appsettings.Production.json` | 你的电脑 → 服务器 |
| 5 | 建应用程序池和网站，给文件夹授权 | 服务器 |
| 6 | 防火墙 | 服务器 |
| 7 | 验证 | 你的电脑 + 服务器 |

---

## 三、部署步骤

### 步骤 1：安装 IIS

**在服务器上**，用管理员身份打开 PowerShell，执行：

```powershell
# 服务器上，管理员 PowerShell
Install-WindowsFeature -Name Web-Server -IncludeManagementTools
```

`Web-Server` 是 IIS 角色，`-IncludeManagementTools` 同时装上"IIS 管理器"。不需要勾 ASP.NET 4.x 相关的功能。

也可以用图形界面：「服务器管理器 → 管理 → 添加角色和功能」，一路下一步，在"服务器角色"里勾「Web 服务器(IIS)」，其余保持默认。

**看到什么算做对**：在服务器上用浏览器打开 `http://localhost/`，出现 IIS 的欢迎页面。

### 步骤 2：安装 .NET 10 Hosting Bundle

1. **在服务器上**下载 Hosting Bundle。写这一章时的最新版本是 10.0.16（2026-12-08 发布），文件名 `dotnet-hosting-10.0.16-win.exe`，地址：

   ```text
   https://builds.dotnet.microsoft.com/dotnet/aspnetcore/Runtime/10.0.16/dotnet-hosting-10.0.16-win.exe
   ```

   也可以到 <https://dotnet.microsoft.com/download/dotnet/10.0>，在"ASP.NET Core Runtime"下找"Windows → Hosting Bundle"。以后有新版本就装新的。
2. 双击安装，一路默认。
3. 装完后**重启 IIS**，在管理员命令提示符里执行（微软官方文档给的做法）：

   ```powershell
   # 服务器上，管理员 PowerShell 或命令提示符
   net stop was /y
   net start w3svc
   ```

为什么要先装 IIS 再装 Hosting Bundle：Hosting Bundle 安装时会把 ASP.NET Core 模块注册到 IIS 里。先装了 Hosting Bundle 后装 IIS，模块没注册上，网站会报 500.19（见本章"常见错误"表）。顺序反了的话，重新运行一次 Hosting Bundle 安装程序，选「修复」。

为什么要重启 IIS：IIS 的工作进程启动时才读取环境变量和模块列表，不重启的话，刚装的模块和运行时它还看不到。

**看到什么算做对**：PowerShell 里执行 `dotnet --list-runtimes`，列表里有 `Microsoft.AspNetCore.App 10.0.16` 和 `Microsoft.NETCore.App 10.0.16`。

### 步骤 3：SQL Server 开混合验证，建只读登录

1. **在服务器上**打开 SSMS，按第 2 章 2.1.1 节的步骤打开「SQL Server 和 Windows 身份验证模式」，然后**重启 SQL Server 服务**。
2. 如果服务器上还没有 `HRDB` 和 `dbo.Employee`，先执行第 2 章的 `01-create-hrdb.sql`。如果已经有了自己的员工表，跳过这一步。
3. 执行下面的脚本（仓库 `code/sql/02-server-reader.sql`）。**先把脚本里的密码 `Srv#Read2027` 换成你自己定的强密码**：

```sql
-- D:\wecom-login\sql\02-server-reader.sql
-- 在服务器的 SSMS 里用管理员账号执行（第 10 章）
-- 作用：给网站建一个只读的 SQL 登录 hr_reader，只能 SELECT dbo.Employee
-- 执行前把下面的密码换成你自己定的强密码，并写进服务器上的 appsettings.Production.json

USE master;
GO
IF SUSER_ID(N'hr_reader') IS NULL
    CREATE LOGIN hr_reader WITH PASSWORD = N'Srv#Read2027', CHECK_POLICY = ON, DEFAULT_DATABASE = HRDB;
GO
USE HRDB;
GO
IF USER_ID(N'hr_reader') IS NULL
    CREATE USER hr_reader FOR LOGIN hr_reader;
GO
GRANT SELECT ON dbo.Employee TO hr_reader;
GO

-- 检查：hr_reader 在 HRDB 里有哪些权限（应该只有 dbo.Employee 的 SELECT）
SELECT pr.name AS 用户, pe.permission_name AS 权限, OBJECT_NAME(pe.major_id) AS 对象
FROM sys.database_permissions AS pe
JOIN sys.database_principals AS pr ON pe.grantee_principal_id = pr.principal_id
WHERE pr.name = N'hr_reader';
GO
```

最后的检查查询，实测结果是两行：

```text
用户        权限      对象
hr_reader   CONNECT   NULL
hr_reader   SELECT    Employee
```

`CONNECT` 是"能连进这个库"，`SELECT Employee` 是"能读员工表"，没有别的权限。

> 如果 `hr_reader` 以前建过，脚本里的 `IF SUSER_ID(...) IS NULL` 会跳过建登录这一步，密码不会变。要改密码用 `ALTER LOGIN hr_reader WITH PASSWORD = N'新密码';`。

### 步骤 4：复制发布包，放生产配置

1. **在服务器上**建文件夹 `D:\sites\WeComLogin`。
2. 把**你电脑上** `D:\wecom-login\publish` 里的**全部内容**复制到服务器的 `D:\sites\WeComLogin`（远程桌面里直接复制粘贴即可）。
3. **在服务器上**，在 `D:\sites\WeComLogin` 里新建 `appsettings.Production.json`，内容照第 9 章步骤 1，填真实值：连接串里的密码换成步骤 3 定的；CorpID、AgentId、Secret 填你的；`RedirectUri` 先填 `https://你将来的域名/`。
4. 在 `D:\sites\WeComLogin` 里新建一个空文件夹 `logs`（步骤 5 和 10.9 节用）。

**看到什么算做对**：`D:\sites\WeComLogin` 里有 `WeComLogin.exe`、`WeComLogin.dll`、`web.config`、`wwwroot`、`appsettings.json`、`appsettings.Production.json` 和空的 `logs` 文件夹。

### 步骤 5：建应用程序池和网站

**在服务器上**打开「IIS 管理器」（服务器管理器 → 工具 → Internet Information Services (IIS) 管理器）：

1. 左侧展开服务器 →「应用程序池」→ 右侧「添加应用程序池」：名称 `WeComLogin`，**.NET CLR 版本选「无托管代码」**，托管管道模式「集成」→ 确定。
2. 左侧「网站」→ 右键「Default Web Site」→「管理网站」→「停止」。它也占着 80 端口，不停的话新网站启动不了（见本章"常见错误"表）。
3. 右键「网站」→「添加网站」：
   - 网站名称 `WeComLogin`
   - 应用程序池：点「选择」，选 `WeComLogin`
   - 物理路径 `D:\sites\WeComLogin`
   - 绑定：类型 http，IP 地址"全部未分配"，端口 80，主机名**先空着**（第 11 章有了域名再填）
   - 确定

也可以用 PowerShell 完成同样的事（⚠ 同样未实机验证）：

```powershell
# 服务器上，管理员 PowerShell
Import-Module WebAdministration
New-WebAppPool -Name WeComLogin
Set-ItemProperty IIS:\AppPools\WeComLogin -Name managedRuntimeVersion -Value ""   # 空字符串 = 无托管代码
Stop-Website -Name "Default Web Site"
New-Website -Name WeComLogin -PhysicalPath D:\sites\WeComLogin -ApplicationPool WeComLogin -Port 80
```

4. **给文件夹授权**。应用程序池默认用一个虚拟账户运行，名字是 `IIS AppPool\WeComLogin`，它要能读网站文件夹、能写 `logs` 文件夹：

```powershell
# 服务器上，管理员 PowerShell
icacls D:\sites\WeComLogin /grant "IIS AppPool\WeComLogin:(OI)(CI)RX"
icacls D:\sites\WeComLogin\logs /grant "IIS AppPool\WeComLogin:(OI)(CI)M"
```

| 参数 | 含义 |
|---|---|
| `(OI)(CI)` | 权限继承给里面的文件和子文件夹 |
| `RX` | 读取和执行 |
| `M` | 修改（能写文件） |

### 步骤 6：防火墙

安装 IIS 时一般会自动启用"万维网服务(HTTP 流量入站)"规则。如果在你的电脑上访问不到服务器的 80 端口，在服务器上检查或手动添加：

```powershell
# 服务器上，管理员 PowerShell
New-NetFirewallRule -DisplayName "WeComLogin HTTP 80" -Direction Inbound -Protocol TCP -LocalPort 80 -Action Allow
```

443 端口第 11 章配 HTTPS 时再放行。

---

## 四、验证

### 10.8 三步验证

**验证 1：浏览器 → IIS**

在**你的电脑上**用浏览器打开 `http://192.168.1.20/`（换成服务器的 IP）。

页面会先显示"正在识别身份…"，然后跳到企业微信的授权地址。因为这是电脑浏览器，不是手机企业微信，企业微信显示的是这个页面（实测，用电脑浏览器打开真实授权链接得到的页面）：

![电脑浏览器打开授权链接](images/ch10-01-电脑浏览器打开授权链接.png)

看到"请在企业微信客户端打开链接"，说明：网站在 IIS 上跑起来了，`index.html` 能打开，`/api/auth-url` 能返回链接，生产配置里的 `AuthorizeBase` 生效了。第 12 章在手机企业微信里打开才能继续往下走。

再打开 `http://192.168.1.20/api/employees/zhangsan`，应该是 **404**：生产环境里调试接口关着（第 8 章 8.9 节）。

**验证 2：IIS → 企业微信，同时查出服务器的公网出口 IP**

在浏览器打开 `http://192.168.1.20/api/me?code=test`。`test` 不是真 code，后端会走完"取 token → 换 userid"两步，根据返回判断配置对不对：

| 看到 | 说明 | 下一步 |
|---|---|---|
| `{"message":"身份验证失败，请从企业微信重新打开","errcode":40029}` | access_token 取到了，CorpID 和 Secret 都对，服务器也能连上企业微信。只是 code 是假的 | 正常，等第 12 章 |
| 返回里 `errcode` 是 60020（可能出现在"取 access_token 失败"，也可能出现在"身份验证失败"里） | 服务器 IP 不在企业可信 IP 里 | 第 12 章配置企业可信 IP |
| `{"message":"服务器取 access_token 失败","errcode":40013}` 或 `40001` | CorpID 或 Secret 填错 | 核对 `appsettings.Production.json` |
| 500 页面，没有 JSON | 程序出了异常，多数是连不上企业微信 | 看 10.9 节的 stdout 日志 |

> 真实服务器上会是哪一行，取决于你的企业和应用设置，⚠ 未实机验证。

**顺便查出服务器的公网出口 IP**：第 12 章填"企业可信 IP"时要用。在**服务器上**的 PowerShell 里执行：

```powershell
# 服务器上，PowerShell
Invoke-RestMethod "https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=test&corpsecret=test"
```

返回里的 `errmsg` 带着 `from ip: x.x.x.x`，这就是企业微信看到的你服务器的公网 IP。第 1 章 1.5.4 节实测的返回就是这种格式：`invalid corpid, hint: [...], from ip: 3.83.98.63, ...`。记下这个 IP。

`Invoke-RestMethod` 会把 JSON 显示成 PowerShell 对象，`errmsg` 那一行里能看到 `from ip`（⚠ 显示格式未在 Windows 上实测）。

**验证 3：IIS → SQL Server**

数据库要等有了真 code 才会查到（第 12 章）。现在先确认 hr_reader 能登录：在服务器的 SSMS 里，用「SQL Server 身份验证」、登录名 `hr_reader` 和你定的密码连接，执行 `SELECT * FROM HRDB.dbo.Employee`，能看到数据就行。

### 10.9 网站起不来时：打开 stdout 日志

浏览器里看到 500.30、502.5 这类错误页面时，程序没起来，原因在程序的控制台输出里。IIS 下没有控制台窗口，要让它写到文件：

1. 用记事本打开**服务器上**的 `D:\sites\WeComLogin\web.config`，把 `stdoutLogEnabled="false"` 改成 `stdoutLogEnabled="true"`，保存。
2. 浏览器里再访问一次。
3. 打开 `D:\sites\WeComLogin\logs`，里面会出现 `stdout_日期时间_进程号.log`，内容就是你在 VS 控制台里见过的那些 `info`、`fail`。
4. **查完把 `stdoutLogEnabled` 改回 `false`**。这个日志不会自动清理，一直开着会越积越多。

同时还可以看「事件查看器 → Windows 日志 → 应用程序」，来源是 `IIS AspNetCore Module V2` 的记录。

第 9 章 9.5 节那个"少一个逗号"的错误，在 IIS 下就表现为 500.30，stdout 日志里是同一段 `Failed to load configuration from file ...` 的异常。

### 10.10 以后怎样更新网站

重新发布后要覆盖服务器上的文件。网站运行时 `WeComLogin.dll` 被占用，直接覆盖会提示"文件正在使用"。做法：

1. 在 `D:\sites\WeComLogin` 里放一个文件 `app_offline.htm`（内容写"系统更新中，请稍后"）。ASP.NET Core 模块看到它就会停掉程序，所有请求都显示这个页面。
2. 复制新的发布包，**覆盖**，不要先删整个文件夹（`appsettings.Production.json` 和 `logs` 要留着；发布包里没有它们，覆盖不会动它们）。
3. 删掉 `app_offline.htm`，网站自动恢复。

---

## 五、常见错误

| 现象 | 在哪里看到 | 原因 | 怎么处理 |
|---|---|---|---|
| HTTP 错误 500.19，错误代码 0x8007000d | 浏览器 | IIS 不认识 `web.config` 里的 `AspNetCoreModuleV2`：没装 Hosting Bundle，或者先装 Hosting Bundle 后装 IIS | 装（或修复）Hosting Bundle，再重启 IIS |
| HTTP 错误 500.30 - ASP.NET Core app failed to start | 浏览器 | 程序启动时就出错了：配置文件 JSON 写错、缺文件等 | 打开 stdout 日志（10.9 节） |
| HTTP 错误 500.31 | 浏览器 | 找不到 .NET 10 运行时 | 确认装的是 .NET **10** 的 Hosting Bundle，`dotnet --list-runtimes` 里有 10.0.x |
| 新网站启动失败，提示端口被占用 | IIS 管理器 | Default Web Site 也绑定了 80 端口 | 停止 Default Web Site |
| 页面打开了，但 `/api/me` 返回 500，日志里 `Login failed for user 'hr_reader'` | stdout 日志 | 没开混合验证（或开了没重启 SQL Server）、密码和 Production 配置不一致 | 第 2 章 2.4.3 节 |
| stdout 日志文件一直没有出现 | `logs` 文件夹 | `logs` 文件夹不存在，或应用程序池账户没有写权限 | 建 `logs` 文件夹，按步骤 5 授权 `M` |
| 页面是 IIS 的 403 或目录列表 | 浏览器 | 网站物理路径指错了（例如指到了 `D:\sites`） | 物理路径要指到放 `web.config` 的那一层 |
| `/api/employees/zhangsan` 能查到数据 | 浏览器 | 服务器上的运行环境被设成了 Development | 检查服务器的系统环境变量和 `web.config`，不要设 `ASPNETCORE_ENVIRONMENT=Development` |
| 复制文件时提示"文件正在使用" | 复制窗口 | 网站在运行，dll 被占用 | 用 `app_offline.htm`（10.10 节） |

> 本表的错误页面文字和错误代码来自微软 ASP.NET Core 模块的文档说明，未在本机实测。

## 🎯 练习

**练习 1：用 PowerShell 检查服务器的三项准备**

在服务器上，只用 PowerShell 回答三个问题：IIS 装了没有？.NET 10 运行时装了没有？服务器的公网出口 IP 是多少？

验收标准：写出三条命令，并说出各自看到什么算"准备好了"。

**练习 2：故意弄坏一次再修好**

把服务器上 `appsettings.Production.json` 里随便删掉一个逗号，访问网站，看到错误页面后，用 stdout 日志找出是哪一行，再改好。

验收标准：说出浏览器显示的错误编号，以及 stdout 日志里指出问题的那一句。

卡住了看文末参考答案。

## 📌 一句话总结

先装 IIS 再装 Hosting Bundle，池子选无托管代码，起不来就开 stdout 日志。

## 下一章

用公司主体买域名、办 ICP 备案，把域名解析到服务器，申请免费 HTTPS 证书并在 IIS 上绑定。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

```powershell
# 服务器上，管理员 PowerShell
Get-WindowsFeature -Name Web-Server
dotnet --list-runtimes
Invoke-RestMethod "https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=test&corpsecret=test"
```

| 命令 | 准备好了的样子 |
|---|---|
| `Get-WindowsFeature -Name Web-Server` | "Install State"一列是 `Installed`，前面方框里是 `[X]` |
| `dotnet --list-runtimes` | 有 `Microsoft.AspNetCore.App 10.0.x` 和 `Microsoft.NETCore.App 10.0.x` 两行 |
| `Invoke-RestMethod ...` | 返回里 `errmsg` 含 `from ip: x.x.x.x`，这就是公网出口 IP |

> ⚠ 三条命令的输出格式未在 Windows 上实测。

**练习 2**

浏览器显示 **HTTP 错误 500.30**（程序启动失败）。按 10.9 节打开 stdout 日志，里面能找到和第 9 章 9.5 节相同的异常：

```text
Unhandled exception. System.IO.InvalidDataException: Failed to load configuration from file 'D:\sites\WeComLogin\appsettings.Production.json'.
 ---> System.FormatException: Could not parse the JSON file.
 ---> System.Text.Json.JsonReaderException: ... LineNumber: N | BytePositionInLine: ...
```

`LineNumber` 加 1 是出错的那一行，问题在它的上一行末尾。补上逗号、保存，刷新浏览器就恢复了。最后记得把 `stdoutLogEnabled` 改回 `false`。

> 异常文字来自第 9 章在本机的实测；IIS 下显示 500.30 未实机验证。
