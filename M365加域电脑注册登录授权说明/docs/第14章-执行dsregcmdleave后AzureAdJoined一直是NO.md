# 第14章　执行 dsregcmd /leave 后 AzureAdJoined 一直是 NO

> 所属部分：第三部分　常见问题和解决办法 ｜ 预计阅读：20 分钟 ｜ 适合：员工、IT 管理员
>
> 出问题的环节：环节二，流程图第 2-3 到 2-6 步（第 2 章 2.2 节）｜按现象查找见[第三部分导读](第三部分导读-故障定位.md)

## 这一章解决什么问题

按第 11 章执行 `dsregcmd /leave` 并重启后，电脑应该自动重新混合加入。如果过了很久 `AzureAdJoined` 还是 `NO`，这一章教你：先判断是不是还在等同步，再用 `dsregcmd /status` 的诊断信息找出卡在哪一步。新加域、重装系统后一直不能混合加入，也按本章处理。

## 开始之前

- 先读第 6 章 6.1、6.2 节，知道混合加入的五个步骤和为什么要等同步。
- 在公司内网操作，或者连上公司 VPN。
- 本章第 3 步是一个例外：为了看 Diagnostic Data（诊断数据），要用**管理员**命令提示符运行 `dsregcmd /status`。这时诊断以系统账户运行，最接近真实的加入过程（加入是以系统账户进行的）。普通命令提示符里也会显示这一段，只是不如管理员命令提示符准确。

## 14.1 现象

| 在哪里看 | 看到什么 |
|---|---|
| 普通命令提示符 `dsregcmd /status` | `AzureAdJoined : NO`、`DomainJoined : YES` |
| 使用中 | Office、Teams、OneDrive 要求手动登录；Edge 没有「选择帐户」 |
| IT 后台 | 设备记录是「待定」状态（旧界面叫「挂起」），或者找不到这台电脑 |

## 14.2 原因

| 原因 | 对应第 6 章的哪一步 | 典型诊断信息 |
|---|---|---|
| 还在等 Entra Connect 同步 | ③ | `Error Phase : join`、`0x801c03f2`、`DirectoryError` |
| 连不上域控制器 | ①② | `AD Connectivity Test : FAIL` |
| SCP 没配置或配置错 | ① | `AD Configuration Test : FAIL`，错误码 `0x801c001d` |
| 连不上设备注册服务（网络、代理） | ④ | `DRS Discovery Test` 或 `DRS Connectivity Test : FAIL` |
| 电脑所在 OU 不在同步范围 | ③ | 一直是 `DirectoryError`，等多久都不变 |
| 联合登录时 AD FS 获取令牌失败 | ④ | `Token acquisition Test : FAIL`（会退回同步方式） |

## 14.3 处理步骤

```mermaid
graph TB
  A["① 等 1 小时<br/>再重启、登录一次"]
  Q1{"AzureAdJoined<br/>变成 YES 了吗"}
  R1["完成"]
  B["② 手动运行加入任务"]
  C["③ 管理员 cmd 查看<br/>Diagnostic Data"]
  D["④ 按失败的测试项处理<br/>或交给 IT"]
  A --> Q1
  Q1 -->|是| R1
  Q1 -->|否| B --> C --> D
```

### 第 1 步：先等待，再重启一次（谁来做：员工）

`dsregcmd /leave` 之后，电脑重新注册时会生成新的设备密钥，写回 AD 里计算机对象的 `userCertificate` 属性，要等 Entra Connect 下一次同步（默认最多约 30 分钟）带到云端，加入才能完成。这是密码哈希同步（托管域）的情况。使用 AD FS 联合时，电脑用 AD FS 给的令牌直接注册，通常重启登录后就能完成，不用等同步；`Token acquisition Test` 失败、退回同步方式时才要等。

1. 保持电脑开机并连着公司网络，等 1 小时左右。
2. 重启电脑，用域账号登录。
3. 用普通命令提示符运行 `dsregcmd /status`。

**看到什么算做对**：`AzureAdJoined : YES`。如果还是 `NO`，继续第 2 步。

### 第 2 步：手动运行加入任务（谁来做：员工，需要管理员权限）

混合加入由计划任务「Automatic-Device-Join」执行，可以手动触发一次。没有管理员权限的员工跳过这一步：重启电脑、用域账号登录也会触发这个任务，然后做第 3 步时请 IT 远程协助。

1. 右键「命令提示符」→「以管理员身份运行」。
2. 运行：

```text
C:\Windows\system32> schtasks /run /tn "\Microsoft\Windows\Workplace Join\Automatic-Device-Join"
成功: 尝试运行 "\Microsoft\Windows\Workplace Join\Automatic-Device-Join"。
```

3. 等 1–2 分钟。

**看到什么算做对**：命令提示「成功」。然后做第 3 步看结果。

也可以打开「任务计划程序」→「任务计划程序库」→「Microsoft」→「Windows」→「Workplace Join」，右键「Automatic-Device-Join」→「运行」，看「上次运行结果」。「操作成功完成。(0x0)」只说明任务运行了，加入是否成功仍以第 3 步为准。

![任务计划程序里的 Automatic-Device-Join](images/ch14-02-加入任务.png)

*示意图，与真实界面可能有细节差异*

### 第 3 步：查看诊断信息（谁来做：员工）

在**管理员**命令提示符里运行：

```text
C:\Windows\system32> dsregcmd /status
```

往下找 Diagnostic Data 段（示例）：

```text
+----------------------------------------------------------------------+
| Diagnostic Data                                                      |
+----------------------------------------------------------------------+

     Diagnostics Reference : www.microsoft.com/aadjerrors
              User Context : SYSTEM
               Client Time : 2026-12-28 02:16:50.000 UTC
      AD Connectivity Test : PASS
     AD Configuration Test : PASS
        DRS Discovery Test : PASS
     DRS Connectivity Test : PASS
    Token acquisition Test : PASS
     Fallback to Sync-Join : ENABLED

     Previous Registration : 2026-12-28 02:16:43.000 UTC
         Registration Type : sync
               Error Phase : join
          Client ErrorCode : 0x801c03f2
          Server ErrorCode : DirectoryError
            Server Message : The device object by the given id (...) isn't found.
              Https Status : 400
                Request Id : 6bff0bd9-820b-484b-ab20-2a4f7b76c58e
```

![Diagnostic Data 段的测试结果](images/ch14-01-加入诊断.png)

*示意图，与真实界面可能有细节差异*

### 第 4 步：按结果处理（谁来做：员工 / IT 管理员）

| 看到 | 说明 | 怎么办 |
|---|---|---|
| 各项测试都 PASS，`Error Phase : join`，`0x801c03f2`，`DirectoryError` | 云端还没有这台电脑的新信息，在等同步 | 员工再等 30–60 分钟后重启；超过 2–3 小时仍如此，IT 检查电脑所在 OU 是否在同步范围、Entra Connect 是否正常同步，必要时手动同步 |
| `AD Connectivity Test : FAIL` | 连不上域控制器 | 员工回公司内网或连 VPN 后重试 |
| `AD Configuration Test : FAIL`，`0x801c001d` | 读不到 SCP | IT 按第 6 章 6.5 节检查 SCP |
| `DRS Discovery Test` / `DRS Connectivity Test : FAIL` | 连不上设备注册服务 | 员工按第 4 章测网络；IT 检查代理（系统账户能否出网、是否做了 SSL 检查） |
| `Token acquisition Test : FAIL`（使用 AD FS 时） | AD FS 获取令牌失败 | IT 检查 AD FS；`Fallback to Sync-Join : ENABLED` 时会退回同步方式，等同步也能完成 |
| 没有 Diagnostic Data 段 | 多半是已经加入成功（看 `AzureAdJoined`）。这一段只在「已加域但没能混合加入」时出现 | 先确认窗口标题是「管理员: 命令提示符」；已经是管理员窗口仍没有这一段，按第 5 步把输出交给 IT |

`Client ErrorCode` 的其他值可以在 `www.microsoft.com/aadjerrors` 查询，或者交给 IT。

### 第 5 步：交给 IT（谁来做：员工）

把管理员命令提示符里的完整输出保存下来，发给 IT：

```text
C:\Windows\system32> dsregcmd /status > C:\Users\Public\dsreg-admin.txt
```

文件保存在 `C:\Users\Public\dsreg-admin.txt`（用 IT 的管理员账号提权时，也会存在这个公共位置，员工能找到）。

### 第 6 步：IT 检查同步（谁来做：IT 管理员）

1. 在「Active Directory 用户和计算机」里打开「查看」→「高级功能」，找到 `ZHANGSAN-PC` 的计算机对象，确认它所在 OU 在 Entra Connect 的同步范围内；再打开它的属性 →「属性编辑器」，确认 `userCertificate` 有值（电脑已写入新的设备密钥）。
2. 在 SYNC01 上以管理员身份打开 PowerShell，运行：

```powershell
Start-ADSyncSyncCycle -PolicyType Delta
```

3. 在 Entra 管理中心搜索 `ZHANGSAN-PC`：出现「待定」状态的混合记录，说明同步已到云端，等电脑下次运行加入任务（或请员工重启）即可完成。

## 14.4 怎样算处理好

- 普通命令提示符：`AzureAdJoined : YES`、`DomainJoined : YES`、`WorkplaceJoined : NO`、`AzureAdPrt : YES`。
- IT 后台：`ZHANGSAN-PC` 有一条已启用、不是「待定」的「已加入 Microsoft Entra 混合」记录。

## 14.5 怎样预防

- 执行 `dsregcmd /leave` 前，确认在公司内网，并留出一两个小时。
- 不要在家里、没连 VPN 时执行 `/leave`。
- IT 把所有放加域电脑的 OU 纳入同步范围；代理对系统账户可用、对设备注册地址不做 SSL 检查。

## ⚠ 常见问题

### 重启了好几次，诊断信息一直是 DirectoryError

**现象**：两三个小时过去，Diagnostic Data 一直显示 `0x801c03f2`、`DirectoryError`。

**原因**：计算机对象没能同步到云端：电脑所在 OU 不在同步范围、Entra Connect 停了，或者同步出错。

**处理步骤**：

1. 员工：把 `C:\Users\Public\dsreg-admin.txt` 发给 IT，说明电脑名 `ZHANGSAN-PC`。
2. IT：检查 OU 筛选和同步日志（Synchronization Service Manager 里的导出错误），修复后手动同步。
3. 员工：IT 通知同步完成后重启电脑。

**怎样算处理好**：`AzureAdJoined : YES`。

**怎样预防**：IT 定期检查 Entra Connect 的同步状态和错误。

### 执行 /leave 时不在公司，回到公司也没恢复

**现象**：在家执行了 `dsregcmd /leave`，回公司后 `AzureAdJoined` 仍是 `NO`。

**原因**：混合加入的计划任务在开机和登录时运行，回到公司后如果没有重启或重新登录，任务没有在能连上域控制器的时候运行。

**处理步骤**：

1. 在公司内网重启电脑，用域账号登录。
2. 仍不行，按本章第 2 步手动运行加入任务。

**怎样算处理好**：`AzureAdJoined : YES`。

**怎样预防**：只在公司内网执行 `dsregcmd /leave`。

## 📌 一句话总结

`/leave` 之后重新混合加入，密码哈希同步的公司要等 Entra Connect 同步，先等一小时再重启（AD FS 联合一般不用等）；仍不行就手动运行加入任务，用管理员命令提示符看 Diagnostic Data，哪一项测试失败就处理哪一项，一直 `DirectoryError` 时由 IT 检查同步。

## 参考资料

- [使用 dsregcmd 命令对设备进行故障排除](https://docs.azure.cn/zh-cn/entra/identity/devices/troubleshoot-device-dsregcmd)（2026-12 查阅）
- [排查 Microsoft Entra 混合联接设备问题](https://docs.azure.cn/zh-cn/entra/identity/devices/troubleshoot-hybrid-join-windows-current)（2026-12 查阅）
- [Microsoft Entra 混合加入的手动配置](https://docs.azure.cn/zh-cn/entra/identity/devices/hybrid-join-manual)（2026-12 查阅）
- [Microsoft Entra Connect Sync：计划程序](https://docs.azure.cn/zh-cn/entra/identity/hybrid/connect/how-to-connect-sync-feature-scheduler)（2026-12 查阅）

## 下一章

[第15章　Office 提示找不到许可证，无法激活](第15章-Office提示找不到许可证，无法激活.md)：身份验证正常，授权出问题时怎么办。
