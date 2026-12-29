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

按现象找到出问题的环节和处理的章节，用[第三部分导读](第三部分导读-故障定位.md)的故障定位表。表按第 2 章的六个环节分组，每一行写了现象、问题出在流程图的哪一步、先确认什么、看哪一章。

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
