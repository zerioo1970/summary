# 写作规则（每章动笔前先读）

## 1. 读者

- 员工：会用电脑、会用 Word 和 Excel，不懂技术。要能照着步骤查看自己电脑的状态，知道什么时候找 IT、给 IT 什么信息。
- IT 管理员：负责公司 AD、Entra Connect、Microsoft 365 和 Intune。每章「IT 管理员」小节写管理中心菜单和 PowerShell。
- 术语第一次出现：中文 + 英文原词 + 一句白话解释，例如「主刷新令牌（Primary Refresh Token，PRT，登录 Windows 时云端发给这台电脑和这个账号的长期凭据）」。

## 2. 每章结构（顺序固定，`tools/check.py` 会检查）

```markdown
# 第NN章　标题

> 所属部分：第X部分　部分名 ｜ 预计阅读：N 分钟 ｜ 适合：员工 / IT 管理员

## 这一章解决什么问题
## 开始之前
## N.1 小节标题
### 第 1 步：……（谁来做：员工 / IT 管理员）
**看到什么算做对**：……
## ⚠ 常见问题
### 问题
**现象** / **原因** / **处理步骤** / **怎样算处理好** / **怎样预防**
## 📌 一句话总结
## 参考资料
## 下一章
```

- 第三部分每章一个问题，正文小节固定为 N.1 现象、N.2 原因、N.3 处理步骤、N.4 怎样算处理好、N.5 怎样预防；`## ⚠ 常见问题` 放 2–3 个相关的补充问题。
- 附录：`# 附录X　标题` → `## 这个附录有什么用` → 正文 → `## 参考资料`。

## 3. 写法

- 中文，短句，一句一件事。按钮、菜单名用「」。
- 每个命令标明执行位置：员工电脑命令提示符 `C:\Users\zhangsan>`；需要管理员权限时 `C:\Windows\system32>`；员工 PowerShell `PS C:\Users\zhangsan>`。
- `powershell` 代码块里**不带提示符**（读者要直接复制），在哪台电脑、以谁的身份运行写在代码块上方；命令和输出分成两个代码块（输出用 `text`）。
- 术语：正文统一用「账号」；引用 Windows、Office 界面文字时照抄界面（「帐户」「工作或学校帐户」「Web 帐户管理器」）；「本机账户」「系统账户（SYSTEM）」是固定说法。「凭据」不写「凭证」。弹窗名统一写「保持登录到你的所有应用」。
- 判断注册在哪套云：看 `AuthCodeUrl`、`JoinSrvUrl`、`AzureAdPrtAuthority` 的域名，不要写「看到 .com 就是国际版」。
- 员工保存输出：普通命令提示符存 `%USERPROFILE%\dsreg.txt`；管理员命令提示符存 `C:\Users\Public\dsreg-admin.txt`（不要写桌面路径，桌面可能被 OneDrive 重定向，提权后 %USERPROFILE% 指向管理员）。
- Graph PowerShell 连世纪互联版必须用自己注册的应用：`Connect-MgGraph -Environment China -ClientId <应用ID> -TenantId <租户ID>`（附录 D 的 D.1）。
- `dsregcmd /status` 要用**普通（不提升）**命令提示符运行，才能看到当前用户的 User State 和 SSO State（官方文档要求）；`dsregcmd /leave` 要用管理员命令提示符。
- 命令输出按官方文档格式整理，字段名不改；文中说明「具体数值是示例」。
- 世纪互联版事实以官方文档为准（见下面「已核实事实」）。查不到、又不能实测的界面细节，写「以你电脑上实际显示为准」，不编造。
- 示例数据：公司「示例科技」，已验证域名 `sample.com.cn`，初始域名 `sample.partner.onmschina.cn`；本地 AD 域 `corp.sample.com.cn`（NetBIOS `SAMPLE`），域控制器 `DC01`，同步服务器 `SYNC01`；员工张三 `zhangsan@sample.com.cn`（域账号 `SAMPLE\zhangsan`，电脑 `ZHANGSAN-PC`）；IT 管理员孙七 `sunqi@sample.com.cn`。租户 ID、设备 ID 用官方文档的示例写法（`aaaabbbb-0000-cccc-1111-dddd2222eeee`、`00aa00aa-bb11-cc22-dd33-44ee44ee44ee`）。
- 外部链接只用打开过的真实页面，写完运行 linkcheck.py。

## 4. 配图

- 原理、流程：Mermaid，`graph TB`，最宽 2 列，节点每行 ≤ 20 个汉字（用 `<br/>` 换行），分支 ≤ 2；写完运行 `bash tools/mm.sh docs/第NN章-*.md`，宽度不超过 700。
- 界面：HTML 示意图，源文件 `tools/fig/src/chNN-序号-中文名.html`，样式用 `fig/common.css`（.winset 设置窗口、.browser 浏览器、.dialog 对话框、.diagram/.box 关系图、table.t 表格、.legend 图下说明、.hl 红框、`<span class="n in">1</span>` 行内编号）。
- 图里不用 emoji；勾叉用 √ ×。check.py 会检查缺字。
- 正文引用：

```markdown
![Windows 设置里的访问工作或学校帐户](images/ch06-01-访问工作或学校帐户.png)

*示意图，与真实界面可能有细节差异*
```

  关系图写 `*原理示意图*`。截图：`bash tools/shot.sh ch06`，截好后打开 PNG 看一眼。

## 5. 每章写完后的检查

1. `python3 tools/check.py 第NN章`、`bash tools/mm.sh docs/第NN章-*.md`、`python3 tools/linkcheck.py 第NN章` 都没有问题。
2. 打开每张 PNG：文字不重叠、不出框。
3. 通读：步骤能照着做；和已核实事实不矛盾；术语前后一致；章节链接正确。
4. README 目录改成链接、更新进度表，提交推送。

## 6. 已核实事实（2026-12 查阅官方文档）

| 事实 | 来源 |
|---|---|
| 混合加入需要电脑能访问 `enterpriseregistration.windows.net`、`enterpriseregistration.partner.microsoftonline.cn`、`login.partner.microsoftonline.cn`、`device.login.partner.microsoftonline.cn`；无缝 SSO 另需 `autologon.hybridauth.microsoft.cn`；联合域还需公司的 AD FS | docs.azure.cn《Microsoft Entra 混合加入的手动配置》 |
| 代理服务器做 SSL 检查时，要排除上面这些地址，否则设备注册会出问题 | 同上 |
| SCP 包含 `azureADId:<租户ID>` 和 `azureADName:<已验证域名>`；AD FS 信赖方标识 `urn:federation:partner.microsoftonline.cn` | 同上 |
| 世纪互联版 Entra Connect 文档列出的登录方式：密码哈希同步、AD FS 联合（未列直通身份验证） | docs.azure.cn《什么是 Microsoft Entra Connect》 |
| Entra Connect 默认每 30 分钟同步一次，`Start-ADSyncSyncCycle -PolicyType Delta` 手动同步 | docs.azure.cn《Microsoft Entra Connect 同步：计划程序》 |
| `dsregcmd /status` 以域用户身份运行；Device State 四种组合；WorkplaceJoined 在 User State；SSO State 字段 AzureAdPrt / AzureAdPrtUpdateTime / AzureAdPrtExpiryTime / AzureAdPrtAuthority；世纪互联版 Idp 显示 `login.chinacloudapi.cn`，JoinSrvUrl 是 `https://enterpriseregistration.partner.microsoftonline.cn/EnrollmentServer/device/`；MdmUrl 有值不代表已注册 MDM；同步加入失败常见 `0x801c03f2 DirectoryError`，同步完成后就能加入 | docs.azure.cn《使用 dsregcmd 命令对设备进行故障排除》 |
| 双重状态：Windows 10 1803（KB4489894）及以后，混合加入后同一域用户登录时会自动删除本机的 Entra 注册状态；注册表 `HKLM\SOFTWARE\Policies\Microsoft\Windows\WorkplaceJoin` 下 `BlockAADWorkplaceJoin=dword:1` 可阻止加域电脑被 Entra 注册；云端设备对象如果由 Intune 管理，不会立即删除 | docs.azure.cn《规划 Microsoft Entra 混合加入部署》 |
| 混合加入设备上 PRT 在 Windows 登录时异步颁发；有效期 90 天，使用中持续续订；CloudAP 每 4 小时续订；密码更改、用户/设备被禁用或删除、TPM 故障会使 PRT 失效；Edge 原生支持 PRT 单点登录，InPrivate 不适用；Entra 注册的设备通过「允许我的组织管理我的设备」提示或「设置 > 帐户 > 访问工作或学校帐户 > 连接」添加账户时产生 | docs.azure.cn《了解主刷新令牌（PRT）》 |
| 世纪互联版 Microsoft 365 E3 含 Entra ID P1、Microsoft 365 Apps for Enterprise、Intune；Office 365 E3 含 Microsoft 365 Apps for Enterprise，不含 Intune 和 Entra ID P1；Office 365 E3 支持共享计算机激活、每人 5 台 PC 或 Mac | learn.microsoft.com《Microsoft 365 operated by 21Vianet - Service Descriptions》 |
| 每人最多 5 台 PC 或 Mac、5 台平板、5 部手机；至少每 30 天连接一次 Office 许可证服务，否则进入功能受限模式 | learn.microsoft.com《Overview of licensing and activation in Microsoft 365 Apps》 |
| 世纪互联版地址：门户 `portal.partner.microsoftonline.cn`；Entra 管理中心 `entra.microsoftonline.cn`；Intune 管理中心 `intune.microsoftonline.cn`；公司门户 `portal.manage.microsoftonline.cn`；Intune 设备通讯 `*.manage.microsoftonline.cn` | learn.microsoft.com《Network endpoints for China deployments》、docs.azure.cn |
| Office 激活和安装地址：`officecdn.microsoft.com`、`officeclient.microsoft.com`、`activation.sls.microsoft.com`、`crl.microsoft.com`、`odc.officeapps.live.com`；登录 `login.partner.microsoftonline.cn`、`*.microsoftonline.cn` 等 | learn.microsoft.com《URLs and IP address ranges for Microsoft 365 operated by 21Vianet》（2026-07-31 更新） |
| 组策略「计算机配置 > 管理模板 > Windows 组件 > MDM > 使用默认 Microsoft Entra 凭据启用自动 MDM 注册」；计划任务每 5 分钟运行、持续一天；验证：设置 > 帐户 > 访问工作或学校帐户 > 选择域帐户 >「信息」 | learn.microsoft.com《使用组策略自动注册 Windows 设备》 |
| 世纪互联版 Intune 没有 Autopilot、Windows 更新策略、Autopatch、远程协助等；Windows 公司门户要用 WinGet 下载后作为业务线应用部署 | learn.microsoft.com《Intune operated by 21Vianet in China》 |
| Graph PowerShell 连世纪互联版：`Connect-MgGraph -Environment China -ClientId <应用ID> -TenantId <租户ID>`（要用自己注册的应用） | docs.azure.cn、learn.microsoft.com |
| 客户端 SCP 注册表 `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\CDJ\AAD`（`TenantId`、`TenantName`）有值时优先于 AD 里的 SCP | docs.azure.cn《Microsoft Entra 混合联接的目标部署》 |
| 不可路由 UPN + 托管域（PHS）：混合加入不支持；不可路由 + 联合：1803 起支持 | docs.azure.cn《规划 Microsoft Entra 混合连接部署》 |
| 本机账户下的 Entra 注册状态不会自动清除（自动清除只针对域账号） | 同上 |
| `WamDefaultId` 始终是 `https://login.microsoft.com`；Diagnostic Data 在普通和管理员命令提示符都会出现，管理员下以 SYSTEM 运行最准；`WamDefaultSet` 在提升的命令提示符里可能显示错误 | docs.azure.cn《使用 dsregcmd 命令对设备进行故障排除》 |
| Edge 文档：目前仅支持全局云或 GCC 主权云的 Entra 账号；世纪互联版以实际为准（实际环境中欢迎页可以列出工作账号） | learn.microsoft.com《Microsoft Edge 标识支持和配置》 |
| 1910 版及以后：新设备激活不提示停用旧设备；超过 10 台时最久没用的 Windows 设备自动停用进入功能受限模式；门户注销也进入功能受限模式；建议提前 24 小时分配许可证；完全断网的电脑建议用 Office LTSC + KMS（LTSC 2021 支持到 2026-10-14 已结束，用 LTSC 2024，支持到 2029-10-10，learn.microsoft.com 生命周期页） | learn.microsoft.com《Overview of licensing and activation in Microsoft 365 Apps》 |
| MSI 版 Office 只到 2016（2019 起只有即点即用）；ODT 的 RemoveMSI 卸载 2007/2010/2013/2016 的 MSI 版 Office、Visio、Project 及语言包、校对工具，用 IgnoreProduct 保留指定产品（《Upgrade Office MSI versions to Microsoft 365 Apps》） | learn.microsoft.com《为 IT 专业人员部署 Office 2019》 |
| AADSTS50053：输错次数过多被锁定，或登录来自有恶意活动的 IP 被拦截 | docs.azure.cn《Microsoft Entra 身份验证和授权错误代码》 |
| SaRA（支持和恢复助手）已弃用，2026-03-10 起的 Windows 更新移除命令行版，改用「获取帮助」/ GetHelpCmd.exe | support.microsoft.com SaRA 移除公告；learn.microsoft.com《Command line version of Get Help》 |
| provisioningStatus：PendingInput 等服务确认、PendingActivation 要管理员手动激活、PendingProvisioning 是 SKU 新加服务未启用 | Graph《servicePlanInfo resource type》 |
| Intune 自动注册：事件查看器 DeviceManagement-Enterprise-Diagnostics-Provider/Admin，事件 75 成功、76 失败；都没有说明没触发；0x80180026 可能是「禁用 MDM 注册」策略 | learn.microsoft.com《Diagnose MDM enrollment failures》 |
| 组策略设置的执行策略优先于 -ExecutionPolicy Bypass；AllSigned 要求可信签名，解除锁定无用 | PowerShell about_Execution_Policies |
| 写法：判断「应用自动登录」以 Edge 打开门户不要求密码为准；Edge 配置文件登录（头像、选择帐户）只作参考，世纪互联版可能报 20、17、0；判断管理员看窗口标题「管理员:」，不看提示符；dsregcmd /leave 两次是公司 IT 的要求，官方只要求一次 | 第三轮外部审阅（2026-12） |
| 实际电脑上看到：世纪互联版账号能登录 Edge 配置文件（显示「托管帐户」），头像菜单显示「此主权云中的帐户尚不支持同步。」；portal.partner.microsoftonline.cn 自动跳转到 microsoft365.microsoftonline.cn/search/?auth=2（auth=2 = 工作或学校账号） | 用户实机截图（2026-12） |
| 产品 ID：企业版 `O365ProPlusRetail`；消费者版 `O365HomePremRetail`、`HomeStudent*Retail`、`Personal*Retail` 等；批量版 `ProPlus2019Volume` 等 | learn.microsoft.com《Office 部署工具支持的即点即用产品 ID》 |
| 全球注册的应用不会复制到 Azure China，Graph PowerShell 要用自己注册的应用；主权云登录卡住可 `Set-MgGraphOption -DisableLoginByWAM $true` | learn.microsoft.com《Use Microsoft Graph PowerShell authentication commands》 |
| 删除设备的委托权限只能是 `Directory.AccessAsUser.All`（角色：Intune 管理员、Windows 365 管理员、云设备管理员）；列出 subscribedSkus 要 `LicenseAssignment.Read.All` 等 | learn.microsoft.com Graph API《删除设备》《列出 subscribedSkus》 |
| Intune 推送 Win32 应用和脚本要放行 `imeswdsc-afd-pri/sec/hotfix.manage.microsoft.com`；需要未经身份验证访问 manage.microsoft.com | learn.microsoft.com《用于中国部署的网络终结点》 |
| AADSTS53000 设备不合规；53001 设备未加入域（要求混合加入）；53003 被条件访问阻止 | learn.microsoft.com《Microsoft Entra 身份验证和授权错误代码》 |
