# 第 9 章 部署到 Windows Server + IIS

## 这一章做什么

把第 8 章的发布包放到公司的 Windows Server 上，用 IIS 运行。做完以后，在你电脑的浏览器里输入 `http://服务器IP/`，能看到网站在运行，并且确认服务器能连上数据库、能连上真实的企业微信。

| 本章做到 | 本章还做不到（第 10、11 章） |
|---|---|
| 网站在 IIS 上运行，页面和接口能访问 | 用域名和 HTTPS 访问 |
| 服务器能连上 SQL Server（只读登录 `hr_reader`） | 企业微信后台的可信域名、可信 IP |
| 服务器能连上 `qyapi.weixin.qq.com`，并且知道自己的公网出口 IP | 手机企业微信里打开，看到自己的信息 |
| 会备份、更新、回滚网站 | — |

你的服务器上很可能已经有别的网站和数据库在用。所以本章每一步都是**先检查，再动手**：会影响别的系统的操作（停网站、重启 IIS、重启 SQL Server、删表）都写明了怎样判断要不要做（9.3 节）。

本章按"检查现状 → 安装 → 数据库 → 放文件 → 建网站 → 权限和防火墙 → 验证 → 排错 → 更新"的顺序写，每一步都标明在哪台电脑上做。

本章引入 3 个新概念：

| 概念 | 一句话 |
|---|---|
| ASP.NET Core 模块（Hosting Bundle） | IIS 本身不认识 .NET 10 程序，装了它，IIS 才知道把请求交给你的 `WeComLogin.exe` |
| 应用程序池选"无托管代码" | ASP.NET Core 程序自己带运行时，IIS 只负责转交请求，不需要它的 .NET Framework |
| stdout 日志 | 网站起不来时，把程序的控制台输出写进文件，原因就在里面 |

## 开始之前

- 第 8 章：你有 `D:\wecom-login\publish` 发布包，以及一份 `appsettings.Production.json`（真实的 CorpID、AgentId、Secret；域名可以先填示例值）。
- 一台 Windows Server（2019、2022 或 2025），你有管理员账号，能远程桌面登录。SQL Server 和网站装在同一台机器上。
- 服务器能上外网（要访问 `qyapi.weixin.qq.com`）。
- 如果服务器上已经有别的系统在用：先和负责这台服务器的同事打个招呼，步骤 3（重启 IIS）和步骤 4（可能要重启 SQL Server）放在约定的时间做。

> ⚠ 本章沙箱里没有 Windows Server 和 IIS，**所有 IIS、PowerShell 操作和界面文字都未实机验证**。下面这几项是实测或核对过的：Hosting Bundle 的版本和下载地址（来自微软官方的版本清单）、发布包里 `web.config` 的内容（第 8 章实测）、`02-server-reader.sql` 脚本和"查验证模式"的查询（在 SQL Server 2022 上实测）、电脑浏览器打开企业微信授权链接看到的页面（实测）。

本章用到的示例值：

| 项目 | 示例值 |
|---|---|
| 服务器内网 IP | `192.168.1.20` |
| 网站文件夹 | `D:\sites\WeComLogin` |
| 备份文件夹 | `D:\sites\backup` |
| IIS 网站名 / 应用程序池名 | `WeComLogin` |
| 网站端口 | 80；80 已被别的网站占用时先用 8080（步骤 1） |

---

## 一、原理

### 9.1 IIS 和你的程序是什么关系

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
| `web.config` 里有什么 | 连接串、`<system.web>`、各种模块 | 只有"交给 AspNetCoreModuleV2"（第 8 章 8.4 节） |
| 连接串在哪 | `web.config` | `appsettings.json` + `appsettings.Production.json` |

为什么应用程序池选"无托管代码"：你的程序自己带着 .NET 10 运行，不用 IIS 加载 .NET Framework。选了 v4.0 也能工作，但会白白加载一个用不到的运行时（微软官方文档同样要求选"无托管代码"）。

### 9.2 部署后谁在访问什么

```mermaid
graph TB
  A["员工的浏览器"] -->|"80 端口"| B["IIS + WeComLogin<br/>D:\sites\WeComLogin"]
  B -->|"本机，SQL 登录 hr_reader"| C["SQL Server<br/>HRDB.dbo.Employee"]
  B -->|"HTTPS 出站"| D["qyapi.weixin.qq.com<br/>企业微信服务端接口"]
```

| 连接 | 需要什么 | 本章怎么检查 |
|---|---|---|
| 浏览器 → IIS | 防火墙放行网站端口 | 9.4 节验证 1 |
| IIS → 企业微信 | 服务器能上外网；第 11 章还要把服务器的公网出口 IP 填进企业可信 IP | 9.4 节验证 2 |
| IIS → SQL Server | 混合验证模式、`hr_reader` 登录、只读权限 | 9.4 节验证 3 |

SQL Server 和网站在同一台机器上，网站用 `Server=.` 连本机，**不需要**在防火墙上开 SQL Server 的 1433 端口（附录 B）。

### 9.3 在正在使用的服务器上部署，哪些操作会影响别的系统

| 操作 | 会影响什么 | 本章的做法 |
|---|---|---|
| 停止 `Default Web Site` | 上面如果有别的系统，全部打不开 | 步骤 1 先看清楚；只有它是刚装 IIS 时自带的空网站才停 |
| 新网站绑定 80 端口 | 和已有网站抢 80 端口，其中一个起不来 | 80 被占用时先用 8080 测试，第 10 章改成按域名绑定 80 |
| 重启 IIS（`net stop was`） | 这台 IIS 上所有网站中断几秒到几十秒 | 装 Hosting Bundle 后要做一次，放在约定的时间 |
| 重启 SQL Server 服务 | 所有用这个数据库的系统断开 | 先查验证模式，已经是混合模式就**不用**重启（步骤 4） |
| 执行第 2 章的 `01-create-hrdb.sql` | 脚本里有 `DROP TABLE dbo.Employee`，**会删掉员工表** | 服务器上**不执行** 01，只执行 `02-server-reader.sql` |
| 安装 .NET 10 Hosting Bundle | 不影响 WebForm 网站，也不影响用 .NET 8 等别的版本的网站（各版本并排安装） | 照常安装 |
| 覆盖网站文件 | 只影响本网站 | 先备份，出问题能回滚（9.6 节） |

---

## 二、实现思路

| 步骤 | 做什么 | 在哪台电脑 |
|---|---|---|
| 1 | 查看服务器现状：IIS、已有网站、端口、.NET 运行时 | 服务器 |
| 2 | 安装 IIS（已装就跳过） | 服务器 |
| 3 | 安装 .NET 10 Hosting Bundle，重启 IIS | 服务器 |
| 4 | SQL Server：查验证模式，建只读登录 `hr_reader` | 服务器 |
| 5 | 复制发布包，放 `appsettings.Production.json` | 你的电脑 → 服务器 |
| 6 | 建应用程序池和网站 | 服务器 |
| 7 | 给网站文件夹设权限 | 服务器 |
| 8 | 防火墙 | 服务器 |
| 9 | 验证 | 你的电脑 + 服务器 |

---

## 三、部署步骤

### 步骤 1：查看服务器现状

**在服务器上**，用管理员身份打开 PowerShell，逐条执行，记下结果：

```powershell
# 服务器上，管理员 PowerShell
# ① IIS 装了没有：Install State 是 Installed 就是装了
Get-WindowsFeature -Name Web-Server

# ② 已有哪些网站、各自绑定了什么端口（IIS 没装时这条会报错，跳过）
Import-Module WebAdministration
Get-Website

# ③ 有没有 .NET 10 运行时（dotnet 不存在时会报"无法识别"，说明还没装）
dotnet --list-runtimes
```

`Get-Website` 的输出大致是这样（⚠ 格式未实机验证）：

```text
Name             ID   State      Physical Path                  Bindings
----             --   -----      -------------                  --------
Default Web Site 1    Started    %SystemDrive%\inetpub\wwwroot  http *:80:
OA               2    Started    D:\sites\OA                    http *:8001:
```

`Bindings` 一列是"协议 IP:端口:主机名"。`http *:80:` 表示占着 80 端口，主机名为空（任何域名、IP 访问 80 端口都归它）。

按结果选你的情况：

| 你看到的 | 情况 | 本章网站用的端口 |
|---|---|---|
| IIS 没装 | A | 80 |
| 只有 `Default Web Site`，并且 `C:\inetpub\wwwroot` 里只有 IIS 自带的 `iisstart.htm`、`iisstart.png` | A：这台 IIS 上没有别的系统 | 80，步骤 6 停掉 `Default Web Site` |
| 有别的网站绑定了 80 端口（包括 `Default Web Site` 里放着别的系统） | B：80 被占用 | 先用 **8080** 测试，**不停任何网站**；第 10 章改成按域名 `hr.abc.com` 绑定 80 和 443 |

本章后面写 `http://192.168.1.20/` 的地方，情况 B 都换成 `http://192.168.1.20:8080/`。

### 步骤 2：安装 IIS（已装就跳过）

```powershell
# 服务器上，管理员 PowerShell
Install-WindowsFeature -Name Web-Server -IncludeManagementTools
```

`Web-Server` 是 IIS 角色，`-IncludeManagementTools` 同时装上"IIS 管理器"。不需要勾 ASP.NET 4.x 相关的功能。

也可以用图形界面：「服务器管理器 → 管理 → 添加角色和功能」，一路下一步，在"服务器角色"里勾「Web 服务器(IIS)」，其余保持默认。

**看到什么算做对**：在服务器上用浏览器打开 `http://localhost/`，出现 IIS 的欢迎页面。

### 步骤 3：安装 .NET 10 Hosting Bundle

步骤 1 的 `dotnet --list-runtimes` 里已经有 `Microsoft.AspNetCore.App 10.0.x`，并且下面这条命令能列出 `AspNetCoreModuleV2`，说明已经装过，跳过本步骤：

```powershell
# 服务器上，管理员 PowerShell
Get-WebGlobalModule -Name AspNetCoreModuleV2
```

没装的话：

1. **在服务器上**下载 Hosting Bundle。写这一章时的最新版本是 10.0.16（2026-12-08 发布），文件名 `dotnet-hosting-10.0.16-win.exe`，地址：

   ```text
   https://builds.dotnet.microsoft.com/dotnet/aspnetcore/Runtime/10.0.16/dotnet-hosting-10.0.16-win.exe
   ```

   也可以到 <https://dotnet.microsoft.com/download/dotnet/10.0>，在"ASP.NET Core Runtime"下找"Windows → Hosting Bundle"。以后有新版本就装新的。
2. 双击安装，一路默认。
3. 装完后**重启 IIS**（会让这台 IIS 上所有网站中断一下，见 9.3 节），在管理员 PowerShell 里执行（微软官方文档给的做法）：

   ```powershell
   # 服务器上，管理员 PowerShell 或命令提示符
   net stop was /y
   net start w3svc
   ```

为什么要先装 IIS 再装 Hosting Bundle：Hosting Bundle 安装时会把 ASP.NET Core 模块注册到 IIS 里。先装了 Hosting Bundle 后装 IIS，模块没注册上，网站会报 500.19（见本章"常见错误"表）。顺序反了的话，重新运行一次 Hosting Bundle 安装程序，选「修复」。

为什么要重启 IIS：IIS 的工作进程启动时才读取环境变量和模块列表，不重启的话，刚装的模块和运行时它还看不到。

**看到什么算做对**：重新打开 PowerShell，执行 `dotnet --list-runtimes`，列表里有 `Microsoft.AspNetCore.App 10.0.16` 和 `Microsoft.NETCore.App 10.0.16`；`Get-WebGlobalModule -Name AspNetCoreModuleV2` 能列出一行。

### 步骤 4：SQL Server：查验证模式，建只读登录

**4-1 查验证模式。** 在服务器的 SSMS 里，用管理员身份（Windows 身份验证）连上，新建查询，执行：

```sql
SELECT SERVERPROPERTY('IsIntegratedSecurityOnly') AS 只允许Windows验证;
```

实测结果（已经是混合模式的 SQL Server）：

```text
只允许Windows验证
------------
0
```

| 结果 | 含义 | 怎么做 |
|---|---|---|
| `0` | 已经是混合模式，SQL 登录能用 | **什么都不用改，也不用重启**，直接做 4-2 |
| `1` | 只允许 Windows 身份验证 | 按第 2 章 2.1.1 节改成「SQL Server 和 Windows 身份验证模式」，然后**重启 SQL Server 服务**。重启会断开所有正在用这个数据库的系统，先和同事约定时间 |

**4-2 确认员工表。** 服务器上正式在用的员工表就是网站要查的表。在 SSMS 里执行：

```sql
SELECT TOP 5 LoginName, EmpName, Mobile FROM HRDB.dbo.Employee;
```

| 结果 | 怎么做 |
|---|---|
| 能查出数据 | 做 4-3。**不要执行第 2 章的 `01-create-hrdb.sql`**，它会删掉这张表重建 |
| 报"对象名无效"，表名或列名和本书不一样 | 本书代码里两处 `SELECT`（`/api/employees` 和 `/api/me`）和 `02` 脚本都写的是 `dbo.Employee` 的 `LoginName`、`EmpName`、`Mobile`，要一起改成你的表名、列名，再重新发布 |
| 这是一台专门的测试服务器，还没有 `HRDB` | 可以执行 01 建示例表，再做 4-3 |

**4-3 建只读登录。** 执行下面的脚本（仓库 `code/sql/02-server-reader.sql`）。**先把脚本里两处密码 `Srv#Read2027` 换成你自己定的强密码**（两处一样）：

```sql
-- D:\wecom-login\sql\02-server-reader.sql
-- 在服务器的 SSMS 里用管理员账号执行（第 9 章步骤 4）
-- 作用：给网站建一个只读的 SQL 登录 hr_reader，只能读 dbo.Employee 的三列
-- 执行前把下面两处密码换成你自己定的强密码（两处要一样），并写进服务器上的 appsettings.Production.json
-- 这个脚本不建表、不删表、不改数据，可以在正在使用的服务器上执行；重复执行也没关系

USE master;
GO
IF SUSER_ID(N'hr_reader') IS NULL
    CREATE LOGIN hr_reader WITH PASSWORD = N'Srv#Read2027', CHECK_POLICY = ON, DEFAULT_DATABASE = HRDB;
ELSE
    -- 以前建过（例如在这台机器上执行过第 2 章的 01 脚本）：把密码改成这里写的，保证和配置文件一致
    ALTER LOGIN hr_reader WITH PASSWORD = N'Srv#Read2027';
GO
USE HRDB;
GO
IF USER_ID(N'hr_reader') IS NULL
    CREATE USER hr_reader FOR LOGIN hr_reader;
GO
-- 只给网站要用的三列。你的员工表里如果还有工资、身份证号这类列，hr_reader 也读不到
GRANT SELECT ON dbo.Employee (LoginName, EmpName, Mobile) TO hr_reader;
GO

-- 检查：hr_reader 在 HRDB 里有哪些权限（应该只有 CONNECT 和三列的 SELECT）
SELECT pr.name AS 用户, pe.permission_name AS 权限, OBJECT_NAME(pe.major_id) AS 对象,
       COL_NAME(pe.major_id, pe.minor_id) AS 列
FROM sys.database_permissions AS pe
JOIN sys.database_principals AS pr ON pe.grantee_principal_id = pr.principal_id
WHERE pr.name = N'hr_reader';
GO
```

这个脚本只建登录、给权限，不动表和数据，重复执行也没关系。最后的检查查询，实测结果是四行：

```text
用户 权限 对象 列
-- -- -- -
hr_reader CONNECT NULL NULL
hr_reader SELECT Employee LoginName
hr_reader SELECT Employee EmpName
hr_reader SELECT Employee Mobile
```

`CONNECT` 是"能连进这个库"，三行 `SELECT` 是"只能读这三列"。

| 脚本里的写法 | 为什么 |
|---|---|
| `IF ... CREATE LOGIN ... ELSE ALTER LOGIN ... WITH PASSWORD` | `hr_reader` 以前建过时（例如这台机器上执行过 01 脚本，密码是 `Hr#Read2026`），也把密码改成你这次定的。否则密码还是旧的，和配置文件对不上，网站报 `Login failed for user 'hr_reader'` |
| `GRANT SELECT ON dbo.Employee (LoginName, EmpName, Mobile)` | 只给三列。正式的员工表里常有工资、身份证号这类列，网站用不到，也就不让它读 |

只给三列的效果（实测，表里多加了一列 `Salary`，用 `hr_reader` 登录执行 `SELECT *`）：

```text
Msg 230, Level 14, State 1, Server ..., Line 1
The SELECT permission was denied on the column 'Salary' of the object 'Employee', database 'HRDB', schema 'dbo'.
```

中文版 SQL Server 的错误号同样是 230。网站代码只查这三列，不受影响。

**看到什么算做对**：检查查询返回上面四行；在 SSMS 里「连接 → 数据库引擎」，身份验证选「SQL Server 身份验证」，登录名 `hr_reader`、密码是你刚定的，能连上，执行 `SELECT LoginName, EmpName, Mobile FROM HRDB.dbo.Employee` 能看到数据。

### 步骤 5：复制发布包，放生产配置

1. **在服务器上**建文件夹 `D:\sites\WeComLogin`。
2. 把**你电脑上** `D:\wecom-login\publish` 里的**全部内容**复制到服务器的 `D:\sites\WeComLogin`（远程桌面里直接复制粘贴即可）。
3. **在服务器上**，在 `D:\sites\WeComLogin` 里新建 `appsettings.Production.json`，内容照第 8 章步骤 1，填真实值：
   - 连接串里的密码换成步骤 4 定的；SQL Server 是命名实例（例如安装时起名 `SQLEXPRESS`）时，`Server=.` 改成 `Server=.\SQLEXPRESS`；
   - CorpID、AgentId、Secret 填你的；
   - `RedirectUri` 先填 `https://你将来的域名/`（第 10 章再核对）。
4. 在 `D:\sites\WeComLogin` 里新建一个空文件夹 `logs`（9.5 节用）。

**看到什么算做对**：`D:\sites\WeComLogin` 里有 `WeComLogin.exe`、`WeComLogin.dll`、`web.config`、`wwwroot`、`appsettings.json`、`appsettings.Production.json` 和空的 `logs` 文件夹。

### 步骤 6：建应用程序池和网站

**在服务器上**打开「IIS 管理器」（服务器管理器 → 工具 → Internet Information Services (IIS) 管理器）：

1. 左侧展开服务器 →「应用程序池」→ 右侧「添加应用程序池」：名称 `WeComLogin`，**.NET CLR 版本选「无托管代码」**，托管管道模式「集成」→ 确定。
2. **只有情况 A**：左侧「网站」→ 右键「Default Web Site」→「管理网站」→「停止」。它占着 80 端口，不停的话新网站启动不了。**情况 B 不要停任何网站。**
3. 右键「网站」→「添加网站」：
   - 网站名称 `WeComLogin`
   - 应用程序池：点「选择」，选 `WeComLogin`
   - 物理路径 `D:\sites\WeComLogin`
   - 绑定：类型 http，IP 地址"全部未分配"，端口**情况 A 填 80，情况 B 填 8080**，主机名**先空着**（第 10 章有了域名再填）
   - 确定

也可以用 PowerShell 完成同样的事（⚠ 同样未实机验证）：

```powershell
# 服务器上，管理员 PowerShell
Import-Module WebAdministration
$port = 80        # 情况 B 改成 8080
New-WebAppPool -Name WeComLogin
Set-ItemProperty IIS:\AppPools\WeComLogin -Name managedRuntimeVersion -Value ""   # 空字符串 = 无托管代码
# 只有情况 A 才执行下一行
Stop-Website -Name "Default Web Site"
New-Website -Name WeComLogin -PhysicalPath D:\sites\WeComLogin -ApplicationPool WeComLogin -Port $port
```

**看到什么算做对**：再执行一次 `Get-Website`，`WeComLogin` 一行的 `State` 是 `Started`；情况 B 里原来的网站也都还是 `Started`。

### 步骤 7：给网站文件夹设权限

`appsettings.Production.json` 里有 Secret 和数据库密码。D 盘默认让服务器上的所有用户（`Users` 组）都能读，网站文件夹继承了这个权限。所以这里先**去掉继承来的权限**，只留三个账户：

```powershell
# 服务器上，管理员 PowerShell
icacls D:\sites\WeComLogin /inheritance:r /grant:r "Administrators:(OI)(CI)F" "SYSTEM:(OI)(CI)F" "IIS AppPool\WeComLogin:(OI)(CI)RX"
icacls D:\sites\WeComLogin\logs /grant "IIS AppPool\WeComLogin:(OI)(CI)M"
# 看结果
icacls D:\sites\WeComLogin
```

| 写法 | 含义 |
|---|---|
| `/inheritance:r` | 去掉从 D 盘继承来的权限（包括 `Users` 能读） |
| `/grant:r` | 授予下面的权限，替换这个账户原有的显式权限 |
| `Administrators` 和 `SYSTEM` 完全控制 `F` | 管理员自己还要能改文件；`SYSTEM` 是第 10 章证书续期任务用的账户。**这两项不能漏**，漏了管理员也打不开这个文件夹 |
| `IIS AppPool\WeComLogin` 读取和执行 `RX` | 应用程序池默认用这个虚拟账户运行程序，能读文件、能运行 |
| `logs` 文件夹给它修改 `M` | stdout 日志要写在这里 |
| `(OI)(CI)` | 权限继承给里面的文件和子文件夹 |

**看到什么算做对**：最后一条命令的输出里只有 `BUILTIN\Administrators:(OI)(CI)(F)`、`NT AUTHORITY\SYSTEM:(OI)(CI)(F)`、`IIS APPPOOL\WeComLogin:(OI)(CI)(RX)` 三行，没有 `BUILTIN\Users`（⚠ 输出格式未实机验证）。

### 步骤 8：防火墙

情况 A：安装 IIS 时一般会自动启用"万维网服务(HTTP 流量入站)"规则，放行 80 端口。如果在你的电脑上访问不到，在服务器上手动添加：

```powershell
# 服务器上，管理员 PowerShell（情况 A）
New-NetFirewallRule -DisplayName "WeComLogin HTTP 80" -Direction Inbound -Protocol TCP -LocalPort 80 -Action Allow
```

情况 B：8080 只是内网测试用，只放行本网段：

```powershell
# 服务器上，管理员 PowerShell（情况 B）
New-NetFirewallRule -DisplayName "WeComLogin 测试 8080" -Direction Inbound -Protocol TCP -LocalPort 8080 -RemoteAddress LocalSubnet -Action Allow
```

443 端口第 10 章配 HTTPS 时再放行。SQL Server 的 1433 端口**不要**放行，网站在本机连数据库用不到它。

---

## 四、验证

### 9.4 三步验证

**验证 1：浏览器 → IIS**

在**你的电脑上**用浏览器打开 `http://192.168.1.20/`（换成服务器的 IP；情况 B 加 `:8080`）。

页面会先显示"正在识别身份…"，然后跳到企业微信的授权地址。因为这是电脑浏览器，不是手机企业微信，企业微信显示的是这个页面（实测，用电脑浏览器打开真实授权链接得到的页面）：

![电脑浏览器打开授权链接](images/ch09-01-电脑浏览器打开授权链接.png)

看到"请在企业微信客户端打开链接"，说明：网站在 IIS 上跑起来了，`index.html` 能打开，`/api/auth-url` 能返回链接，生产配置里的 `AuthorizeBase` 生效了。第 11 章在手机企业微信里打开才能继续往下走。

再打开 `http://192.168.1.20/api/employees/zhangsan` 和 `http://192.168.1.20/api/dev/user/zhangsan`，都应该是 **404**：生产环境里调试接口关着（第 8 章 8.5 节）。404 时网站没有返回内容，Edge、Chrome 会显示自己的错误页，上面有 "HTTP ERROR 404" 字样。

**验证 2：IIS → 企业微信，同时查出服务器的公网出口 IP**

在浏览器打开 `http://192.168.1.20/api/me?code=test`。`test` 不是真 code，后端会走"取 token → 换 userid"两步，根据返回判断配置对不对：

| 看到 | 说明 | 下一步 |
|---|---|---|
| `{"message":"身份验证失败，请从企业微信重新打开","errcode":40029}` | **配置对了。** access_token 取到了，CorpID 和 Secret 都对，服务器也能连上企业微信，只是 code 是假的 | 等第 11 章 |
| `{"message":"身份验证失败，请从企业微信重新打开","errcode":60020}` | **配置也对了。** token 取到了，只是服务器的公网 IP 还不在企业可信 IP 里 | 第 11 章步骤 2 配置企业可信 IP |
| `{"message":"服务器取 access_token 失败","errcode":60020}` | 同上，只是取 token 这一步就检查了 IP | 同上 |
| `{"message":"服务器取 access_token 失败","errcode":40013}` 或 `40001` | CorpID 或 Secret 填错 | 核对 `appsettings.Production.json`，改完回收应用程序池 |
| 500 页面，没有 JSON | 程序出了异常，多数是连不上企业微信或数据库 | 看 9.5 节的 stdout 日志 |

> 真实服务器上会是哪一行，取决于你的企业和应用设置，⚠ 未实机验证。

**顺便查出服务器的公网出口 IP**：第 11 章填"企业可信 IP"时要用。在**服务器上**的 PowerShell 里执行：

```powershell
# 服务器上，PowerShell
Invoke-RestMethod "https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=test&corpsecret=test"
```

返回里的 `errmsg` 带着 `from ip: x.x.x.x`，这就是企业微信看到的你服务器的公网 IP。第 1 章 1.5.4 节实测的返回就是这种格式：`invalid corpid, hint: [...], from ip: 3.83.98.63, ...`。记下这个 IP。

`Invoke-RestMethod` 会把 JSON 显示成 PowerShell 对象，`errmsg` 那一行里能看到 `from ip`（⚠ 显示格式未在 Windows 上实测）。

**验证 3：IIS → SQL Server**

网站要等有了真 code 才会查库（第 11 章）。这里确认的是网站用的那个登录能连上：步骤 4 最后已经用 SSMS 以 `hr_reader` 登录查过数据；再核对一次 `appsettings.Production.json` 里的 `User ID`、`Password` 和你在 SSMS 里用的完全一样。

### 9.5 网站起不来时：打开 stdout 日志

浏览器里看到 500.30、502.5 这类错误页面时，程序没起来，原因在程序的控制台输出里。IIS 下没有控制台窗口，要让它写到文件：

1. 用记事本打开**服务器上**的 `D:\sites\WeComLogin\web.config`，把 `stdoutLogEnabled="false"` 改成 `stdoutLogEnabled="true"`，保存。
2. 浏览器里再访问一次。
3. 打开 `D:\sites\WeComLogin\logs`，里面会出现 `stdout_日期时间_进程号.log`，内容就是你在 VS 控制台里见过的那些 `info`、`fail`。
4. **查完把 `stdoutLogEnabled` 改回 `false`**。这个日志不会自动清理，一直开着会越积越多；里面还有员工账号和 code（附录 B）。

同时还可以看「事件查看器 → Windows 日志 → 应用程序」，来源是 `IIS AspNetCore Module V2` 的记录。

第 8 章 8.5 节那个"少一个逗号"的错误，在 IIS 下就表现为 500.30，stdout 日志里是同一段 `Failed to load configuration from file ...` 的异常。

**平时不开 stdout 日志，出过的问题去哪查**：ASP.NET Core 在 Windows 上默认会把 `warn` 和 `fail` 级别的日志写进事件查看器的「Windows 日志 → 应用程序」，来源是 `.NET Runtime`（微软官方文档《.NET 中的日志记录》里 EventLog 提供程序的默认设置；⚠ 未实机验证）。所以"员工表里没有""code 换 userid 失败"这类警告，过后还能在事件查看器里找到；`info` 级别的（例如"查到员工"）不会写进去。

### 9.6 备份、更新和回滚

以后改了代码要重新发布，覆盖服务器上的文件。网站运行时 `WeComLogin.dll` 被占用，直接覆盖会提示"文件正在使用"。按下面的顺序做：

1. **备份**当前网站（**在服务器上**，PowerShell）：

   ```powershell
   # 服务器上，PowerShell：复制到 D:\sites\backup\WeComLogin-日期时间
   Copy-Item D:\sites\WeComLogin "D:\sites\backup\WeComLogin-$(Get-Date -Format yyyyMMdd-HHmm)" -Recurse
   ```

   备份里有 `appsettings.Production.json`（有 Secret），备份文件夹也要照步骤 7 设权限，或者放在只有管理员能进的地方。
2. 在 `D:\sites\WeComLogin` 里放一个文件 `app_offline.htm`（内容写"系统更新中，请稍后"）。ASP.NET Core 模块看到它就会停掉程序，所有请求都显示这个页面。
3. 复制新的发布包，**覆盖**，不要先删整个文件夹。`appsettings.Production.json` 和 `logs` 发布包里没有，覆盖不会动它们。
4. 删掉 `app_offline.htm`，网站自动恢复。按 9.4 节验证 1、2 再试一次。

**`web.config` 会被覆盖**：发布包里有 `web.config`。你在服务器上直接改过它（例如 9.5 节打开 stdout 日志），覆盖后就回到发布包里的样子。要长期保留的设置，写进项目里的 `web.config`，随发布包一起走（第 10 章的 HTTP 跳 HTTPS 规则就是这样做的）。

**回滚**：新版本有问题时，同样先放 `app_offline.htm`，把第 1 步备份文件夹里的全部文件复制回 `D:\sites\WeComLogin`，再删掉 `app_offline.htm`。

---

## 五、常见错误

| 现象 | 在哪里看到 | 原因 | 怎么处理 |
|---|---|---|---|
| HTTP 错误 500.19，错误代码 0x8007000d | 浏览器 | IIS 不认识 `web.config` 里的 `AspNetCoreModuleV2`：没装 Hosting Bundle，或者先装 Hosting Bundle 后装 IIS | 装（或修复）Hosting Bundle，再重启 IIS |
| HTTP 错误 500.30 - ASP.NET Core app failed to start | 浏览器 | 程序启动时就出错了：配置文件 JSON 写错、缺少 CorpId 等配置（第 4 章的启动检查）、缺文件 | 打开 stdout 日志（9.5 节） |
| HTTP 错误 500.31 | 浏览器 | 找不到 .NET 10 运行时 | 确认装的是 .NET **10** 的 Hosting Bundle，`dotnet --list-runtimes` 里有 10.0.x |
| HTTP 错误 502.5 | 浏览器 | 程序进程没能启动（多见于 `web.config` 里 `processPath` 不对，或者程序启动后马上退出） | 打开 stdout 日志；核对 `web.config` 是发布包里的那份 |
| HTTP 错误 503 Service Unavailable | 浏览器 | 应用程序池停了。程序连续启动失败几次后 IIS 会自动停掉应用程序池 | 先按 500.30 查原因并改好，再在 IIS 管理器里启动应用程序池 `WeComLogin` |
| HTTP 错误 403.14 - Forbidden | 浏览器 | 物理路径指错了（例如指到了 `D:\sites`），IIS 找不到 `web.config`，就想列目录 | 物理路径要指到放 `web.config` 的那一层 |
| 新网站启动失败，提示端口被占用 | IIS 管理器 | 别的网站也绑定了同一个端口 | 按步骤 1 判断情况；情况 B 用 8080 |
| 页面打开了，但 `/api/me` 返回 500，日志里 `Login failed for user 'hr_reader'` | stdout 日志 | 不是混合验证模式、密码和 Production 配置不一致、`hr_reader` 以前建过密码没改 | 步骤 4：查验证模式，重新执行 02 脚本（会改密码） |
| 日志里 `The SELECT permission was denied on the column ...` | stdout 日志 | 代码里查的列不在 02 脚本授权的三列里 | 代码和 02 脚本里的列名保持一致 |
| stdout 日志文件一直没有出现 | `logs` 文件夹 | `logs` 文件夹不存在，或应用程序池账户没有写权限 | 建 `logs` 文件夹，按步骤 7 授权 `M` |
| 管理员也打不开 `D:\sites\WeComLogin` | 资源管理器 | 步骤 7 漏了 `Administrators` | 用管理员 PowerShell 执行 `icacls D:\sites\WeComLogin /grant "Administrators:(OI)(CI)F"` |
| `/api/employees/zhangsan` 能查到数据 | 浏览器 | 服务器上的运行环境被设成了 Development | 检查服务器的系统环境变量和 `web.config`，不要设 `ASPNETCORE_ENVIRONMENT=Development` |
| 复制文件时提示"文件正在使用" | 复制窗口 | 网站在运行，dll 被占用 | 用 `app_offline.htm`（9.6 节） |

> 本表的错误页面文字和错误代码来自微软 ASP.NET Core 模块的文档说明，未在本机实测；`Msg 230` 那一行是 SQL Server 实测。

## 🎯 练习

**练习 1：用 PowerShell 检查服务器的三项准备**

在服务器上，只用 PowerShell 回答三个问题：IIS 装了没有？.NET 10 运行时装了没有？服务器的公网出口 IP 是多少？

验收标准：写出三条命令，并说出各自看到什么算"准备好了"。

**练习 2：故意弄坏一次再修好**

先按 9.6 节备份网站。把服务器上 `appsettings.Production.json` 里随便删掉一个逗号，访问网站，看到错误页面后，用 stdout 日志找出是哪一行，再改好。

验收标准：说出浏览器显示的错误编号，以及 stdout 日志里指出问题的那一句。

卡住了看文末参考答案。

## 📌 一句话总结

先查现状再动手，池子选无托管代码，权限收紧，更新前先备份。

## 下一章

用公司主体买域名、办 ICP 备案，把域名解析到服务器，申请免费 HTTPS 证书并在 IIS 上绑定，再让 http 自动跳到 https。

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

浏览器显示 **HTTP 错误 500.30**（程序启动失败）。按 9.5 节打开 stdout 日志，里面能找到和第 8 章 8.5 节相同的异常：

```text
Unhandled exception. System.IO.InvalidDataException: Failed to load configuration from file 'D:\sites\WeComLogin\appsettings.Production.json'.
 ---> System.FormatException: Could not parse the JSON file.
 ---> System.Text.Json.JsonReaderException: ... LineNumber: N | BytePositionInLine: ...
```

`LineNumber` 加 1 是出错的那一行，问题在它的上一行末尾。补上逗号、保存，刷新浏览器就恢复了。最后记得把 `stdoutLogEnabled` 改回 `false`。

> 异常文字来自第 8 章在本机的实测；IIS 下显示 500.30 未实机验证。
