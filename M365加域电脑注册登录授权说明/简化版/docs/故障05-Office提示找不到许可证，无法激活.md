# 故障 5　Office 提示找不到许可证，无法激活

> 出问题的环节：环节五，流程图第 5-1、5-2 步（第 1 章 1.3 节的流程图）

## 现象

| 在哪里看 | 看到什么（文字以实际显示为准） |
|---|---|
| 打开 Word 时 | 顶部出现黄色或红色提示条，例如「需要激活」「无法验证许可证」「找不到许可证」 |
| 「文件」→「帐户」 | 「产品信息」下没有「订阅产品」，或显示「产品需要激活」「未经许可的产品」 |
| 使用中 | 能打开、查看、打印文档，但不能编辑和新建 |

![Word 提示需要激活](../../docs/images/ch15-01-需要激活.png)

*示意图，与真实界面可能有细节差异*

## 原因

| 原因 | 怎么判断 | 谁处理 |
|---|---|---|
| 账号没有分配 E3，或 E3 里「Microsoft 365 企业应用版」被关掉了 | 门户「订阅」里没有对应项（第 3 章 3.1 节） | IT |
| Word 登录的不是工作账号（例如 QQ 邮箱、outlook.com 等个人 Microsoft 账号，或别的公司账号） | 「文件」→「帐户」→「用户信息」里不是 `zhangsan@sample.com.cn`；常伴有「再创建和编辑 N 天」「购买 Microsoft 365」「开始免费试用」的提示 | 员工（完整版第 15 章常见问题） |
| 装的是消费者版 Office（家庭版、个人版、家庭和学生版，多为新电脑预装） | 「文件」→「帐户」→「关于 Word」里产品名称不是 Microsoft 365 企业应用版 | IT 卸载后安装企业应用版（完整版第 9 章） |
| 许可证刚分配，还没生效 | IT 刚分配不久；IT 用 PowerShell 查到 `PendingInput` 等状态（完整版第 9 章 9.5 节） | 多数情况等待，最长可能要 24 小时；`PendingActivation` 要管理员手动处理（完整版第 9 章 9.5 节的表） |
| 激活地址连不上 | 完整版第 4 章测试 `officeclient.microsoft.com`、`activation.sls.microsoft.com` 不通 | IT |
| 电脑上残留了旧的激活信息 | 换过账号、从别的版本升级过 | IT |
| 用本机账户登录 Windows，被公司策略拦截 | `whoami` 显示 `电脑名\账户名`；登录报 AADSTS53000、53001、53003 | 员工改用域账号登录（故障 12） |

`dsregcmd /status` 里 `AzureAdPrt : YES` 只说明「你是谁」已经确认，**不能**说明有许可证（完整版第 3 章 3.4 节）。

## 处理步骤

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

#### 第 1 步：确认账号、产品和 Windows 登录方式（谁来做：员工）

1. 打开 Word →「文件」→「帐户」，看「用户信息」。
2. 在同一页点「关于 Word」，看最上面的产品名称。
3. 点「开始」，输入 `cmd`，点「命令提示符」，运行：

```text
C:\Users\zhangsan> whoami
```

**看到什么算做对**：

| 检查项 | 应该是 | 不是时 |
|---|---|---|
| 用户信息 | `zhangsan@sample.com.cn` | 点「注销」，关闭所有 Office 程序，重新打开 Word，用工作账号登录（完整版第 15 章常见问题） |
| 产品名称 | Microsoft 365 企业应用版（Microsoft 365 Apps for enterprise） | 家庭版、个人版等消费者版：请 IT 卸载后安装企业应用版（第 3 章 3.1 节） |
| `whoami` 显示 | `sample\zhangsan`（域账号） | 显示 `zhangsan-pc\…` 是本机账户，见故障 12 |

#### 第 2 步：确认账号有许可证（谁来做：员工）

1. 打开 `https://portal.partner.microsoftonline.cn` → 右上角头像 →「查看帐户」→「订阅」。

**看到什么算做对**：有 Microsoft 365 E3 或 Office 365 E3，并且包含「Microsoft 365 企业应用版」。没有的话，告诉 IT：「我的账号 zhangsan@sample.com.cn 门户里看不到 Microsoft 365 企业应用版，请分配。」

#### 第 3 步：IT 分配许可证（谁来做：IT 管理员）

1. Microsoft 365 管理中心 →「用户」→「活动用户」→ 张三 →「许可证和应用」。
2. 勾选 E3，展开「应用」，确认「Microsoft 365 企业应用版」已勾选，点「保存更改」。
3. 用 PowerShell 确认（完整版第 9 章 9.5 节）：`OFFICESUBSCRIPTION` 的 `ProvisioningStatus`。

**看到什么算做对**：`ProvisioningStatus` 为 `Success`。刚分配时可能显示 `PendingInput`，属于正在开通，等一段时间（最长 24 小时）再查；显示 `PendingActivation`、`Error` 等其他值时，按完整版第 9 章 9.5 节的表处理，不要只是等。`Success` 后请员工关闭所有 Office 程序重新打开。

#### 第 4 步：注销 Office 再登录（谁来做：员工）

1. Word →「文件」→「帐户」→「注销」。
2. 关闭所有 Office 程序（包括 Outlook、Teams 里打开的 Office 文件）。
3. 重新打开 Word，按提示用 `zhangsan@sample.com.cn` 登录。

**看到什么算做对**：「产品信息」下显示「订阅产品」「Microsoft 365 企业应用版」「属于: zhangsan@sample.com.cn」。

#### 第 5 步：测试激活地址（谁来做：员工）

按完整版第 4 章 4.3 节运行测试，重点看：

- `officeclient.microsoft.com`
- `activation.sls.microsoft.com`
- `login.partner.microsoftonline.cn`

**看到什么算做对**：都是 `True`。有 `False` 时，如果公司上网要走代理，先按完整版第 4 章 4.3 节第 3 步用浏览器测试（`Test-NetConnection` 不走代理，`False` 不一定是真的不通）；浏览器也打不开，再把结果发给 IT 检查防火墙和代理。

#### 第 6 步：重置激活状态（谁来做：IT 管理员）

如果以上都正常仍然激活不了，可能是电脑上残留了旧的激活信息。按微软官方《重置 Microsoft 365 企业应用版的激活状态》清理，然后让员工重新打开 Office 登录。官方给出的方法：

| 方法 | 说明 |
|---|---|
| Windows「获取帮助」应用里的 Microsoft 365 激活疑难解答，或它的命令行版 `GetHelpCmd.exe` | 自动完成。原来的「Microsoft 支持和恢复助手」（SaRA）已经弃用，2026 年 3 月 10 日起的 Windows 更新里已经移除，不要再找它。世纪互联版账号是否支持以实际为准，不支持时用下面的脚本 |
| 脚本 `OLicenseCleanup.vbs` 和 `signoutofwamaccounts.ps1` | 从官方文章下载 `OLicenseCleanup.zip` 和 `signoutofwamaccounts.zip`，解压到同一个文件夹，在员工电脑上以管理员身份运行 `OLicenseCleanup.vbs`（同一文件夹里的 `signoutofwamaccounts.ps1` 会被自动执行）。清除 Office 许可证、缓存的账号和 WAM 里与 Office 关联的账号。官方说明 `signoutofwamaccounts.ps1` 在混合加入的电脑上不影响单点登录和设备状态 |
| 脚本 `WPJCleanUp.cmd` | 只在电脑「已加入工作区」（Entra 注册）时才需要。混合加入的电脑不要随意运行，先按故障 1 处理双重状态 |

清理会注销 Office 里的所有账号，员工要重新登录。

## 怎样算处理好

- Word「文件」→「帐户」显示订阅产品并属于工作账号。
- 顶部不再出现激活提示，可以正常编辑和保存。

预防措施和更多相关情况，见完整版[第 15 章](../../docs/第15章-Office提示找不到许可证，无法激活.md)。
