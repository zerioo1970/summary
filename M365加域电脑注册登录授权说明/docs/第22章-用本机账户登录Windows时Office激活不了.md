# 第22章　用本机账户登录 Windows 时 Office 激活不了

> 所属部分：第三部分　常见问题和解决办法 ｜ 预计阅读：15 分钟 ｜ 适合：员工、IT 管理员

## 这一章解决什么问题

同一台公司电脑，用域账号 `SAMPLE\zhangsan` 登录 Windows 时，Office 自动激活；换成本机账户（例如 `ZHANGSAN-PC\admin`）登录后，在 Word 里手动输入工作账号也激活不了，或者登录时报错。这一章说明原因、怎样确认是哪一种原因，以及正确的做法。

## 开始之前

- 先读第 7 章（PRT 怎样产生）和第 8 章 8.5 节（「允许我的组织管理我的设备」）。
- 本章讲的原因是按常见的公司配置推断的。你们公司实际用了哪些策略，以 IT 在登录日志里查到的为准。

## 22.1 现象

| 在哪里看 | 用域账号登录 Windows | 用本机账户登录 Windows |
|---|---|---|
| 打开 Word | 自动登录工作账号，显示已激活 | 提示登录或激活 |
| 在 Word 里手动输入 `zhangsan@sample.com.cn` | 不需要 | 报错，或登录后仍然显示需要激活 |
| `dsregcmd /status` 的 SSO State | `AzureAdPrt : YES` | `AzureAdPrt : NO`，或没有 SSO State 的内容 |

手动登录时常见的报错代码（文字以实际显示为准）：

| 代码 | 含义 |
|---|---|
| `AADSTS53000` | 条件访问要求设备合规（在 Intune 里注册并符合合规策略），当前设备不满足 |
| `AADSTS53001` | 条件访问要求混合加入（加域）的设备。用本机账户登录时，请求里带不上设备身份，所以即使电脑已经加域也会报这个错 |
| `AADSTS53003` | 被条件访问策略阻止 |
| 提示组织不允许此设备注册 | 点了「允许我的组织管理我的设备」后，注册被阻止 |

![手动登录时被条件访问拦截](images/ch22-01-登录被拦截.png)

*示意图，与真实界面可能有细节差异*

### 怎样确认自己是用哪种账户登录的

在普通命令提示符里运行 `whoami`：

```text
C:\Users\admin> whoami
zhangsan-pc\admin

C:\Users\admin> whoami /upn
错误: 无法获取用户主体名称(UPN)，因为当前登录的用户不是域用户。
```

（错误文字以实际显示为准。）

![域账号和本机账户的 whoami 对照](images/ch22-02-whoami对照.png)

*示意图，与真实界面可能有细节差异*

| 显示 | 说明 |
|---|---|
| `sample\zhangsan`，`whoami /upn` 显示 `zhangsan@sample.com.cn` | 域账号，正常 |
| `zhangsan-pc\admin`（反斜杠前面是电脑名），`whoami /upn` 报错 | 本机账户 |

也可以看「设置」→「帐户」→「你的信息」：本机账户会显示「本地帐户」。

## 22.2 原因

### 原因一：本机账户拿不到 PRT，Office 不能自动激活

PRT 只在用**同步到云端的账号**（域账号）登录 Windows 时发放，并且和这台电脑的混合加入身份绑在一起（第 7 章）。本机账户在云端不存在，登录时拿不到 PRT。所以 Office 不能像在域账号下那样自动登录，只能手动输入工作账号。

### 原因二：公司的条件访问要求「公司电脑」，手动登录证明不了

条件访问（Conditional Access）是 Entra ID 的一项功能，可以规定「只有满足条件的设备才能访问 Office、邮件等服务」，例如要求设备已混合加入或已标记为合规。它需要 Microsoft Entra ID P1；世纪互联版 Microsoft 365 E3 包含 P1（第 9 章 9.2 节），所以公司用这类策略很常见。公司用的是 Office 365 E3（不含 P1）时，就没有条件访问，主要是原因一和原因三。

在本机账户下手动登录时，没有 PRT，登录请求里带不上「这是一台混合加入的公司电脑」的证明。云端把它当作不明设备，按策略拒绝，Office 就激活不了。报错代码通常是 `AADSTS53000`、`AADSTS53001` 或 `AADSTS53003`。

### 原因三：公司阻止了 Entra 注册

手动登录后弹出「保持登录到你的所有应用」时：

| 选择 | 结果 |
|---|---|
| 勾着「允许我的组织管理我的设备」点「确定」 | Windows 尝试把这台电脑 Entra 注册。公司下发了 `BlockAADWorkplaceJoin`，或 Intune 禁止注册，就会报错；即使没被拦住，也会产生第 11 章的双重状态 |
| 点「否，仅登录此应用」 | 不注册，但仍然证明不了设备身份，又会被原因二的条件访问拦住 |

公司下发了 `BlockAADWorkplaceJoin`，或者有要求公司设备的条件访问时，这一步报错是预期结果。

另外要注意：在本机账户下产生的「已注册」状态，Windows 不会自动清除（自动清除只针对域账号）。要在本机账户下按第 11 章 11.3 节第 2 步手动断开，再请 IT 删除云端记录。

### 补充：激活是按 Windows 用户分开的

本机账户和域账号是两个不同的 Windows 用户，各自有自己的 Office 登录和激活状态。域账号下已经激活，不代表本机账户下也激活了。在本机账户下另外激活成功的话，可能在门户的设备列表里多出一条记录（以实际显示为准，每人 5 台的规定见第 21 章）。

```mermaid
graph TB
  A["用本机账户登录 Windows"]
  B["拿不到 PRT<br/>Office 不能自动激活"]
  C["在 Word 里手动登录工作账号"]
  Q{"公司有要求公司电脑的<br/>条件访问吗"}
  R1["被拒绝<br/>AADSTS53000、53001、53003"]
  R2["可以激活<br/>但单独占用一个激活名额"]
  A --> B --> C --> Q
  Q -->|有| R1
  Q -->|没有| R2
```

## 22.3 处理步骤

### 第 1 步：改用域账号登录 Windows（谁来做：员工）

1. 「开始」→ 头像 →「注销」。
2. 在登录界面点左下角「其他用户」，输入 `SAMPLE\zhangsan`（或 `zhangsan@sample.com.cn`）和域密码。
3. 不在公司内网、又是第一次在这台电脑上用这个域账号登录时，电脑没有缓存的凭据，连不上域控制器就登录不了。这时要用支持在登录前连接的 VPN（见本章常见问题），否则回公司完成第一次登录。

**看到什么算做对**：`whoami` 显示 `sample\zhangsan`。

### 第 2 步：确认 PRT 并打开 Office（谁来做：员工）

1. 普通命令提示符运行 `dsregcmd /status`，确认 `AzureAdPrt : YES`（不是就看第 13 章）。
2. 打开 Word →「文件」→「帐户」。

**看到什么算做对**：「产品信息」显示订阅产品，属于 `zhangsan@sample.com.cn`。

### 第 3 步：确实需要在本机账户下用 Office 时，交给 IT（谁来做：员工）

1. 在本机账户下手动登录 Word，把报错窗口截图，记下 `AADSTS` 代码、「关联 ID」和时间。
2. 把截图和使用原因（例如这台是多人共用的电脑）交给 IT。

### 第 4 步：IT 查登录日志（谁来做：IT 管理员）

1. Entra 管理中心 `https://entra.microsoftonline.cn` →「Entra ID」（旧版界面叫「标识」）→「用户」→ 张三 →「登录日志」（或「监视和运行状况」→「登录日志」）。
2. 按时间或关联 ID 找到这次失败的登录，打开「条件访问」页，看是哪条策略、因为什么条件拦截的。
3. 按公司规定决定：
   - 保持现状，要求员工用域账号登录（推荐）。
   - 多人共用的电脑，评估共享计算机激活（世纪互联版服务说明里 Office 365 E3 支持；Microsoft 365 E3 是否支持，请向世纪互联确认）。
   - 确有需要时调整策略的适用范围，并评估安全影响。

**看到什么算做对**：IT 能说清楚是哪条策略拦的，并给出处理决定。

## 22.4 怎样算处理好

- 员工日常用域账号登录 Windows，`whoami` 显示 `sample\zhangsan`，`AzureAdPrt : YES`。
- Office 在域账号下显示已激活，属于工作账号。
- 有特殊需要的电脑，IT 已经给出明确的处理方式。

## 22.5 怎样预防

| 谁 | 做什么 |
|---|---|
| 员工 | 日常办公一律用域账号登录 Windows；本机账户留给 IT 维护用 |
| 员工 | 本机账户下不要登录工作账号；遇到「允许我的组织管理我的设备」选「否，仅登录此应用」并退出 |
| IT | 在入职文档里写明必须用域账号登录；本机管理员账户不发给员工日常使用 |
| IT | 多人共用的电脑提前规划授权方式 |

## ⚠ 常见问题

### 在家开机，用域账号登录提示「没有可用的登录服务器」

**现象**：在家想改用域账号登录，提示当前没有可用的登录服务器。

**原因**：这个域账号从来没有在这台电脑上登录过，电脑没有缓存凭据；在家又连不上公司的域控制器。

**处理步骤**：

1. 用能登录的账户进入系统，连上公司 VPN。
2. 按 IT 的说明在登录前连接 VPN（有的 VPN 客户端支持在 Windows 登录界面连接），再用域账号登录；或者回公司后完成第一次登录。

**怎样算处理好**：能用域账号登录，之后在家也能用缓存凭据登录。

**怎样预防**：新电脑在公司内网用域账号完成第一次登录（第 4 章常见问题）。

### 本机账户下以前能激活，现在不行了

**现象**：以前在本机账户下手动登录 Word 能用，最近开始报错。

**原因**：IT 新上线或调整了条件访问策略，或者开始阻止 Entra 注册；也可能是以前那次登录在本机账户下产生了 registered 记录，被 IT 清理掉了（第 11 章）。

**处理步骤**：

1. 改用域账号登录 Windows（22.3 节第 1 步）。
2. 确需继续使用本机账户时，按 22.3 节第 3 步交给 IT。

**怎样算处理好**：在域账号下 Office 正常激活。

**怎样预防**：关注 IT 关于安全策略调整的通知。

## 📌 一句话总结

本机账户登录 Windows 时拿不到 PRT，Office 不能自动激活；手动登录又证明不了「这是公司电脑」，会被要求公司设备的条件访问或注册限制拦住。日常请用域账号登录，确有需要再交给 IT 查登录日志处理。

## 参考资料

- [了解 Microsoft Entra ID 中的主刷新令牌（PRT）](https://docs.azure.cn/zh-cn/entra/identity/devices/concept-primary-refresh-token)（2026-12 查阅）
- [规划 Microsoft Entra 混合连接部署](https://docs.azure.cn/zh-cn/entra/identity/devices/hybrid-join-plan)（2026-12 查阅）
- [由世纪互联运营的 Microsoft 365 - Service Descriptions](https://learn.microsoft.com/zh-cn/office365/servicedescriptions/office-365-platform-service-description/microsoft-365-operated-by-21vianet)（2026-12 查阅）
- [Microsoft 365 应用版的共享计算机激活概述](https://learn.microsoft.com/zh-cn/microsoft-365-apps/licensing-activation/overview-shared-computer-activation)（2026-12 查阅）
- [Microsoft Entra 身份验证和授权错误代码](https://learn.microsoft.com/zh-cn/entra/identity-platform/reference-error-codes)（2026-12 查阅）
- [排查使用条件访问时的登录问题](https://docs.azure.cn/zh-cn/entra/identity/conditional-access/troubleshoot-conditional-access)（2026-12 查阅）

## 下一章

[第23章　离线安装 Office 和确认 Intune 推送状态](第23章-离线安装Office和确认Intune推送状态.md)：Intune 是否同步完成怎样确认，以及怎样离线安装 Office。
