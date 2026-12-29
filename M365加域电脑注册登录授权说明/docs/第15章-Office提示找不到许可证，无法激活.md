# 第15章　Office 提示找不到许可证，无法激活

> 所属部分：第三部分　常见问题和解决办法 ｜ 预计阅读：20 分钟 ｜ 适合：员工、IT 管理员
>
> 出问题的环节：环节五，流程图第 5-1、5-2 步（第 2 章 2.2 节）｜按现象查找见[第三部分导读](第三部分导读-故障定位.md)

## 这一章解决什么问题

Office 已经装好，账号也能登录，但 Word、Excel 提示找不到许可证、需要激活，或者只能查看不能编辑。这一章说明为什么「能登录」不等于「有授权」，以及员工和 IT 分别怎么处理。

## 开始之前

- 先读第 9 章 9.1、9.6 节，知道许可证挂在云端账号上。
- 准备好查看 `dsregcmd /status`（第 7 章）。

## 15.1 现象

| 在哪里看 | 看到什么（文字以实际显示为准） |
|---|---|
| 打开 Word 时 | 顶部出现黄色或红色提示条，例如「需要激活」「无法验证许可证」「找不到许可证」 |
| 「文件」→「帐户」 | 「产品信息」下没有「订阅产品」，或显示「产品需要激活」「未经许可的产品」 |
| 使用中 | 能打开、查看、打印文档，但不能编辑和新建 |

![Word 提示需要激活](images/ch15-01-需要激活.png)

*示意图，与真实界面可能有细节差异*

## 15.2 原因

| 原因 | 怎么判断 | 谁处理 |
|---|---|---|
| 账号没有分配 E3，或 E3 里「Microsoft 365 企业应用版」被关掉了 | 门户「订阅」里没有对应项（第 9 章 9.4 节） | IT |
| Word 登录的不是工作账号（例如 QQ 邮箱、outlook.com 等个人 Microsoft 账号，或别的公司账号） | 「文件」→「帐户」→「用户信息」里不是 `zhangsan@sample.com.cn`；常伴有「再创建和编辑 N 天」「购买 Microsoft 365」「开始免费试用」的提示 | 员工（本章常见问题） |
| 装的是消费者版 Office（家庭版、个人版、家庭和学生版，多为新电脑预装） | 「文件」→「帐户」→「关于 Word」里产品名称不是 Microsoft 365 企业应用版 | IT 卸载后安装企业应用版（第 9 章） |
| 许可证刚分配，还没生效 | IT 刚分配不久；IT 用 PowerShell 查到 `PendingInput` 等状态（第 9 章 9.5 节） | 多数情况等待，最长可能要 24 小时；`PendingActivation` 要管理员手动处理（第 9 章 9.5 节的表） |
| 激活地址连不上 | 第 4 章测试 `officeclient.microsoft.com`、`activation.sls.microsoft.com` 不通 | IT |
| 电脑上残留了旧的激活信息 | 换过账号、从别的版本升级过 | IT |
| 用本机账户登录 Windows，被公司策略拦截 | `whoami` 显示 `电脑名\账户名`；登录报 AADSTS53000、53001、53003 | 员工改用域账号登录（第 22 章） |

`dsregcmd /status` 里 `AzureAdPrt : YES` 只说明「你是谁」已经确认，**不能**说明有许可证（第 3 章 3.4 节）。

## 15.3 处理步骤

```mermaid
graph TB
  A["① 确认 Word 账号和产品<br/>确认用域账号登录 Windows"]
  B["② 门户里确认有许可证"]
  Q{"门户里有<br/>企业应用版吗"}
  R1["③ IT 分配许可证<br/>分配后重开 Office"]
  C["④ 注销 Office 再登录"]
  D["⑤ 测试激活地址"]
  E["⑥ 仍不行交给 IT<br/>重置激活状态"]
  A --> B --> Q
  Q -->|没有| R1
  Q -->|有| C --> D --> E
```

### 第 1 步：确认账号、产品和 Windows 登录方式（谁来做：员工）

1. 打开 Word →「文件」→「帐户」，看「用户信息」。
2. 在同一页点「关于 Word」，看最上面的产品名称。
3. 点「开始」，输入 `cmd`，点「命令提示符」，运行：

```text
C:\Users\zhangsan> whoami
```

**看到什么算做对**：

| 检查项 | 应该是 | 不是时 |
|---|---|---|
| 用户信息 | `zhangsan@sample.com.cn` | 点「注销」，关闭所有 Office 程序，重新打开 Word，用工作账号登录（本章常见问题） |
| 产品名称 | Microsoft 365 企业应用版（Microsoft 365 Apps for enterprise） | 家庭版、个人版等消费者版：请 IT 卸载后安装企业应用版（第 9 章 9.3 节） |
| `whoami` 显示 | `sample\zhangsan`（域账号） | 显示 `zhangsan-pc\…` 是本机账户，见第 22 章 |

### 第 2 步：确认账号有许可证（谁来做：员工）

1. 打开 `https://portal.partner.microsoftonline.cn` → 右上角头像 →「查看帐户」→「订阅」。

**看到什么算做对**：有 Microsoft 365 E3 或 Office 365 E3，并且包含「Microsoft 365 企业应用版」。没有的话，告诉 IT：「我的账号 zhangsan@sample.com.cn 门户里看不到 Microsoft 365 企业应用版，请分配。」

### 第 3 步：IT 分配许可证（谁来做：IT 管理员）

1. Microsoft 365 管理中心 →「用户」→「活动用户」→ 张三 →「许可证和应用」。
2. 勾选 E3，展开「应用」，确认「Microsoft 365 企业应用版」已勾选，点「保存更改」。
3. 用 PowerShell 确认（第 9 章 9.5 节）：`OFFICESUBSCRIPTION` 的 `ProvisioningStatus`。

**看到什么算做对**：`ProvisioningStatus` 为 `Success`。刚分配时可能显示 `PendingInput`，属于正在开通，等一段时间（最长 24 小时）再查；显示 `PendingActivation`、`Error` 等其他值时，按第 9 章 9.5 节的表处理，不要只是等。`Success` 后请员工关闭所有 Office 程序重新打开。

### 第 4 步：注销 Office 再登录（谁来做：员工）

1. Word →「文件」→「帐户」→「注销」。
2. 关闭所有 Office 程序（包括 Outlook、Teams 里打开的 Office 文件）。
3. 重新打开 Word，按提示用 `zhangsan@sample.com.cn` 登录。

**看到什么算做对**：「产品信息」下显示「订阅产品」「Microsoft 365 企业应用版」「属于: zhangsan@sample.com.cn」。

### 第 5 步：测试激活地址（谁来做：员工）

按第 4 章 4.3 节运行测试，重点看：

- `officeclient.microsoft.com`
- `activation.sls.microsoft.com`
- `login.partner.microsoftonline.cn`

**看到什么算做对**：都是 `True`。有 `False` 时，如果公司上网要走代理，先按第 4 章 4.3 节第 3 步用浏览器测试（`Test-NetConnection` 不走代理，`False` 不一定是真的不通）；浏览器也打不开，再把结果发给 IT 检查防火墙和代理。

### 第 6 步：重置激活状态（谁来做：IT 管理员）

如果以上都正常仍然激活不了，可能是电脑上残留了旧的激活信息。按微软官方《重置 Microsoft 365 企业应用版的激活状态》清理，然后让员工重新打开 Office 登录。官方给出的方法：

| 方法 | 说明 |
|---|---|
| Windows「获取帮助」应用里的 Microsoft 365 激活疑难解答，或它的命令行版 `GetHelpCmd.exe` | 自动完成。原来的「Microsoft 支持和恢复助手」（SaRA）已经弃用，2026 年 3 月 10 日起的 Windows 更新里已经移除，不要再找它。世纪互联版账号是否支持以实际为准，不支持时用下面的脚本 |
| 脚本 `OLicenseCleanup.vbs` 和 `signoutofwamaccounts.ps1` | 从官方文章下载 `OLicenseCleanup.zip` 和 `signoutofwamaccounts.zip`，解压到同一个文件夹，在员工电脑上以管理员身份运行 `OLicenseCleanup.vbs`（同一文件夹里的 `signoutofwamaccounts.ps1` 会被自动执行）。清除 Office 许可证、缓存的账号和 WAM 里与 Office 关联的账号。官方说明 `signoutofwamaccounts.ps1` 在混合加入的电脑上不影响单点登录和设备状态 |
| 脚本 `WPJCleanUp.cmd` | 只在电脑「已加入工作区」（Entra 注册）时才需要。混合加入的电脑不要随意运行，先按第 11 章处理双重状态 |

清理会注销 Office 里的所有账号，员工要重新登录。

## 15.4 怎样算处理好

- Word「文件」→「帐户」显示订阅产品并属于工作账号。
- 顶部不再出现激活提示，可以正常编辑和保存。

## 15.5 怎样预防

- 安装 Office 前完成第 9 章 9.3 节的 5 项检查，特别是第 ① 项许可证。
- IT 给新员工分配 E3 时，确认「Microsoft 365 企业应用版」没有被关掉。
- Office 里不要登录个人 Microsoft 账号或别的公司账号。

## ⚠ 常见问题

### Word 登录了个人账号，提示「再创建和编辑 5 天」

**现象**：Word 顶部提示「Word 未激活。若要无中断地继续使用 Word，请在某日期之前激活」；弹窗写着「再创建和编辑 5 天」「已经以 xxx@qq.com 身份登录」，下面有「购买 Microsoft 365」「开始免费试用」「我有产品密钥」（文字以实际显示为准）。「文件」→「帐户」→「用户信息」里是 QQ 邮箱、outlook.com 等个人账号。

**原因**：Word 用个人 Microsoft 账号去找许可证。公司的 E3 许可证在工作账号上，个人账号没有订阅。Word 先给几天可以编辑的宽限期，到期后只能查看和打印（功能受限模式，第 20 章）。弹窗里的购买和试用是给个人账号的，和公司无关。

**处理步骤**：

1. 关掉弹窗，**不要**点「购买 Microsoft 365」「开始免费试用」，也不用输入产品密钥。
2. Word →「文件」→「帐户」→「用户信息」下点「注销」，注销个人账号。
3. 如果「设置」→「帐户」→「电子邮件和帐户」里也有这个个人账号，选中它 →「删除」（第 17 章第 4 步），否则下次打开 Office 可能又自动用它登录。
4. 关闭所有 Office 程序（包括 Outlook、Excel），重新打开 Word，用工作账号登录。
5. 「文件」→「帐户」→「关于 Word」看产品名称。如果是家庭版、个人版、家庭和学生版，说明装的是消费者版，请 IT 卸载后安装企业应用版（第 9 章 9.3 节）。

**怎样算处理好**：「产品信息」显示「订阅产品　Microsoft 365 企业应用版」「属于: zhangsan@sample.com.cn」，不再出现购买、试用、剩余天数的提示。

**怎样预防**：公司电脑上的 Office、Teams、OneDrive 只登录工作账号，不要登录个人的 QQ 邮箱、outlook.com 等 Microsoft 账号。

### IT 已经分配了许可证，Office 还是提示找不到

**现象**：IT 说已经分配，门户「订阅」里也能看到，Word 仍提示激活。

**原因**：Office 还在用打开时拿到的旧状态，没有重新检查。

**处理步骤**：

1. 关闭所有 Office 程序。
2. 重新打开 Word，必要时按第 5 步注销再登录。

**怎样算处理好**：Word 显示订阅产品。

**怎样预防**：IT 分配许可证后通知员工重开 Office。

## 📌 一句话总结

能登录不等于有授权；Office 找不到许可证时，先确认 Word 里登录的是工作账号、门户里有「Microsoft 365 企业应用版」，没有就请 IT 分配，有就测激活地址并注销重登，最后由 IT 重置激活状态。

## 参考资料

- [Microsoft 365 应用版中的许可和激活概述](https://learn.microsoft.com/zh-cn/microsoft-365-apps/licensing-activation/overview-licensing-activation-microsoft-365-apps)（2026-12 查阅）
- [重置Microsoft 365 企业应用版的激活状态](https://learn.microsoft.com/zh-cn/office/troubleshoot/activation/reset-office-365-proplus-activation-state)（2026-12 查阅）
- [Command line version of Get Help](https://learn.microsoft.com/en-us/troubleshoot/microsoft-365/admin/miscellaneous/get-help-command-line-overview)（2026-12 查阅）
- [Microsoft Support and Recovery Assistant (SaRA) command-line utility removal from Windows](https://support.microsoft.com/en-us/servicing/os/windows/docs/2026/03/microsoft-support-and-recovery-assistant-sara-command-line-utility-removal-from-windows)（2026-12 查阅）
- [URLs and IP address ranges for Microsoft 365 operated by 21Vianet](https://learn.microsoft.com/en-us/microsoft-365/networking/urls-and-ip-address-ranges-21vianet)（2026-12 查阅）

## 下一章

[第16章　门户里找不到「安装 Office」按钮](第16章-门户里找不到「安装Office」按钮.md)：还没装 Office、又找不到安装入口时怎么办。
