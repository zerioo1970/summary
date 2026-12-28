# 第15章　Office 提示找不到许可证，无法激活

> 所属部分：第三部分　常见问题和解决办法 ｜ 预计阅读：15 分钟 ｜ 适合：员工、IT 管理员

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
| Word 登录的不是工作账号（例如个人 Microsoft 账户、别的公司账号） | 「文件」→「帐户」→「用户信息」里不是 `zhangsan@sample.com.cn` | 员工 |
| 许可证刚分配，还没生效 | IT 刚分配不久 | 等一会儿 |
| 激活地址连不上 | 第 4 章测试 `officeclient.microsoft.com`、`activation.sls.microsoft.com` 不通 | IT |
| 已激活的电脑超过 5 台 | 门户「应用和设备」里已有 5 台电脑 | 员工（第 21 章） |
| 电脑上残留了旧的激活信息 | 换过账号、从别的版本升级过 | IT |
| 用本机账户登录 Windows，被公司策略拦截 | `whoami` 显示 `电脑名\账户名`；登录报 AADSTS53000、53001、53003 | 员工改用域账号登录（第 22 章） |

`dsregcmd /status` 里 `AzureAdPrt : YES` 只说明「你是谁」已经确认，**不能**说明有许可证（第 3 章 3.4 节）。

## 15.3 处理步骤

```mermaid
graph TB
  A["① Word 里确认登录的是工作账号"]
  B["② 门户里确认有许可证"]
  Q{"门户里有<br/>企业应用版吗"}
  R1["找 IT 分配许可证<br/>分配后重开 Office"]
  C["③ 测试激活地址"]
  D["④ 注销 Office 再登录"]
  E["⑤ 仍不行交给 IT<br/>重置激活状态"]
  A --> B --> Q
  Q -->|没有| R1
  Q -->|有| C --> D --> E
```

### 第 1 步：确认 Word 登录的是工作账号（谁来做：员工）

1. 打开 Word →「文件」→「帐户」。
2. 看「用户信息」。

**看到什么算做对**：是 `zhangsan@sample.com.cn`。不是的话，点「注销」，关闭所有 Office 程序，重新打开 Word，用工作账号登录。

### 第 2 步：确认账号有许可证（谁来做：员工）

1. 打开 `https://portal.partner.microsoftonline.cn` → 右上角头像 →「查看帐户」→「订阅」。

**看到什么算做对**：有 Microsoft 365 E3 或 Office 365 E3，并且包含「Microsoft 365 企业应用版」。没有的话，告诉 IT：「我的账号 zhangsan@sample.com.cn 门户里看不到 Microsoft 365 企业应用版，请分配。」

### 第 3 步：IT 分配许可证（谁来做：IT 管理员）

1. Microsoft 365 管理中心 →「用户」→「活动用户」→ 张三 →「许可证和应用」。
2. 勾选 E3，展开「应用」，确认「Microsoft 365 企业应用版」已勾选，点「保存更改」。
3. 用 PowerShell 确认（第 9 章 9.5 节）：`OFFICESUBSCRIPTION` 的 `ProvisioningStatus` 为 `Success`。

**看到什么算做对**：`ProvisioningStatus` 为 `Success`。之后请员工关闭所有 Office 程序，过一会儿重新打开。

### 第 4 步：测试激活地址（谁来做：员工）

按第 4 章 4.3 节运行测试，重点看：

- `officeclient.microsoft.com`
- `activation.sls.microsoft.com`
- `login.partner.microsoftonline.cn`

**看到什么算做对**：都是 `True`。有 `False` 时，把结果发给 IT 检查防火墙和代理。

### 第 5 步：注销 Office 再登录（谁来做：员工）

1. Word →「文件」→「帐户」→「注销」。
2. 关闭所有 Office 程序（包括 Outlook、Teams 里打开的 Office 文件）。
3. 重新打开 Word，按提示用 `zhangsan@sample.com.cn` 登录。

**看到什么算做对**：「产品信息」下显示「订阅产品」「Microsoft 365 企业应用版」「属于: zhangsan@sample.com.cn」。

### 第 6 步：重置激活状态（谁来做：IT 管理员）

如果以上都正常仍然激活不了，可能是电脑上残留了旧的激活信息。按微软官方《重置 Microsoft 365 企业应用版的激活状态》的方法清理（官方提供 OLicenseCleanup 等脚本），然后让员工重新打开 Office 登录。

## 15.4 怎样算处理好

- Word「文件」→「帐户」显示订阅产品并属于工作账号。
- 顶部不再出现激活提示，可以正常编辑和保存。

## 15.5 怎样预防

- 安装 Office 前完成第 9 章 9.3 节的 5 项检查，特别是第 ① 项许可证。
- IT 给新员工分配 E3 时，确认「Microsoft 365 企业应用版」没有被关掉。
- Office 里不要登录个人 Microsoft 账户或别的公司账号。

## ⚠ 常见问题

### Word 里同时登录了个人账户和工作账号

**现象**：「文件」→「帐户」→「切换帐户」里同时有个人邮箱和工作账号，激活时用的是个人邮箱。

**原因**：以前在这台电脑上用个人 Microsoft 账户登录过 Office。

**处理步骤**：

1. 「切换帐户」里选工作账号。
2. 「帐户」页「注销」个人账户。
3. 关闭所有 Office 程序后重新打开。

**怎样算处理好**：「用户信息」和「属于:」都是工作账号。

**怎样预防**：公司电脑上的 Office 只登录工作账号。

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
- [由世纪互联运营的 Microsoft 365 运营的 由世纪互联运营的 Microsoft 365 的 URL 和 IP 地址范围](https://learn.microsoft.com/zh-cn/microsoft-365/enterprise/urls-and-ip-address-ranges-21vianet)（2026-12 查阅）

## 下一章

[第16章　门户里找不到「安装 Office」按钮](第16章-门户里找不到「安装Office」按钮.md)：还没装 Office、又找不到安装入口时怎么办。
