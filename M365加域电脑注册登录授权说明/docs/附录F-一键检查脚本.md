# 附录F　一键检查脚本

## 这个附录有什么用

正文的检查步骤比较多。这个附录提供一个小程序，双击运行，一般 15–30 秒就能告诉你：这台电脑**能不能安装 Microsoft 365 企业应用版（Office）**；不能装或者装了会有问题时，列出**原因和解决办法**，并注明对应说明文档的哪一章。

程序只读取信息，**不修改电脑上的任何设置**，也不需要管理员权限。

## F.1 它检查什么

| 序号 | 检查项 | 不通过会怎样 | 对应章节 |
|---|---|---|---|
| 1 | Windows 版本和位数 | 系统太旧不能装；32 位系统不能装 64 位 Office | 第 9 章 |
| 2 | C 盘可用空间（至少 4 GB） | 空间不够装不上 | 第 9 章 |
| 3 | 当前账号是不是本机管理员 | 不是管理员自己装不了，要 IT 安装或推送 | 第 16 章 |
| 4 | 已安装的 Office：消费者版（家庭版、个人版等）、2019/2021/2024 批量版、MSI 版 Office、Visio、Project（2007–2016）、商店版、32/64 位冲突 | 有冲突装不上；消费者版用工作账号激活不了 | 第 9、15 章 |
| 5 | 用域账号还是本机账户登录 Windows | 本机账户下 Office 不能自动激活；公司有条件访问时手动登录也会被拒 | 第 22 章 |
| 6 | `dsregcmd /status`：混合加入、双重状态、租户、PRT | 能装，但不能自动登录和激活 | 第 11、13、14、19 章 |
| 7 | 网络：Office 下载和激活地址、世纪互联版登录和门户、设备注册 | 下载或激活失败（离线安装时见 F.8 节） | 第 4、23 章 |
| 8 | 许可证（可选，要加参数） | 装上也激活不了 | 第 9、15 章 |

结论有下面几种：

| 结论 | 含义 |
|---|---|
| **可以安装** | 所有项都通过 |
| **条件都满足，但你不是本机管理员：请 IT 安装或推送 Office** | 只有「管理员权限」一项需要注意 |
| **可以安装，但有 N 项需要注意** | 能装上，但有些问题会让 Office 不能自动登录或激活，建议先处理 |
| **暂时不能安装** | 有项目不通过，按列出的办法处理后再检查 |

许可证默认**不自动检查**（要登录你的账号才能查）。所以程序检查完以后，会**自动用 Edge 打开门户** `https://portal.partner.microsoftonline.cn`，让你顺手确认许可证（F.3 第 3 步）。也可以用 F.4 节的方法让程序自动查许可证。

## F.2 下载

**由 IT 审核后统一分发，员工不要自己从网上下载、自己解除锁定。** 分两步：

### 第 1 步：IT 下载、审核、放到共享盘（谁来做：IT 管理员）

1. IT 在自己的电脑上下载 zip（地址见下面），解除锁定后解压。
2. 用记事本打开 `Check-M365Install.ps1` 通读，确认只有读取和检查操作（脚本是只读的，不修改系统设置）。先在一台测试电脑上运行一次（F.7 节）。
3. 公司用组策略把 PowerShell 执行策略设成了 `AllSigned` 时，未签名的脚本一律不能运行，解除锁定也没用。这时 IT 要用公司的代码签名证书给 `Check-M365Install.ps1` 签名（`Set-AuthenticodeSignature`），签名后员工电脑要信任这张证书。
4. 把「M365安装检查」文件夹复制到公司共享盘，例如 `\\FS01\工具\M365安装检查`。从公司内网共享复制的文件一般不带「来自网上」的标记，员工不需要解除锁定。

下载地址（本说明的存放位置，国内访问可能不稳定，正式发布后可能变化）：

1. 打开下面的链接，浏览器会下载 `M365安装检查.zip`：
   https://github.com/zerioo1970/summary/raw/docs/m365-hybrid-join-guide/M365%E5%8A%A0%E5%9F%9F%E7%94%B5%E8%84%91%E6%B3%A8%E5%86%8C%E7%99%BB%E5%BD%95%E6%8E%88%E6%9D%83%E8%AF%B4%E6%98%8E/code/M365%E5%AE%89%E8%A3%85%E6%A3%80%E6%9F%A5.zip
2. 右键下载好的 zip →「属性」→ 如果底部有「解除锁定」，勾选后点「确定」。要在解压**之前**做。
3. 右键 zip →「全部解压缩」。不要在压缩包里直接双击运行。

**看到什么算做对**：脚本已经审核、测试过，共享盘上有「M365安装检查」文件夹。

### 第 2 步：员工从共享盘复制（谁来做：员工）

1. 打开文件资源管理器，地址栏输入 IT 通知的共享路径（例如 `\\FS01\工具\M365安装检查`），按回车。
2. 把整个「M365安装检查」文件夹复制到桌面。

**看到什么算做对**：桌面上有「M365安装检查」文件夹，里面有两个文件：`Check-M365Install.ps1`（程序本身）和 `双击运行检查.cmd`（启动用）。

## F.3 运行

### 第 1 步：双击「双击运行检查.cmd」（谁来做：员工）

1. 先确认是用**域账号**登录的 Windows（第 22 章），程序会检查这一点。
2. 打开「M365安装检查」文件夹，双击 `双击运行检查.cmd`。**不要**右键选「以管理员身份运行」，否则 dsregcmd 看到的用户状态不准。
3. 如果弹出「Windows 已保护你的电脑」，关掉窗口找 IT，不要自己点「仍要运行」，也不要自己解除锁定。

**看到什么算做对**：出现一个黑色窗口，显示「正在检查，一般 15–30 秒……」，下面逐行显示进度：

```text
  [1/8] 检查 Windows 版本……
  ……
  [7/8] 检查网络：依次连接 9 个地址……
      正在连接 1/9：officecdn.microsoft.com，用于下载 Office 安装文件…… 通（0.3 秒）
      正在连接 2/9：officeclient.microsoft.com，用于Office 配置和激活…… 连不上（10.0 秒）
  [8/8] 许可证（默认不自动查）……
  检查完成。
```

进度在动就说明程序在正常运行。网络这一步最慢：每个地址连不上时要等约 10 秒，后面会显示「连不上」，最长约 1 分半。进度停在某个地址不动、超过 1 分钟时，关掉窗口找 IT。

### 第 2 步：看结果（谁来做：员工）

窗口里每一项前面有标记：

| 标记 | 颜色 | 含义 |
|---|---|---|
| `[√]` | 绿 | 通过 |
| `[!]` | 黄 | 需要注意：能装，但可能不能自动登录或激活；或者需要 IT 来装 |
| `[×]` | 红 | 不通过：要先处理 |
| `[-]` | 灰 | 跳过：没有检查（例如许可证） |

下面是一次运行的示例结果（这台电脑有双重状态）：

![一键检查脚本的运行结果](images/apxF-01-运行结果.png)

*示意图，与真实界面可能有细节差异*

**看到什么算做对**：「结论」一行显示出来，下面是「最后一步：在门户里确认」的提示，窗口提示「请按任意键继续」。

### 第 3 步：在自动打开的门户里确认两件事（谁来做：员工）

程序最后会用 Edge 打开 `https://portal.partner.microsoftonline.cn`（没有 Edge 时用默认浏览器）。程序只负责打开网页，看不到网页上的内容，下面两件事要你自己看：

| 看什么 | 正常 | 不正常时 |
|---|---|---|
| 打开时有没有要求输入密码 | 不要求，直接进入门户，右上角是你本人：网页自动登录正常（PRT 能用） | 先用工作账号和域密码登录（弹出手机验证就按提示完成），再看报告里「登录凭据 PRT」一项（第 13 章） |
| 头像 →「查看帐户」→「订阅」 | 有「Microsoft 365 企业应用版」：许可证没问题 | 找 IT 分配（第 15 章） |

窗口里的检查都通过，再加上这两件事都正常，就满足了全部 6 个条件（第 2 章 2.1 节）：可以安装 Office，装好后会自动登录、自动激活。

不想自动打开 Edge 时，运行时加 `-NoBrowser`（F.4 节）。

### 第 4 步：按「原因和解决办法」处理（谁来做：员工 / IT）

1. 结果下面的「原因和解决办法」列出了每个没通过的项：原因、办法，以及「详见说明文档第 N 章」。
2. 能自己做的按办法做（例如断开多余的工作帐户、改用域账号登录、注销重新登录）。
3. 需要 IT 的，把报告发给 IT（见第 5 步）。
4. 处理完再双击运行一次，直到结论是「可以安装」（或「请 IT 安装或推送 Office」）。

### 第 5 步：把报告发给 IT（谁来做：员工）

程序会把报告保存为 `C:\Users\你的用户名\M365安装检查报告.txt`（窗口最后一行会显示完整路径），里面有全部检查结果和 dsregcmd 的原始输出。需要 IT 帮忙时，把这个文件发给 IT。

文件里有电脑名、账号、设备 ID、租户 ID，只发给公司 IT，不要发到外部群里。

![检查报告](images/apxF-02-检查报告.png)

*示意图，与真实界面可能有细节差异*

## F.4 可选参数

在「M365安装检查」文件夹的空白处右键 →「在终端中打开」（或按住 Shift 右键 →「在此处打开 PowerShell 窗口」），然后运行（代码块里没有提示符，可以直接复制）：

```powershell
powershell -ExecutionPolicy Bypass -File .\Check-M365Install.ps1 -CheckLicense -ClientId <应用ID> -TenantId <租户ID>
```

| 参数 | 作用 |
|---|---|
| `-CheckLicense -ClientId <应用ID> -TenantId <租户ID>` | 自动查询自己账号的许可证：弹出世纪互联版登录窗口，查「Microsoft 365 企业应用版」是否已分配并启用。世纪互联版不能用微软全球注册的 Graph PowerShell 应用，`<应用ID>`、`<租户ID>` 要向 IT 要（IT 按附录 D 的 D.1 节注册的「M365 安装检查（员工）」应用，只有 `User.Read` 委托权限，已授予管理员同意，并添加了 WAM 重定向 URI）。登录窗口报错或卡住时，请 IT 先确认这条重定向 URI 已添加。电脑上还要有 `Microsoft.Graph.Authentication` 模块 |
| `-Bitness x86` | 准备装 32 位 Office 时用（默认按 64 位检查） |
| `-NoNetwork` | 跳过网络检查 |
| `-OfflineInstall` | 准备用 Office 部署工具离线安装时用（F.8 节、第 23 章） |
| `-NoBrowser` | 检查完以后不自动打开门户。用 `-DsregFile` 只分析文件时，本来就不会打开 |
| `-DsregFile 路径` | IT 用：只分析员工发来的 `dsreg.txt`，不检查 IT 自己电脑的 Windows、磁盘、已装 Office、网络（报告抬头会注明）。这种方式判断不了员工是不是用本机账户登录的，给出 `dsregcmd /leave` 建议前要先确认（第 22 章） |
| `-ReportPath 路径` | 报告保存到指定位置 |

双击运行时也可以带参数：在同一文件夹里打开命令提示符，运行 `双击运行检查.cmd -NoNetwork` 之类。

安装 Graph 模块（只在需要自动查许可证的电脑上装）：

- IT 一次给电脑上所有用户装：用管理员 PowerShell 运行下面的命令。

```powershell
Install-Module Microsoft.Graph.Authentication -Scope AllUsers
```

- 员工只给自己装：在自己的 PowerShell 里把 `-Scope AllUsers` 换成 `-Scope CurrentUser`。

第一次运行 `Install-Module` 会提示安装 NuGet 提供程序，并且要能访问 PowerShell 库（PowerShell Gallery）。公司网络不允许时，许可证就按第 9 章 9.4 节在门户里手动看。

## F.5 判断规则

| 检查项 | 通过 | 警告（能装） | 不通过（先处理） |
|---|---|---|---|
| Windows | Windows 11 24H2 及以后（版本号 26100 以上） | 较早的 Windows 11；Windows 10 22H2（19045，已结束常规支持） | 更旧的版本；32 位系统装 64 位 |
| C 盘 | ≥ 4 GB | | < 4 GB |
| 管理员 | 当前账号在本机管理员组 | 不在（要 IT 安装或推送） | |
| 已装 Office | 没装；或已装企业应用版（`O365ProPlusRetail` 等）且位数一致 | 只有 Visio、Project、语言包；装的是商业应用版（`O365BusinessRetail`） | 消费者版和零售永久版（`O365HomePremRetail`、`Home2024Retail`、`HomeStudent*Retail`、`Personal*Retail`、单个应用的 `*Retail` 等）；批量版（`ProPlus2021Volume` 等，Visio、Project 除外）；MSI 版；商店版；已装的位数和要装的不同 |
| 登录账户 | 域账号 | | 本机账户 |
| 混合加入 | `AzureAdJoined`、`DomainJoined` 都是 YES；或只有 `AzureAdJoined : YES`（Entra 加入） | 只有 `DomainJoined : YES`；都不是 YES | |
| 双重状态 | `WorkplaceJoined : NO` | `WorkplaceJoined : YES`（本机账户下不建议 `dsregcmd /leave`，按第 22 章处理） | |
| 租户 | `AuthCodeUrl` 的域名是 `login.partner.microsoftonline.cn` | 无法判断时 | 域名是国际版 `login.microsoftonline.com` |
| PRT | `AzureAdPrt : YES` | `AzureAdPrt : NO`（按诊断信息给办法） | |
| 网络 | 目标服务器有回应（任何 HTTP 状态码都算通） | 证书校验失败（多为代理 SSL 检查）；经过代理返回 403；非必需地址（Office 客户端服务、证书吊销列表、设备注册）不通 | Office 下载、激活、登录、门户地址连不上（加 `-OfflineInstall` 时下载和门户只给警告，见 F.8 节）；任何地址代理返回 407（要求身份验证） |
| 许可证（加参数时） | 企业应用版状态 Success | 状态 Pending…（正在开通） | 没有分配，或企业应用版被关闭 |

网络检查走系统的代理设置（「Internet 选项」里的代理）。经过代理时，407、403 这类回应来自代理本身，程序按上表单独判断；代理环境下的结果仍建议在公司网络里实测确认。

## F.6 常见问题

| 现象 | 原因 | 办法 |
|---|---|---|
| 窗口里出现红字「……因为在此系统上禁止运行脚本」 | 公司用组策略禁止运行 PowerShell 脚本，命令行里的 `-ExecutionPolicy Bypass` 不起作用 | 请 IT 运行，或请 IT 放行这个脚本 |
| 窗口里出现红字「……未进行数字签名」 | 公司用组策略设置了执行策略（这时启动文件里的 `-ExecutionPolicy Bypass` 不起作用）：`RemoteSigned` 时，是文件带着「来自网上」的标记；`AllSigned` 时，是脚本没有可信的数字签名 | 找 IT：`RemoteSigned` 时 IT 解除锁定后重新放到共享盘；`AllSigned` 时只能由 IT 用代码签名证书签名（F.2 第 1 步），解除锁定解决不了 |
| 窗口提示「公司策略限制了 PowerShell（受限语言模式）」 | 公司用 AppLocker、WDAC 限制了 PowerShell | 请 IT 运行 |
| 提示找不到 `Check-M365Install.ps1` | 在压缩包里直接双击了 `.cmd`，没有解压 | 按 F.2 第 3 步先解压，再到解压出来的文件夹里双击 |
| 窗口里中文是乱码 | 文件被重新保存成了其他编码 | 重新下载 zip 解压，不要用记事本另存脚本 |
| 「管理员权限」显示需要注意，但我能装软件 | 公司用其他方式提权（例如提权工具） | 以公司规定的安装方式为准 |
| 许可证一项显示「跳过」 | 默认不登录账号查许可证 | 按提示在门户里看，或按 F.4 节加参数 |
| 结论是「可以安装」，装上后仍提示激活 | 许可证没有自动检查，或账号没有企业应用版 | 第 15 章 |

## F.7 验证情况

- 编写和测试环境：PowerShell 7.7.1（Linux）。用 `-DsregFile` 输入多种 dsregcmd 输出（正常、双重状态 + PRT 失败、国际版租户、非加域电脑只添加了工作帐户、UTF-16 编码文件），验证了判断和报告；网络检查实际连接了 9 个地址。`-OfflineInstall` 用改成不存在域名的地址模拟连不上，验证过判定级别、原因和结论文字。1.6 版新加的「检查完自动打开门户」，在沙箱里用模拟的 Start-Process 验证过：找不到 Edge 时改用默认浏览器，加 `-NoBrowser` 或 `-DsregFile` 时不打开；真实 Windows 上 Edge 能否正常弹出，要实际运行确认。
- 用 PSScriptAnalyzer 按 Windows PowerShell 5.1（Windows 10/11 自带的版本）检查了语法、命令和 .NET 类型的兼容性，没有问题。
- **没有在真实的 Windows 电脑上运行过**：Windows 版本、管理员组、已装 Office（注册表、商店版）、本机账户判断、`dsregcmd`、`-CheckLicense` 登录这几部分，要在你们的电脑上实际跑一次确认。网络结果也要在公司网络（含代理）里实测。正式发给员工之前，IT 至少在下面几种电脑上各跑一次，核对结论和实际是否一致：

| 测试电脑 | 要确认什么 |
|---|---|
| 正常的混合加入电脑 | 不误报，结论是「可以安装」 |
| 有双重状态的电脑（`WorkplaceJoined : YES`） | 能指出双重状态 |
| 用本机账户登录的电脑 | 「登录 Windows 的账户」一项判断正确 |
| 预装家庭版 Office 的新电脑 | 能识别出消费者版 |
| 装有 MSI 版 Office 2016、Visio 或 Project 的旧电脑 | 能识别 MSI 版，提示里说明卸载影响 |
| 没有企业应用版许可证的测试账号 | 加 `-CheckLicense` 时判为不通过 |
| 公司代理网络（含要求身份验证的代理） | 网络各项结果和浏览器实际情况一致 |

## F.8 离线安装前的检查

用 Office 部署工具离线安装（第 23 章）时，加 `-OfflineInstall` 参数运行。要在**准备安装的那台员工电脑上**、由员工本人在自己登录的会话里运行，不要用管理员窗口（否则 dsregcmd 一项不准，F.3 节）。在「M365安装检查」文件夹空白处右键「在终端中打开」，运行下面的命令，或者运行 `.\双击运行检查.cmd -OfflineInstall`：

```powershell
powershell -ExecutionPolicy Bypass -File .\Check-M365Install.ps1 -OfflineInstall
```

| 检查项 | 加了 `-OfflineInstall` 后 |
|---|---|
| `officecdn.microsoft.com`（下载安装文件）、`portal.partner.microsoftonline.cn`（门户） | 连不上只给**警告**：离线安装不需要它们。officecdn 连不上时，装好后 Office 收不到更新，除非 IT 按第 23 章 23.6 节第 3 步配置从共享盘更新；门户连不上时，员工在门户里查看订阅、注销设备会受影响。代理返回 407 时仍判**不通过**（F.5 节） |
| `login.partner.microsoftonline.cn`（登录）、`officeclient.microsoft.com`、`activation.sls.microsoft.com`（激活） | 和平时一样，连不上就**不通过**：装好后第一次激活必须能连上 |
| 已安装的 Office、本机账户、dsregcmd、管理员权限等其他项目 | 和平时一样 |

脚本**不检查** Intune 是否同步、Intune 推送的 Office 是否装好，这两件事按第 23 章 23.2、23.3 节在「设置」和 Intune 管理中心里看。报告抬头的「准备安装」一行会写「（离线安装）」。

## 参考资料

- [使用 dsregcmd 命令对设备进行故障排除](https://docs.azure.cn/zh-cn/entra/identity/devices/troubleshoot-device-dsregcmd)（2026-12 查阅）
- [URLs and IP address ranges for Microsoft 365 operated by 21Vianet](https://learn.microsoft.com/en-us/microsoft-365/networking/urls-and-ip-address-ranges-21vianet)（2026-12 查阅）
- [Microsoft 365 应用版中的许可和激活概述](https://learn.microsoft.com/zh-cn/microsoft-365-apps/licensing-activation/overview-licensing-activation-microsoft-365-apps)（2026-12 查阅）
- [Office 部署工具支持的即点即用产品 ID](https://learn.microsoft.com/zh-cn/troubleshoot/microsoft-365-apps/office-suite-issues/product-ids-supported-office-deployment-click-to-run)（2026-12 查阅）
- [Use Microsoft Graph PowerShell authentication commands](https://learn.microsoft.com/zh-cn/powershell/microsoftgraph/authentication-commands)（2026-12 查阅）
