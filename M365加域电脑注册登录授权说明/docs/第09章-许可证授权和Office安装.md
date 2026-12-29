# 第09章　许可证授权和 Office 安装

> 所属部分：第二部分　每一步的原理和操作 ｜ 预计阅读：30 分钟 ｜ 适合：员工、IT 管理员

## 这一章解决什么问题

这一章讲环节五：Office 怎样确认你有权使用。读完你会知道：

- 许可证挂在哪里，E3 里哪一项决定能不能用桌面版 Office。
- 世纪互联版 Microsoft 365 E3 和 Office 365 E3 的区别。
- 安装 Office 之前要确认的 5 项，以及员工和 IT 各自怎么查。
- 激活的过程，以及装好后怎样确认已激活。

## 开始之前

- 前四个环节正常时，Office 能自动登录并激活：能用工作账号登录门户，`AzureAdPrt : YES`。PRT 不正常时也可以手动输入账号激活，除非公司的条件访问要求公司电脑（第 22 章原因二）。
- 安装 Office 需要本机管理员权限，或者由 IT 统一推送。
- 第 3 章 3.4 节讲过：`AzureAdPrt : YES` 只说明身份验证通过，**不能**说明有 Office 许可证。

## 9.1 许可证挂在云端账号上

许可证是 IT 在管理中心分配给**账号**的，不是分配给电脑的。一个 E3 许可证里包含很多项服务（官方叫服务计划 Service plan，是许可证里每一项服务各自的开关），决定能不能用桌面版 Office 的是其中一项：**Microsoft 365 企业应用版**（Microsoft 365 Apps for enterprise）。

![许可证和服务计划的关系](images/ch09-01-许可证结构.png)

*原理示意图*

IT 分配 E3 时可以单独关掉其中某一项。分配了 E3、却关掉了「Microsoft 365 企业应用版」，桌面版 Office 一样激活不了。

## 9.2 Microsoft 365 E3 和 Office 365 E3 的区别

按微软官方《由世纪互联运营的 Microsoft 365 - Service Descriptions》：

| 服务 | Office 365 E3 | Microsoft 365 E3 |
|---|---|---|
| Microsoft 365 企业应用版（桌面版 Office） | 有 | 有 |
| Exchange Online（计划 2）、SharePoint Online（计划 2）、Teams | 有 | 有 |
| Office 网页版 | 有 | 有 |
| Microsoft Entra ID P1（条件访问等） | 没有 | 有 |
| Microsoft Intune | 没有 | 有 |
| 每人可在 5 台 PC 或 Mac 上安装 | 有 | 有 |
| 共享计算机激活（多人共用一台电脑） | 有 | 服务说明的功能表没有单列，以 IT 向世纪互联确认的为准 |

两种 E3 都能用桌面版 Office。区别主要在 Intune 和 Entra ID P1：只有 Office 365 E3 时，第 10 章（Intune）和第 22 章原因二（条件访问，要 Entra ID P1）不适用。

## 9.3 安装前的 5 项检查

这 5 项和第 2 章 2.1 节的条件图对应：① 许可证、③ 网络、④ 本机条件是「安装需要」的 A 组；⑤ 账号身份是「自动激活需要」的 B 组；② 是这里多出来的一项，只影响能不能自己从门户安装。

![安装 Office 前的 5 项检查](images/ch09-02-安装前5项检查.png)

*原理示意图*

[附录F　一键检查脚本](附录F-一键检查脚本.md)可以自动检查第 ③④ 项（包括已装的是不是消费者版 Office），以及第 ⑤ 项里除了核对公司名以外的部分，第 ① 项许可证要加参数才查，第 ② 项要自己在门户里看。双击运行，约 1 分钟给出结论。

| 检查项 | 谁查 | 怎么查 | 看到什么算通过 |
|---|---|---|---|
| ① 许可证 | 员工 / IT | 9.4、9.5 节 | 有 E3，且「Microsoft 365 企业应用版」已打开 |
| ② 允许自己安装 | 员工 | 门户首页有没有「安装应用」 | 能看到安装按钮；看不到见第 16 章 |
| ③ 网络 | 员工 | 第 4 章 4.3 节 | `officecdn.microsoft.com`、`officeclient.microsoft.com`、`activation.sls.microsoft.com`、`login.partner.microsoftonline.cn` 能连上 |
| ④ 本机条件 | 员工 | 见下表 | 都满足 |
| ⑤ 账号身份 | 员工 | 普通命令提示符（开始菜单搜索 `cmd`）运行 `whoami`：显示 `sample\zhangsan` 是域账号，显示 `zhangsan-pc\…` 是本机账户（第 22 章）；再运行 `dsregcmd /status` 看右边三个字段 | 用域账号登录 Windows（第 22 章）；`TenantName` 是示例科技，`AzureAdPrt : YES`，`WorkplaceJoined : NO` |

第 ④ 项本机条件：

| 条件 | 怎么确认 |
|---|---|
| 有本地管理员权限，或 IT 统一推送 | 安装程序会弹出管理员确认窗口，能点「是」或输入管理员账号 |
| 没有旧的 MSI 版 Office、Visio、Project（2007–2016） | 「设置」→「应用」→「安装的应用」里搜索 Office。即点即用版的名称后面带语言代码，例如「Microsoft 365 企业应用版 - zh-cn」；MSI 版没有语言后缀，例如「Microsoft Office Professional Plus 2016」。有的话先问清员工还要不要用，IT 再决定是否用 Office 部署工具（ODT）的 `RemoveMSI` 卸载（第 23 章 23.5 节第 2 步，它会连 MSI 版 Visio、Project 一起卸载） |
| 没有预装的消费者版 Office | 新电脑常预装「Microsoft 365 家庭版 / 个人版」「Office 家庭和学生版」等。打开 Word →「文件」→「帐户」→「关于 Word」看产品名称。消费者版只能用个人 Microsoft 账号激活，工作账号激活不了，要先卸载 |
| 没有 Office 2019、2021、2024 批量版（即点即用，产品 ID 形如 `ProPlus2021Volume`） | 同上，看产品名称；有的话请 IT 先卸载 |
| 不混装 32 位和 64 位 | 已装的 Office 组件（如 Visio、Project）位数要和新装的一致 |
| C 盘至少 4 GB 可用空间 | 「此电脑」里看 C 盘 |

## 9.4 员工：在门户里查看许可证并安装

### 第 1 步：查看订阅（谁来做：员工）

1. 打开 Edge，进入 `https://portal.partner.microsoftonline.cn`。
2. 点右上角头像 →「查看帐户」。
3. 点「订阅」。

![门户里的订阅页面](images/ch09-03-门户订阅.png)

*示意图，与真实界面可能有细节差异*

**看到什么算做对**：列表里有 Microsoft 365 E3 或 Office 365 E3，下面包含「Microsoft 365 企业应用版」或 Office 相关的项。IT 关掉某一项服务计划后，这里是否还会显示，以实际为准；最终以 IT 在管理中心（9.5 节）看到的为准。

### 第 2 步：安装（谁来做：员工，公司允许自己安装时）

1. 回到门户首页，点右上角「安装应用」→「Microsoft 365 应用」。
2. 浏览器下载安装程序，打开它。
3. 弹出管理员确认窗口时，按公司规定输入管理员账号或找 IT。
4. 安装程序自动下载并安装，完成后显示「一切就绪！」之类的提示。

**看到什么算做对**：开始菜单里出现 Word、Excel、PowerPoint、Outlook。

**不对时**：安装程序报错或进度很久不动，记下错误代码（例如 `30xx-xxxx` 这种格式）并截图；先按第 4 章 4.3 节测试 `officecdn.microsoft.com`，不通或仍报错，就交给 IT。

如果公司由 IT 统一推送 Office（例如通过 Intune 或 SCCM），门户里可能没有「安装应用」按钮，这是正常的，等推送或问 IT。怎样确认 Intune 推送的 Office 装好了，见第 23 章 23.3 节。

电脑所在网络下载慢、不能直接从微软下载时，IT 可以用 Office 部署工具先下载安装文件再离线安装，见第 23 章 23.4、23.5 节。离线安装只是安装过程不用联网，激活仍然要联网。

## 9.5 IT 管理员：查看许可证

### 第 1 步：在 Microsoft 365 管理中心查看（谁来做：IT 管理员）

1. 打开 `https://portal.partner.microsoftonline.cn`，用管理员账号登录，点左上角应用启动器 →「管理」。
2. 进入「用户」→「活动用户」，点「张三」。
3. 点「许可证和应用」。

![管理中心里的许可证和应用](images/ch09-04-管理中心许可证.png)

*示意图，与真实界面可能有细节差异*

**看到什么算做对**：「许可证」下 E3 已勾选；展开「应用」，「Microsoft 365 企业应用版」处于打开状态。

### 第 2 步：用 PowerShell 查看（谁来做：IT 管理员）

在管理员自己的电脑上运行（`<应用ID>`、`<租户ID>` 换成 IT 按附录 D 的 D.1 节准备好的值。世纪互联版不能直接用微软全球注册的 Graph PowerShell 应用，要用公司自己注册的应用。）：

```powershell
Connect-MgGraph -Environment China -ClientId <应用ID> -TenantId <租户ID> -Scopes "User.Read.All"
(Get-MgUserLicenseDetail -UserId zhangsan@sample.com.cn).ServicePlans |
    Where-Object ServicePlanName -eq "OFFICESUBSCRIPTION" |
    Select-Object ServicePlanName, ProvisioningStatus
```

**看到什么算做对**：`ProvisioningStatus` 是 `Success`。其他值的含义（Graph 官方定义）：

| 值 | 含义 | 怎么办 |
|---|---|---|
| `Success` | 已开通 | 不用处理 |
| `Disabled` | 这一项被关掉了 | 在管理中心打开「Microsoft 365 企业应用版」（9.5 节第 1 步） |
| `PendingInput` | 还没开通，在等服务确认 | 一般等一段时间再查（微软建议在使用前 24 小时分配许可证）；超过 24 小时仍是这个值，联系世纪互联支持 |
| `PendingActivation` | 已开通，但要管理员手动激活 | 管理员要去对应服务里激活，**等待不会自己变好** |
| `PendingProvisioning` | 微软给这个产品新加了一项服务，租户里还没启用 | 和 Office 能不能用一般无关；`OFFICESUBSCRIPTION` 显示这个值时联系世纪互联支持 |
| `Error` | 开通出错 | 联系世纪互联支持 |
`OFFICESUBSCRIPTION` 是 Microsoft 365 企业应用版的服务计划名，如果查不到，去掉 `Where-Object` 那一行看完整列表。

## 9.6 激活过程

```mermaid
graph TB
  A["第一次打开 Word"]
  B["Word 向 WAM 要令牌<br/>WAM 用 PRT 换回"]
  C["Word 带令牌联系许可证服务<br/>officeclient、activation.sls"]
  D{"张三有 Microsoft 365<br/>企业应用版吗"}
  E["发回许可证<br/>保存在电脑上"]
  F["提示找不到许可证<br/>只能查看文档"]
  A --> B --> C --> D
  D -->|有| E
  D -->|没有| F
```

- 第二步就是第 8 章讲的自动登录。PRT 正常时，激活过程不用你输入密码。
- 第四步只看云端账号的许可证，和电脑的注册状态无关。
- 保存在电脑上的是一个许可证令牌（licensing token）文件，按 Windows 用户分别存放在 `%localappdata%\Microsoft\Office\Licenses`，有有效期。Office 定期联网续订它；长时间续订不上会进入功能受限模式（9.8 节、第 20 章）；换账号或重装后残留的旧令牌，按第 15 章第 6 步清理。

## 9.7 员工：在 Word 里确认已激活

### 第 1 步：打开帐户页（谁来做：员工）

1. 打开 Word，新建一个空白文档。
2. 点「文件」→ 左下角「帐户」。

![Word 的帐户页](images/ch09-05-Word帐户页.png)

*示意图，与真实界面可能有细节差异*

**看到什么算做对**：

- 「用户信息」里是 `zhangsan@sample.com.cn`。
- 「产品信息」下显示「订阅产品」和「Microsoft 365 企业应用版」，并写着「属于: zhangsan@sample.com.cn」。

常见的不对的情况（提示文字以实际显示为准）：

| 看到 | 说明 | 见 |
|---|---|---|
| 「用户信息」是 QQ 邮箱、outlook.com 等个人账号；出现「再创建和编辑 N 天」「购买 Microsoft 365」「开始免费试用」 | Word 用个人 Microsoft 账号找许可证，个人账号没有订阅 | 第 15 章常见问题 |
| 「关于 Word」里产品名称是家庭版、个人版、家庭和学生版 | 装的是消费者版，工作账号激活不了 | 第 15 章 |
| 「需要激活」「找不到许可证」或红色提示 | 账号没有许可证，或没登录上工作账号 | 第 15 章 |

## 9.8 激活后的定期复查

| 项目 | 说明 |
|---|---|
| 复查方式 | Office 在后台定期联系许可证服务，确认许可证还在 |
| 联网要求 | 至少每 30 天能连上一次许可证服务 |
| 超过 30 天连不上 | 进入功能受限模式：能打开和打印文档，不能编辑和新建（第 20 章） |
| 许可证被收回 | 下次复查时发现，同样进入功能受限模式 |
| 安装数量 | 每人最多在 5 台 PC 或 Mac、5 台平板、5 部手机上安装。1910 版及以后，在新电脑上激活不需要先停用旧电脑；激活超过 10 台时，最久没用的那台会被自动停用，进入功能受限模式（第 21 章） |

## ⚠ 常见问题

### 装好后打开 Word 显示「需要激活」

**现象**：Office 安装完成，打开 Word 后顶部出现黄色或红色提示，要求登录或激活。

**原因**：常见四种：PRT 不可用，Word 没能自动登录；Word 登录的是别的账号（例如个人 Microsoft 账号）；装的是消费者版 Office；账号没有分配 Microsoft 365 企业应用版。

**处理步骤**：

1. 打开普通命令提示符（不要以管理员身份运行），运行 `dsregcmd /status`，在 SSO State 段确认 `AzureAdPrt : YES`，不是则先看第 13 章。
2. 在 Word「文件」→「帐户」里看「用户信息」，不是工作账号就点「注销」，再用 `zhangsan@sample.com.cn` 登录。
3. 按 9.4 节第 1 步查看订阅，没有就找 IT 分配许可证（第 15 章）。
4. 「文件」→「帐户」→「关于 Word」看产品名称，是家庭版、个人版等消费者版时，请 IT 卸载后安装企业应用版。

**怎样算处理好**：Word 帐户页显示订阅产品，属于工作账号。

**怎样预防**：安装前完成 9.3 节的 5 项检查。

### 同时装了 32 位和 64 位

**现象**：安装时提示「无法安装 64 位版本的 Office，因为在你的电脑上找到了以下 32 位程序」。

**原因**：同一台电脑上 Office 各组件（包括 Visio、Project）的位数必须一致。

**处理步骤**：

1. 记下提示里列出的程序。
2. 找 IT 确认：卸载旧的 32 位组件后装 64 位，或者统一改装 32 位。
3. IT 用 Office 部署工具（Office Deployment Tool）的配置文件指定位数统一安装（写法见第 23 章 23.4、23.5 节）。

**怎样算处理好**：安装完成，所有 Office 组件位数一致。

**怎样预防**：IT 制定统一的位数标准（微软默认推荐 64 位），新电脑按标准安装。

## 📌 一句话总结

许可证挂在云端账号上，决定能不能用桌面版 Office 的是 E3 里的「Microsoft 365 企业应用版」；安装前确认许可证、安装权限、网络、本机条件和账号身份，装好后在 Word「文件」→「帐户」里确认属于工作账号。

## 参考资料

- [由世纪互联运营的 Microsoft 365 - Service Descriptions](https://learn.microsoft.com/zh-cn/office365/servicedescriptions/office-365-platform-service-description/microsoft-365-operated-by-21vianet)（2026-12 查阅）
- [Microsoft 365 应用版中的许可和激活概述](https://learn.microsoft.com/zh-cn/microsoft-365-apps/licensing-activation/overview-licensing-activation-microsoft-365-apps)（2026-12 查阅）
- [Microsoft 365 应用版的共享计算机激活概述](https://learn.microsoft.com/zh-cn/microsoft-365-apps/licensing-activation/overview-shared-computer-activation)（2026-12 查阅）
- [URLs and IP address ranges for Microsoft 365 operated by 21Vianet](https://learn.microsoft.com/en-us/microsoft-365/networking/urls-and-ip-address-ranges-21vianet)（2026-12 查阅）
- [Use Microsoft Graph PowerShell authentication commands](https://learn.microsoft.com/zh-cn/powershell/microsoftgraph/authentication-commands)（2026-12 查阅）

## 下一章

[第10章　Intune 注册和设备管理](第10章-Intune注册和设备管理.md)：环节六，电脑怎样交给 Intune 管理。
