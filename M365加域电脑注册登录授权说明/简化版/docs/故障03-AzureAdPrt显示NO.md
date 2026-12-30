# 故障 3　AzureAdPrt 显示 NO

> 出问题的环节：环节三，流程图第 3-2、3-3 步（第 1 章 1.3 节的流程图）

## 现象

| 在哪里看 | 看到什么 |
|---|---|
| `dsregcmd /status` 的 SSO State | `AzureAdPrt : NO`，可能还有 `AcquirePrtDiagnostics : PRESENT` 和一组诊断信息 |
| 使用中 | Office、Teams、OneDrive 要求输入账号密码；Edge 欢迎页没有「选择帐户」 |

![SSO State 里的 PRT 诊断信息](../../docs/images/ch13-01-PRT诊断.png)

*示意图，与真实界面可能有细节差异*

## 原因

| 原因 | 典型表现 |
|---|---|
| 电脑没有混合加入 | Device State 里 `AzureAdJoined : NO`，SSO State 里根本不会有 PRT |
| 设备在云端被禁用或删除 | Device Details 里 `DeviceAuthStatus` 显示 FAILED |
| 密码不对、账号被禁用或锁定 | 诊断信息里 `Server Error Description` 是 AADSTS50126、50057、50053 等 |
| 网络连不上登录地址 | 诊断信息里 `HTTP Error` 不是 `0x0`，例如 `0x2ee2`（超时）、`0x2efd`（无法连接） |
| 登录 Windows 时没联网 | 没有诊断信息，`AzureAdPrtUpdateTime` 很旧或没有 |
| 使用 AD FS 时 AD FS 有问题 | 诊断信息里的 `Endpoint URI` 是公司的 AD FS 地址 |
| TPM 被清除或出故障（更新过 BIOS、清除过 TPM、修过主板） | `DeviceAuthStatus` 可能是 FAILED，或诊断信息里有和密钥、TPM 有关的错误；找 IT，通常要在管理员命令提示符运行 `dsregcmd /leave` 后重新加入（故障 4） |

## 处理步骤

```mermaid
graph TB
  A["① 看 Device State"]
  Q1{"AzureAdJoined<br/>是 YES 吗"}
  R1["先按故障 4<br/>完成混合加入"]
  B["② 看 DeviceAuthStatus"]
  Q2{"是 SUCCESS 吗"}
  R2["找 IT：设备被禁用或删除"]
  C["③ 看 PRT 诊断信息<br/>按错误说明处理"]
  A --> Q1
  Q1 -->|否| R1
  Q1 -->|是| B --> Q2
  Q2 -->|否| R2
  Q2 -->|是| C
```

#### 第 1 步：看 Device State（谁来做：员工）

运行 `dsregcmd /status`，看最上面的 Device State 段。

**看到什么算做对**：`AzureAdJoined : YES`、`DomainJoined : YES`。如果 `AzureAdJoined : NO`，说明还没完成混合加入，先按故障 4 处理；混合加入完成后 PRT 通常就有了。

#### 第 2 步：看 DeviceAuthStatus（谁来做：员工）

在 Device Details 段找 `DeviceAuthStatus`。

| 显示 | 含义 | 怎么办 |
|---|---|---|
| `SUCCESS` | 设备在云端存在并已启用 | 继续第 3 步 |
| `FAILED. Device is either disabled or deleted` | 云端记录被禁用或删除 | 找 IT：先看本地 AD 里 `ZHANGSAN-PC` 计算机对象有没有被禁用，是的话在 AD 里启用并等同步（混合加入设备的启用状态以本地 AD 为准，只在云端启用，下次同步又会被改回）；只在云端被禁用的，在 Entra 管理中心启用。已删除时，在管理员命令提示符运行 `dsregcmd /leave`，重启后重新注册，要等同步完成（故障 4） |
| `FAILED. ERROR` | 检查没能运行，一般是网络问题 | 按完整版第 4 章检查网络 |

#### 第 3 步：看 PRT 诊断信息（谁来做：员工）

在 SSO State 段找 `Server Error Description`、`HTTP Error`、`Endpoint URI` 这几行。

![常见错误说明和处理办法](../../docs/images/ch13-02-错误对照.png)

*示意图，与真实界面可能有细节差异*

| 看到 | 原因 | 处理 |
|---|---|---|
| `AADSTS50126`（invalid username or password） | 密码不对。使用密码哈希同步时，常见于刚改密码、云端还没同步到新密码 | 使用密码哈希同步：等 5 分钟后注销，用新密码重新登录；仍不行找 IT 查同步。使用 AD FS：多半就是密码输错了 |
| `AADSTS50034`（account does not exist） | 云端找不到这个账号 | 找 IT：账号没同步，或 UPN 后缀不对（完整版第 5 章、故障 8） |
| `AADSTS50057`（account is disabled） | 云端账号被禁用 | 找 IT |
| `AADSTS50053`（account is locked） | 两种可能：输错账号或密码次数太多被临时锁定；或者登录请求来自有恶意活动记录的 IP 地址，被云端拦截 | 等一段时间再试；仍不行找 IT，在登录日志里看是哪一种（换了网络后才出现的，多半是 IP 被拦截） |
| `AADSTS50155`、`AADSTS135011`（设备验证失败、设备被禁用） | 云端设备记录有问题 | 找 IT，按第 2 步处理 |
| `HTTP Error` 不是 `0x0` | 电脑连不上 `Endpoint URI` 里的地址 | 按完整版第 4 章测试网络；公司有代理时请 IT 检查 |
| `Endpoint URI` 是公司 AD FS 地址 | AD FS 服务器或它的 WS-Trust 端点有问题 | 找 IT 检查 AD FS |
| 没有任何诊断信息 | 多数是登录时没联网，或者还没到下一次续订 | 做第 4 步 |

#### 第 4 步：重新登录一次（谁来做：员工）

1. 确认电脑已经联网，能打开 `https://portal.partner.microsoftonline.cn`。
2. 注销 Windows，用域账号和密码重新登录（不要用 PIN，先用密码试一次。刚改过密码或 PIN 有问题时，用密码登录能让 Windows 用新密码重新向云端申请 PRT）。
3. 等 1–2 分钟，再运行 `dsregcmd /status`。

**看到什么算做对**：`AzureAdPrt : YES`，`AzureAdPrtUpdateTime` 是刚才的时间（UTC，加 8 小时是北京时间）。

#### 第 5 步：仍然不行，把信息交给 IT（谁来做：员工）

在普通命令提示符里运行，把结果保存到 `C:\Users\你的用户名\dsreg.txt`：

```text
C:\Users\zhangsan> dsregcmd /status > %USERPROFILE%\dsreg.txt
```

把 `C:\Users\zhangsan\dsreg.txt` 发给 IT，并说明问题从什么时候开始、之前做过什么（例如改过密码、执行过 `dsregcmd /leave`）。

#### 第 6 步：IT 排查（谁来做：IT 管理员）

1. 在 Entra 管理中心「设备」里确认这台电脑只有一条混合记录，并且已启用。
2. 在 Entra 管理中心「Entra ID」（旧版界面叫「标识」）→「用户」→ 张三 →「登录日志」（或「监视和运行状况」→「登录日志」）里，用 dsreg.txt 中的时间和 `Correlation ID` 查找失败记录，看详细原因。「交互式用户登录」和「非交互式用户登录」两个选项卡都要看，登录 Windows 时申请 PRT 的记录可能在非交互式里；没有 Entra ID P1 的租户只能查最近几天的记录（保留天数以实际为准）。
3. 使用 AD FS 时，检查 `usernamemixed`、`windowstransport` 等 WS-Trust 端点是否启用。

## 怎样算处理好

- `AzureAdPrt : YES`，更新时间是最近的。
- Office、Teams、OneDrive 不再要求输入密码；用 Edge 打开门户不要求输入密码。

预防措施和更多相关情况，见完整版[第 13 章](../../docs/第13章-AzureAdPrt显示NO.md)。
