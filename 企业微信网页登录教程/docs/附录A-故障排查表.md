# 附录 A 故障排查表

出了问题，先按 A.1 判断卡在哪一步，再到对应的表里找现象。手机上打不开网站、证书和域名的问题在 A.7。表里标"实测"的，是本书在沙箱里实际得到的结果（连企业微信的部分是直接连真实服务器）；标"测试工具验证"的，是用按官方返回格式写的测试程序验证了代码的反应，真实服务器上未实测；标"官方"的，来自企业微信或微软的文档说明；其余是根据官方说明整理的，未实机验证。

---

## A.1 先判断卡在哪一步

| 页面停在哪里 | 说明 | 看哪里 |
|---|---|---|
| 浏览器自己的错误页（"无法访问此网站"、证书错误） | 请求没到你的网站：域名、网络、证书 | A.7 |
| "HTTP ERROR 404"、IIS 错误页（500.xx、502.5、503、403.14） | 网站没起来或路径不对 | A.4 |
| "请在企业微信客户端打开链接" | 不是在企业微信里打开的 | A.3 第一行 |
| 一直是"正在识别身份…" | 后端在等数据库或企业微信 | 下表，看日志最后一条 |
| 红字说明 | 按红字和 errcode 找原因 | A.2、A.3 |

后端的分步日志（第 6 章起）在开发时显示在 VS 控制台，在 IIS 上要打开 stdout 日志（第 9 章 9.5 节）：

| 最后一条日志 | 卡在哪一步 | 先查什么 |
|---|---|---|
| 一条都没有 | 请求没到 `/api/me` | 网址、网站是否在运行、浏览器 F12 网络面板 |
| `1/5 收到 code` 后面紧跟 `fail` | 连不上企业微信 | `ApiBase` 配置、这台电脑能否上外网 |
| `2/5 取 access_token 失败：…` | 取 token | 看 errcode：40001、40013、60020 |
| `3/5 code 换 userid 失败：…` | 换 userid | 看 errcode：40029、50001、60020 |
| `3/5 不是企业成员` | 打开的人不是企业成员 | 正常拒绝 |
| `4/5 读成员失败：…` | 读成员 | 看 errcode：60011、60111；可见范围 |
| `4/5 部门 N 读取失败：…` | 读某个部门（不影响其他信息） | 可见范围是否包含这个部门 |
| `4/5 部门：…` 后面紧跟 `fail` | 连数据库 | 连接串、SQL Server、`hr_reader` |
| `5/5 员工表里没有：…` | 员工表 | `dbo.Employee.LoginName` 和企业微信账号是否一致 |

---

## A.2 页面上的红字

| 红字 | 状态码 | 原因 | 处理 | 出处 |
|---|---|---|---|---|
| 缺少 code，请从企业微信里打开 | 400 | 直接打开了 `/api/me` | 从企业微信应用里打开 | 第 5 章，实测 |
| 身份验证失败，请从企业微信重新打开 | 401 | code 无效（40029）或域名不对（50001） | 看 errcode | 第 5 章，实测 |
| 你不是本企业成员，不能使用 | 403 | 企业微信只返回了 openid | 正常拒绝 | 第 5 章，实测 |
| 系统里没有你的员工资料（xxx），请联系管理员 | 404 | 员工表里没有这个账号 | 在 `dbo.Employee` 补上，`LoginName` 填企业微信账号 | 第 5 章，实测 |
| 服务器取 access_token 失败 | 500 | CorpID、Secret 不对，或 IP 不可信 | 看 errcode | 第 5 章，实测 |
| 读取企业微信成员信息失败 | 500 | 成员不在可见范围内，或已删除 | 看 errcode | 第 6 章，测试工具验证 |
| 服务器出错，状态码 500 | 500 | 后端抛了异常（例如数据库连不上） | 看日志里的 `fail` | 第 7 章，实测 |
| 部门显示"部门N（无法读取）" | 200 | 某个部门读不到 | 可见范围加上这个部门 | 第 6 章，测试工具验证 |

---

## A.3 企业微信的错误码

所有错误的 HTTP 状态码都是 200，要看 `errcode`。

| errcode | 含义 | 常见原因 | 处理 | 出处 |
|---|---|---|---|---|
| —（页面"请在企业微信客户端打开链接"） | 不是在企业微信里打开 | 用电脑浏览器、手机自带浏览器打开了授权链接 | 在企业微信里打开 | 实测（第 9 章） |
| 40001 | 不合法的 secret 参数 | Secret 不是这个应用的；重置过 Secret 还用旧的；应用已停用 | 重新查看 Secret | 官方；测试工具验证 |
| 40013 | 不合法的 CorpID | 企业ID 写错；用户机密或 Production 文件里填错 | 管理后台「我的企业」核对 | 真实服务器实测（第 1、4、8 章） |
| 40014 | 不合法的 access_token | token 写错、过期 | 重新取 token | 真实服务器实测（第 1 章） |
| 40029 | 不合法的 oauth_code | code 用过了（刷新带 code 的页面）、超过 5 分钟、多个地方用了同一个 code | 第 7 章 `replaceState`；从应用入口重新打开 | 官方；测试工具验证 |
| 41002 | 缺少 corpid 参数 | 配置里 CorpId 为空 | 填上 | 真实服务器实测（第 1 章） |
| 41004 | 缺少 corpsecret 参数 | 配置里 Secret 为空 | 填上 | 真实服务器实测（第 1 章） |
| 42001 | access_token 已过期 | token 超过 7200 秒 | 本书每次都重新取，不会遇到；做了缓存才会遇到 | 官方 |
| 50001 | redirect_url 未登记可信域名 | 跳回的域名和可信域名不完全一致；用了"通讯录同步"的 Secret | 两处写成同一个域名；用这个自建应用的 Secret | 官方；测试工具验证 |
| 60011 | 指定的成员/部门/标签参数无权限 | 成员或部门不在应用可见范围内 | 可见范围按部门设置 | 官方 |
| 60020 | 不安全的访问 IP | 服务器公网出口 IP 不在企业可信 IP 里；刚配置还没过 1 分钟。**开发电脑上看到它是正常的**，说明 token 已取到、代码写对了（第 5 章步骤 2） | 第 11 章步骤 2 | 官方 |
| 60111 | UserID 不存在 | 成员已删除或离职 | 正常情况 | 官方；测试工具验证 |
| 60123 | 无效的部门 id | 部门不存在 | — | 官方；测试工具验证 |

官方全局错误码：<https://developer.work.weixin.qq.com/document/path/90313>。真实服务器返回的 `errmsg` 后面带有 `more info at https://open.work.weixin.qq.com/devtool/query?e=错误码`，打开可以看官方的排查说明。

---

## A.4 网站和 IIS

| 现象 | 在哪里看到 | 原因 | 处理 | 出处 |
|---|---|---|---|---|
| 打开 `/` 是浏览器的 404 错误页（"HTTP ERROR 404"） | 浏览器 | `UseDefaultFiles` 漏了或顺序反了；文件不在 `wwwroot` | 第 3 章 3.8 节 | 实测 |
| 页面只有一行"WeComLogin 正在运行" | 浏览器 | 第 2 章的 `MapGet("/")` 没删 | 删掉 | 实测 |
| 中文乱码 | 浏览器 | `index.html` 存成了 GBK | 存成 UTF-8 | 实测 |
| 刷新后报"身份验证失败" | 浏览器 | 没去掉地址栏里的 code | 第 7 章 7.3 节 | 实测 |
| 打开 `/` 后不停跳转 | 浏览器 | `RedirectUri` 配错；`get('code')` 拼错 | 第 7 章常见问题 | 按代码分析 |
| `Failed to bind to address ... address already in use` | 控制台 | 端口被占用 | 关掉旧程序 | 实测 |
| `Failed to load configuration from file ...json` | 控制台、stdout 日志 | 配置文件 JSON 写错 | `LineNumber` 加 1 找那一行 | 实测 |
| HTTP 错误 500.19（0x8007000d） | 浏览器 | 没装 Hosting Bundle，或先装 Hosting Bundle 后装 IIS | 装或修复 Hosting Bundle，重启 IIS | 微软文档 |
| HTTP 错误 500.30 | 浏览器 | 程序启动失败 | 打开 stdout 日志 | 微软文档 |
| HTTP 错误 500.31 | 浏览器 | 找不到 .NET 10 运行时 | 装 .NET 10 Hosting Bundle | 微软文档 |
| HTTP 错误 500.19，刚加了 `web.config` 跳转规则 | 浏览器 | 服务器没装 URL Rewrite 模块 | 第 10 章步骤 9 安装 | 微软文档 |
| HTTP 错误 502.5 | 浏览器 | 程序进程没能启动 | 打开 stdout 日志；核对 `web.config` 是发布包里的 | 微软文档 |
| HTTP 错误 503 | 浏览器 | 程序连续启动失败，IIS 停掉了应用程序池 | 先改好启动失败的原因，再启动应用程序池 | 微软文档 |
| HTTP 错误 403.14 | 浏览器 | 网站物理路径没指到放 `web.config` 的那层 | 第 9 章步骤 6 | 微软文档 |
| 新网站启动不了 | IIS 管理器 | 别的网站占着同一个端口 | 第 9 章步骤 1：判断情况 A 还是 B，**不要随便停别的网站** | — |
| 加了网站以后别的网站打不开 | 浏览器 | 停了别人在用的 `Default Web Site`，或者抢了它的端口 | 恢复原来的网站；按第 9 章情况 B 用 8080，第 10 章按主机名绑定 | — |
| 生产环境里 `/api/employees/...` 能查到数据 | 浏览器 | 运行环境被设成了 Development | 去掉 `ASPNETCORE_ENVIRONMENT=Development` | 实测（反过来验证：Production 时是 404） |
| 改了配置不生效 | 浏览器 | 程序启动时读配置 | VS 里重新运行；IIS 里回收应用程序池 | 按代码分析 |
| 复制文件提示"文件正在使用" | 复制窗口 | 网站在运行 | 放 `app_offline.htm` | 微软文档 |

---

## A.5 后端代码

| 现象 | 原因 | 处理 | 出处 |
|---|---|---|---|
| 编译报 CS1678 / CS1661，说参数应为 `HttpContext` | lambda 里的 `return` 类型不一致 | 都用 `Results.Xxx(...)` | 实测（第 2 章） |
| 编译报 CS1579，`JsonNode` 不能 `foreach` | 少了 `.AsArray()` | 加上 | 实测（第 6 章） |
| 400，`Required parameter "string xxx" was not provided` | lambda 参数名和路由模板不一致；或参数没写成可空 | 名字一致；可空参数写 `string?` | 实测（第 2、5 章） |
| `HttpRequestException ... 404 (Not Found)` | `ApiBase` 末尾多了 `/` | 去掉 | 实测（第 4 章） |
| `HttpRequestException`，括号里是 `(qyapi.weixin.qq.com:443)` | 这台电脑上不了外网，或者 `ApiBase` 域名写错 | 检查网络和 `ApiBase` | 实测（第 4 章） |
| `TaskCanceledException ... HttpClient.Timeout of 10 seconds` | 10 秒内连不上企业微信 | 检查网络、防火墙 | 实测（第 4 章） |
| 启动时 `InvalidOperationException: 没有配置 WeCom:CorpId…` 或 `…有没配置的` | 开发时用户机密没填；上线时 `appsettings.Production.json` 没放或少了项 | 第 4 章步骤 1、第 8 章步骤 1 | 实测（第 4、7、8 章） |
| `NullReferenceException` | 没判断 errcode 就取 `access_token` | 先判断 errcode | 实测（第 4 章） |
| `The parameterized query ... expects the parameter '@LoginName', which was not supplied.` | userid 是 null（外部人员）还拿去查库 | 先判断 userid 是否为 null | 实测（第 5 章） |

---

## A.6 SQL Server

| 现象 | 原因 | 处理 | 出处 |
|---|---|---|---|
| `Login failed for user 'hr_reader'.`（18456） | 没开混合验证（或开了没重启）、密码错、登录被禁用；服务器上 `hr_reader` 以前建过、密码没改 | 第 2 章 2.1.1 节；服务器上重新执行 `02-server-reader.sql`（会改密码，第 9 章步骤 4）；SSMS 里用 hr_reader 登录一次 | 实测（第 2、9 章） |
| `Certificate failed chain validation` | 连接串少了 `TrustServerCertificate=True` | 加上 | 实测（第 2 章） |
| `A network-related or instance-specific error ...` | SQL Server 没运行；实例名写错。沙箱（Linux）里实测括号里是 `error: 35`；Windows 上常见的是 `error: 26`（找不到指定的实例，多是命名实例没写 `.\实例名`）或 `error: 40`（无法打开连接） | 启动服务；核对 `Server=` | 实测（第 2 章）；Windows 上的错误号来自微软文档 |
| `The SELECT permission was denied on the column ...`（Msg 230） | 代码查的列不在 `02-server-reader.sql` 授权的三列里 | 代码和脚本里的列名保持一致 | 实测（第 9 章） |
| 页面停在"正在识别身份…"十几秒 | 连不上数据库时 SqlClient 默认最长等 15 秒 | 等它超时，看日志 | — |

---

## A.7 域名、证书和手机（第 10、11 章）

这一节都是根据官方说明整理的，⚠ 未实机验证。

| 现象 | 在哪里看到 | 原因 | 处理 |
|---|---|---|---|
| `Resolve-DnsName hr.abc.com` 查不到 IP | 你的电脑 | DNS 解析没加或还没生效 | 第 10 章步骤 3；等几十分钟再查 |
| 外网打不开，内网用 IP 能打开 | 外网设备 | 端口映射没做，或运营商封了 80/443 | 第 10 章步骤 4；问网络管理员和运营商 |
| 提示网站未备案、被拦截 | 外网设备 | 备案没通过，或备案的接入商和实际网络不一致 | 等备案通过；备案信息要和实际接入一致 |
| 手机流量能打开，连公司 Wi-Fi 打不开 | 手机 | 路由器不支持 NAT 回流 | 第 10 章步骤 4：打开 NAT 回流，或内网 DNS 单独解析 |
| win-acme 验证失败 | `wacs.exe` 窗口 | 外网访问不到 `http://hr.abc.com/.well-known/...`：80 端口没开、DNS 没生效、没备案 | 先确认外网能打开 `http://hr.abc.com/`；加 `--test --verbose` 运行看过程 |
| 验证时 `.well-known/acme-challenge/...` 404 | `wacs.exe` 窗口 | 选了 FileSystem 验证，ASP.NET Core 网站只发 `wwwroot` 里的文件 | 用默认的 SelfHosting 验证（主菜单 `N`） |
| 证书不受信任、域名不匹配 | 浏览器 | 443 绑定用的不是 `hr.abc.com` 的证书 | IIS 绑定里选 win-acme 申请的证书 |
| 两个月后浏览器报证书过期 | 浏览器 | 自动续期失败：80 端口被关、win-acme 文件夹被删、续期任务被禁用 | 恢复 80 端口；`wacs.exe` → `A` 看续期记录，手动续期一次 |
| `http://` 没有跳到 `https://` | 浏览器、`curl.exe -I` | 发布包里没有第 10 章的 `web.config`，或服务器没装 URL Rewrite | 第 10 章步骤 9 |
| 可信域名校验不通过 | 企业微信管理后台 | 校验文件 `WW_verify_xxx.txt` 没放进 `wwwroot`、文件名改了、外网访问不到 | 外网浏览器打开 `https://hr.abc.com/WW_verify_xxx.txt` 能看到内容（第 11 章步骤 1） |
| 提示域名主体和企业不一致 | 企业微信管理后台 | 域名备案不是公司名义 | 第 10 章 10.2 节 |
| 工作台里找不到应用 | 手机 | 你不在可见范围内 | 第 11 章步骤 4 |
| 页面显示"请在企业微信客户端打开链接" | 手机 | 用手机自带浏览器或微信打开了，不是企业微信 | 在企业微信「工作台」里点应用 |
