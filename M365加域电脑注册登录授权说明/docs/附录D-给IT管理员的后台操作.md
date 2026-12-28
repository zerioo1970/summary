# 附录D　给 IT 管理员的后台操作

## 这个附录有什么用

把正文里 IT 管理员要做的后台操作集中在一起，方便查找：查找和删除重复的设备记录、查看和分配许可证、查看同步状态、批量清理旧设备。命令使用 Microsoft Graph PowerShell。

**注意**：删除设备记录不能撤销，设备上的 BitLocker 恢复密钥会一起删除。先导出、先禁用，过一段宽限期确认没有影响再删除。

本附录的命令都在**管理员自己的电脑**上运行（D.5 的同步命令除外），代码块里没有提示符，可以直接复制。

## D.1 准备

### 第 1 步：注册自己的应用（谁来做：IT 管理员，一次即可）

微软《Use Microsoft Graph PowerShell authentication commands》说明：全球注册的应用不会复制到 Azure China，连接时必须用自己注册的应用。所以世纪互联版要先在 Entra 里注册一个应用，给 Graph PowerShell 使用：

1. Entra 管理中心 `https://entra.microsoftonline.cn` →「标识」→「应用程序」→「应用注册」→「新注册」。
2. 名称填「Graph PowerShell（IT）」，支持的帐户类型选「仅此组织目录中的帐户」。
3. 重定向 URI 选「公共客户端/本机(移动和桌面)」，填 `http://localhost`，点「注册」。
4. 记下「应用程序(客户端) ID」和「目录(租户) ID」。
5. 「API 权限」→「添加权限」→「Microsoft Graph」→「委托的权限」，添加下面表里要用的权限，然后点「代表 示例科技 授予管理员同意」。

| 用途 | 委托权限 | 登录账号需要的角色 |
|---|---|---|
| 查看设备（D.2） | `Device.Read.All` | 能读取目录的角色 |
| 查看用户和许可证（D.4、D.5） | `User.Read.All`、`LicenseAssignment.Read.All` | 能读取目录的角色 |
| 禁用、删除设备（D.3、D.6） | `Directory.AccessAsUser.All` | 云设备管理员、Intune 管理员或 Windows 365 管理员 |
| 员工用检查脚本自查许可证（附录 F 的 `-CheckLicense`） | `User.Read` | 员工本人 |

按 Graph API 参考，删除设备的委托权限只能用 `Directory.AccessAsUser.All`；`Device.ReadWrite.All` 只适用于应用权限，委托方式下用它删除会报权限不足。

菜单名以 Entra 管理中心实际显示为准，详细步骤见《如何在 Microsoft Entra ID 中注册应用》。

**看到什么算做对**：应用注册完成，API 权限一栏显示「已授予 示例科技」。

### 第 2 步：安装模块并连接（谁来做：IT 管理员）

```powershell
Install-Module Microsoft.Graph -Scope CurrentUser
Connect-MgGraph -Environment China -ClientId <应用ID> -TenantId <租户ID> -Scopes "Device.Read.All","User.Read.All","LicenseAssignment.Read.All"
```

`<应用ID>`、`<租户ID>` 换成第 1 步记下的值。登录窗口卡住或超时时，先运行 `Set-MgGraphOption -DisableLoginByWAM $true` 改用浏览器登录（官方针对主权云的排障建议）。

**看到什么算做对**：运行 `Get-MgContext`，`Account` 是你的管理员账号，`Scopes` 里有刚才申请的权限。

`TrustType` 和联接类型的对应：

| TrustType | 联接类型 |
|---|---|
| `ServerAd` | 已加入 Microsoft Entra 混合 |
| `Workplace` | 已注册 Microsoft Entra |
| `AzureAd` | 已加入 Microsoft Entra |

## D.2 查找双重状态的电脑

找出同一个设备名既有 `ServerAd` 又有 `Workplace` 记录的 Windows 设备：

```powershell
$devs = Get-MgDevice -All -Property DisplayName,Id,DeviceId,TrustType,OperatingSystem,AccountEnabled,ApproximateLastSignInDateTime |
    Where-Object OperatingSystem -eq "Windows"
$dual = $devs | Group-Object DisplayName |
    Where-Object { ($_.Group.TrustType -contains "ServerAd") -and ($_.Group.TrustType -contains "Workplace") }
$dual | ForEach-Object { $_.Group } |
    Select-Object DisplayName, TrustType, Id, DeviceId, AccountEnabled, ApproximateLastSignInDateTime |
    Export-Csv "$env:USERPROFILE\dual-state.csv" -NoTypeInformation -Encoding UTF8
```

**看到什么算做对**：`C:\Users\你的用户名\dual-state.csv` 生成，每台问题电脑至少有两行（重装过的电脑可能更多）。

## D.3 处理一台电脑的重复记录

按第 11 章的顺序：

1. 通知员工完成本机清理（断开多余的工作帐户、`dsregcmd /leave`、重启），确认 `WorkplaceJoined : NO`、`AzureAdJoined : YES`。
2. 如果「已注册」那条记录被 Intune 管理：Intune 管理中心 `https://intune.microsoftonline.cn` →「设备」→「所有设备」→ 找到它 →「停用」或「删除」。
3. 用有删除权限的连接，先找到记录的 `Id`：

```powershell
Connect-MgGraph -Environment China -ClientId <应用ID> -TenantId <租户ID> -Scopes "Directory.AccessAsUser.All"
Get-MgDevice -Filter "displayName eq 'ZHANGSAN-PC'" |
    Select-Object Id, DisplayName, TrustType, AccountEnabled, ApproximateLastSignInDateTime
```

4. 先禁用 `TrustType` 为 `Workplace` 的那一条，观察几天：

```powershell
Update-MgDevice -DeviceId <Workplace 那一行的 Id> -BodyParameter @{ accountEnabled = $false }
```

5. 确认没有影响后再删除：

```powershell
Remove-MgDevice -DeviceId <Workplace 那一行的 Id>
```

`Remove-MgDevice` 不会提示确认，执行前核对 Id。参数 `-DeviceId` 填的是对象的 `Id`，不是 dsregcmd 里的 `DeviceId`。

6. **不要**删除 `ServerAd` 记录。只在云端删除仍在 AD 里的 Windows 10/11 混合设备，Entra Connect 会把它重新同步成「挂起」状态，电脑要重新注册。

**看到什么算做对**：再运行第 3 步的 `Get-MgDevice`，只剩一行，`TrustType` 是 `ServerAd`，`AccountEnabled` 是 `True`。

## D.4 查看和分配许可证

查看一个用户的企业应用版状态：

```powershell
(Get-MgUserLicenseDetail -UserId zhangsan@sample.com.cn).ServicePlans |
    Where-Object ServicePlanName -eq "OFFICESUBSCRIPTION" |
    Select-Object ServicePlanName, ProvisioningStatus
```

**看到什么算做对**：`ProvisioningStatus` 是 `Success`（`Disabled` 表示被关掉了，`Pending` 开头表示正在开通，见第 9 章 9.5 节）。

查看租户里有哪些许可证、还剩多少：

```powershell
Get-MgSubscribedSku | Select-Object SkuPartNumber, ConsumedUnits,
    @{n="Enabled";e={$_.PrepaidUnits.Enabled}}
```

**看到什么算做对**：能看到 E3 的 `SkuPartNumber`，`Enabled`（购买数量）大于 `ConsumedUnits`（已分配数量），说明还有空余的许可证可以分配。

分配许可证建议在 Microsoft 365 管理中心操作（「用户」→「活动用户」→ 用户 →「许可证和应用」），或者用基于组的许可证分配，避免逐个手动分配时漏掉「Microsoft 365 企业应用版」。

## D.5 查看同步状态、手动同步

在同步服务器 SYNC01 上打开 PowerShell：

```powershell
Get-ADSyncScheduler
Start-ADSyncSyncCycle -PolicyType Delta
```

**看到什么算做对**：`SyncCycleEnabled : True`、`StagingModeEnabled : False`；手动同步返回 `Result` 为 `Success`。

在管理员自己的电脑上（先按 D.1 连接），查看一个用户最后同步时间：

```powershell
Get-MgUser -UserId zhangsan@sample.com.cn -Property OnPremisesSyncEnabled,OnPremisesLastSyncDateTime |
    Select-Object OnPremisesSyncEnabled, OnPremisesLastSyncDateTime
```

**看到什么算做对**：`OnPremisesSyncEnabled` 是 `True`，`OnPremisesLastSyncDateTime` 在最近 30 分钟左右（UTC 时间）。

## D.6 批量清理旧设备

按微软《如何在 Microsoft Entra ID 中管理陈旧设备》的建议：

| 原则 | 说明 |
|---|---|
| 先导出 | 先把设备列表导出 CSV 留档 |
| 先禁用再删除 | 禁用后过一段宽限期（例如 30 天）确认没人用，再删除 |
| 时间范围不要太短 | 活动时间戳大约每 14 天才更新一次，不要把 21 天以内的当作陈旧 |
| MDM 管理的设备 | 先在 Intune 停用或删除 |
| 混合加入的设备 | 在本地 AD 里禁用或删除，让 Entra Connect 同步到云端 |
| BitLocker | 删除前确认恢复密钥不再需要 |

导出 90 天未活动的设备（没有活动时间的设备，例如刚同步上来、还是「挂起」状态的，另外导出、单独判断，不要混进陈旧清单）：

```powershell
$dt = (Get-Date).AddDays(-90)
$all = Get-MgDevice -All
$all | Where-Object { $_.ApproximateLastSignInDateTime -and $_.ApproximateLastSignInDateTime -le $dt } |
    Select-Object AccountEnabled, Id, DeviceId, OperatingSystem, DisplayName, TrustType, ApproximateLastSignInDateTime |
    Export-Csv "$env:USERPROFILE\stale-devices.csv" -NoTypeInformation -Encoding UTF8
$all | Where-Object { -not $_.ApproximateLastSignInDateTime } |
    Select-Object AccountEnabled, Id, DeviceId, OperatingSystem, DisplayName, TrustType |
    Export-Csv "$env:USERPROFILE\no-activity-devices.csv" -NoTypeInformation -Encoding UTF8
```

**看到什么算做对**：`C:\Users\你的用户名\` 下生成 `stale-devices.csv` 和 `no-activity-devices.csv`。按上面的原则逐条确认后：

- `TrustType` 是 `Workplace` 或 `AzureAd` 的，用 D.3 第 4、5 步的命令先禁用、再删除。
- `TrustType` 是 `ServerAd`（混合加入）的，**不要**用 Graph 删除，在本地 AD 里禁用或删除对应的计算机对象，让 Entra Connect 同步到云端；只在云端删除会被同步回「挂起」状态。

## D.7 预防措施汇总

| 措施 | 见 |
|---|---|
| 组策略下发 `HKLM\SOFTWARE\Policies\Microsoft\Windows\WorkplaceJoin` → `BlockAADWorkplaceJoin=1` | 第 6 章 6.5 节 |
| Entra 设备设置里保持「用户可以将其设备注册到 Microsoft Entra ID」为允许 | 第 6 章 6.5 节 |
| 放加域电脑的 OU 全部纳入同步范围 | 第 6 章 6.5 节 |
| UPN 后缀统一用已验证域名 | 第 5、18 章 |
| 代理对系统账户可用，设备注册地址不做 SSL 检查 | 第 4 章 |
| 自动 MDM 注册 GPO 覆盖所有加域电脑 | 第 10 章 |
| 定期运行 D.2 的脚本 | 本附录 |

## 参考资料

- [Use Microsoft Graph PowerShell authentication commands](https://learn.microsoft.com/zh-cn/powershell/microsoftgraph/authentication-commands)（2026-12 查阅）
- [如何在 Microsoft Entra ID 中注册应用](https://docs.azure.cn/zh-cn/entra/identity-platform/quickstart-register-app)（2026-12 查阅）
- [删除设备](https://learn.microsoft.com/zh-cn/graph/api/device-delete?view=graph-rest-1.0)（2026-12 查阅）
- [更新设备](https://learn.microsoft.com/zh-cn/graph/api/device-update?view=graph-rest-1.0)（2026-12 查阅）
- [列出 subscribedSkus](https://learn.microsoft.com/zh-cn/graph/api/subscribedsku-list?view=graph-rest-1.0)（2026-12 查阅）
- [如何在 Microsoft Entra ID 中管理陈旧设备](https://docs.azure.cn/zh-cn/entra/identity/devices/manage-stale-devices)（2026-12 查阅）
- [规划 Microsoft Entra 混合连接部署](https://docs.azure.cn/zh-cn/entra/identity/devices/hybrid-join-plan)（2026-12 查阅）
- [Microsoft Entra Connect Sync：计划程序](https://docs.azure.cn/zh-cn/entra/identity/hybrid/connect/how-to-connect-sync-feature-scheduler)（2026-12 查阅）
