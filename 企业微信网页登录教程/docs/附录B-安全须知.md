# 附录 B 安全须知

这一页按"上线前逐条检查"的方式写。每一条都说明：防的是什么、本书在哪里做了、你要检查什么。

---

## B.1 上线前检查清单

| # | 检查项 | 防的是什么 | 本书在哪里做的 | 怎么检查 |
|---|---|---|---|---|
| 1 | Secret 开发时只在用户机密里，上线时只在服务器的 `appsettings.Production.json` 里 | Secret 泄露后，别人能以你应用的身份调企业微信接口 | 第 4 章 4.3 节、第 8 章 8.3 节 | 项目文件夹、发布包、网页代码里搜不到真实 Secret |
| 2 | access_token 不交给浏览器 | 同上，token 在 2 小时内等于 Secret | 第 4 章只返回开头几位；`/api/me` 不返回 token | F12 网络面板里看不到完整 token |
| 3 | `/api/me` 只收 code，不收 userid | 防止改网址冒充别人 | 第 5 章 5.2 节 | 接口没有 userid 参数 |
| 4 | 调试接口在生产环境关闭 | `/api/employees/{loginName}` 能查任何人的手机号，`/api/dev/user/{userid}` 能查任何人的部门 | 第 7 章 7.5 节 | 正式网址打开 `/api/employees/zhangsan`、`/api/dev/token`、`/api/dev/user/zhangsan` 都是 404 |
| 5 | 服务器上不设 `ASPNETCORE_ENVIRONMENT=Development` | 开发环境会开放调试接口，并在出错时显示代码细节 | 第 8 章 8.1 节 | 第 4 项是 404 就说明对了 |
| 6 | 网站只用只读登录 `hr_reader` 连库，只能读 `dbo.Employee` 的三列 | 网站有漏洞或连接串泄露时，损失限制在"能读员工的登录名、姓名、手机号" | 第 2 章 2.1.2 节、第 9 章步骤 4 | `02-server-reader.sql` 最后的检查查询只返回 CONNECT 和三列的 SELECT |
| 7 | SQL 全部用参数 | SQL 注入 | 第 2、5 章 `@LoginName` | 第 2 章实测：`zhangsan' OR '1'='1` 只返回 404 |
| 8 | 页面填数据用 `textContent` | XSS：别人构造的内容在员工页面上执行 | 第 3 章 3.9 节 | 代码里没有 `innerHTML` |
| 9 | 拼进网址的 code、userid 先编码 | 来自浏览器的值改变网址的意思 | 第 5、6 章 `Uri.EscapeDataString` | — |
| 10 | 用过的 code 从地址栏去掉 | 刷新报 40029；地址栏里的 code 被别人看到 | 第 7 章 `replaceState` | 打开后地址栏是 `/` |
| 11 | 全站 HTTPS | code 在传输途中被截获 | 第 10 章 | 地址栏有锁图标 |
| 12 | 可信域名、企业可信 IP 都配上 | code 只能交给你的域名；Secret 只能从你的服务器用 | 第 11 章 | 两项在管理后台都有值 |
| 13 | stdout 日志平时关闭 | 日志文件越积越多；日志里有员工账号 | 第 9 章 9.5 节 | `web.config` 里 `stdoutLogEnabled="false"` |
| 14 | 应用可见范围只给需要的部门 | 不相关的人能打开应用 | 第 11 章步骤 4 | — |
| 15 | SQL Server 的 1433 端口不对外开放；网站不用 `sa` 连库 | 数据库被外网直接扫描、暴力破解 `sa` 密码 | 第 9 章 9.2 节、步骤 8 | 服务器防火墙里没有放行 1433 的入站规则；路由器没有把 1433 映射出去；连接串里是 `hr_reader` |
| 16 | 网站文件夹去掉继承权限，只留管理员、`SYSTEM` 和应用程序池账户 | 服务器上的其他账户读到 `appsettings.Production.json` 里的 Secret | 第 9 章步骤 7 | `icacls D:\sites\WeComLogin` 里没有 `BUILTIN\Users` |
| 17 | 网站的备份也要保护 | 备份文件夹里同样有 `appsettings.Production.json` | 第 9 章 9.6 节 | 备份文件夹只有管理员能进 |
| 18 | http 一律跳 https | 员工手工输入 `hr.abc.com` 时走了不加密的 http | 第 10 章步骤 9 | `curl.exe -I http://hr.abc.com/` 返回 301 |

---

## B.2 `appsettings.Production.json` 的保护

这个文件里有 Secret 和数据库密码。

| 做法 | 说明 |
|---|---|
| 只放在服务器上 | 不放进项目、不进发布包、不发给别人（第 8 章 8.3 节） |
| 文件夹权限 | `D:\sites\WeComLogin` 去掉从 D 盘继承来的权限，只给 `Administrators`、`SYSTEM` 和应用程序池账户 `IIS AppPool\WeComLogin`（只读）。不要给 Everyone、Users（第 9 章步骤 7） |
| 备份 | 第 9 章 9.6 节的备份里也有这个文件，备份文件夹同样只给管理员 |
| 浏览器访问不到 | 它不在 `wwwroot` 里，`UseStaticFiles` 不会发它（第 3 章 3.8 节实测：`wwwroot` 以外的文件都是 404） |
| 怀疑泄露时 | 立即在管理后台重置应用 Secret；修改 `hr_reader` 的密码；更新配置后回收应用程序池 |

更进一步的做法是把 Secret 放进 Windows 的环境变量或专门的密钥管理服务，本书为保持简单没有采用。

---

## B.3 code 为什么安全，又为什么还要 HTTPS

| code 的设计 | 作用 |
|---|---|
| 字面上看不出是谁 | 地址栏、日志里出现也不直接暴露身份 |
| 只能用一次 | 后端用过以后别人拿到也没用 |
| 5 分钟过期 | 没被用掉的 code 也很快失效 |
| 只能被可信域名的网站使用 | 换 userid 时企业微信检查域名，不对就 50001 |

剩下的风险在"code 被用掉之前的那几百毫秒里被人截获"。所以必须 HTTPS：传输加密以后，网络上的人看不到网址里的 code。

本书的 `state` 固定写 `wecom`，没有拿它做校验。更严格的做法是每次生成一个随机值、存进 Cookie，跳回时核对，防止别人诱导员工打开一个伪造的跳回链接。本书的页面只显示员工自己的信息、没有任何修改操作，所以没有做。

---

## B.4 本书没做、以后可能需要的

| 需求 | 什么时候需要 | 做法方向 |
|---|---|---|
| 登录状态（Cookie 会话） | 有多个页面、多个接口都要知道"当前是谁"时。本书每次打开都重新走一遍授权，只适合一个页面 | `/api/me` 成功后用 ASP.NET Core 的 Cookie 认证发一个登录 Cookie，其他接口检查它 |
| access_token 缓存 | 访问量大、gettoken 调得太频繁时 | token 有效 7200 秒，存在内存里，快过期时再取；多台服务器时要共享 |
| 部门名称缓存 | 部门很多、打开页面明显变慢时 | 按部门 ID 缓存名称几分钟 |
| 操作日志 | 页面以后能修改数据时 | 记录谁在什么时间做了什么，存数据库 |
| 手机号从企业微信取 | 员工表里没有手机号时 | 授权改用 `snsapi_privateinfo`，员工手动同意后用 `user_ticket` 调 `auth/getuserdetail`；本书用自己的员工表，不需要 |

---

## B.5 日志里写了什么

| 日志 | 内容 | 是否敏感 |
|---|---|---|
| `1/5 收到 code：…` | code | 低：一次有效、5 分钟过期，写日志时通常已经用掉了 |
| IIS 自己的访问日志（默认在 `C:\inetpub\logs\LogFiles`） | 每个请求的网址，包括 `/api/me?code=...` 里的 code、访问者 IP | 低：理由同上。这个日志 IIS 一直在写，不受 `stdoutLogEnabled` 控制，按公司规定定期清理 |
| `2/5 取到 access_token` | 只写"取到"，**不写 token 本身** | — |
| `3/5 code 换出 userid：…`、`5/5 查到员工：…` | 员工账号 | 中：能看出谁在什么时候打开了应用 |
| 错误日志里的 `errmsg` | 真实企业微信的 `errmsg` 带 `from ip` | 低 |

**不要**为了排错在日志里打出 Secret、access_token 或连接串。`warn`、`fail` 级别的日志还会进事件查看器（第 9 章 9.5 节），同样不要在里面写这些。
