# 第 35 章 发布到 IIS

> 第七部分 WebForm 实战和发布

## 这一章学什么

开发机能运行，只证明开发机到 MySQL 的链路成立。发布后，请求改由 IIS 应用程序池身份执行，网络来源变成 IIS 服务器 IP，配置和 bin 也来自发布包。本章按这条新链路逐层部署和验收。

学完能做到：

- 用 Visual Studio Release 发布到文件夹，核对 MySql.Data 和 13 个依赖 dll。
- 建 IIS 站点与独立应用程序池，选择 .NET CLR v4.0、集成模式和正确身份验证。
- 从 IIS 服务器测试 3306，并让 MySQL 账号 Host 精确包含 IIS IP。
- 部署生产私密配置，按 500.19、502、缺 dll 和位数问题的真实边界排错。

## 开始之前

- 已完成第 30–34 章，测试环境查询、分页、录入、事务和日志均通过。
- 准备 Windows Server 测试机、IIS 管理权限、MySQL 管理员协助和可回滚的当前发布包。
- 本章脚本与配置模板在 `code/ch35/`。
- ⚠ 写作环境不是 Windows Server，Visual Studio 发布、IIS、NTFS ACL、Windows 身份验证、Protected Configuration 均未实机验证。命令和界面需先在测试服务器验收。
- MySql.Data 依赖清单来自第 7 章 net48 实测；MySQL 账号 Host 规则依据 MySQL 8.4 官方文档核实。

## 原理

### 35.1 发布后的连接来源变了

![部署链路](images/ch35-03-部署链路.png)

*图 35-1 从发布包到 MySQL 账号 Host 的完整链路*

开发时，MySQL 看到的是开发电脑 IP。发布后，TCP 连接由 IIS 工作进程所在服务器发起，MySQL 看到 IIS 服务器 IP。`'app_invoice'@'开发机IP'` 不会自动允许 IIS。

MySQL 账号由用户名和 Host 共同组成。官方 [MySQL 8.4 账号名称说明](https://dev.mysql.com/doc/refman/8.4/en/account-names.html) 明确把账号写成 `'user'@'host'`。生产应给 IIS 服务器精确账号，不要为了省事改成 root 或任意来源 `%`。

### 35.2 发布包必须自带驱动依赖

IIS 不会替网站从 NuGet 下载包。发布目录的 bin 必须包含构建时复制出的驱动和依赖。只复制 `MySql.Data.dll` 可能在简单查询时成功，等某个功能首次加载缺失依赖才失败。

发布包是整体版本：程序集、web.config、页面和静态文件要来自同一次 Release 构建。不要在生产服务器手工拼接不同日期的 dll。

### 35.3 应用程序池隔离运行环境

应用程序池决定 CLR、管道、进程身份和位数。ASP.NET Web Forms .NET Framework 4.8 使用 **.NET CLR v4.0**；IIS 界面不会显示“v4.8”，因为 .NET Framework 4.x 共用 CLR 4。

集成（Integrated）管道是本教程默认。独立应用池避免一个网站回收或崩溃影响另一个，也能只给 `IIS AppPool\InvoiceWebPool` 所需目录权限。Microsoft IIS 文档说明 [应用程序池身份可用该名称授予 ACL](https://learn.microsoft.com/en-us/iis/configuration/system.applicationHost/applicationPools/add/)。

## 功能和目的

本章流程用于可控发布：先生成暂存包，离线检查，再备份旧版本，部署到测试 IIS，最后逐层验收。它优先保证可回滚和证据完整。

它不覆盖高可用、负载均衡、零停机发布、证书申请和集中密钥管理。多台服务器时，文件日志、加密密钥和配置分发都要改成集群方案。

## 方法

发布分成五个关口：

1. **构建关**：Release 发布到本机暂存文件夹。
2. **文件关**：bin、Web.config、私密配置和日志目录齐全。
3. **IIS 关**：站点、应用池、认证、ACL 和 ASP.NET 4.x 组件正确。
4. **网络账号关**：IIS 服务器能到 3306，MySQL Host 与权限匹配。
5. **业务关**：身份、查询、分页、录入、事务、日志和错误页逐项通过。

以下 Microsoft / MySQL 官方资料内容均以转述方式使用：IIS ASP.NET 模块安装、应用池设置、500.19、32 位工作进程、Protected Configuration 和 MySQL 账号 Host；链接放在对应小节。

## 操作步骤

### 35.4 在服务器准备 IIS 和 .NET Framework

⚠ Windows Server 界面未实机验证。先在测试服务器操作。

在“服务器管理器 → 添加角色和功能”中安装：

- Web Server (IIS)。
- Web Server → Application Development → ASP.NET 4.x、.NET Extensibility 4.x、ISAPI Extensions、ISAPI Filters。
- Security → Windows Authentication（本教程使用 Windows 身份）。
- IIS Management Console。
- 服务器支持的 .NET Framework 4.8 运行时与安全更新。

Microsoft 的 [IIS 与 ASP.NET 模块安装指南](https://learn.microsoft.com/en-us/iis/application-frameworks/scenario-build-an-aspnet-website-on-iis/configuring-step-1-install-iis-and-asp-net-modules) 说明必须同时安装 IIS 和 ASP.NET 模块。不要安装 ASP.NET Core Hosting Bundle 来代替 .NET Framework ASP.NET；两者不是同一托管模型。

验收：IIS 管理器存在，服务器角色中 ASP.NET 4.x 和 Windows Authentication 已安装。

### 35.5 Visual Studio 发布到文件夹

⚠ Visual Studio 2026 发布界面未实机验证，文字可能有小版本差异。

![发布到文件夹](images/ch35-01-发布到文件夹.png)

*图 35-2 Visual Studio 文件夹发布界面示意图，与真实界面可能有细节差异*

1. 先提交源代码并在测试库完成回归。
2. 右击 InvoiceWeb 项目，选择“发布”。
3. 新建配置，目标选“文件夹”。
4. 暂存目录例如 `D:\Publish\InvoiceWeb`，配置选 **Release**。
5. 不勾选自动删除生产目录，不直接发布到生产共享路径。
6. 点击发布，保存构建输出和发布时间。

看到暂存目录有 `bin`、`.aspx`、Web.config 和内容文件，且没有 `.cs` 源文件（预编译 Web Application 的常见结果），算第一步完成。

### 35.6 检查 bin 依赖

MySql.Data 26.10.0 在本教程 net48 实测解析为 14 个 dll：

```text
BouncyCastle.Cryptography.dll
Google.Protobuf.dll
K4os.Compression.LZ4.dll
K4os.Compression.LZ4.Streams.dll
K4os.Hash.xxHash.dll
MySql.Data.dll
System.Buffers.dll
System.Configuration.ConfigurationManager.dll
System.IO.Pipelines.dll
System.Memory.dll
System.Numerics.Vectors.dll
System.Runtime.CompilerServices.Unsafe.dll
System.Threading.Tasks.Extensions.dll
ZstdSharp.dll
```

同一清单在 `code/ch35/bin-manifest.txt`。实际发布还会有 `InvoiceWeb.dll`、pdb（取决于发布设置）和网站自己的其他程序集。

不要仅按文件名判断版本。`Check-Deployment.ps1` 还读取 MySql.Data 的 AssemblyVersion，并检查 customErrors、debug 和 3306。脚本只读文件和网络，不打印连接字符串：

```powershell
PS C:\> .\Check-Deployment.ps1 `
  -SitePath D:\Publish\InvoiceWeb `
  -MySqlHost 192.168.1.60
```

⚠ 脚本未在 Windows 实机验证。预期关键输出：

```text
bin 依赖检查: 14 个文件齐全
customErrors=On: True
debug=false: True
MySQL 网络 192.168.1.60:3306 = True
```

### 35.7 建独立应用程序池和站点

![IIS 站点](images/ch35-02-IIS站点.png)

*图 35-3 IIS 应用程序池和站点设置示意图，与真实界面可能有细节差异*

1. 在 IIS 管理器“应用程序池”中新建 `InvoiceWebPool`。
2. .NET CLR 版本选 **v4.0**，托管管道模式选 **集成**。
3. 身份先用默认 ApplicationPoolIdentity；只有访问网络资源确有需要时才改域服务账号。
4. 新建网站 `InvoiceWeb`，物理路径例如 `D:\Sites\InvoiceWeb`，应用池选 InvoiceWebPool。
5. 绑定测试主机名和 HTTPS 证书。不要与现有站点抢同一 IP/端口/主机名组合。
6. 给 `IIS AppPool\InvoiceWebPool` 网站目录读取和执行权限；只给 `App_Data\Logs` 修改权限。

应用池“启用 32 位应用程序”保持默认 **False**。MySql.Data 和本章依赖是托管 AnyCPU 场景，不需要为了 MySQL 打开 32 位。Microsoft 的 [32 位工作进程说明](https://learn.microsoft.com/en-us/iis/web-hosting/web-server-for-shared-hosting/32-bit-mode-worker-processes) 表明该选项用于让 32 位应用在 64 位 Windows 上运行；只有网站依赖 32 位原生 COM、ODBC 或 native dll 时才按依赖要求启用。

### 35.8 配置 Windows 身份验证

在站点“IIS → 身份验证”：

- Windows 身份验证：启用。
- 匿名身份验证：禁用。

`web.config` 同时使用 `<authentication mode="Windows" />`。站点打开后，第 32、33 章页面应显示实际账号。若显示空字符串，先修 IIS 身份验证，不要在代码中硬编码 `zhangsan`。

如果现有网站使用 Forms Authentication，不要强行切到 Windows；应保留原认证，修改 `GetSubmitBy` 从现有已验证身份取账号。认证变更会影响全站，必须单独回归。

### 35.9 从 IIS 服务器测试网络

在 **IIS 服务器** PowerShell 执行，不是在开发机：

```powershell
PS C:\> Test-NetConnection 192.168.1.60 -Port 3306
```

预期：

```text
RemotePort       : 3306
TcpTestSucceeded : True
```

False 时按第 3、14 章查路由、防火墙、MySQL `bind_address` 和端口。先让网络通，再改连接字符串；不要把连接超时调大来掩盖不可达。

### 35.10 为 IIS IP 建生产账号

由 MySQL 管理员按真实 IIS IP 执行 `code/ch35/01-create-production-user.example.sql`。示例假设 IIS IP 是 `192.168.1.23`：

```sql
CREATE USER 'invoice_web'@'192.168.1.23'
  IDENTIFIED BY 'REPLACE_WITH_SECRET';
GRANT SELECT, INSERT, UPDATE, DELETE, EXECUTE
  ON invoice_demo.* TO 'invoice_web'@'192.168.1.23';
SHOW GRANTS FOR 'invoice_web'@'192.168.1.23';
```

必须先替换密码，真实文件不进 Git。若有两台 IIS，就分别建立精确 Host 账号，或由 DBA 按受控网段设计；不要默认 `%`。

从 IIS 服务器用 mysql 客户端或受控探针登录，执行：

```sql
SELECT USER(), CURRENT_USER(), DATABASE();
```

`CURRENT_USER()` 应显示 MySQL 实际匹配的账号，例如 `invoice_web@192.168.1.23`。

### 35.11 部署生产连接字符串

仓库只提交 `ConnectionStrings.private.config.example`。部署时复制为不进 Git 的真实文件：

```xml
<connectionStrings>
  <add name="InvoiceMySql"
       providerName="MySql.Data.MySqlClient"
       connectionString="Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=invoice_web;Pwd=真实密码;CharSet=utf8mb4;SslMode=Required;" />
</connectionStrings>
```

主 Web.config 使用：

```xml
<connectionStrings configSource="ConnectionStrings.private.config" />
```

外部文件只包含 connectionStrings 节，不能再套 configuration。给应用池身份读取权限，限制其他普通账号。`SslMode=Required` 要求 TLS；部署前由 DBA 确认 MySQL TLS 已配置。若生产要求校验证书身份，应按组织 CA 方案设置更严格模式和证书，不要为了跑通降到明文。

可选再使用 Protected Configuration。Microsoft 的 [Web Forms 连接字符串保护指南](https://learn.microsoft.com/en-us/aspnet/web-forms/overview/data-access/advanced-data-access-scenarios/protecting-connection-strings-and-other-configuration-information-cs) 和 [aspnet_regiis 加密说明](https://learn.microsoft.com/en-us/previous-versions/aspnet/zhhddkxy(v=vs.100)) 说明 ASP.NET 可在运行时自动解密受保护节。示例命令：

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\aspnet_regiis.exe `
  -pef "connectionStrings" "D:\Sites\InvoiceWeb" `
  -prov "DataProtectionConfigurationProvider"
```

⚠ 命令、外部 configSource 组合和密钥访问未在本环境实机验证。先备份配置，在**目标服务器的测试站点副本**执行并验证应用池能解密。DPAPI 结果通常绑定机器；Web Farm 应设计可共享/导出的 RSA 密钥方案，不能把一台机器的加密文件直接复制到所有节点。

### 35.12 安全部署与回滚

部署前确认维护窗口和回滚负责人：

1. 将新发布包复制到独立暂存目录，运行检查脚本。
2. 备份当前站点文件、真实配置和必要数据库状态，记录时间。
3. 停止站点或使用维护页，避免复制一半时收到请求。
4. 部署整套文件；生产私密配置按环境注入，不用开发配置覆盖。
5. 启动应用池和站点，立即执行冒烟测试。
6. 失败时停止站点，保存 IIS/应用日志证据，恢复完整旧发布包与旧配置，再启动验证。

不要在失败现场随机替换单个 dll。这样会破坏证据并产生从未测试过的组合。

### 35.13 发布后逐层验收

![发布验收](images/ch35-04-发布验收.png)

*图 35-4 发布后验收清单示意图，与真实界面可能有细节差异*

按顺序测试：

- 静态内容和 Default.aspx 可打开，HTTPS 证书与主机名正确。
- Windows 身份显示正确账号，匿名访问被拒绝。
- Default 页面能连 MySQL；完成后限制或删除版本探针。
- 第 32 章查询、条件、两页分页和账号隔离正确。
- 第 33 章测试账号录入、1062、PRG 和两张事务处理正确，并清理测试数据。
- 故意触发受控错误，浏览器只见关联编号，App_Data 有日志且 URL 不能下载。
- 应用池回收后再查询一次，排除只在首次启动或配置加载时失败。

只有全部通过才结束维护窗口。

### 35.14 500.19 怎么查

HTTP 500.19 表示 IIS 无法使用配置。Microsoft 的 [500.19 排查文档](https://learn.microsoft.com/en-us/troubleshoot/developer/webapps/iis/site-behavior-performance/http-error-500-19-webpage) 列出的常见机制包括 XML/配置无效、配置节锁定、权限不足、重复配置和缺少模块。

先记录页面上的 Error Code 和 Config Source，再对应处理：

| 线索 | 常见方向 | 本章检查 |
|---|---|---|
| 0x8007000d | 配置数据无效或模块不认识该节 | 检查 XML、ASP.NET 4.x / URL Rewrite 等模块 |
| 0x80070005 | IIS 读取配置或目录权限不足 | 给应用池身份最小读取权限 |
| 0x800700b7 | 上层与本站重复定义条目 | 查重复 add / handler / module，不盲删继承 |
| configSource 报错 | 外部文件缺失、路径或结构错 | 文件同目录、无 configuration 外壳、可读取 |

500.19 可能发生在 ASP.NET 启动前，所以第 34 章 Logger 和 customErrors 未必有记录。看 IIS 详细错误、事件查看器和 Failed Request Tracing（若已配置）。

### 35.15 502、503 与应用错误分开

直接由 IIS 托管的 Web Forms 页面，普通未处理 .NET 异常通常是 500，不是 502。502 表示网关或代理从上游得到无效响应；如果前面有 ARR、负载均衡或反向代理，记录 **502 子状态码**，同时查代理日志和后端站点是否可直连。

若没有代理却看到 502，先确认请求实际经过了什么网络设备，不要把它直接归因于 MySql.Data。应用池停止或快速失败更常见的是 503；到 IIS 应用程序池和 Windows 事件查看器查停止原因。

### 35.16 缺 dll 和位数问题

`Could not load file or assembly`：

1. 记录完整程序集名、Version、PublicKeyToken 和内部异常。
2. 对照发布暂存目录与服务器 bin，不只看主 dll。
3. 核对绑定重定向与实际 AssemblyVersion。
4. 从同一次 Release 发布包重新部署，不从开发机 bin 临时抓一个文件。

32 位选项不是通用修复。MySql.Data 纯托管路径在 64 位应用池运行。只有错误明确指出 32 位 native dll、COM 或 ODBC 位数不匹配时，才盘点依赖并决定启用 32 位或改用 64 位组件。更改后要回归整个应用池内所有网站；最好每个站点独立池。

### 35.17 故意改错：漏掉一个依赖

只在测试发布目录临时移走 `System.Memory.dll`，运行 `Check-Deployment.ps1`。预期脚本立即列出缺少文件，不等网站运行到特定功能才发现。恢复文件后重新检查。

不要在正在运行的生产目录做这个实验。

## ⚠ 常见问题

### 开发机能连，IIS 服务器连不上

**现象**：本机页面正常，发布后 Unable to connect 或 1045。

**原因**：IIS 到 3306 网络不通，或 MySQL 账号 Host 只允许开发机 IP。

**处理步骤**：在 IIS 服务器 Test-NetConnection；用 mysql 客户端测试账号；查 USER/CURRENT_USER；由 DBA 创建匹配 IIS IP 的最小权限账号。

**怎样算处理好**：网络为 True，CURRENT_USER 匹配生产账号，网站连接成功。

**怎样预防**：部署清单同时记录网络来源 IP 和 MySQL Host，不复用开发账号。

### 发布后找不到 MySql.Data 或依赖

**现象**：页面报 Could not load file or assembly，本机无错。

**原因**：发布包漏 bin 文件、只复制主 dll，或服务器残留混合版本。

**处理步骤**：对照 14 文件清单；读 AssemblyVersion；恢复完整同批 Release 包；核对重定向；不要依赖 GAC。

**怎样算处理好**：干净站点只靠发布包可启动并覆盖所用功能。

**怎样预防**：发布前自动检查 bin，部署整体版本，不在服务器手改 dll。

### HTTP 500.19

**现象**：站点启动前显示配置错误，应用日志没有记录。

**原因**：XML、权限、重复配置、锁定节、configSource 或缺模块。

**处理步骤**：记录错误码和 Config Source；按 35.14 对应原因；检查 IIS 组件和事件日志；修复后回收应用池。

**怎样算处理好**：IIS 能加载 Web.config，Default.aspx 进入 ASP.NET。

**怎样预防**：在同版本测试 IIS 验证发布包和生产配置模板。

### 开启 32 位仍然无效

**现象**：遇到加载错误后开启 32 位，错误不变或其他页面又失败。

**原因**：原问题是缺托管 dll / 版本冲突，不是 native 位数；或池内另一个应用只支持 64 位。

**处理步骤**：恢复原设置；从异常中识别具体程序集；检查它是否原生及目标架构；给不同位数应用拆池。

**怎样算处理好**：位数设置由明确依赖证据决定，所有页面回归通过。

**怎样预防**：MySql.Data 部署先保持 64 位默认，不把 32 位当万能开关。

## 🎯 动手练习

**练习 1**：对测试发布目录运行检查脚本，再临时移走一个依赖。

验收标准：完整包显示 14 个齐全；移走后准确列出文件名；恢复后再次通过；没有输出连接字符串。

**练习 2**：从测试 IIS 服务器完成网络与账号验收。

验收标准：Test-NetConnection=True；CURRENT_USER 显示匹配 IIS IP 的生产账号；zhangsan 查询为 7 条；日志 URL 不可下载。

## 📌 一句话总结

发布成功取决于完整包、正确 IIS、服务器网络和匹配 IIS IP 的 MySQL 账号。

## 和 SqlClient 的对照

| 项 | SQL Server（SqlClient） | MySQL（MySql.Data） | 要注意什么 |
|---|---|---|---|
| 客户端依赖 | 框架 SqlClient 常已在系统 | MySql.Data + 13 个包 dll | 发布 bin 要完整 |
| 网络测试 | Test-NetConnection SQL端口 | Test-NetConnection 3306 | 都在 IIS 服务器测 |
| 登录来源 | SQL/Windows 登录规则 | `'user'@'host'` | Host 要匹配 IIS IP |
| 应用池 | CLR v4.0 集成 | 相同 | 驱动不要求 32 位 |
| 私密配置 | configSource / 加密 | 相同 | 不进 Git，限制 ACL |

## 下一章

下一章比较 C# 直连 MySQL 与 SQL Server 链接服务器，决定一个页面同时使用两边数据时走哪条路。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

在暂存目录运行 `Check-Deployment.ps1`，完整包应输出“14 个文件齐全”。把 `System.Memory.dll` 移到暂存目录之外，脚本应输出 `bin 缺少: System.Memory.dll`。恢复文件再运行。整个过程只操作暂存包，不操作生产站点。

**练习 2**

先在 IIS 服务器确认：

```powershell
Test-NetConnection 192.168.1.60 -Port 3306
```

再用生产账号查询 `SELECT USER(), CURRENT_USER(), DATABASE()`。CURRENT_USER 应是 `invoice_web@192.168.1.23`（按真实 IP 调整）。发布后以 zhangsan 登录，第 32 章初始数据总数为 7。最后请求 App_Data 日志 URL，响应不能包含日志正文。
