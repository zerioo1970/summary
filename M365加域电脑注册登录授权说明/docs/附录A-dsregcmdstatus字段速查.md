# 附录A　dsregcmd /status 字段速查

## 这个附录有什么用

`dsregcmd /status` 的输出很长。这个附录按段列出常用字段的含义、标准加域电脑（混合加入）应该看到的值，以及不对时看哪一章。字段说明依据微软官方《使用 dsregcmd 命令对设备进行故障排除》。

运行方法：

| 目的 | 怎么运行 |
|---|---|
| 查看自己的状态（日常） | **普通**命令提示符：`C:\Users\zhangsan> dsregcmd /status` |
| 查看加入失败的诊断信息 | **管理员**命令提示符：`C:\Windows\system32> dsregcmd /status` |
| 保存结果发给 IT | 普通命令提示符：`C:\Users\zhangsan> dsregcmd /status > %USERPROFILE%\dsreg.txt`，文件在 `C:\Users\zhangsan\dsreg.txt` |
| 保存加入失败的诊断 | 管理员命令提示符：`C:\Windows\system32> dsregcmd /status > C:\Users\Public\dsreg-admin.txt` |

![dsregcmd /status 输出的六段](images/apxA-01-六段结构.png)

*原理示意图*

## A.1 Device State（设备状态）

| 字段 | 含义 | 标准加域电脑 | 不对时 |
|---|---|---|---|
| `AzureAdJoined` | 是否加入了 Entra ID | `YES` | 第 14 章 |
| `EnterpriseJoined` | 是否加入本地设备注册服务（很少用） | `NO` | |
| `DomainJoined` | 是否加入本地域 | `YES` | 找 IT |
| `DomainName` | 本地域的 NetBIOS 名 | `SAMPLE` | |

四种组合见第 3 章 3.1 节。

## A.2 Device Details（设备详细信息）

只在 Entra 加入或混合加入时显示。

| 字段 | 含义 | 标准加域电脑 |
|---|---|---|
| `DeviceId` | 这台电脑在 Entra ID 里的编号，IT 查问题时常用 | 一个 GUID |
| `Thumbprint` | 设备证书的指纹 | |
| `DeviceCertificateValidity` | 设备证书有效期 | 包含当前日期 |
| `KeyProvider` | 设备私钥存在哪里 | `Microsoft Platform Crypto Provider` 表示在 TPM 里 |
| `TpmProtected` | 私钥是否受 TPM 保护 | 一般 `YES` |
| `DeviceAuthStatus` | 设备在云端是否存在并已启用 | `SUCCESS`。`FAILED. Device is either disabled or deleted`：云端记录被禁用或删除，见第 13 章、找 IT；`FAILED. ERROR`：检查没能运行，多为系统账户连不上网络，见第 4 章 |

## A.3 Tenant Details（租户详细信息）

只在 Entra 加入或混合加入时显示。

| 字段 | 含义 | 世纪互联版应该是 |
|---|---|---|
| `TenantName` | 公司（租户）名称 | 示例科技 |
| `TenantId` | 租户 ID | 和 Entra 管理中心「概述」里的一致 |
| `Idp` | 身份提供方 | `login.chinacloudapi.cn` |
| `AuthCodeUrl`、`AccessTokenUrl` | 登录地址 | `https://login.partner.microsoftonline.cn/...` |
| `MdmUrl` | Intune 自动注册地址 | 有值：租户配置了自动注册（不代表已注册，第 10 章）；空：没配置或不在范围内。这个地址不一定是 `.cn` 域名，属于正常 |
| `JoinSrvUrl`、`KeySrvUrl` | 设备注册服务地址 | `https://enterpriseregistration.partner.microsoftonline.cn/...` |

判断注册到哪套云，看 `AuthCodeUrl`、`AccessTokenUrl`、`JoinSrvUrl`、`KeySrvUrl` 和 SSO State 的 `AzureAdPrtAuthority` 的**域名**：是 `login.partner.microsoftonline.cn`、`enterpriseregistration.partner.microsoftonline.cn` 就是世纪互联版；`Idp` 应该是 `login.chinacloudapi.cn`。域名是 `login.microsoftonline.com`、`enterpriseregistration.windows.net` 时见第 19 章。

## A.4 User State（用户状态）

要用普通命令提示符运行才准确。

| 字段 | 含义 | 标准加域电脑 | 不对时 |
|---|---|---|---|
| `NgcSet` | 是否设置了 Windows Hello 企业版（PIN） | `YES` 或 `NO` 都正常 | |
| `WorkplaceJoined` | 当前用户是否给电脑添加了 Entra 注册的工作账号 | **`NO`** | 第 11 章 |
| `WamDefaultSet` | 是否为当前用户建立了 WAM 默认账号 | `YES` | 先确认用的是普通命令提示符（管理员命令提示符里这个字段可能显示错误）；仍为 `NO` 看第 13、17 章 |
| `WamDefaultAuthority` | WAM 默认账号类型 | `organizations` | |
| `WamDefaultId` | WAM 默认账号的地址 | `https://login.microsoft.com` | 世纪互联版电脑上也是这个值，属于正常，不要据此判断为国际版 |

## A.5 SSO State（单一登录状态）

要用普通命令提示符运行才准确。

| 字段 | 含义 | 标准加域电脑 | 不对时 |
|---|---|---|---|
| `AzureAdPrt` | 是否有 PRT | **`YES`** | 第 13 章 |
| `AzureAdPrtUpdateTime` | 上次更新 PRT 的时间（UTC，加 8 小时是北京时间） | 最近几小时内 | 第 7 章 |
| `AzureAdPrtExpiryTime` | 不续订时的过期时间 | 未来 | |
| `AzureAdPrtAuthority` | PRT 来自哪里 | `https://login.partner.microsoftonline.cn/...` | 第 19 章 |
| `EnterprisePrt` | 是否有来自公司 AD FS 的 PRT | 用 AD FS 的公司可能 `YES`，其他 `NO` | |
| `AcquirePrtDiagnostics` | 有没有获取 PRT 失败的诊断信息 | 通常不显示 | 显示 `PRESENT` 时看下面几行 |
| `Server Error Description` | 失败时服务器给的原因 | | 第 13 章 13.3 节的表 |
| `HTTP Error` | 网络错误码 | `0x0` | 非 0 看第 4 章 |
| `RefreshPrtDiagnostics` | 有没有续订 PRT 失败的诊断信息，格式和 `AcquirePrtDiagnostics` 一样 | 通常不显示 | 显示 `PRESENT` 时看下面几行 |

## A.6 Diagnostic Data（诊断数据）

加域电脑还没完成混合加入时显示。普通命令提示符里也会显示，用管理员命令提示符运行时诊断以系统账户运行，最准确。

| 字段 | 含义 | 失败时 |
|---|---|---|
| `AD Connectivity Test` | 能否连上域控制器 | 回公司内网或连 VPN |
| `AD Configuration Test` | 能否读到 SCP（服务连接点：IT 写在 AD 里的一条配置，告诉电脑该注册到哪个租户，第 6 章） | IT 检查 SCP（第 6 章） |
| `DRS Discovery Test` | 能否发现设备注册服务 | 网络、代理（第 4 章） |
| `DRS Connectivity Test` | 能否连上设备注册服务 | 网络、代理 |
| `Token acquisition Test` | 联合域能否从 AD FS 拿到令牌 | IT 检查 AD FS |
| `Fallback to Sync-Join` | AD FS 失败时是否退回同步加入 | 默认 `ENABLED` |
| `Error Phase` | 卡在哪个阶段：precheck、discover、auth、join | |
| `Client ErrorCode` | 客户端错误码 | 见 A.7 |

已加入的电脑上还可能显示 `AadRecoveryEnabled`（`YES` 表示设备密钥不可用，下次登录会自动恢复）和 `KeySignTest`（`PASSED` 表示设备密钥正常；这一项要管理员权限才会运行，普通命令提示符里看不到属于正常）。

## A.7 常见错误码

| 错误码 | 含义 | 处理 |
|---|---|---|
| `0x801c03f2`（Server ErrorCode `DirectoryError`） | 云端还找不到这台电脑的设备对象，同步加入的预期错误 | 等 Entra Connect 同步后重启（第 14 章） |
| `0x801c001d` | 读不到 SCP | IT 配置 SCP |
| `0xc000006d`（Attempt Status） | 登录失败，多为密码不对 | 第 13 章 |
| `AADSTS50126` | 用户名或密码不对 | 第 13 章 |
| `AADSTS50034` | 云端找不到账号 | 第 5、18 章 |
| `AADSTS50057` / `AADSTS50053` | 账号被禁用 / 被锁定（50053 也可能是登录来自被拦截的恶意 IP） | 找 IT（第 13 章） |
| `AADSTS53000` / `AADSTS53001` / `AADSTS53003` | 条件访问要求设备合规 / 要求混合加入的设备 / 被条件访问阻止 | 第 22 章；找 IT 查登录日志 |
| `HTTP Error 0x2ee2` / `0x2efd` | 网络超时 / 无法连接 | 第 4 章 |

其他错误码可以在 `www.microsoft.com/aadjerrors` 查询。

## A.8 标准加域电脑一眼对照

| 段 | 字段 | 应该是 |
|---|---|---|
| Device State | `AzureAdJoined` / `DomainJoined` | `YES` / `YES` |
| Device Details | `DeviceAuthStatus` | `SUCCESS` |
| Tenant Details | `TenantName`；`AuthCodeUrl`、`JoinSrvUrl` 的域名 | 示例科技；`login.partner.microsoftonline.cn`、`enterpriseregistration.partner.microsoftonline.cn` |
| User State | `WorkplaceJoined` | `NO` |
| SSO State | `AzureAdPrt` | `YES`，更新时间最近 |

## 参考资料

- [使用 dsregcmd 命令对设备进行故障排除](https://docs.azure.cn/zh-cn/entra/identity/devices/troubleshoot-device-dsregcmd)（2026-12 查阅）
- [排查 Microsoft Entra 混合联接设备问题](https://docs.azure.cn/zh-cn/entra/identity/devices/troubleshoot-hybrid-join-windows-current)（2026-12 查阅）
- [Microsoft Entra 身份验证和授权错误代码](https://learn.microsoft.com/zh-cn/entra/identity-platform/reference-error-codes)（2026-12 查阅）
