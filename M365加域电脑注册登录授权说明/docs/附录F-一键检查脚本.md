# 附录F　一键检查脚本

## 这个附录有什么用

正文的检查步骤比较多。这个附录提供一个小程序，双击运行，大约 30 秒到 1 分钟就能告诉你：这台电脑**能不能安装 Microsoft 365 企业应用版（Office）**；不能装或者装了会有问题时，列出**原因和解决办法**，并注明对应说明文档的哪一章。

程序只读取信息，**不修改电脑上的任何设置**，也不需要管理员权限。

## F.1 它检查什么

| 序号 | 检查项 | 不通过会怎样 | 对应章节 |
|---|---|---|---|
| 1 | Windows 版本和位数 | 系统太旧不能装；32 位系统不能装 64 位 Office | 第 9 章 |
| 2 | C 盘可用空间（至少 4 GB） | 空间不够装不上 | 第 9 章 |
| 3 | 当前账号是不是本机管理员 | 不是管理员自己装不了，要 IT 安装或推送 | 第 16 章 |
| 4 | 已安装的 Office：旧的批量版（MSI）、32/64 位冲突 | 有冲突装不上 | 第 9 章 |
| 5 | `dsregcmd /status`：混合加入、双重状态、租户、PRT | 能装，但不能自动登录和激活 | 第 11、13、14、19 章 |
| 6 | 网络：Office 下载和激活地址、世纪互联版登录和门户、设备注册 | 下载或激活失败 | 第 4 章 |
| 7 | 许可证（可选） | 装上也激活不了 | 第 9、15 章 |

结论分三种：

| 结论 | 含义 |
|---|---|
| **可以安装** | 所有项都通过 |
| **可以安装，但有 N 项需要注意** | 能装上，但有些问题会让 Office 不能自动登录或激活，建议先处理 |
| **暂时不能安装** | 有项目不通过，按列出的办法处理后再检查 |

许可证默认**不自动检查**（要登录你的账号才能查）。这时结论下面会提示你按 9.4 节的方法在门户里确认，或者用 F.4 节的方法让程序自动查。

## F.2 下载

1. 打开下面的链接，浏览器会下载 `M365安装检查.zip`：
   https://github.com/zerioo1970/summary/raw/docs/m365-hybrid-join-guide/M365%E5%8A%A0%E5%9F%9F%E7%94%B5%E8%84%91%E6%B3%A8%E5%86%8C%E7%99%BB%E5%BD%95%E6%8E%88%E6%9D%83%E8%AF%B4%E6%98%8E/code/M365%E5%AE%89%E8%A3%85%E6%A3%80%E6%9F%A5.zip
2. 右键下载好的 zip →「属性」→ 如果底部有「解除锁定」，勾选后点「确定」。
3. 右键 zip →「全部解压缩」，解压到桌面。

**看到什么算做对**：桌面上有「M365安装检查」文件夹，里面有两个文件：`Check-M365Install.ps1`（程序本身）和 `双击运行检查.cmd`（启动用）。

也可以由 IT 把这个文件夹放到公司共享盘，员工复制到自己电脑上运行。

## F.3 运行

### 第 1 步：双击「双击运行检查.cmd」（谁来做：员工）

1. 打开「M365安装检查」文件夹。
2. 双击 `双击运行检查.cmd`。**不要**右键选「以管理员身份运行」，否则 dsregcmd 看到的用户状态不准。
3. 如果弹出「Windows 已保护你的电脑」，点「更多信息」→「仍要运行」（文件来自公司或本说明的下载地址时）。

**看到什么算做对**：出现一个黑色窗口，显示「正在检查，大约需要 30 秒到 1 分钟，请稍候……」。

### 第 2 步：看结果（谁来做：员工）

窗口里每一项前面有标记：

| 标记 | 颜色 | 含义 |
|---|---|---|
| `[√]` | 绿 | 通过 |
| `[!]` | 黄 | 需要注意：能装，但可能不能自动登录或激活 |
| `[×]` | 红 | 不通过：要先处理 |
| `[-]` | 灰 | 跳过：没有检查（例如许可证） |

下面是一次运行的示例结果（这台电脑有双重状态）：

![一键检查脚本的运行结果](images/apxF-01-运行结果.png)

*示意图，与真实界面可能有细节差异*

**看到什么算做对**：最后一行「结论」显示出来，窗口提示「按任意键继续」。

### 第 3 步：按「原因和解决办法」处理（谁来做：员工 / IT）

1. 结果下面的「原因和解决办法」列出了每个没通过的项：原因、办法，以及「详见说明文档第 N 章」。
2. 能自己做的按办法做（例如断开多余的工作帐户、注销重新登录）。
3. 需要 IT 的，把报告发给 IT（见第 4 步）。
4. 处理完再双击运行一次，直到结论是「可以安装」。

### 第 4 步：把报告发给 IT（谁来做：员工）

程序会在桌面保存 `M365安装检查报告.txt`，里面有全部检查结果和 dsregcmd 的原始输出。需要 IT 帮忙时，把这个文件发给 IT。

文件里有电脑名、账号、设备 ID、租户 ID，只发给公司 IT，不要发到外部群里。

![桌面上的检查报告](images/apxF-02-检查报告.png)

*示意图，与真实界面可能有细节差异*

## F.4 可选参数

在文件夹空白处按住 Shift 右键 →「在终端中打开」（或「在此处打开 PowerShell 窗口」），然后运行：

```powershell
PS C:\Users\zhangsan\Desktop\M365安装检查> powershell -ExecutionPolicy Bypass -File .\Check-M365Install.ps1 -CheckLicense
```

| 参数 | 作用 |
|---|---|
| `-CheckLicense` | 自动查询自己账号的许可证：会弹出世纪互联版登录窗口，查「Microsoft 365 企业应用版」是否已分配并启用。需要电脑上装有 `Microsoft.Graph.Authentication` 模块；公司不允许用户给 Graph PowerShell 授权时会查询失败，这时按第 9 章 9.4 节在门户里手动看 |
| `-Bitness x86` | 准备装 32 位 Office 时用（默认按 64 位检查） |
| `-NoNetwork` | 跳过网络检查 |
| `-DsregFile 路径` | IT 用：不在本机运行 dsregcmd，改为分析员工发来的 `dsreg.txt` |
| `-ReportPath 路径` | 报告保存到指定位置 |

双击运行时也可以带参数：在 `双击运行检查.cmd` 的同一文件夹里打开命令提示符，运行 `双击运行检查.cmd -CheckLicense`。

IT 安装 Graph 模块（一次即可，每台需要自动查许可证的电脑都要装）：

```powershell
PS C:\Users\zhangsan> Install-Module Microsoft.Graph.Authentication -Scope CurrentUser
```

## F.5 判断规则

| 检查项 | 通过 | 警告（能装） | 不通过（先处理） |
|---|---|---|---|
| Windows | Windows 11 | Windows 10 22H2 等受支持版本 | 更旧的版本；32 位系统装 64 位 |
| C 盘 | ≥ 4 GB | | < 4 GB |
| 管理员 | 当前账号在本机管理员组 | | 不在（由 IT 推送的公司属于正常情况） |
| 已装 Office | 没装，或已装且位数一致 | | 有批量版 MSI Office；已装的位数和要装的不同 |
| 混合加入 | `AzureAdJoined`、`DomainJoined` 都是 YES | 只有 `DomainJoined : YES` | |
| 双重状态 | `WorkplaceJoined : NO` | `WorkplaceJoined : YES` | |
| 租户 | 地址是 `partner.microsoftonline.cn` | 无法判断时 | 地址是国际版 `microsoftonline.com` |
| PRT | `AzureAdPrt : YES` | `AzureAdPrt : NO`（按诊断信息给办法） | |
| 网络 | 地址有回应（任何 HTTP 状态码都算通） | 证书校验失败（多为代理 SSL 检查）；设备注册地址不通 | Office 下载、激活、登录、门户地址连不上 |
| 许可证（-CheckLicense） | 企业应用版状态 Success | | 没有分配，或企业应用版被关闭 |

网络检查走系统的代理设置（「Internet 选项」里的代理），公司上网要经过代理时也能正确判断。

## F.6 常见问题

| 现象 | 原因 | 办法 |
|---|---|---|
| 双击后窗口一闪就没了 | 公司策略禁止运行 PowerShell 脚本 | 请 IT 运行，或请 IT 放行这个脚本 |
| 窗口里中文是乱码 | 文件被重新保存成了其他编码 | 重新下载 zip 解压，不要用记事本另存 |
| 「管理员权限」不通过，但我能装软件 | 公司用其他方式提权（例如提权工具） | 以公司规定的安装方式为准 |
| 许可证一项显示「跳过」 | 默认不登录账号查许可证 | 按提示在门户里看，或加 `-CheckLicense` |
| 结论是「可以安装」，装上后仍提示激活 | 许可证没有自动检查，或账号没有企业应用版 | 第 15 章 |

## F.7 验证情况

- 编写和测试环境：PowerShell 7.7.1（Linux），用 `-DsregFile` 输入三种 dsregcmd 输出（正常、双重状态 + PRT 失败、国际版租户）验证了判断和报告；网络检查实际连接了 6 个地址。
- 用 PSScriptAnalyzer 按 Windows PowerShell 5.1（Windows 10/11 自带的版本）检查了语法和命令兼容性，没有问题。
- **没有在真实的 Windows 电脑上运行过**：Windows 版本、管理员组、已装 Office（注册表）、`dsregcmd`、`-CheckLicense` 登录这几部分要在你们的电脑上实际跑一次确认。建议 IT 先在一台正常的加域电脑和一台有问题的电脑上各跑一次。

## 参考资料

- [使用 dsregcmd 命令对设备进行故障排除](https://docs.azure.cn/zh-cn/entra/identity/devices/troubleshoot-device-dsregcmd)（2026-12 查阅）
- [由世纪互联运营的 Microsoft 365 运营的 由世纪互联运营的 Microsoft 365 的 URL 和 IP 地址范围](https://learn.microsoft.com/zh-cn/microsoft-365/enterprise/urls-and-ip-address-ranges-21vianet)（2026-12 查阅）
- [Microsoft 365 应用版中的许可和激活概述](https://learn.microsoft.com/zh-cn/microsoft-365-apps/licensing-activation/overview-licensing-activation-microsoft-365-apps)（2026-12 查阅）
- [Use Microsoft Graph PowerShell authentication commands](https://learn.microsoft.com/zh-cn/powershell/microsoftgraph/authentication-commands)（2026-12 查阅）
