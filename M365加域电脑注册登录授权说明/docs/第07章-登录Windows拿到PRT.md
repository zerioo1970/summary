# 第07章　登录 Windows 拿到 PRT

> 所属部分：第二部分　每一步的原理和操作 ｜ 预计阅读：25 分钟 ｜ 适合：员工、IT 管理员

## 这一章解决什么问题

这一章讲环节三：张三登录 Windows 时，电脑怎样从世纪互联版 Entra ID 拿到主刷新令牌（PRT）。读完你会知道：

- PRT 是什么，为什么有了它 Office、Teams、Edge 就能自动登录。
- PRT 怎样产生、保存在哪里、多久续一次、什么时候失效。
- 怎样在 `dsregcmd /status` 里查看 PRT 的状态和时间。

## 开始之前

- 电脑已经完成混合加入（第 6 章）：`AzureAdJoined : YES`、`DomainJoined : YES`。
- 用**普通**命令提示符运行 `dsregcmd /status`（不要以管理员身份运行），否则看不到你自己的 PRT。

## 7.1 PRT 是什么

主刷新令牌（Primary Refresh Token，PRT）是登录 Windows 时，世纪互联版 Entra ID 发给「这台电脑 + 这个用户」的一张长期凭据。可以把它想成公司大楼的**通行证**：

- 进大楼时在前台验一次身份（登录 Windows 时验一次密码），领到通行证。
- 之后去各个楼层办事（打开 Office、Teams、Edge），出示通行证就行，不用再验身份。
- 通行证和这台电脑绑在一起，拿到别的电脑上不能用。

PRT 的内容是加密的，任何程序都看不到里面写了什么。你能看到的只是「有没有」「什么时候更新」「什么时候过期」。

## 7.2 PRT 怎样产生

```mermaid
graph TB
  A["张三按 Ctrl+Alt+Del 输入密码"]
  B["域控制器核对密码<br/>张三进入桌面"]
  C["CloudAP 在后台向 Entra ID<br/>发送密码和设备签名"]
  D["Entra ID 核对密码、设备<br/>设备必须有效且已启用"]
  E["发回 PRT 和会话密钥<br/>会话密钥由 TPM 保护"]
  A --> B
  A --> C
  C --> D --> E
```

对混合加入的电脑，本地域是主要的身份来源：域控制器核对通过，你就能进桌面；PRT 在后台**异步**获取。所以「能进桌面」不等于「已经拿到 PRT」。

云端核对密码的方式取决于第 5 章讲的验证方式：

| 公司用的方式 | 核对过程 |
|---|---|
| 密码哈希同步 | CloudAP 把密码、一次性随机数和设备签名一起发给 Entra ID，云端直接核对 |
| AD FS 联合 | CloudAP 先用密码向公司 AD FS 换一个 SAML 令牌，再把令牌交给 Entra ID |

## 7.3 PRT 保存在哪里，为什么复制不走

| 东西 | 保存在哪里 | 作用 |
|---|---|---|
| PRT | 电脑上 CloudAP 的缓存里，加密保存 | 换取各应用的令牌 |
| 会话密钥 | 由 TPM 芯片保护 | 每次用 PRT 时，用它签名证明「是这台电脑在用」 |
| 设备私钥 | 由 TPM 芯片保护 | 证明设备身份 |

即使有人设法复制了 PRT，没有这台电脑 TPM 里的会话密钥，也签不出有效的请求。这就是 PRT 比「记住的密码」安全的地方。电脑没有可用的 TPM（`TpmProtected : NO`）时，密钥由软件保护，这层保护会弱一些。

## 7.4 PRT 的有效期和续期

| 项目 | 说明 |
|---|---|
| 有效期 | 颁发后 90 天；只要你在用这台电脑，会一直续订 |
| 自动续订 | 登录状态下，CloudAP 每 4 小时续订一次 |
| 应用使用时续订 | 应用通过 WAM 要令牌时，也可能顺便拿到新的 PRT |
| 不在线时 | 没有网络时用缓存登录，联网并重新登录 Windows 后再续订 |

## 7.5 员工：查看 PRT 状态

### 第 1 步：运行 dsregcmd /status（谁来做：员工）

点「开始」，输入 `cmd`，点「命令提示符」（不要选「以管理员身份运行」），提示符是 `C:\Users\zhangsan>`，然后运行：

```text
C:\Users\zhangsan> dsregcmd /status
```

往下找到 SSO State 段（示例）：

```text
+----------------------------------------------------------------------+
| SSO State                                                            |
+----------------------------------------------------------------------+

                AzureAdPrt : YES
      AzureAdPrtUpdateTime : 2026-12-28 01:15:33.000 UTC
      AzureAdPrtExpiryTime : 2027-01-11 01:15:32.000 UTC
       AzureAdPrtAuthority : https://login.partner.microsoftonline.cn/aaaabbbb-0000-cccc-1111-dddd2222eeee
             EnterprisePrt : NO
    EnterprisePrtAuthority :
```

![SSO State 段的 PRT 字段](images/ch07-01-PRT状态.png)

*示意图，与真实界面可能有细节差异*

**看到什么算做对**：

| 字段 | 应该是 | 怎么理解 |
|---|---|---|
| `AzureAdPrt` | `YES` | 已拿到 PRT |
| `AzureAdPrtUpdateTime` | 一般在 4 小时以内（电脑开着、联网时 CloudAP 每 4 小时续订）；电脑睡眠或断网过，可能更早，联网并重新登录后会更新 | **UTC 时间**，加 8 小时是北京时间。例如 `01:15 UTC` 是北京时间 09:15 |
| `AzureAdPrtExpiryTime` | 未来的时间 | 不续订的话什么时候过期，会随续订不断往后推。上面示例是更新时间之后 14 天，很多电脑上显示的就是这样；官方文档写的 PRT 有效期是 90 天（7.4 节），微软没有说明这两个时间的对应关系。判断时只看它是不是未来的时间 |
| `AzureAdPrtAuthority` | 以 `login.partner.microsoftonline.cn` 开头 | 说明 PRT 来自世纪互联版 |
| `EnterprisePrt` | 使用 AD FS 的公司可能是 `YES`，其他公司是 `NO` | 来自公司 AD FS 的 PRT，两种情况都正常 |

### 第 2 步：看有没有诊断信息（谁来做：员工）

如果 `AzureAdPrt : NO`，SSO State 段里可能多出 `AcquirePrtDiagnostics : PRESENT` 和下面这些行：

```text
                AzureAdPrt : NO
     AcquirePrtDiagnostics : PRESENT
      Previous Prt Attempt : 2026-12-28 01:10:33.789 UTC
            Attempt Status : 0xc000006d
             User Identity : zhangsan@sample.com.cn
           Credential Type : Password
            Correlation ID : aaaa0000-bb11-2222-33cc-444444dddddd
              Endpoint URI : https://login.partner.microsoftonline.cn/aaaabbbb-0000-cccc-1111-dddd2222eeee/oauth2/token/
               HTTP Method : POST
                HTTP Error : 0x0
               HTTP status : 400
         Server Error Code : invalid_grant
  Server Error Description : AADSTS50126: Error validating credentials due to invalid username or password.
```

`Server Error Description` 是最有用的一行，它直接说明了失败原因。上面的例子是密码不对（`AADSTS50126`）。`HTTP Error` 不是 `0x0` 时，多半是网络或代理问题。报修时把 `Correlation ID` 和 `Server Error Description` 一起发给 IT，IT 可以用它在登录日志里找到这次失败。处理办法见第 13 章。

这一长串 GUID 不要手抄，保存完整输出发给 IT：在同一个窗口运行：

```text
C:\Users\zhangsan> dsregcmd /status > %USERPROFILE%\dsreg.txt
C:\Users\zhangsan> notepad %USERPROFILE%\dsreg.txt
```

记事本打开后确认内容完整，把 `C:\Users\zhangsan\dsreg.txt` 这个文件发给 IT。

**看到什么算做对**：`AzureAdPrt : YES` 时没有这段诊断，不用做这一步；是 `NO` 时，已经把 `dsreg.txt` 发给 IT，并按第 13 章处理。

## 7.6 什么情况下 PRT 会失效

![PRT 失效的几种情况](images/ch07-02-PRT失效.png)

*原理示意图*

| 情况 | 会发生什么 | 怎么恢复 |
|---|---|---|
| 改了密码 | 用旧密码拿的 PRT 失效 | 用新密码重新登录 Windows |
| 账号在云端被禁用或删除 | PRT 失效，应用都不能自动登录 | 找 IT |
| 设备在云端被禁用或删除 | 电脑上所有令牌失效；能登录域，但不能单点登录云服务 | 找 IT（第 13、14 章） |
| TPM 故障 | 电脑证明不了自己持有密钥，所有 PRT 失效 | 混合加入的电脑会自动静默恢复、重新注册；不行再找 IT |
| 超过 90 天没用 | PRT 过期 | 联网后重新登录 Windows |

## ⚠ 常见问题

### 在家登录后 AzureAdPrt 是 NO

**现象**：在家开机登录后，Teams 要求输入密码；`dsregcmd /status` 显示 `AzureAdPrt : NO`。

**原因**：登录时电脑还没联网（例如 Wi-Fi 在登录后才连上），只能用缓存登录，没能向云端续订 PRT；使用 AD FS 的公司，AD FS 没有对外发布时，在外面也续订不了。

**处理步骤**：

1. 确认电脑已经联网，能打开 `https://portal.partner.microsoftonline.cn`。
2. 注销 Windows 后用密码重新登录（锁屏后用密码解锁通常也可以）。
3. 再运行 `dsregcmd /status` 查看。

**怎样算处理好**：`AzureAdPrt : YES`，`AzureAdPrtUpdateTime` 是刚才的时间。

**怎样预防**：在家时先连好网络再登录；公司使用 AD FS 时，问 IT 在外面是否需要先连 VPN。

### 改密码后，应用反复要求输入密码

**现象**：改了域密码后，Outlook、Teams 弹窗要求重新输入密码；`AzureAdPrtUpdateTime` 还是改密码之前的时间。

**原因**：改密码后，用旧密码换来的 PRT 失效，要用新密码重新登录 Windows 才会拿到新 PRT；已经打开的应用还在用旧凭据。使用密码哈希同步时，新密码同步到云端要几分钟，太快重新登录可能仍然失败。

**处理步骤**：

1. 应用弹窗时，先输入新密码，可以临时继续用。
2. 改密码后等 5 分钟，注销 Windows，用新密码重新登录（不要用 PIN）。
3. 运行 `dsregcmd /status` 查看更新时间。

**怎样算处理好**：`AzureAdPrt : YES`，更新时间是重新登录的时间。

**怎样预防**：改密码在公司内网进行，改完等几分钟再注销重新登录。

## 📌 一句话总结

PRT 是登录 Windows 时云端发给「这台电脑 + 这个用户」的通行证，受 TPM 保护、每 4 小时续订；`AzureAdPrt : YES` 加上最近的更新时间，说明应用自动登录的前提已经具备。

## 参考资料

- [了解 Microsoft Entra ID 中的主刷新令牌（PRT）](https://docs.azure.cn/zh-cn/entra/identity/devices/concept-primary-refresh-token)（2026-12 查阅）
- [使用 dsregcmd 命令对设备进行故障排除](https://docs.azure.cn/zh-cn/entra/identity/devices/troubleshoot-device-dsregcmd)（2026-12 查阅）

## 下一章

[第08章　应用自动登录](第08章-应用自动登录.md)：WAM 怎样用 PRT 让 Office、Teams、Edge 自动登录。
