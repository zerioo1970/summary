# 第10章　Intune 注册和设备管理

> 所属部分：第二部分　每一步的原理和操作 ｜ 预计阅读：30 分钟 ｜ 适合：员工、IT 管理员

## 这一章解决什么问题

这一章讲环节六：加域电脑怎样注册到 Intune，交给公司统一管理。读完你会知道：

- Intune 注册是什么，和第 6 章的 Entra 混合加入有什么不同。
- 加域电脑怎样在后台自动注册到 Intune。
- 注册后 IT 能做什么、看不到什么。
- 员工怎样查看电脑有没有注册；IT 怎样配置自动注册。
- 世纪互联版 Intune 和国际版的主要差异。

## 开始之前

- 公司订阅包含 Intune：世纪互联版 Microsoft 365 E3 包含，Office 365 E3 不包含（第 9 章 9.2 节）。没有 Intune 的公司可以跳过本章。
- 电脑已完成混合加入，`AzureAdPrt : YES`。

## 10.1 Intune 注册是什么

Intune 注册（Intune enrollment）是把电脑交给公司的 Intune 服务**管理**。它和 Entra 混合加入的分工见第 3 章 3.2 节，这里再用一张表对照：

| | Entra 混合加入 | Intune 注册 |
|---|---|---|
| 回答的问题 | 这台电脑是谁、可不可信 | 这台电脑按公司规定配置了吗 |
| 类比 | 员工领了工牌，门禁认得他 | 行政部给工位装统一配置，并定期检查 |
| 能做什么 | 拿 PRT，应用自动登录 | 推送策略和软件、检查合规、远程锁定或擦除 |
| 顺序 | 先完成 | 之后才能注册（要用登录用户的身份） |

一台电脑可以只混合加入而不注册 Intune：自动登录照常，只是 IT 不能通过 Intune 管它。但公司的条件访问如果要求「设备合规」，没注册 Intune 的电脑打开邮件、文件时会被拒绝（错误 AADSTS53000，第 22 章）。

## 10.2 加域电脑怎样自动注册到 Intune

```mermaid
graph TB
  A["IT 用组策略打开<br/>自动 MDM 注册"]
  B["电脑刷新组策略<br/>创建一个计划任务"]
  C["计划任务每 5 分钟运行<br/>持续一天"]
  D["用登录用户的身份<br/>向 Intune 注册"]
  E["注册成功<br/>之后定期签入领取策略"]
  A --> B --> C --> D --> E
```

要点：

- 组策略位置：「计算机配置」→「管理模板」→「Windows 组件」→「MDM」→「使用默认 Microsoft Entra 凭据启用自动 MDM 注册」。在域控制器的组策略管理编辑器里，路径中间多一层「策略」（10.5 节第 2 步）。
- 这个计划任务由注册客户端创建，名字类似「Schedule created by enrollment client for automatically enrolling in MDM from Microsoft Entra ID」。查看方法：以管理员身份打开「任务计划程序」（普通用户看不到这个任务）→「任务计划程序库」→「Microsoft」→「Windows」→「EnterpriseMgmt」，看这个任务的「上次运行结果」；注册成功与否以事件日志为准（本章常见问题「设置里没有『信息』按钮」）。
- 注册用的是登录用户的身份，所以要求混合加入已经完成、用户在 Intune 的注册范围内，并且账号分配了包含 Intune 的许可证（E3 里的 Intune 这一项没被关掉）。
- 如果云端要求多重身份验证，会弹出通知让你完成验证。

## 10.3 注册后 IT 能做什么、看不到什么

![Intune 能做和不能做的事](images/ch10-01-能做和看不到.png)

*原理示意图*

| IT 能做的 | IT 看不到的 |
|---|---|
| 下发设置：BitLocker 加密、密码复杂度、锁屏时间、防火墙 | 你的个人文件内容 |
| 推送软件：Microsoft 365 应用、公司门户等 | 浏览记录 |
| 检查合规：是否加密、系统版本、杀毒是否开启 | 聊天和邮件内容 |
| 配合条件访问：不合规的电脑不能打开公司邮件和文件 | 你在网页上输入的内容 |
| 远程锁定、清除公司数据、恢复出厂设置 | |

对公司电脑，IT 能看到设备型号、序列号、已安装应用列表等管理信息。

## 10.4 员工：查看电脑是否已注册 Intune

### 第 1 步：打开「访问工作或学校帐户」（谁来做：员工）

1. 点「开始」→「设置」。
2. 点「帐户」→「访问工作或学校帐户」。

![访问工作或学校帐户页面](images/ch10-02-访问工作或学校帐户.png)

*示意图，与真实界面可能有细节差异*

**看到什么算做对**：列表里有一项「已连接到 SAMPLE AD 域」（具体文字以实际显示为准），点开后能看到「信息」按钮。

如果除了这一项，还有一条单独的 `zhangsan@sample.com.cn` 工作或学校帐户，说明电脑有双重状态，见第 11 章。

### 第 2 步：点「信息」查看同步状态（谁来做：员工）

1. 点开域那一项，点「信息」。
2. 页面显示「由 示例科技 管理」以及上次同步时间。
3. 可以点「同步」立即和 Intune 同步一次。

![管理信息页面](images/ch10-03-管理信息.png)

*示意图，与真实界面可能有细节差异*

**看到什么算做对**：同步状态显示「已成功同步」或类似文字，时间是最近的。IT 在 Intune 管理中心怎样确认这台电脑已签入、Intune 推送的 Office 装好了没有，见第 23 章 23.2、23.3 节。

### 第 3 步：用 dsregcmd 看配置（谁来做：员工，可选）

`dsregcmd /status` 的 Tenant Details 段里有 `MdmUrl`。官方文档说明：

- `MdmUrl` 为空：租户没有配置自动 MDM 注册，或当前用户不在注册范围内。
- `MdmUrl` 有值：租户配置了自动注册，但**不代表这台电脑已经注册成功**，要以第 1、2 步为准。

## 10.5 IT 管理员：启用自动注册

### 第 1 步：确认 Intune 自动注册范围（谁来做：IT 管理员）

1. 打开 Intune 管理中心 `https://intune.microsoftonline.cn`。
2. 进入「设备」→「Windows」→「Windows 注册」→「自动注册」（菜单名以实际界面为准）。
3. 「MDM 用户范围」设为「全部」或包含员工的组。

**看到什么算做对**：员工账号在 MDM 用户范围内。

### 第 2 步：创建并链接组策略（谁来做：IT 管理员）

1. 在域控制器上打开「组策略管理」，新建一个 GPO，例如「Intune 自动注册」。
2. 编辑：「计算机配置」→「策略」→「管理模板」→「Windows 组件」→「MDM」→「使用默认 Microsoft Entra 凭据启用自动 MDM 注册」，选「已启用」，凭据类型选「用户凭据」。
3. 链接到放加域电脑的 OU，用安全组筛选要注册的电脑。

![组策略里的自动 MDM 注册设置](images/ch10-04-自动MDM注册策略.png)

*示意图，与真实界面可能有细节差异*

如果找不到这个策略，从微软下载对应 Windows 版本的管理模板（ADMX），复制到中央存储。

**看到什么算做对**：员工在电脑上运行 `gpupdate /force`（`C:\Users\zhangsan> gpupdate /force`）并注销重新登录，通常 5–30 分钟后，Intune 管理中心「设备」→「所有设备」里出现这台电脑。

### 第 3 步：确认放行 Intune 地址（谁来做：IT 管理员）

按官方《用于中国部署的网络终结点》，至少放行 `*.manage.microsoftonline.cn`（HTTP 80 和 HTTPS 443）、`enterpriseregistration.partner.microsoftonline.cn`，以及 Windows 推送通知服务（WNS，按微软《支持 WNS 流量的企业防火墙和代理配置》放行）。用 Intune 推送 Win32 应用或 PowerShell 脚本时（例如推送 Office），还要放行 `imeswdsc-afd-pri.manage.microsoft.com`、`imeswdsc-afd-sec.manage.microsoft.com`、`imeswdsc-afd-hotfix.manage.microsoft.com`，注意这几个是 `.com`。代理要允许所有用户访问，部分任务要求不经身份验证就能访问 `manage.microsoft.com`。

## 10.6 世纪互联版 Intune 的主要差异

按微软官方《由世纪互联运营的 Intune》（2026-11 更新），和本说明相关的差异：

| 功能 | 世纪互联版 | 对公司的影响 |
|---|---|---|
| Windows 设备管理 | 支持（现代 MDM 通道） | 本章的自动注册可用 |
| 和 Configuration Manager 共同管理 | 支持 | 已有 SCCM 的公司可以共同管理 |
| Windows Autopilot | **没有** | 新电脑不能开箱自动完成公司配置，要靠加域 + 自动注册 |
| Windows 功能更新、质量更新策略、Autopatch | **没有** | 系统更新用 WSUS、组策略等其他方式 |
| 远程协助（Remote Help）、终结点权限管理等高级功能 | **没有** | |
| 修正（Remediations）、Win32 应用的传递优化、Windows 订阅激活 | **没有** | 用 Intune 推送大型应用时，下载不能用传递优化节省带宽 |
| Windows 公司门户 | 支持，但要用 WinGet 下载后作为业务线应用部署 | 不能从应用商店直接装 |
| 安卓设备 | 国内没有 Google 服务，不支持 Android Enterprise；Android 公司门户的部分任务最长要 8 小时才完成 | |

## ⚠ 常见问题

### 设置里没有「信息」按钮

**现象**：「访问工作或学校帐户」里点开域那一项，只有「断开连接」之类的按钮，没有「信息」。

**原因**：电脑没有注册到 Intune。可能是公司没有启用 Intune、订阅是 Office 365 E3、组策略没有下发到这台电脑、你的账号不在 MDM 用户范围内，或者账号没有 Intune 许可证。

**处理步骤**：

1. 问 IT 公司是否用 Intune 管理加域电脑。用的话继续下面的步骤。
2. 打开普通命令提示符，运行 `C:\Users\zhangsan> gpupdate /force`，然后注销重新登录。
3. 等 30 分钟后再看「信息」按钮。
4. 仍然没有，在普通命令提示符运行 `C:\Users\zhangsan> dsregcmd /status > %USERPROFILE%\dsreg.txt`，把 `C:\Users\zhangsan\dsreg.txt` 发给 IT。
5. IT：在员工电脑上按 10.2 节的方法看 EnterpriseMgmt 任务的「上次运行结果」。`0x80180026` 是「设备管理被阻止」，微软说明可能是启用了组策略「禁用 MDM 注册」导致的，先检查并关掉这一项（也可能有其他原因，按下面的事件日志查）；其他错误按微软《诊断 MDM 注册》排查，并确认账号有 Intune 许可证。

6. IT：在员工电脑上看事件日志，按下面的方法判断注册是失败了还是根本没触发。

**IT 用事件查看器排查**（微软《诊断 MDM 注册》）：

1. 在员工电脑上打开「事件查看器」（「开始」→ 输入 `eventvwr`）。
2. 左侧依次展开「应用程序和服务日志」→「Microsoft」→「Windows」→「DeviceManagement-Enterprise-Diagnostics-Provider」→「Admin」。
3. 右侧点「筛选当前日志」，事件 ID 填 `75,76`。

| 看到 | 含义 | 下一步 |
|---|---|---|
| 事件 75 | 自动注册成功 | 等一会儿再看「信息」按钮；仍然没有，在 Intune 管理中心搜索这台电脑 |
| 事件 76 | 自动注册失败 | 看事件里的错误代码（例如 `0x80180026`、`0x80180018` 许可证错误），按微软《Troubleshooting Windows device enrollment problems in Microsoft Intune》查 |
| 75、76 都没有 | 注册根本没有触发 | 看「应用程序和服务日志」→「Microsoft」→「Windows」→「TaskScheduler」→「Operational」里，EnterpriseMgmt 下的注册任务有没有运行（事件 107 表示触发、102 表示运行完；102 不代表注册成功）。没有运行，多半是组策略没下发：运行 `gpupdate /force`，再查 AD 和组策略 |

注意：EnterpriseMgmt 任务只有用管理员身份打开「任务计划程序」才看得到。

**怎样算处理好**：出现「信息」按钮，显示由示例科技管理；事件日志里有事件 75。

**怎样预防**：IT 把自动注册 GPO 链接到所有加域电脑所在的 OU。

### 注册后电脑上多了「公司门户」等软件

**现象**：电脑注册到 Intune 后，自动装上了「公司门户」或其他软件，有的还弹出合规提示。

**原因**：这是 IT 通过 Intune 推送的。公司门户用来查看设备合规状态、安装公司提供的软件。

**处理步骤**：

1. 不要卸载 IT 推送的软件。
2. 如果公司门户提示「需要处理」，打开它，按提示操作（例如打开 BitLocker、更新系统）。

**怎样算处理好**：公司门户里设备状态显示合规。

**怎样预防**：留意 IT 的通知，按公司规定保持系统更新和加密。

## 📌 一句话总结

Intune 注册管「设备」，在混合加入之后由组策略触发、用登录用户的身份自动完成；在「访问工作或学校帐户」里看到「信息」按钮才算注册成功，`MdmUrl` 有值只说明租户配置了注册。

## 参考资料

- [使用组策略自动注册 Windows 设备](https://learn.microsoft.com/zh-cn/windows/client-management/enroll-a-windows-10-device-automatically-using-group-policy)（2026-12 查阅）
- [由世纪互联运营的 Intune](https://learn.microsoft.com/zh-cn/intune/intune-service/fundamentals/china)（2026-12 查阅）
- [用于中国部署的网络终结点](https://learn.microsoft.com/zh-cn/intune/fundamentals/endpoints-china)（2026-12 查阅）
- [使用 dsregcmd 命令对设备进行故障排除](https://docs.azure.cn/zh-cn/entra/identity/devices/troubleshoot-device-dsregcmd)（2026-12 查阅）
- [Diagnose MDM enrollment failures](https://learn.microsoft.com/en-us/windows/client-management/mdm-diagnose-enrollment)（2026-12 查阅）
- [Troubleshooting Windows device enrollment problems in Microsoft Intune](https://learn.microsoft.com/en-us/troubleshoot/mem/intune/device-enrollment/troubleshoot-windows-enrollment-errors)（2026-12 查阅）

## 下一章

[第11章　同一台电脑既有混合加入又有已注册记录](第11章-同一台电脑既有混合加入又有已注册记录.md)：进入第三部分，先处理 IT 最常提到的问题。
