# 企业微信网页登录教程（HTML + fetch + Minimal API + ADO.NET）

> 版本基线
> - 后端：.NET 10（实测 SDK 10.0.405）+ C# 14 + Visual Studio 2026｜ASP.NET Core Minimal API｜`Microsoft.Data.SqlClient 7.1.1`（另引用 `System.Security.Cryptography.Pkcs 10.0.14` 消除 NU1903 警告）
> - 前端：原生 HTML + 纯 JavaScript + 浏览器自带 `fetch`，一个 `index.html` 放在后端的 `wwwroot` 里。不用 TypeScript、npm、打包工具和框架（规范 6.1 例外，2026-12-22 确认）
> - 数据库：SQL Server（实测 2022），**SQL 登录**（用户名 + 密码），示例库 `HRDB`，表 `dbo.Employee`（LoginName / EmpName / Mobile）
> - 部署：Windows Server + IIS，网站和 SQL Server 装在同一台机器上
> - 企业微信：自建应用｜OAuth2 网页授权（`snsapi_base` 静默授权）｜服务端 API `gettoken`、`auth/getuserinfo`、`user/get`、`department/get`
> - 本地开发用一个「模拟企业微信」小项目代替真实的企业微信（第 4 章），没有域名也能把整个流程跑通
>
> 后端调用企业微信只用 .NET 自带的 `HttpClient` 和 `System.Text.Json.Nodes.JsonNode`，不引入第三方 SDK。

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

## 本地开发怎样代替企业微信

真实的企业微信只认手机企业微信 App 带来的身份，而且要求已备案的可信域名。为了在电脑上就能把流程跑通，第 4 章做一个「模拟企业微信」程序 `WeComMock`，运行在 `http://localhost:5090`：

| 真实企业微信 | 模拟企业微信 |
|---|---|
| `open.weixin.qq.com` 授权页：认出手机上登录的员工 | 授权页让你点选"假装是谁"（张三、李四……或公司外部人员） |
| 生成 code，302 跳回你的网页 | 同样生成 code，同样 302 跳回 |
| `qyapi.weixin.qq.com` 的 gettoken、getuserinfo、user/get、department/get | 同名接口，按官方文档的格式返回，code 同样只能用一次、5 分钟过期 |

你的网站代码一行不改，只在配置文件里把接口地址从 `http://localhost:5090` 换成真实地址，就能连真实企业微信（第 9 章）。

## 必须提前准备：已备案的域名

企业微信规定，网页授权跳回的地址必须在应用的**可信域名**下；现在新建的自建应用，可信域名的 **ICP 备案主体必须与企业微信认证主体相同或有关联关系**。你目前没有这样的域名和 HTTPS 证书，所以：

| 阶段 | 需要域名吗 | 说明 |
| --- | --- | --- |
| 第 1–9 章 | 不需要 | 在开发电脑上用模拟企业微信完成全部功能 |
| 第 10 章 | 不需要 | 用服务器 IP 访问，验证 IIS 部署成功 |
| 第 11 章 | **需要** | 用公司主体买域名、办备案、申请免费证书。备案通常需要 1–3 周，建议现在就开始办 |
| 第 12 章 | **需要** | 企业微信后台配置 + 手机实测 |

**最短路径**：第 2–8 章，约 9 小时，在电脑上用模拟企业微信做出完整的"自动认人、显示员工信息和部门"页面。
**完整路径**：12 章 + 2 附录，按每天 2 小时约 2–3 周（不含等待备案的时间）。

## 本地开发各章的写法

第 3–8 章每章都按同一个顺序写：

| 顺序 | 小节 | 作用 |
|---|---|---|
| 1 | 这一章做什么 | 实现第 1 章 1.6 节 8 个环节里的哪几个（图） |
| 2 | 原理 | 这一段是怎么工作的 |
| 3 | 实现思路 | 为什么这样做，别的做法为什么不选 |
| 4 | 开发步骤 | 编号；每步写明改哪个文件、完整代码、看到什么算做对 |
| 5 | 运行和验证 | 实测表：操作、页面显示、后端日志、浏览器 F12 网络面板 |
| 6 | 常见问题 | 现象、在哪里看到、原因、怎么处理 |
| 7 | 练习和参考答案 | 带验收标准 |

代码保持最简：`Program.cs` 里直接写，匿名对象 + `JsonNode`，不定义 JSON 类，不做 token 缓存和封装；前端只有一个 `index.html`。

---

## 进度

| 章节 | 状态 |
| --- | --- |
| [第 1 章 网页怎么知道"你是谁"](docs/第01章-网页怎么知道你是谁.md) | ✅ |
| [第 2 章 Minimal API 用 ADO.NET 读员工](docs/第02章-MinimalAPI用ADO.NET读员工.md) | ✅ |
| [第 3 章 HTML 和 fetch 显示员工信息](docs/第03章-HTML和fetch显示员工信息.md) | ✅ |
| [第 4 章 本地模拟企业微信](docs/第04章-本地模拟企业微信.md) | ✅ |
| [第 5 章 后端取 access_token](docs/第05章-后端取access_token.md) | ✅ |
| [第 6 章 用 code 换 userid](docs/第06章-用code换userid.md) | ✅ |
| [第 7 章 查部门名称](docs/第07章-查部门名称.md) | ✅ |
| [第 8 章 页面接入授权流程](docs/第08章-页面接入授权流程.md) | ✅ |
| [第 9 章 发布网站](docs/第09章-发布网站.md) | ✅ |
| [第 10 章 部署到 Windows Server + IIS](docs/第10章-部署到WindowsServer和IIS.md) | ✅ |
| [第 11 章 域名、备案和 HTTPS 证书](docs/第11章-域名、备案和HTTPS证书.md) | ✅ |
| [第 12 章 企业微信后台配置与手机实测](docs/第12章-企业微信后台配置与手机实测.md) | ✅ |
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

**[第 2 章 Minimal API 用 ADO.NET 读员工](docs/第02章-MinimalAPI用ADO.NET读员工.md)**（实现环节 ⑦）
- 建 HRDB、Employee 表和只读 SQL 登录 `hr_reader`
- VS 2026 新建「ASP.NET Core 空」项目，`MapGet` 和路由参数，`appsettings.json` 连接串
- `Results.Ok` / `Results.NotFound` 返回 JSON；看懂 VS 控制台日志

**[第 3 章 HTML 和 fetch 显示员工信息](docs/第03章-HTML和fetch显示员工信息.md)**（实现环节 ③ ⑧）
- `wwwroot` 和 `UseDefaultFiles` / `UseStaticFiles`：后端顺便提供网页
- `fetch` + `await`：网页调用 `/api/employees/zhangsan`，按状态码区分查到和查不到
- 修改页面元素：`getElementById`、`textContent`、`hidden`；F12 网络面板看请求

**[第 4 章 本地模拟企业微信](docs/第04章-本地模拟企业微信.md)**（模拟环节 ① ②）
- 为什么要模拟，模拟到什么程度，哪些只能到手机上验证
- 新建 `WeComMock` 项目：授权页、gettoken、getuserinfo、user/get、department/get
- 同时运行两个程序；用浏览器走一遍模拟授权，看到地址栏带着 code 跳回

**[第 5 章 后端取 access_token](docs/第05章-后端取access_token.md)**（实现环节 ⑤）
- CorpID、Secret、接口地址放进 `appsettings.json` 的 `WeCom` 节
- `HttpClient` 只建一个；`GetFromJsonAsync<JsonNode>` 读返回，按 `errcode` 判断成败
- 先连模拟企业微信，再连真实服务器看 40013 等真实报错

**[第 6 章 用 code 换 userid](docs/第06章-用code换userid.md)**（实现环节 ④ ⑥ ⑦）
- 新增 `GET /api/me?code=`：gettoken → `auth/getuserinfo` → 查库
- userid 和 openid 两种返回；40029（刷新页面）、50001（域名不对）
- 每一步写一行日志，在 VS 控制台看到流程走到哪里

**[第 7 章 查部门名称](docs/第07章-查部门名称.md)**
- `user/get` 拿部门 ID 数组，逐个 `department/get` 拿名称，用顿号连接
- 为什么不建部门表；为什么手机号不从企业微信拿（2022-06-20 以后新建的自建应用 `user/get` 不返回手机号）
- 一个人属于多个部门、部门读不到时怎样处理

**[第 8 章 页面接入授权流程](docs/第08章-页面接入授权流程.md)**（串起环节 ①–⑧）
- 后端 `GET /api/auth-url` 按配置拼授权链接；网页没有 code 就跳过去
- 有 code 就调 `/api/me`；用 `history.replaceState` 去掉地址栏里的 code，防止刷新报 40029
- 加载中、成功、失败三种状态；开发用的接口只在开发环境开放

### 第三部分 部署

**[第 9 章 发布网站](docs/第09章-发布网站.md)**
- `appsettings.Production.json`：真实 CorpID、Secret、接口地址、连接串
- 开发环境和生产环境的区别（`ASPNETCORE_ENVIRONMENT`）
- VS 2026「发布 → 文件夹」，看懂发布包里的每个文件

**[第 10 章 部署到 Windows Server + IIS](docs/第10章-部署到WindowsServer和IIS.md)**
- 服务器管理器安装 IIS 角色；安装 .NET 10 Hosting Bundle，装完为什么要重启 IIS
- 新建网站，应用程序池选「无托管代码」及原因
- SQL Server 开混合验证、建 `hr_reader`；复制发布包、目录授权、`web.config` 打开 stdout 日志；防火墙
- 动手：用 `http://服务器IP/` 验证页面和接口

**[第 11 章 域名、备案和 HTTPS 证书](docs/第11章-域名、备案和HTTPS证书.md)**
- 为什么企业微信要求备案主体和企业一致
- 以公司主体买域名、办 ICP 备案的流程和时间；DNS 解析和端口映射
- 申请免费 HTTPS 证书并在 IIS 绑定 443，设置自动续期

**[第 12 章 企业微信后台配置与手机实测](docs/第12章-企业微信后台配置与手机实测.md)**
- 可信域名：`WW_verify_xxx.txt` 放进 `wwwroot` 完成校验
- 企业可信 IP；应用主页设为 `https://你的域名/`；可见范围**按部门**设置
- 手机企业微信打开应用，看到自己的登录名、姓名、手机号和部门
- 改坏一处试试：删掉可信域名、换一个不在 Employee 表里的员工

### 附录

**[附录 A 故障排查表](docs/附录A-故障排查表.md)**：企业微信错误码、IIS 错误（500.30、500.19 等）、SQL Server 18456，按"现象 → 在哪里看到 → 原因 → 处理"排列

**[附录 B 安全须知](docs/附录B-安全须知.md)**：Secret 只放服务器、code 为什么一次有效、生产配置的保护、开发接口不能上线、什么时候需要加 Cookie 会话

---

## 文件命名

正文文件名和章标题一致：`docs/第NN章-章标题.md`（两位数章号保证排序，去掉空格、英文引号和 + 号），附录为 `docs/附录X-标题.md`。代码目录 `code/chNN/` 不改名。

## 本书示例值

| 项目 | 值 |
|---|---|
| 工作目录 | `D:\wecom-login` |
| 网站项目 | `D:\wecom-login\WeComLogin`，开发时 `http://localhost:5080` |
| 模拟企业微信 | `D:\wecom-login\WeComMock`，`http://localhost:5090` |
| 数据库 | `HRDB`，只读登录 `hr_reader` / `Hr#Read2026` |
| 员工 | zhangsan 张三、lisi 李四、wangwu 王五（无手机号）；sunqi 孙七只在企业微信里，不在 Employee 表里 |

## 代码

| 目录 | 内容 |
| --- | --- |
| `资料/` | 《企业微信网页授权原理详解》（[Markdown](资料/企业微信网页授权原理详解.md)、[PDF](资料/企业微信网页授权原理详解.pdf)），第 1 章原理的展开版，十个环节逐个讲 |
| `code/sql/` | `01-create-hrdb.sql` 建 HRDB 示例库、Employee 表和只读登录（第 2 章）；`02-server-reader.sql` 服务器上建只读登录（第 10 章） |
| `code/chNN/WeComLogin/` | 第 NN 章结束时网站项目的完整代码 |
| `code/chNN/answers/` | 第 NN 章练习的参考答案 |
| `code/WeComMock/` | 模拟企业微信（第 4 章） |
| `code/ch09/server/` | 服务器上用的 `appsettings.Production.json` 样板（第 9 章） |
| `tools/` | 沙箱实测工具，读者不需要 |
