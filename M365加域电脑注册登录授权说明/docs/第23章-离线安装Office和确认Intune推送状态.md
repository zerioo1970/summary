# 第23章　离线安装 Office 和确认 Intune 推送状态

> 所属部分：第四部分　补充操作 ｜ 预计阅读：30 分钟 ｜ 适合：员工、IT 管理员

## 这一章解决什么问题

有两种常见需求，这一章分别讲清楚：

- 域账号登录以后，怎样确认电脑已经和 Intune 同步完成，Intune 推送的 Office 装好了没有。
- 电脑所在的网络下载慢、不能直接从微软下载安装包时，怎样先把安装文件下载好，再在电脑上**离线安装** Microsoft 365 企业应用版，装好后怎样确认激活。

读完你会知道：这两件事是独立的，「Intune 已同步」不代表「可以离线安装」；离线安装只是安装过程不用联网，**激活仍然要联网**。

## 开始之前

- 先读第 9 章（许可证、安装前 5 项检查）和第 10 章（Intune 注册）。
- 用**域账号**登录 Windows（第 22 章），`dsregcmd /status` 里 `AzureAdJoined : YES`、`AzureAdPrt : YES`。
- 离线安装由 IT 操作，需要本机管理员权限。还需要一台能上网的电脑（能打开微软下载中心和 `officecdn.microsoft.com`），用来下载部署工具和安装文件；以及一个共享文件夹，或者一个容量足够的 U 盘（单语言 64 位约几 GB，以实际下载大小为准）。
- 用共享文件夹时，IT 先在文件服务器 FS01 上建两个共享：`\\FS01\Office365`（放安装文件）和 `\\FS01\ODT`（放 `setup.exe` 和配置文件）。权限：IT 管理员组可写（下载时要往里写文件）；`Domain Users` 和 `Domain Computers` 只读。用 Intune 等方式以系统账户（SYSTEM）安装时，访问共享盘的是电脑本身的计算机账户，所以要给 `Domain Computers` 读权限。
- 在员工电脑上提权运行安装时，要用 IT 的**域账号**（这个域账号要是这台电脑的本机管理员），不要用本机管理员账户（例如 `ZHANGSAN-PC\admin`）：本机账户访问不了域里的共享盘。
- 公司没有用 Intune 时，跳过 23.2、23.3 节。
- 手上已经有离线安装包、只想照着做：直接用 23.7 节的一页清单（可以打印）。

## 23.1 先分清三件事

```mermaid
graph TB
  A["Intune 已同步<br/>电脑领到了公司的策略和应用"]
  B["Office 已安装<br/>可以在线装，也可以离线装"]
  C["Office 已激活<br/>要能联网连上登录和激活地址"]
  A -.->|推送 Office 时才相关| B
  B -->|装好后第一次打开| C
```

| 事情 | 需要什么 | 不需要什么 |
|---|---|---|
| Intune 同步 | 电脑已注册 Intune，能连上 `*.manage.microsoftonline.cn` | 和 Office 能不能离线装无关 |
| 离线安装 Office | 事先下载好的安装文件、本机管理员权限、本机条件满足（第 9 章 9.3 节第 ④ 项） | 安装过程不连 Office 下载服务器，也不需要 Intune |
| 激活 Office | 账号有「Microsoft 365 企业应用版」许可证；电脑能连上世纪互联版登录地址和激活地址；之后至少每 30 天联网一次 | 不需要 Intune |

微软官方说明：Microsoft 365 企业应用版要靠联网激活，**完全不能上网的电脑用不了**。这类电脑见第 20 章常见问题。

![三件事的关系](images/ch23-01-三件事.png)

*原理示意图*

## 23.2 确认 Intune 已同步完成

### 第 1 步：员工在「设置」里确认（谁来做：员工）

1. 「开始」→「设置」→「帐户」→「访问工作或学校帐户」。
2. 点开「已连接到 SAMPLE AD 域」那一项 →「信息」。
3. 点「同步」，等它转完。

**看到什么算做对**：页面显示「由 示例科技 管理」，「上次尝试同步时间」是刚才的时间，状态是成功（文字以实际显示为准，见第 10 章 10.4 节的图）。没有「信息」按钮，说明电脑还没注册 Intune，按第 10 章常见问题处理。

### 第 2 步：IT 在 Intune 管理中心确认（谁来做：IT 管理员）

1. 打开 `https://intune.microsoftonline.cn`，进入「设备」→「所有设备」，搜索 `ZHANGSAN-PC`。
2. 点开这台设备，看「概述」。

![Intune 管理中心里的设备概述](images/ch23-02-Intune设备概述.png)

*示意图，与真实界面可能有细节差异*

**看到什么算做对**：

| 项目 | 应该是 |
|---|---|
| 「上次签入时间」 | 刚才员工点「同步」的时间附近 |
| 「主要用户」 | 张三 |
| 「合规性」 | 「合规」（公司配置了合规策略时） |
| 「Microsoft Entra ID 中的联接类型」 | 已加入 Microsoft Entra 混合（不是「已注册」，否则见第 11 章） |

菜单名和字段名以 Intune 管理中心实际显示为准。概述里找不到联接类型时，到 Entra 管理中心 →「Entra ID」→「设备」→「所有设备」搜索 `ZHANGSAN-PC`，看「联接类型」列是「已加入 Microsoft Entra 混合」，并且只有一行。

## 23.3 确认 Intune 推送的 Office 装好了没有

公司用 Intune 推送 Office 时，按下面的方法确认。具体用哪种应用类型（Microsoft 365 应用、或把 Office 部署工具打包成 Win32 应用），以 IT 的部署方式为准；世纪互联版 Intune 支持哪些应用类型，以 Intune 管理中心实际能选的为准。

Win32 应用是 Intune 推送普通 Windows 安装程序的方式：IT 把 `setup.exe` 和配置文件打包上传，电脑上的 Intune 管理扩展下载后以系统账户运行。这种方式要放行 `imeswdsc-afd-pri/sec/hotfix.manage.microsoft.com` 这几个 `.com` 地址（附录 B），否则推送会一直失败。

### 第 1 步：员工看开始菜单和 Word（谁来做：员工）

1. 开始菜单里搜索 Word，能找到并打开。
2. Word →「文件」→「帐户」。

**看到什么算做对**：「产品信息」显示「订阅产品」「Microsoft 365 企业应用版」「属于: zhangsan@sample.com.cn」（第 9 章 9.7 节）。

还没出现时，打开公司门户（如果 IT 部署了），在「已安装的应用」或「应用」里看 Office 的状态；显示「正在安装」就等它完成。

### 第 2 步：IT 看应用安装状态（谁来做：IT 管理员）

1. Intune 管理中心 →「应用」→「Windows」→ 点开部署 Office 的那个应用。
2. 看「设备安装状态」或「用户安装状态」，搜索 `ZHANGSAN-PC`。

**看到什么算做对**：状态是「已安装」。显示「失败」时，点开看错误码；显示「挂起」时，请员工再点一次第 23.2 节的「同步」。

用 Win32 应用方式推送时，员工电脑上的详细日志在 `C:\ProgramData\Microsoft\IntuneManagementExtension\Logs\IntuneManagementExtension.log`，IT 排查时可以看。

## 23.4 离线安装：用 Office 部署工具下载安装文件

离线安装用微软的 **Office 部署工具**（Office Deployment Tool，ODT）。它是一个命令行工具：`setup.exe` 加一个 XML 配置文件。配置文件名可以自己起，本章用 `download.xml`（下载用）和 `install.xml`（安装用）两个。分两步：先在能上网的电脑上**下载**（download 模式），再在目标电脑上**安装**（configure 模式）。

![离线安装的两个步骤](images/ch23-03-离线安装两步.png)

*原理示意图*

### 第 1 步：下载 Office 部署工具（谁来做：IT 管理员）

1. 从微软下载中心下载 Office 部署工具（下载地址见本章参考资料《Overview of the Office Deployment Tool》里的链接）。
2. 运行下载的文件，解压到一个文件夹，例如 `D:\ODT`。

**看到什么算做对**：`D:\ODT` 里有 `setup.exe` 和几个示例配置文件（示例文件不用管）。

### 第 2 步：写下载用的配置文件（谁来做：IT 管理员）

在 `D:\ODT` 里新建配置文件 `download.xml`，内容如下（64 位、简体中文，安装文件下载到共享盘 `\\FS01\Office365`）。

用记事本新建：粘贴下面的内容，点「文件」→「另存为」，「保存类型」选「所有文件 (\*.\*)」，文件名写 `download.xml`，编码选 UTF-8。Windows 默认隐藏扩展名，右键「新建 → 文本文档」再改名，文件实际会变成 `download.xml.txt`，运行时报找不到配置文件。保存后在文件资源管理器「查看」→「显示」里勾选「文件扩展名」，确认没有多出 `.txt`。

```xml
<Configuration>
  <Add SourcePath="\\FS01\Office365" OfficeClientEdition="64" Channel="MonthlyEnterprise">
    <Product ID="O365ProPlusRetail">
      <Language ID="zh-cn" />
    </Product>
  </Add>
</Configuration>
```

| 项目 | 含义 |
|---|---|
| `SourcePath` | 安装文件下载到哪里。可以是共享盘，也可以是本地文件夹（例如 `D:\Office365`），以后拷到 U 盘带走 |
| `OfficeClientEdition` | `64` 或 `32`，要和公司规定的位数一致（第 9 章常见问题） |
| `Channel` | 更新通道（Channel），决定 Office 多久收到一次新功能。`Current`（当前通道）新功能做好就推送，每月至少一次，没有固定日期；`MonthlyEnterprise`（每月企业通道）每月第二个星期二推送一次，日期可预期，企业常用。不写时默认是 `Current`。下载的是哪个通道的文件，安装就只能装这个通道，所以两个配置文件里要写同一个值 |
| `O365ProPlusRetail` | Microsoft 365 企业应用版的产品 ID，E3 用这个 |
| `zh-cn` | 简体中文 |

世纪互联版不需要在配置文件里做特别设置：安装文件来自微软的 Office 内容分发网络 `officecdn.microsoft.com`，它在世纪互联版的官方地址清单里（附录 B）；装好后登录和激活走的是世纪互联版的地址。

也可以用微软的 Office 自定义工具（Office Customization Tool，`config.office.com`）在网页上生成配置文件。它是全球服务，世纪互联版租户能不能登录使用以实际为准；用不了时，像上面这样手写即可。

### 第 3 步：在能上网的电脑上下载（谁来做：IT 管理员）

用管理员命令提示符运行：

```text
C:\Windows\system32> cd /d D:\ODT
D:\ODT> setup.exe /download download.xml
```

下载量有几 GB，视网络要几分钟到几十分钟，窗口里没有进度显示，运行结束后回到提示符。

**看到什么算做对**：命令运行结束、回到提示符，没有报错窗口；`\\FS01\Office365\Office\Data\` 下有 `v64.cab`、`v64_16.0.xxxxx.xxxxx.cab` 这类文件和一个版本号命名的文件夹（例如 `16.0.xxxxx.xxxxx`；32 位是 `v32`。具体文件名以实际下载结果为准）。不确定是否下全时，再运行一次同样的命令：文件已齐全时只补缺的文件，很快就结束。

出问题时看日志：在运行下载的这个命令提示符窗口里输入 `explorer %temp%`，打开当前账号的临时文件夹，按修改时间排序，打开最新的以电脑名开头的 `.log` 文件，搜索 `error`。

## 23.5 离线安装：在员工电脑上安装

### 第 1 步：确认安装前条件（谁来做：员工 / IT 管理员）

1. 按第 9 章 9.3 节确认：账号有许可证（①）、本机条件满足（④）、用域账号登录并且 PRT 正常（⑤）。
2. 可以运行一键检查脚本，加 `-OfflineInstall` 参数（附录 F 的 F.8 节）：这时 Office 下载地址和门户连不上只给警告，**登录地址和激活地址**仍然必须能连上，否则装好也激活不了。

运行脚本时要注意账号和窗口：在员工自己登录的会话里运行，**不要**用管理员命令提示符（以管理员身份运行时，dsregcmd 看到的用户状态不准）。打开解压好的「M365安装检查」文件夹，在空白处右键「在终端中打开」，运行：

```powershell
.\双击运行检查.cmd -OfflineInstall
```

**看到什么算做对**：许可证、本机条件、账号状态都通过；`login.partner.microsoftonline.cn`、`officeclient.microsoft.com`、`activation.sls.microsoft.com` 能连上。

### 第 2 步：写安装用的配置文件（谁来做：IT 管理员）

在下载电脑的 `D:\ODT` 里新建 `install.xml`（新建和保存方法同 23.4 节第 2 步，写好后按下一步复制到共享盘）：

```xml
<Configuration>
  <Add SourcePath="\\FS01\Office365" OfficeClientEdition="64" Channel="MonthlyEnterprise">
    <Product ID="O365ProPlusRetail">
      <Language ID="zh-cn" />
    </Product>
  </Add>
  <Display Level="Full" AcceptEULA="TRUE" />
</Configuration>
```

| 项目 | 含义 |
|---|---|
| `SourcePath` | 指向 23.4 节第 3 步下载好的文件夹（`Office` 文件夹的上一级），**位数和通道要和下载时一致** |
| `Display Level="Full"` | 显示安装界面；改成 `None` 就是静默安装 |
| `AcceptEULA="TRUE"` | 自动接受许可条款 |

上面的配置文件**没有**写 `<RemoveMSI />`，不会自动卸载任何软件。电脑上有旧的 MSI 版 Office 时，按下面的顺序决定：

1. 先在员工电脑上「设置」→「应用」→「安装的应用」里，列出所有 Office、Visio、Project 和它们的版本，问清员工哪些还要用。也可以运行一键检查脚本（附录 F），看「已安装的 Office」一项。
2. 确认可以全部卸载时，在 `</Add>` 后面加一行 `<RemoveMSI />`。它会在安装前卸载 MSI 方式安装的 Office、Visio、Project（2007/2010/2013/2016 版），**连同它们的语言包和校对工具**。
3. 员工还要用 MSI 版 Visio 或 Project 时，不要只写 `<RemoveMSI />`，否则装完它们就没了。改写成 `<RemoveMSI><IgnoreProduct ID="VisPro" /></RemoveMSI>` 这类形式保留指定产品；哪些产品能保留、ID 怎么写、保留后能不能和企业应用版共存，以官方文档《Upgrade Office MSI versions to Microsoft 365 Apps》为准，先在测试电脑上验证。

电脑上装着消费者版（家庭版、个人版等）或 2019/2021/2024 批量版时，`RemoveMSI` 不会卸载它们，要先在「设置」→「应用」→「安装的应用」里手动卸载（第 9 章 9.3 节）。

公司要让 Office 以后从共享盘更新时，**在运行安装之前**，在 `install.xml` 的 `</Add>` 后面加一行 `<Updates Enabled="TRUE" UpdatePath="\\FS01\Office365" />`（见 23.6 节第 3 步）。

### 第 3 步：把部署工具放到共享盘（谁来做：IT 管理员）

1. 把下载电脑 `D:\ODT` 里的 `setup.exe` 和刚写好的 `install.xml` 复制到共享文件夹 `\\FS01\ODT`（共享和权限见本章「开始之前」）。
2. 在员工电脑的文件资源管理器地址栏输入 `\\FS01\ODT`，按回车。

**看到什么算做对**：能看到 `setup.exe` 和 `install.xml` 两个文件；地址栏输入 `\\FS01\Office365` 能看到 `Office` 文件夹。

员工电脑访问不了共享盘时改用 U 盘：

1. 在 U 盘上建文件夹 `E:\Office365`，把下载好的 `\\FS01\Office365` 里的 `Office` 文件夹整个复制进去，再把 `setup.exe` 也复制进去。
2. 在 `E:\Office365` 里新建 `install-usb.xml`，内容和 `install.xml` 相同，只是去掉 `SourcePath="\\FS01\Office365"` 这一项。不写 `SourcePath` 时，部署工具先在 `setup.exe` 所在的文件夹里找安装文件。

**看到什么算做对**：`E:\Office365` 里有 `Office` 文件夹、`setup.exe` 和 `install-usb.xml`。

### 第 4 步：运行安装（谁来做：IT 管理员）

在员工电脑上，用 IT 的域账号以管理员身份打开命令提示符（「开始」→ 输入 `cmd` → 右键「命令提示符」→「以管理员身份运行」，弹出的窗口里输入 IT 的域账号和密码）。安装文件在共享盘上时，`setup.exe` 和配置文件都要写完整的网络路径：

```text
C:\Windows\system32> \\FS01\ODT\setup.exe /configure \\FS01\ODT\install.xml
```

用 U 盘时，先进入 U 盘上的文件夹再运行：

```text
C:\Windows\system32> cd /d E:\Office365
E:\Office365> setup.exe /configure install-usb.xml
```

**看到什么算做对**：出现 Office 安装界面，装完后命令提示符显示 `Products configured successfully.`（官方文档写的结果），开始菜单里出现 Word、Excel、PowerPoint、Outlook。

![离线安装完成](images/ch23-04-安装完成.png)

*示意图，与真实界面可能有细节差异*

### 第 5 步：确认装的是企业应用版（谁来做：员工）

可以用命令确认（普通或管理员命令提示符都可以，图里是在安装的同一个窗口里接着运行的）：

```text
C:\Users\zhangsan> reg query HKLM\SOFTWARE\Microsoft\Office\ClickToRun\Configuration /v ProductReleaseIds
```

**看到什么算做对**：输出里 `ProductReleaseIds` 的值是 `O365ProPlusRetail`。

## 23.6 装好后第一次激活

### 第 1 步：联网后打开 Word（谁来做：员工）

1. 确认电脑联网（在公司外面时先连 VPN），能打开 `https://portal.partner.microsoftonline.cn`。
2. 打开 Word。用域账号登录 Windows 且 PRT 正常时，Word 会自动登录工作账号并激活；弹出登录框时，输入 `zhangsan@sample.com.cn` 登录。弹出「保持登录到你的所有应用」时选「否，仅登录此应用」（第 8 章 8.5 节）。

### 第 2 步：确认激活（谁来做：员工）

Word →「文件」→「帐户」。

**看到什么算做对**：「产品信息」显示「订阅产品」「Microsoft 365 企业应用版」「属于: zhangsan@sample.com.cn」；顶部没有「需要激活」之类的提示。显示需要激活时，按第 15 章处理。

### 第 3 步：以后保持联网复查和更新（谁来做：员工 / IT 管理员）

激活后，电脑至少每 30 天要联网一次，否则 Office 进入功能受限模式（第 20 章）。离线安装的 Office 默认从微软的内容分发网络 `officecdn.microsoft.com` 自动更新。

公司要让 Office 从共享盘更新时：

1. IT 在运行安装**之前**，在 `install.xml` 的 `</Add>` 后面加一行 `<Updates Enabled="TRUE" UpdatePath="\\FS01\Office365" />`。已经装好的电脑，改好 `install.xml` 后再运行一次 23.5 节第 4 步的命令才生效。
2. 以后每个月（每月企业通道是每月第二个星期二之后），IT 在下载电脑上重新运行 23.4 节第 3 步的命令，把新版本下载到同一个文件夹。
3. Office 自动更新以系统服务运行，从共享盘更新时访问共享盘的是计算机账户，`Domain Computers` 要有读权限（本章「开始之前」）。

共享盘和 `officecdn.microsoft.com` 都连不上时，Office 不会更新，会缺安全补丁。

## 23.7 离线安装一页清单（可以打印）

适用于：已经有用 Office 部署工具下载好的离线安装包，放在 U 盘 `E:\Office365`（里面有 `setup.exe` 和 `Office` 文件夹）。用共享盘时，把路径换成 `\\FS01\Office365`，配置文件按 23.5 节第 2 步写。每一项做完在 □ 里打勾，有一项不通过就先停下，按「不通过时」一列处理。

### 一、安装前检查（员工本人，在自己的账号下做）

| □ | 检查 | 怎么做 | 通过 | 不通过时 |
|---|---|---|---|---|
| □ | 1 一键检查 | 在「M365安装检查」文件夹空白处右键 →「在终端中打开」，运行 `.\双击运行检查.cmd -OfflineInstall`。**不要**以管理员身份运行 | 结论是「可以安装」或「条件满足，可以离线安装」 | 按报告里的办法处理（附录 F） |
| □ | 2 许可证 | 打开门户 `https://portal.partner.microsoftonline.cn` → 头像 →「查看帐户」→「订阅」 | 有「Microsoft 365 企业应用版」 | 找 IT 分配（第 15 章） |
| □ | 3 用域账号登录 | 普通命令提示符运行 `whoami` | 显示 `sample\zhangsan` | 改用域账号登录 Windows（第 22 章） |
| □ | 4 激活地址能连上 | 一键检查报告里的「网络」各项 | `login.partner.microsoftonline.cn`、`officeclient.microsoft.com`、`activation.sls.microsoft.com` 都通过 | 第 4 章；不通也能装，但装好激活不了 |

一键检查已经包括 Windows 版本、磁盘空间、已装的 Office 有没有冲突、`dsregcmd` 状态。报告里出现旧的 MSI 版 Visio、Project 时，先问清还要不要用，再找 IT（23.5 节第 2 步）。

### 二、准备安装包（装的人做）

| □ | 检查 | 怎么做 | 通过 |
|---|---|---|---|
| □ | 5 安装包完整 | 打开 `E:\Office365\Office\Data\` | 有一个版本号文件夹（例如 `16.0.xxxxx.xxxxx`）和 `v64.cab` 之类的文件 |
| □ | 6 位数和通道 | 问清下载时 `download.xml` 写的 `OfficeClientEdition`、`Channel` | 下面的 `install-usb.xml` 写成一样的值 |
| □ | 7 配置文件 | 在 `E:\Office365` 用记事本新建 `install-usb.xml`（内容见下），「保存类型」选「所有文件」 | 文件资源管理器勾选「文件扩展名」后，文件名不是 `.xml.txt` |
| □ | 8 管理员权限 | 右键「命令提示符」→「以管理员身份运行」，运行 `net session` | 窗口标题是「管理员: 命令提示符」，没有提示「拒绝访问」 |

`install-usb.xml` 的内容（64 位、每月企业通道；不写 `SourcePath`，部署工具会在 `setup.exe` 所在的文件夹里找安装文件）：

```xml
<Configuration>
  <Add OfficeClientEdition="64" Channel="MonthlyEnterprise">
    <Product ID="O365ProPlusRetail">
      <Language ID="zh-cn" />
    </Product>
  </Add>
  <Display Level="Full" AcceptEULA="TRUE" />
</Configuration>
```

### 三、安装（在第 8 项打开的管理员命令提示符里）

| □ | 做什么 | 命令或操作 | 看到什么算做对 |
|---|---|---|---|
| □ | 9 运行安装 | `cd /d E:\Office365`，再运行 `setup.exe /configure install-usb.xml` | 出现安装界面，装完显示 `Products configured successfully.` |
| □ | 10 确认装的是企业应用版 | `reg query HKLM\SOFTWARE\Microsoft\Office\ClickToRun\Configuration /v ProductReleaseIds` | 值是 `O365ProPlusRetail` |

第 9 项马上结束或报错：在同一个窗口运行 `explorer %temp%`，打开最新的以电脑名开头的 `.log` 文件搜索 `error`（本章常见问题）。

### 四、激活（员工本人）

| □ | 做什么 | 怎么做 | 看到什么算做对 |
|---|---|---|---|
| □ | 11 联网 | 在公司外面先连 VPN | 能打开门户 |
| □ | 12 打开 Word | 自动登录时不用操作；弹出登录框就输入 `zhangsan@sample.com.cn`；弹出「保持登录到你的所有应用」选「否，仅登录此应用」 | 不再提示登录 |
| □ | 13 确认激活 | Word →「文件」→「帐户」 | 显示「订阅产品」「Microsoft 365 企业应用版」「属于: zhangsan@sample.com.cn」，顶部没有「需要激活」 |

第 13 项不对：按第 15 章处理；手动登录报 `AADSTS53000`、`53001`、`53003` 时见第 22 章。

装好以后：电脑至少每 30 天联网一次，否则进入功能受限模式（第 20 章）；连不上 `officecdn.microsoft.com` 的电脑收不到更新，请 IT 配置从共享盘更新（23.6 节第 3 步）。

## ⚠ 常见问题

### 运行 setup.exe /configure 报错，或者一闪就结束了

**现象**：运行后马上回到提示符，没有出现安装界面；或者弹出错误。

**原因**：常见的有：没用管理员命令提示符；配置文件名实际是 `install.xml.txt`；配置文件里 `SourcePath` 写错或员工电脑访问不了共享盘（用本机管理员账户提权时访问不了域里的共享盘）；`OfficeClientEdition`、`Channel` 和下载时不一致；配置文件里有中文引号等格式错误；电脑上有冲突的 Office（位数不同、消费者版、批量版、没卸载的 MSI 版）。

**处理步骤**：

1. 确认用的是管理员命令提示符（窗口标题是「管理员: 命令提示符」，或者运行 `net session` 没有提示「拒绝访问」），并且提权时用的是 IT 的域账号。
2. 在员工电脑上打开文件资源管理器，地址栏输入 `\\FS01\Office365`，确认能打开并看到 `Office` 文件夹。在文件资源管理器里勾选「查看」→「显示」→「文件扩展名」，确认配置文件不是 `.xml.txt`。
3. 用记事本打开 `install.xml`，确认引号是英文的 `"`，位数和通道和 `download.xml` 一致。
4. 在**运行安装的那个命令提示符窗口**里输入 `explorer %temp%` 打开临时文件夹（`%temp%` 是运行 `setup.exe` 的那个账号的临时文件夹，IT 用自己的账号提权时在 `C:\Users\<IT 账号>\AppData\Local\Temp`，员工自己的临时文件夹里找不到；用 Intune 推送时看 `C:\Windows\Temp`），按修改时间排序，打开最新的以电脑名开头的 `.log` 文件，搜索 `error` 查看原因。
5. 先运行一键检查脚本（附录 F），处理「已安装的 Office」一项里的冲突。

**怎样算处理好**：重新运行后显示 `Products configured successfully.`。

**怎样预防**：下载和安装用同一套位数、通道设置；IT 先在一台测试电脑上跑通再批量使用。

### 离线装好了，打开 Word 一直提示需要激活

**现象**：安装顺利，打开 Word 提示需要登录或激活，登录后仍然不行。

**原因**：激活要联网：电脑连不上登录地址或激活地址；或者账号没有许可证、登录的是个人账号、用本机账户登录了 Windows。

**处理步骤**：

1. 按第 4 章 4.3 节测试 `login.partner.microsoftonline.cn`、`officeclient.microsoft.com`、`activation.sls.microsoft.com`。
2. 用 `whoami` 确认是域账号登录（第 22 章）。
3. 按第 15 章检查 Word 里的账号和许可证。

**怎样算处理好**：Word 显示订阅产品，属于工作账号。

**怎样预防**：离线安装前就按 23.5 节第 1 步确认激活地址能连上。

### Intune 显示已同步，但 Office 一直没有推送下来

**现象**：「信息」页同步成功，等了很久开始菜单里还是没有 Word。

**原因**：Office 应用没有分配给这台电脑或这个用户所在的组；分配方式是「可用」（要员工在公司门户里自己点安装），不是「必需」；用 Win32 应用推送时，`imeswdsc-afd-*.manage.microsoft.com` 没有放行（23.3 节）；或者安装失败了。

**处理步骤**：

1. 员工打开公司门户（如果有），看 Office 是否在「应用」里等待你点「安装」。
2. IT 按 23.3 节第 2 步看这台设备的安装状态和错误码，确认分配的组包含张三或 `ZHANGSAN-PC`。
3. 推送一直失败、又急着用时，可以改用 23.4、23.5 节的离线安装。

**怎样算处理好**：Office 装好并激活。

**怎样预防**：IT 把需要 Office 的员工或电脑都加到「必需」分配的组里。

## 📌 一句话总结

Intune 是否同步看「设置」里的「信息」页和 Intune 管理中心的上次签入时间；离线安装用 Office 部署工具先下载、再用同样的位数和通道安装，但激活仍要联网连上世纪互联版登录地址和激活地址。

## 参考资料

- [Overview of the Office Deployment Tool](https://learn.microsoft.com/en-us/microsoft-365-apps/deploy/overview-office-deployment-tool)（2026-12 查阅）
- [Configuration options for the Office Deployment Tool](https://learn.microsoft.com/en-us/microsoft-365-apps/deploy/office-deployment-tool-configuration-options)（2026-12 查阅）
- [Upgrade Office MSI versions to Microsoft 365 Apps](https://learn.microsoft.com/en-us/microsoft-365-apps/deploy/upgrade-from-msi-version)（2026-12 查阅）
- [Overview of update channels for Microsoft 365 Apps](https://learn.microsoft.com/en-us/microsoft-365-apps/updates/overview-update-channels)（2026-12 查阅）
- [Microsoft 365 应用版中的许可和激活概述](https://learn.microsoft.com/zh-cn/microsoft-365-apps/licensing-activation/overview-licensing-activation-microsoft-365-apps)（2026-12 查阅）
- [Office 部署工具支持的即点即用产品 ID](https://learn.microsoft.com/zh-cn/troubleshoot/microsoft-365-apps/office-suite-issues/product-ids-supported-office-deployment-click-to-run)（2026-12 查阅）
- [URLs and IP address ranges for Microsoft 365 operated by 21Vianet](https://learn.microsoft.com/en-us/microsoft-365/networking/urls-and-ip-address-ranges-21vianet)（2026-12 查阅）
- [使用组策略自动注册 Windows 设备](https://learn.microsoft.com/zh-cn/windows/client-management/enroll-a-windows-10-device-automatically-using-group-policy)（2026-12 查阅）
- [由世纪互联运营的 Intune](https://learn.microsoft.com/zh-cn/intune/intune-service/fundamentals/china)（2026-12 查阅）

## 下一章

[附录A　dsregcmd /status 字段速查](附录A-dsregcmdstatus字段速查.md)：把 dsregcmd 的各段字段集中列成一张表。
