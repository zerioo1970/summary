# 附录C　员工自查清单和报修信息

## 这个附录有什么用

给员工用的三样东西：五分钟自查清单、按现象找对应章节的表、报修时要提供的信息和收集方法。新电脑、新员工第一天，或者遇到登录、激活问题时，从这里开始。

## C.1 五分钟自查清单

按顺序做，哪一项不对就停下，去看右边的章节。第 0、2–5 项和网络检查也可以用[附录F　一键检查脚本](附录F-一键检查脚本.md)自动完成。

![五分钟自查清单](images/apxC-01-自查清单.png)

*原理示意图*

| 序号 | 检查什么 | 怎么查 | 看到什么算通过 | 不通过看 |
|---|---|---|---|---|
| 0 | 用域账号登录了 Windows | 命令提示符运行 `whoami` | 显示 `sample\zhangsan`，不是 `电脑名\账户名` | 第 22 章 |
| 1 | 能登录门户 | Edge 打开 `https://portal.partner.microsoftonline.cn` | 进入门户，右上角是自己的名字 | 第 5 章 |
| 2 | 电脑已混合加入 | 普通命令提示符 `dsregcmd /status` | `AzureAdJoined : YES`、`DomainJoined : YES` | 第 14 章 |
| 3 | 没有双重状态 | 同上，User State 段 | `WorkplaceJoined : NO` | 第 11 章 |
| 4 | 租户正确 | 同上，Tenant Details 段 | `TenantName` 是公司名，`AuthCodeUrl` 的域名是 `login.partner.microsoftonline.cn` | 第 19 章 |
| 5 | 拿到 PRT | 同上，SSO State 段 | `AzureAdPrt : YES`，更新时间最近 | 第 13 章 |
| 6 | 应用自动登录 | 打开 Outlook、Teams；用 Edge 打开门户 | 都不要求输入密码（Edge 欢迎页的「选择帐户」只作参考，第 12 章 12.1 节） | 第 12、17 章 |
| 7 | Office 已激活 | Word →「文件」→「帐户」 | 订阅产品，属于工作账号 | 第 15、20 章 |
| 8 | 只有一条工作或学校连接 | 「设置」→「帐户」→「访问工作或学校帐户」 | 只有「已连接到 … AD 域」 | 第 11 章 |
| 9 | Intune 已注册并同步（公司启用时） | 同上，点开域那一项 →「信息」→「同步」 | 有「信息」按钮，上次同步时间是刚才 | 第 10、23 章 |

## C.2 按现象查找

| 现象 | 看哪一章 |
|---|---|
| IT 说电脑有 hybrid joined 和 registered 两条记录 | [第 11 章](第11章-同一台电脑既有混合加入又有已注册记录.md) |
| Edge 欢迎页没有「选择帐户」，要手动输入账号 | [第 12 章](第12章-Edge没有「选择帐户」，要求手动输入账号.md) |
| Edge 头像登录时提示「目前无法使你登录」，错误代码 20、17、0 | [第 12 章](第12章-Edge没有「选择帐户」，要求手动输入账号.md)常见问题 |
| `AzureAdPrt : NO` | [第 13 章](第13章-AzureAdPrt显示NO.md) |
| 执行 `dsregcmd /leave` 后 `AzureAdJoined` 一直是 NO | [第 14 章](第14章-执行dsregcmdleave后AzureAdJoined一直是NO.md) |
| 新加域、重装后不能混合加入 | [第 14 章](第14章-执行dsregcmdleave后AzureAdJoined一直是NO.md) |
| Office 提示找不到许可证、需要激活 | [第 15 章](第15章-Office提示找不到许可证，无法激活.md) |
| 门户里没有「安装应用」或「安装 Office」按钮 | [第 16 章](第16章-门户里找不到「安装Office」按钮.md) |
| Outlook、Teams、OneDrive 反复要求输入密码 | [第 17 章](第17章-Office、Teams、OneDrive反复要求登录.md) |
| `whoami /upn` 显示 `@xxx.local`，云端登录名和 Windows 不一样 | [第 18 章](第18章-登录名后缀是.local，云端不认.md) |
| `TenantName` 不是公司名，或 `AuthCodeUrl` 的域名是 `login.microsoftonline.com` | [第 19 章](第19章-电脑注册到了错误的租户或国际版.md) |
| Office 原来正常，突然只能查看不能编辑 | [第 20 章](第20章-Office进入功能受限模式.md) |
| 很久没用的旧电脑上 Office 突然只能查看；门户设备列表里电脑太多 | [第 20 章](第20章-Office进入功能受限模式.md)、[第 21 章](第21章-Office激活的电脑超过5台.md) |
| Word 提示「再创建和编辑 5 天」「购买 Microsoft 365」「开始免费试用」，登录的是 QQ 邮箱等个人账号 | [第 15 章](第15章-Office提示找不到许可证，无法激活.md)常见问题 |
| 新电脑预装了家庭版、个人版 Office | [第 9 章](第09章-许可证授权和Office安装.md) 9.3 节、[第 15 章](第15章-Office提示找不到许可证，无法激活.md) |
| 想确认 Intune 已同步、Intune 推送的 Office 装好了没有 | [第 23 章](第23章-离线安装Office和确认Intune推送状态.md) 23.2、23.3 节 |
| 网络下载慢，要离线安装 Office；已经有离线安装包 | [第 23 章](第23章-离线安装Office和确认Intune推送状态.md) 23.4–23.6 节，照着做用 23.7 节的一页清单 |
| 用本机账户登录 Windows 时 Office 不能自动激活，手动登录报 AADSTS53000、53001、53003 | [第 22 章](第22章-用本机账户登录Windows时Office不能自动激活.md) |
| 应用弹出「允许我的组织管理我的设备」 | [第 8 章](第08章-应用自动登录.md) 8.5 节：选「否，仅登录此应用」 |
| 改密码后各应用要求重新登录 | [第 5 章](第05章-账号同步.md)、[第 7 章](第07章-登录Windows拿到PRT.md)常见问题 |
| Test-NetConnection 显示 False | [第 4 章](第04章-网络通讯方式和要放行的地址.md) |

## C.3 报修时要提供的信息

| 信息 | 怎么收集 |
|---|---|
| 账号和电脑名 | 账号：`zhangsan@sample.com.cn`；电脑名：普通命令提示符运行 `hostname` |
| dsregcmd 输出 | 普通命令提示符：`C:\Users\zhangsan> dsregcmd /status > %USERPROFILE%\dsreg.txt`，把 `C:\Users\zhangsan\dsreg.txt` 发给 IT |
| 加入失败时的诊断 | 管理员命令提示符：`C:\Windows\system32> dsregcmd /status > C:\Users\Public\dsreg-admin.txt`（存在公共目录，用 IT 的管理员账号提权时也能找到） |
| 登录名 | `whoami /upn` |
| 网络测试结果 | 第 4 章 4.3 节第 2 步的输出截图 |
| 代理设置 | `netsh winhttp show proxy` |
| 出错的应用和提示 | 截图（Windows 键 + Shift + S），注明时间 |
| Office 版本和账号 | Word →「文件」→「帐户」页截图 |
| 之前做过什么 | 例如：改过密码、执行过 `dsregcmd /leave`、在设置里连接过工作账号 |

![收集 dsregcmd 输出](images/apxC-02-收集信息.png)

*示意图，与真实界面可能有细节差异*

发送前看一眼 `dsreg.txt`：里面有设备 ID、租户 ID 和你的账号，只发给公司 IT，不要发到外部群里。

## 参考资料

- [使用 dsregcmd 命令对设备进行故障排除](https://docs.azure.cn/zh-cn/entra/identity/devices/troubleshoot-device-dsregcmd)（2026-12 查阅）
