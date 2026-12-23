# 企业微信网页登录教程（HTML + fetch + Minimal API + ADO.NET）

> 版本基线
> - 后端：.NET 10（实测 SDK 10.0.405）+ C# 14 + Visual Studio 2026｜ASP.NET Core Minimal API｜`Microsoft.Data.SqlClient 7.1.1`（另引用 `System.Security.Cryptography.Pkcs 10.0.14` 消除 NU1903 警告）
> - 前端：原生 HTML + 纯 JavaScript + 浏览器自带 `fetch`，一个 `index.html` 放在后端的 `wwwroot` 里。不用 TypeScript、npm、打包工具和框架（规范 6.1 例外，2026-12-22 确认）
> - 数据库：SQL Server（实测 2022），**SQL 登录**（用户名 + 密码），示例库 `HRDB`，表 `dbo.Employee`（LoginName / EmpName / Mobile）
> - 部署：Windows Server + IIS（.NET 10 Hosting Bundle，写书时 10.0.16），网站和 SQL Server 装在同一台机器上
> - 企业微信：自建应用｜OAuth2 网页授权（`snsapi_base` 静默授权）｜服务端 API `gettoken`、`auth/getuserinfo`、`user/get`、`department/get`
>
> 代码直接连真实的企业微信（`qyapi.weixin.qq.com`、`open.weixin.qq.com`），只用 .NET 自带的 `HttpClient` 和 `System.Text.Json.Nodes.JsonNode`，不引入第三方 SDK。**第 10 章结束时的 `code/ch10/WeComLogin` 就是可以直接部署的正式版本**，只需要在服务器上按 `code/ch08/server/appsettings.Production.json` 的格式填好你的 CorpID、AgentId、Secret、域名和数据库密码。

---

## 这本教程写给谁

- 熟悉 C# 和 ADO.NET，能用 `SqlConnection` / `SqlCommand` / `SqlDataReader` 查 SQL Server。
- 没写过 ASP.NET Core Minimal API，网页前端只会一点 HTML。
- 要做出这样一个东西：员工在手机企业微信里点开应用，页面自动认出"我是谁"，不用输入账号密码，显示他的**登录名、姓名、手机号**（来自你的数据库）和**部门名称**（来自企业微信通讯录，属于多个部门时全部显示，用顿号隔开）。

## 整体架构

```mermaid
graph TB
    A["手机企业微信<br/>点开应用"] --> B["企业微信授权页<br/>认出员工，带着 code 跳回"]
    B --> C["网页 index.html<br/>拿到 code 调 /api/me"]
    C --> D["Minimal API<br/>code 换 userid"]
    D --> G["企业微信通讯录<br/>user/get + department/get 查部门名称"]
    G --> E["SQL Server<br/>按 LoginName 查姓名、手机号"]
    E --> F["页面显示<br/>登录名、姓名、手机号、部门"]
```

网页 `index.html` 放在 Minimal API 项目的 `wwwroot` 里，**同一个 IIS 站点、同一个域名**同时提供页面和接口。这样做的理由：不用处理跨域（CORS）；企业微信后台只需要配一个可信域名；服务器上只维护一个站点。

## 配置和机密放在哪

| 配置 | 开发电脑 | 服务器 |
|---|---|---|
| 企业微信接口地址、授权地址 | `appsettings.json`（固定值） | 同左，随发布包带上去 |
| CorpID、AgentId、Secret、RedirectUri | VS「管理用户机密」（不在项目文件夹里，第 4 章） | `appsettings.Production.json`（只放在服务器上，第 8 章） |
| 数据库连接串 | `appsettings.json` | `appsettings.Production.json` |

缺了任何一项企业微信配置，程序启动时就报错退出，并说明缺的是什么。

## 开发电脑上能看到什么

真实的 code 只有手机企业微信能拿到，而且网页必须在已备案的可信域名下（第 10、11 章）。所以：

| 章 | 在开发电脑上能看到 |
|---|---|
| 第 2、3 章 | 全部：查库、网页显示 |
| 第 4 章 | 用你真实的 CorpID、Secret 取到 access_token |
| 第 5 章 | 接口走到"用 code 换 userid"，得到 40029（code 是假的）或 60020（电脑 IP 不在企业可信 IP 里），**两种都说明代码写对了**；换出 userid 要到第 11 章 |
| 第 6 章 | 用开发用接口 `/api/dev/user/你的账号` 检查查部门：多数情况是 60020（同上，代码写对了）；电脑和服务器的公网出口 IP 相同时，第 11 章配好企业可信 IP 后能直接看到部门名称 |
| 第 7 章 | 网页正确跳到企业微信授权地址，企业微信显示"请在企业微信客户端打开链接" |
| 第 11 章 | 手机上完整走通，看到自己的信息 |

书中每个输出都注明出处：**真实服务器实测**（在沙箱里直接连 `qyapi.weixin.qq.com`，用编造的 CorpID）、**测试工具验证**（真实服务器上无法制造的情况，作者用按官方返回格式写的测试程序验证了代码的反应，在 `tools/mock/`，读者不需要）、**官方**（来自官方文档）、**未实机验证**。

## 必须提前准备：已备案的域名

企业微信规定，网页授权跳回的地址必须在应用的**可信域名**下；现在新建的自建应用，可信域名的 **ICP 备案主体必须与企业微信认证主体相同或有关联关系**。你目前没有这样的域名和 HTTPS 证书，所以：

| 阶段 | 需要域名吗 | 说明 |
| --- | --- | --- |
| 第 1–8 章 | 不需要 | 在开发电脑上写完全部代码并发布 |
| 第 9 章 | 不需要 | 用服务器 IP 访问，验证 IIS 部署成功 |
| 第 10 章 | **需要** | 用公司主体买域名、办备案、申请免费证书。备案通常需要 1–3 周，建议现在就开始办 |
| 第 11 章 | **需要** | 企业微信后台配置 + 手机实测 |

## 开工前先确认这几件事

第 1–9 章在开发电脑和服务器上就能做完，但第 10、11 章要求下面几件事都满足。有一件做不到，网站就没法在手机企业微信里打开。**建议先花半天问清楚，再开始第 2 章。**

| # | 要确认的事 | 怎么确认 | 做不到时 |
|---|---|---|---|
| 1 | 企业微信是**已认证**的企业，认证主体就是你们公司 | 管理后台「我的企业 → 企业信息」看认证状态（⚠ 菜单名以后台为准） | 先完成企业认证。可信域名要求备案主体和认证主体一致（第 10 章 10.2 节） |
| 2 | 你是企业微信管理员，或者能请管理员配合 | 能登录管理后台 `work.weixin.qq.com`，能进「应用管理」 | 第 1、11 章的建应用、看 Secret、配可信域名和可信 IP 都要管理员做 |
| 3 | 员工表里每个人的 `LoginName` 等于他在企业微信里的**账号** | 管理后台「通讯录」点开一个成员，看"账号"一栏，和员工表对一下（第 2 章 2.1.2 节） | 不一致的人打开页面会提示"系统里没有你的员工资料"。先把员工表补齐或改对 |
| 4 | 服务器所在的网络**能办 ICP 备案** | 问网络管理员或运营商：这条线路能不能备案（企业专线一般可以，普通企业宽带往往不行） | 见下面"替代做法" |
| 5 | 公司有**固定公网 IP** | 问网络管理员或运营商 | 动态 IP 一变，域名解析和企业可信 IP 都要跟着改，网站会时断时续。见"替代做法" |
| 6 | 外网能访问到服务器的 **80 和 443 端口** | 运营商不封这两个端口，路由器或防火墙能做端口映射（第 10 章步骤 4） | 80 端口申请和续期证书要一直用；443 是员工访问用的。见"替代做法" |
| 7 | 员工连公司 Wi-Fi 时，也能用域名访问到服务器 | 路由器支持"NAT 回流"（也叫回环、Hairpin NAT），或者公司有内网 DNS（第 10 章步骤 4） | 员工只能用手机流量打开，连上公司 Wi-Fi 就打不开 |
| 8 | 服务器能访问外网 | 服务器上浏览器能打开 `https://qyapi.weixin.qq.com/` | 请网络管理员放行服务器出站的 443 端口 |

**替代做法**（第 4、5、6 条做不到时）：把网站放到云服务器上，在云服务商那里备案。这样"网站和 SQL Server 在同一台机器"的前提就变了：网站要通过 VPN 或专线连回公司的 SQL Server，或者把员工表的三列定时同步到云上。连接串要改，**绝不能把 SQL Server 的 1433 端口直接开放到外网**。本书不展开这种做法，代码本身不用改。

**最短路径**：第 2–7 章，约 8 小时，写完网站的全部代码。
**完整路径**：11 章 + 2 附录，按每天 2 小时约 2–3 周（不含等待备案的时间）。

## 本地开发各章的写法

第 3–7 章每章都按同一个顺序写：

| 顺序 | 小节 | 作用 |
|---|---|---|
| 1 | 这一章做什么 | 完整的 19 步三方图，本章负责的步骤用橙色底框出 |
| 2 | 原理 | 这一段是怎么工作的 |
| 3 | 实现思路 | 为什么这样做，别的做法为什么不选 |
| 4 | 开发步骤 | 编号；每步写明改哪个文件、完整代码、看到什么算做对 |
| 5 | 运行和验证 | 操作、页面显示、后端日志、浏览器 F12 网络面板 |
| 6 | 常见问题 | 现象、在哪里看到、原因、怎么处理 |
| 7 | 练习和参考答案 | 带验收标准 |

书里有三种编号，写法固定，不会混用：

| 写法 | 指的是 | 例子 |
|---|---|---|
| 第 N 步 | 第 1 章 1.6 节完整流程里的 19 步 | "第 10 步：网页请求 `/api/me?code=`" |
| 步骤 N | 某一章里你要动手做的操作 | "第 9 章步骤 4：建只读登录" |
| `N/5` | 后端日志的编号，`/api/me` 走到第几段（第 5 章是 `N/4`，第 6 章起加了查部门，变成 `N/5`） | `3/5 code 换出 userid` |

代码保持最简：`Program.cs` 里直接写，匿名对象 + `JsonNode`，不定义 JSON 类，不做 token 缓存和封装；前端只有一个 `index.html`。

---

## 进度

| 章节 | 状态 |
| --- | --- |
| [第 1 章 网页怎么知道"你是谁"](docs/第01章-网页怎么知道你是谁.md) | ✅ |
| [第 2 章 Minimal API 用 ADO.NET 读员工](docs/第02章-MinimalAPI用ADO.NET读员工.md) | ✅ |
| [第 3 章 HTML 和 fetch 显示员工信息](docs/第03章-HTML和fetch显示员工信息.md) | ✅ |
| [第 4 章 后端取 access_token](docs/第04章-后端取access_token.md) | ✅ |
| [第 5 章 用 code 换 userid](docs/第05章-用code换userid.md) | ✅ |
| [第 6 章 查部门名称](docs/第06章-查部门名称.md) | ✅ |
| [第 7 章 页面接入授权流程](docs/第07章-页面接入授权流程.md) | ✅ |
| [第 8 章 发布网站](docs/第08章-发布网站.md) | ✅ |
| [第 9 章 部署到 Windows Server + IIS](docs/第09章-部署到WindowsServer和IIS.md) | ✅ |
| [第 10 章 域名、备案和 HTTPS 证书](docs/第10章-域名、备案和HTTPS证书.md) | ✅ |
| [第 11 章 企业微信后台配置与手机实测](docs/第11章-企业微信后台配置与手机实测.md) | ✅ |
| [附录 A 故障排查表](docs/附录A-故障排查表.md) | ✅ |
| [附录 B 安全须知](docs/附录B-安全须知.md) | ✅ |

---

## 目录

### 第一部分 原理

**[第 1 章 网页怎么知道"你是谁"](docs/第01章-网页怎么知道你是谁.md)**
- 为什么网页自己拿不到身份：身份在企业微信手里，要走一次授权跳转
- 网页授权和 code：授权链接逐个参数讲，code 一次有效、5 分钟过期
- 三个凭证 CorpID、AgentId、Secret，以及 access_token
- 动手：建自建应用，用浏览器调 `gettoken`

### 第二部分 本地开发

**[第 2 章 Minimal API 用 ADO.NET 读员工](docs/第02章-MinimalAPI用ADO.NET读员工.md)**（实现查库、第 19 步）
- 建 HRDB、Employee 表和只读 SQL 登录 `hr_reader`
- VS 2026 新建「ASP.NET Core 空」项目，`MapGet` 和路由参数，`appsettings.json` 连接串
- `Results.Ok` / `Results.NotFound` 返回 JSON；看懂 VS 控制台日志

**[第 3 章 HTML 和 fetch 显示员工信息](docs/第03章-HTML和fetch显示员工信息.md)**（实现第 2、8、19 步）
- `wwwroot` 和 `UseDefaultFiles` / `UseStaticFiles`：后端顺便提供网页
- `fetch` + `await`：网页调用 `/api/employees/zhangsan`，按状态码区分查到和查不到
- 修改页面元素：`getElementById`、`textContent`、`hidden`；F12 网络面板看请求

**[第 4 章 后端取 access_token](docs/第04章-后端取access_token.md)**（实现第 11、12 步）
- 接口地址写在 `appsettings.json`；CorpID、Secret 放进用户机密；没配置就不启动
- `HttpClient` 只建一个、超时 10 秒；`GetFromJsonAsync<JsonNode>` 读返回，按 `errcode` 判断成败
- 开发电脑和"企业可信 IP"

**[第 5 章 用 code 换 userid](docs/第05章-用code换userid.md)**（实现第 10、13、14 步和查库）
- 新增 `GET /api/me?code=`：gettoken → `auth/getuserinfo` → 查库
- userid 和 openid 两种返回；每种失败一个状态码（400/401/403/404/500）
- 每一步写一行日志，看日志判断停在哪一步

**[第 6 章 查部门名称](docs/第06章-查部门名称.md)**（实现第 15–18 步）
- `user/get` 拿部门 ID 数组，逐个 `department/get` 拿名称，用顿号连接
- 为什么不建部门表；为什么手机号不从企业微信拿（2022-06-20 以后新建的自建应用 `user/get` 不返回手机号）
- 某个部门读不到时怎样处理

**[第 7 章 页面接入授权流程](docs/第07章-页面接入授权流程.md)**（实现第 3、4、9、10 步，串起全部 19 步；7.9 节按 19 步列出代码）
- 后端 `GET /api/auth-url` 按配置拼授权链接；网页没有 code 就跳过去
- 有 code 就调 `/api/me`；用 `history.replaceState` 去掉地址栏里的 code，防止刷新报 40029
- 加载中、成功、失败三种状态；调试接口只在开发环境开放

### 第三部分 部署

**[第 8 章 发布网站](docs/第08章-发布网站.md)**
- `appsettings.Production.json`：CorpID、AgentId、Secret、RedirectUri、服务器连接串
- 开发环境和生产环境的区别、配置叠加
- VS 2026「发布 → 文件夹」，看懂发布包里的每个文件；在本机以生产环境试运行

**[第 9 章 部署到 Windows Server + IIS](docs/第09章-部署到WindowsServer和IIS.md)**
- 服务器管理器安装 IIS 角色；安装 .NET 10 Hosting Bundle，装完为什么要重启 IIS
- 新建网站，应用程序池选「无托管代码」及原因
- 先查服务器现状（已有网站、端口、验证模式），不影响正在使用的系统
- SQL Server 建只读登录 `hr_reader`（只授权三列）；复制发布包、收紧目录权限、stdout 日志；防火墙
- 备份、更新和回滚
- 动手：用 `http://服务器IP/` 验证页面和接口，查出服务器公网出口 IP

**[第 10 章 域名、备案和 HTTPS 证书](docs/第10章-域名、备案和HTTPS证书.md)**
- 为什么企业微信要求备案主体和企业一致
- 以公司主体买域名、办 ICP 备案；DNS 解析和端口映射
- win-acme 申请免费 HTTPS 证书并自动续期；http 自动 301 跳到 https
- 页面底部加备案号、项目里加 `web.config` 跳转规则（网站代码的最终版本）

**[第 11 章 企业微信后台配置与手机实测](docs/第11章-企业微信后台配置与手机实测.md)**
- 可信域名：`WW_verify_xxx.txt` 放进 `wwwroot` 完成校验
- 企业可信 IP；应用主页设为 `https://你的域名/`；可见范围**按部门**设置
- 手机企业微信打开应用，看到自己的登录名、姓名、手机号和部门；按 19 步对照 IIS 日志和 stdout 日志逐步核对

### 附录

**[附录 A 故障排查表](docs/附录A-故障排查表.md)**：企业微信错误码、IIS 错误（500.30、500.19 等）、SQL Server 18456，按"现象 → 在哪里看到 → 原因 → 处理"排列

**[附录 B 安全须知](docs/附录B-安全须知.md)**：Secret 只放用户机密和服务器、code 为什么一次有效、生产配置的保护、开发接口不能上线、什么时候需要加 Cookie 会话

---

## 文件命名

正文文件名和章标题一致：`docs/第NN章-章标题.md`（两位数章号保证排序，去掉空格、英文引号和 + 号），附录为 `docs/附录X-标题.md`。代码目录 `code/chNN/` 和章号对应。

## 本书示例值

| 项目 | 值 |
|---|---|
| 工作目录 | `D:\wecom-login` |
| 网站项目 | `D:\wecom-login\WeComLogin`，开发时 `http://localhost:5080` |
| 数据库 | `HRDB`，只读登录 `hr_reader`（开发密码 `Hr#Read2026`） |
| 员工 | zhangsan 张三、lisi 李四、wangwu 王五（无手机号）；sunqi 孙七只在企业微信里，不在 Employee 表里 |
| 正式网站 | `https://hr.abc.com/`（示例，换成你的域名） |

## 代码

| 目录 | 内容 |
| --- | --- |
| `资料/` | 《企业微信网页授权原理详解》（[Markdown](资料/企业微信网页授权原理详解.md)、[PDF](资料/企业微信网页授权原理详解.pdf)），第 1 章原理的展开版 |
| `code/sql/` | `01-create-hrdb.sql` 建 HRDB 示例库、Employee 表和只读登录（第 2 章）；`02-server-reader.sql` 服务器上建只读登录（第 9 章） |
| `code/chNN/WeComLogin/` | 第 NN 章结束时网站项目的完整代码 |
| `code/chNN/answers/` | 第 NN 章练习的参考答案 |
| **`code/ch10/WeComLogin/`** | **最终可部署版本** |
| `code/ch08/server/` | 服务器上用的 `appsettings.Production.json` 样板 |
| `tools/` | 沙箱实测工具，读者不需要（`tools/mock/` 是验证代码逻辑用的测试程序） |
