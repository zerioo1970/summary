# 附录D　给 IT 管理员的后台操作

## 这个附录有什么用

把正文里 IT 管理员要做的后台操作集中在一起，方便查找：查找和删除重复的设备记录、查看和分配许可证、查看同步状态、批量清理旧设备。命令使用 Microsoft Graph PowerShell，世纪互联版连接时必须带 `-Environment China`。

**注意**：删除设备记录不能撤销，设备上的 BitLocker 恢复密钥会一起删除。先导出、先禁用，过一段宽限期再删除。

## D.1 准备

```powershell
PS C:\Users\sunqi> Install-Module Microsoft.Graph -Scope CurrentUser
PS C:\Users\sunqi> Connect-MgGraph -Environment China -Scopes "Device.Read.All","User.Read.All"
```

需要修改设备时，权限改为 `Device.ReadWrite.All`（账号要有云设备管理员或 Intune 管理员角色）。

`TrustType` 和联接类型的对应：

| TrustType | 联接类型 |
|---|---|
| `ServerAd` | 已加入 Microsoft Entra 混合 |
| `Workplace` | 已注册 Microsoft Entra |
| `AzureAd` | 已加入 Microsoft Entra |

## D.2 查找双重状态的电脑

找出同一个设备名既有 `ServerAd` 又有 `Workplace` 记录的 Windows 设备：

```powershell
PS C:\Users\sunqi> $devs = Get-MgDevice -All -Property DisplayName,Id,DeviceId,TrustType,OperatingSystem,AccountEnabled,ApproximateLastSignInDateTime |
    Where-Object OperatingSystem -eq "Windows"
PS C:\Users\sunqi> $dual = $devs | Group-Object DisplayName |
    Where-Object { ($_.Group.TrustType -contains "ServerAd") -and ($_.Group.TrustType -contains "Workplace") }
PS C:\Users\sunqi> $dual | ForEach-Object { $_.Group } |
    Select-Object DisplayName, TrustType, DeviceId, AccountEnabled, ApproximateLastSignInDateTime |
    Export-Csv "$env:USERPROFILE\Desktop\dual-state.csv" -NoTypeInformation -Encoding UTF8
```

**看到什么算做对**：桌面上生成 `dual-state.csv`，每台问题电脑有两行。

## D.3 处理一台电脑的重复记录

按第 11 章的顺序：

1. 通知员工完成本机清理（断开多余工作帐户、`dsregcmd /leave`、重启），确认 `WorkplaceJoined : NO`、`AzureAdJoined : YES`。
2. 如果「已注册」那条记录被 Intune 管理：Intune 管理中心 `https://intune.microsoftonline.cn` →「设备」→「所有设备」→ 找到它 →「停用」或「删除」。
3. 删除 Entra 里的「已注册」记录：

```powershell
PS C:\Users\sunqi> Connect-MgGraph -Environment China -Scopes "Device.ReadWrite.All"
PS C:\Users\sunqi> Get-MgDevice -Filter "displayName eq 'ZHANGSAN-PC'" |
    Select-Object Id, DisplayName, TrustType, ApproximateLastSignInDateTime
PS C:\Users\sunqi> Remove-MgDevice -DeviceId <上一步 TrustType 为 Workplace 那一行的 Id>
```

`Remove-MgDevice` 不会提示确认，执行前核对 Id。参数 `-DeviceId` 填的是对象的 `Id`，不是 dsregcmd 里的 `DeviceId`。

4. **不要**删除 `ServerAd` 记录。只在云端删除仍在 AD 里的 Windows 10/11 混合设备，Entra Connect 会把它重新同步成「挂起」状态，电脑要重新注册。

## D.4 查看和分配许可证

查看一个用户的企业应用版状态：

```powershell
PS C:\Users\sunqi> (Get-MgUserLicenseDetail -UserId zhangsan@sample.com.cn).ServicePlans |
    Where-Object ServicePlanName -eq "OFFICESUBSCRIPTION" |
    Select-Object ServicePlanName, ProvisioningStatus
```

查看租户里有哪些许可证、还剩多少：

```powershell
PS C:\Users\sunqi> Get-MgSubscribedSku | Select-Object SkuPartNumber, ConsumedUnits,
    @{n="Enabled";e={$_.PrepaidUnits.Enabled}}
```

分配许可证建议在 Microsoft 365 管理中心操作（「用户」→「活动用户」→ 用户 →「许可证和应用」），或者用基于组的许可证分配，避免逐个手动分配时漏掉「Microsoft 365 企业应用版」。

## D.5 查看同步状态、手动同步

在同步服务器 SYNC01 上：

```powershell
PS C:\Users\sunqi> Get-ADSyncScheduler
PS C:\Users\sunqi> Start-ADSyncSyncCycle -PolicyType Delta
```

查看一个用户最后同步时间：

```powershell
PS C:\Users\sunqi> Get-MgUser -UserId zhangsan@sample.com.cn -Property OnPremisesSyncEnabled,OnPremisesLastSyncDateTime |
    Select-Object OnPremisesSyncEnabled, OnPremisesLastSyncDateTime
```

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

导出 90 天未活动的设备：

```powershell
PS C:\Users\sunqi> $dt = (Get-Date).AddDays(-90)
PS C:\Users\sunqi> Get-MgDevice -All | Where-Object { $_.ApproximateLastSignInDateTime -le $dt } |
    Select-Object AccountEnabled, DeviceId, OperatingSystem, DisplayName, TrustType, ApproximateLastSignInDateTime |
    Export-Csv "$env:USERPROFILE\Desktop\stale-devices.csv" -NoTypeInformation -Encoding UTF8
```

## D.7 预防措施汇总

| 措施 | 见 |
|---|---|
| 组策略下发 `HKLM\SOFTWARE\Policies\Microsoft\Windows\WorkplaceJoin` → `BlockAADWorkplaceJoin=1` | 第 6 章 6.5 节 |
| 放加域电脑的 OU 全部纳入同步范围 | 第 6 章 6.5 节 |
| UPN 后缀统一用已验证域名 | 第 5、18 章 |
| 代理对系统账户可用，设备注册地址不做 SSL 检查 | 第 4 章 |
| 自动 MDM 注册 GPO 覆盖所有加域电脑 | 第 10 章 |
| 定期运行 D.2 的脚本 | 本附录 |

## 参考资料

- [如何在 Microsoft Entra ID 中管理陈旧设备](https://docs.azure.cn/zh-cn/entra/identity/devices/manage-stale-devices)（2026-12 查阅）
- [规划 Microsoft Entra 混合连接部署](https://docs.azure.cn/zh-cn/entra/identity/devices/hybrid-join-plan)（2026-12 查阅）
- [Microsoft Entra Connect Sync：计划程序](https://docs.azure.cn/zh-cn/entra/identity/hybrid/connect/how-to-connect-sync-feature-scheduler)（2026-12 查阅）
- [Use Microsoft Graph PowerShell authentication commands](https://learn.microsoft.com/zh-cn/powershell/microsoftgraph/authentication-commands)（2026-12 查阅）
