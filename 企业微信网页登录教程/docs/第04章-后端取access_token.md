# 第 4 章 后端取 access_token

## 这一章做什么

第 1 章 1.5 节你在浏览器地址栏里手工调过一次 gettoken。这一章让网站后端自己去调：新增一个开发用的接口 `/api/dev/token`。打开它，后端就向企业微信服务器 `qyapi.weixin.qq.com` 取一次 access_token，把结果告诉你。用你自己的 CorpID 和 Secret，成功时看到：

```json
{"ok":true,"tokenStart":"(token 的前 12 个字符)...","expiresIn":7200}
```

后面第 5、6 章每调一个企业微信接口，都要先这样取 token。所以这一章把"后端调企业微信接口"的基本写法定下来，同时把 CorpID、Secret 放到安全的地方。

本章在完整流程（第 1 章 1.6 节，共 19 步）里的位置，橙色底的是本章负责的步骤：

```mermaid
sequenceDiagram
    autonumber
    participant P as 手机企业微信<br/>（App + 网页）
    participant S as 你的后台服务器<br/>（网站 + SQL Server）
    participant W as 企业微信服务器<br/>（腾讯）
    Note over P,W: 第一段：认人，拿到 code
    P->>S: 点开应用，打开应用主页 https://hr.abc.com/
    S-->>P: 返回网页 index.html
    P->>S: 网页发现没有 code，请求 /api/auth-url
    S-->>P: 返回授权链接 open.weixin.qq.com/...
    P->>W: 打开授权链接，App 同时带上登录身份
    Note over W: 认出员工<br/>生成 code
    W-->>P: 跳转：请去 https://hr.abc.com/?code=CODE&state=wecom
    P->>S: 浏览器自动打开带 code 的网址
    S-->>P: 再次返回 index.html
    Note over P,W: 第二段：后台用 code 换出身份
    P->>P: 网页先把 code 从地址栏去掉
    P->>S: 请求 /api/me?code=CODE
    rect rgb(255, 224, 178)
        S->>W: gettoken：CorpID + Secret
        W-->>S: access_token
    end
    S->>W: auth/getuserinfo：access_token + code
    W-->>S: userid = zhangsan
    Note over P,W: 第三段：查部门、查数据库，返回结果
    S->>W: user/get：access_token + userid
    W-->>S: department = [2]（部门 ID）
    S->>W: department/get：access_token + 部门 ID
    W-->>S: name = 销售部
    Note over S: 查 HRDB.dbo.Employee<br/>得到姓名、手机号
    S-->>P: JSON：登录名、姓名、手机号、部门
    Note over P: 网页显示员工信息
```

| 步骤 | 做什么 | 本章怎么做 |
|---|---|---|
| 11 | 后台带上 CorpID + Secret 调 `gettoken` | `HttpClient.GetFromJsonAsync<JsonNode>`（4.4 节）；CorpID、Secret 放用户机密（步骤 1） |
| 12 | 企业微信返回 access_token | 先判断 `errcode` 再取 `access_token`（4.4 节） |

本章先用一个开发用的接口 `/api/dev/token` 单独做这两步，第 5 章把它接进 `/api/me`。

本章引入 3 个新概念：

| 概念 | 一句话 |
|---|---|
| 配置节 `WeCom` 和用户机密 | 接口地址写在 `appsettings.json` 里；CorpID、Secret 开发时放在"用户机密"里，不进项目文件夹 |
| `HttpClient` 和 `GetFromJsonAsync` | 后端向企业微信服务器发请求，把返回的 JSON 读进来 |
| `JsonNode` 和 errcode 判断 | 不定义类，按字段名取值；先看 errcode 再取 access_token |

## 开始之前

- 第 3 章：`http://localhost:5080/` 能显示张三的信息。
- 第 1 章 1.5.2 节：你已经在企业微信管理后台建好了自建应用，记下了 **CorpID**（企业ID）和这个应用的 **Secret**。
- 开发电脑能上外网（要访问 `https://qyapi.weixin.qq.com`）。
- 本章只改 `WeComLogin` 项目的 `WeComLogin.csproj`（VS 会自动改）、`appsettings.json` 和 `Program.cs`。

本章的输出都是实测：网站在沙箱里运行，**直接连真实的企业微信服务器**。沙箱里没有真实企业，所以用的是编造的 CorpID `wwabc1234567890`，得到的是真实服务器对"企业ID 不对"的回答。用你自己的 CorpID 和 Secret 拿到 token 的那一步没有实测，标"未实机验证"。VS 的菜单操作同样未实机验证。

---

## 一、原理

### 4.1 谁去取 token，为什么是后端

```mermaid
graph TB
  A["浏览器打开 /api/dev/token"] --> B["你的后端拼出 gettoken 网址<br/>带上 CorpID 和 Secret"]
  B --> C["后端用 HttpClient 发请求<br/>到 https://qyapi.weixin.qq.com/cgi-bin/gettoken"]
  C --> D["企业微信返回 JSON<br/>errcode、access_token、expires_in"]
  D --> E{"errcode 是 0 吗？"}
  E -->|"是"| F["返回 ok：true<br/>只给出 token 开头几位"]
  E -->|"不是"| G["返回 ok：false 和 errcode<br/>HTTP 状态码 500"]
```

第 1 章讲过：Secret 只能放在后端，access_token 也不能交给网页。这一章的接口只是让你确认"后端能取到 token"，所以只返回 token 的开头几位。

### 4.2 后端调接口和浏览器调有什么不同

| 对比项 | 浏览器地址栏里调（第 1 章） | 后端代码里调（本章） |
|---|---|---|
| 谁发请求 | 你的浏览器 | 你的网站程序 |
| Secret 出现在哪 | 地址栏、浏览器历史记录 | 只在后端的配置里，浏览器看不到 |
| 请求从哪台电脑发出 | 你的电脑 | 网站所在的电脑。开发时是你的电脑，上线后是服务器。企业微信的"企业可信 IP"检查的就是这台电脑的公网 IP（4.7 节） |
| 结果给谁 | 你看 | 程序拿去用，再决定返回什么给浏览器 |

### 4.3 配置放在哪：三个地方

| 配置 | 放在哪 | 为什么 |
|---|---|---|
| `ApiBase`（`https://qyapi.weixin.qq.com`） | `appsettings.json` | 不是机密，开发和上线都一样 |
| `CorpId`、`Secret`（开发时） | **用户机密**（user secrets） | 用户机密存在你电脑的个人目录里，不在项目文件夹中，不会被复制给别人，也不会被发布出去 |
| `CorpId`、`Secret`（上线时） | 服务器上的 `appsettings.Production.json` | 第 8 章 |

用户机密（user secrets，ASP.NET Core 开发时专用的机密存储）是一个 JSON 文件，在 Windows 上的位置是 `%APPDATA%\Microsoft\UserSecrets\<编号>\secrets.json`。程序只在**开发环境**读它，生产环境不读（4.8 节实测）。

为什么 `ApiBase` 不直接写死在代码里：几乎不用改，但万一公司要求接口走代理服务器、或者企业微信的接口地址调整，改配置就行，不用重新编译。

---

## 二、实现思路

| 要做的事 | 怎么做 | 为什么 |
|---|---|---|
| 存 CorpID、Secret | VS「管理用户机密」，写进 `secrets.json` | 4.3 节 |
| 读配置 | `builder.Configuration["WeCom:CorpId"]` | 开发时自动读用户机密，上线时自动读 Production 文件，代码一样 |
| 没配置怎么办 | 启动时检查，空的就直接报错退出 | 启动那一刻就知道少了什么，不用等到有人打开页面 |
| 发请求 | 整个程序只建一个 `HttpClient`，超时设 10 秒 | 每次新建会把连接耗尽；默认超时 100 秒太长 |
| 读返回 | `GetFromJsonAsync<JsonNode>` | 一行完成"发请求、等结果、把 JSON 读进来"，不用定义类 |
| 判断成败 | 先取 `errcode`，不是 0 就返回错误 | 企业微信出错时 HTTP 也是 200（第 1 章 1.5.3 节实测） |

---

## 三、开发步骤

### 步骤 1：把 CorpID、Secret 放进用户机密

1. 在 VS 的「解决方案资源管理器」里右键项目 `WeComLogin` →「管理用户机密」。
2. VS 打开一个 `secrets.json`，内容是 `{ }`。整个替换成下面的内容，换成你自己的值：

```json
{
  "WeCom:CorpId": "你的企业ID",
  "WeCom:Secret": "你的应用的Secret"
}
```

3. 保存。

第一次点「管理用户机密」时，VS 会在 `WeComLogin.csproj` 里加一行 `<UserSecretsId>…</UserSecretsId>`，这是这个项目的用户机密编号。

> ⚠ VS 菜单未实机验证。不用 VS 也可以，在命令行里做同样的事（实测）：

```powershell
# 在 D:\wecom-login\WeComLogin 目录执行
dotnet user-secrets init
dotnet user-secrets set "WeCom:CorpId" "你的企业ID"
dotnet user-secrets set "WeCom:Secret" "你的应用的Secret"
dotnet user-secrets list
```

`dotnet user-secrets set` 每条显示 `Successfully saved WeCom:CorpId to the secret store.`；`list` 列出已存的项（实测）：

```text
WeCom:Secret = 你的应用的Secret
WeCom:CorpId = 你的企业ID
```

### 步骤 2：`appsettings.json` 加 `WeCom` 节

整个替换成（仓库 `code/ch04/WeComLogin/appsettings.json`）：

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "HRDB": "Server=.;Database=HRDB;User ID=hr_reader;Password=Hr#Read2026;TrustServerCertificate=True;"
  },
  "WeCom": {
    "ApiBase": "https://qyapi.weixin.qq.com"
  }
}
```

这里只有接口地址，**没有** CorpID 和 Secret。`ApiBase` 末尾不要加 `/`（4.8 节）。

### 步骤 3：修改 `Program.cs`

整个替换成下面的内容（仓库 `code/ch04/WeComLogin/Program.cs`）：

```csharp
// D:\wecom-login\WeComLogin\Program.cs
using System.Data;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// 从 appsettings.json 的 "ConnectionStrings": { "HRDB": ... } 读连接串
// 末尾的 ! 表示"我确定配置里有它"；真没配时，下面 OpenAsync 会报错
string connStr = builder.Configuration.GetConnectionString("HRDB")!;

// 调企业微信用的配置，来自 "WeCom" 节
// ApiBase（接口地址）写在 appsettings.json 里；CorpId、Secret 是机密：
// 开发时放在"用户机密"里（不在项目文件夹中），上线时放在服务器上的 appsettings.Production.json
string apiBase = builder.Configuration["WeCom:ApiBase"]!;
string corpId = builder.Configuration["WeCom:CorpId"] ?? "";
string secret = builder.Configuration["WeCom:Secret"] ?? "";

// 机密没配置就不启动：启动时就报出原因，比运行到一半才看到 41002、41004 更容易发现
if (corpId == "" || secret == "")
{
    throw new InvalidOperationException(
        "没有配置 WeCom:CorpId 或 WeCom:Secret。开发时填在用户机密里，上线时填在 appsettings.Production.json 里");
}

// 整个网站只建一个 HttpClient，所有请求共用（每次 new 一个会耗尽连接）
// 超时设 10 秒：默认是 100 秒，企业微信连不上时页面会一直停在"正在识别身份…"
var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

// 访问 / 时改成找 wwwroot/index.html（只改路径，不发文件）
app.UseDefaultFiles();
// 把 wwwroot 里的文件原样发给浏览器
app.UseStaticFiles();

// {loginName} 是路由参数，会自动传给同名的 lambda 参数 loginName
app.MapGet("/api/employees/{loginName}", async (string loginName) =>
{
    // 写一行日志，运行时在 VS 的控制台窗口里能看到每次查的是谁
    app.Logger.LogInformation("查询员工：{LoginName}", loginName);

    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(
        "SELECT LoginName, EmpName, Mobile FROM dbo.Employee WHERE LoginName = @LoginName", conn);
    // 用参数传值，不拼接字符串：地址栏里输入什么都只会被当成一个登录名
    cmd.Parameters.Add("@LoginName", SqlDbType.VarChar, 64).Value = loginName;

    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        app.Logger.LogWarning("没有这个员工：{LoginName}", loginName);
        // 查不到返回 404，前端据此显示"没有这个员工"
        return Results.NotFound(new { message = $"找不到登录名为 {loginName} 的员工" });
    }

    // 匿名对象会被自动转成 JSON，属性名就是 JSON 的字段名
    return Results.Ok(new
    {
        loginName = reader.GetString(0),
        empName = reader.GetString(1),
        mobile = reader.IsDBNull(2) ? null : reader.GetString(2)
    });
});

// 开发时检查"能不能取到 access_token"。第 7 章会改成只在开发环境开放
app.MapGet("/api/dev/token", async () =>
{
    var url = $"{apiBase}/cgi-bin/gettoken?corpid={corpId}&corpsecret={secret}";
    // 发 GET 请求，把返回的 JSON 读成 JsonNode，不用为它定义类
    var json = await http.GetFromJsonAsync<JsonNode>(url);

    int errcode = (int)json!["errcode"]!;
    app.Logger.LogInformation("gettoken 返回 errcode={Errcode}", errcode);

    // 企业微信出错时 HTTP 也是 200，必须看 errcode
    if (errcode != 0)
    {
        return Results.Json(new { ok = false, errcode, errmsg = (string?)json["errmsg"] }, statusCode: 500);
    }

    string token = (string)json["access_token"]!;
    // 只返回开头几位，access_token 不能完整地交给浏览器
    return Results.Ok(new { ok = true, tokenStart = token[..12] + "...", expiresIn = (int)json["expires_in"]! });
});

app.Run();
```

和第 3 章相比改了三处：

| 位置 | 改动 |
|---|---|
| 开头 | 多了 `using System.Text.Json.Nodes;`，`JsonNode` 在这个命名空间里 |
| 读连接串之后 | 读出 `WeCom` 节的三项配置，检查有没有配；建一个 `HttpClient` |
| `app.Run()` 之前 | 新增 `/api/dev/token` 接口 |

完成后的 `WeComLogin.csproj`（仓库 `code/ch04/WeComLogin/WeComLogin.csproj`；`UserSecretsId` 是你电脑上 VS 生成的，和这里的不一样没关系）：

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <!-- 用户机密的编号：开发时 CorpId、Secret 存在本机的用户机密里，不放进项目（第 4 章） -->
    <UserSecretsId>8f3c2a71-5d4e-4b9a-9c1e-2b7d6a0f4e13</UserSecretsId>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Data.SqlClient" Version="7.1.1" />
    <PackageReference Include="System.Security.Cryptography.Pkcs" Version="10.0.14" />
  </ItemGroup>

</Project>
```

### 4.4 读懂新代码

**读配置**：

| 写法 | 含义 |
|---|---|
| `builder.Configuration["WeCom:ApiBase"]` | 读 `"WeCom"` 节下的 `"ApiBase"`。冒号表示"下一层"；第 2 章的 `GetConnectionString("HRDB")` 其实等于 `Configuration["ConnectionStrings:HRDB"]` |
| `?? ""` | 没配置时读到的是 null，换成空字符串，方便下一行判断 |
| `throw new InvalidOperationException(...)` | 抛出异常，程序启动失败，控制台里显示这句话 |

用户机密里写的是 `"WeCom:CorpId": "..."` 这种"一层写到底"的格式，`appsettings.json` 里写的是嵌套的 `"WeCom": { "ApiBase": ... }`。两种写法读出来是一样的。

**发请求、读 JSON**：

| 写法 | 含义 |
|---|---|
| `new HttpClient { Timeout = TimeSpan.FromSeconds(10) }` | 建一个 HttpClient，等不到回答最多等 10 秒 |
| `$"{apiBase}/cgi-bin/gettoken?corpid={corpId}&corpsecret={secret}"` | 拼出完整网址，和第 1 章 1.5.2 节你手工输入的一样 |
| `await http.GetFromJsonAsync<JsonNode>(url)` | 发 GET 请求，等返回，把 JSON 读成 `JsonNode`。**返回的 HTTP 状态码不是 2xx、连不上、超时，都会直接抛异常**（4.8 节） |
| `json!["errcode"]` | 取 JSON 里的 `errcode` 字段，得到的还是一个 `JsonNode`；字段不存在时是 null |
| `(int)json["errcode"]!` | 转成 `int` |
| `(string?)json["errmsg"]` | 转成字符串；字段不存在时得到 null，不报错 |
| `(string)json["access_token"]!` | 转成字符串；这里确定有这个字段（前面已经判断过 errcode 是 0） |

和 ADO.NET 对照着看：`json["errcode"]` 相当于 `reader["errcode"]`，`(int)` 相当于 `(int)reader["errcode"]`。不同的是，JSON 的字段可能根本不存在，所以要多考虑 null。

**返回结果**：

| 写法 | 含义 |
|---|---|
| `Results.Json(对象, statusCode: 500)` | 返回 JSON，同时把 HTTP 状态码设成 500。`Results.Ok` 只能是 200 |
| `token[..12]` | 取字符串前 12 个字符 |

### 步骤 4：运行

按 F5，浏览器打开 `http://localhost:5080/api/dev/token`。

用你真实的 CorpID 和 Secret，应该看到（⚠ 未实机验证，token 每次不同）：

```json
{"ok":true,"tokenStart":"(token 的前 12 个字符)...","expiresIn":7200}
```

看到 `"ok":true` 就算做对了。如果看到的是 `"ok":false`，按 4.6 节的表查 errcode。

---

## 四、运行和验证

### 4.5 控制台里看到什么

网站控制台里有一行（实测格式）：

```text
info: WeComLogin[0]
      gettoken 返回 errcode=0
```

浏览器的 F12 网络面板里**只能看到一次请求** `GET /api/dev/token`，看不到后端发给 `qyapi.weixin.qq.com` 的那次。后端发出的请求不经过浏览器，所以要看后端日志。

```mermaid
graph TB
  A["浏览器 → localhost:5080<br/>GET /api/dev/token<br/>F12 网络面板能看到"] --> B["localhost:5080 → qyapi.weixin.qq.com<br/>GET /cgi-bin/gettoken<br/>只在网站控制台里能看到"]
```

### 4.6 各种结果

| 情况 | 浏览器看到 | 出处 |
|---|---|---|
| CorpID、Secret 都对 | `{"ok":true,"tokenStart":"...","expiresIn":7200}` | ⚠ 未实机验证 |
| CorpID 不对（用 `wwabc1234567890` 实测） | `{"ok":false,"errcode":40013,"errmsg":"invalid corpid, hint: [1797983484406662960244791], from ip: 13.218.55.26, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}`，状态码 500 | 真实服务器实测 |
| CorpID 对、Secret 不对 | `"errcode":40001`（不合法的 secret 参数） | 官方错误码说明 |
| 开发电脑的 IP 不在企业可信 IP 里 | `"errcode":60020`（不安全的访问 IP） | 官方错误码说明；会不会在 gettoken 这一步出现见 4.7 节 |

`hint` 每次不同；`from ip` 是企业微信看到的发请求那台电脑的公网 IP，在你那里会是你公司的公网 IP。

### 4.7 开发电脑和"企业可信 IP"

企业微信要求：调接口的电脑，公网 IP 要登记在应用的"企业可信 IP"里，否则返回 60020。官方说明配置后 1 分钟生效。

| 时间 | 情况 |
|---|---|
| 现在（还没有备案域名） | 管理后台可能要求先设置可信域名才能配置企业可信 IP（⚠ 未实机验证）。所以开发电脑调 gettoken 以外的接口时，可能会一直是 60020 |
| 第 11 章配好以后 | 把**服务器**的公网 IP 登记进去。如果还想在开发电脑上调试，开发电脑所在网络的公网 IP 也登记进去 |

gettoken 本身会不会检查企业可信 IP，官方文档没有写清楚（⚠ 未实机验证）。所以本章如果拿到的是 60020，属于正常情况，按上表处理。

**怎样查开发电脑的公网 IP**：看 4.6 节报错里 `from ip:` 后面的那个地址。

---

## 五、改坏一处试试

### 4.8 几种写错

以下全部实测，"浏览器看到"只截前几行：

| 改法 | 浏览器看到 | 原因 |
|---|---|---|
| 用户机密里没填 CorpId 或 Secret | 程序起不来，控制台显示 `Unhandled exception. System.InvalidOperationException: 没有配置 WeCom:CorpId 或 WeCom:Secret。开发时填在用户机密里，上线时填在 appsettings.Production.json 里` | 启动检查起作用了 |
| 用户机密里填好了，但以生产环境运行 | 同上，启动失败 | 生产环境不读用户机密，要用 `appsettings.Production.json`（第 8 章） |
| `ApiBase` 写错域名：`https://qyapi.weixin.qq.con` | 500，`System.Net.Http.HttpRequestException: Name or service not known (qyapi.weixin.qq.con:443)` | 找不到这个域名。Windows 上的英文说明一般是 `No such host is known.`（⚠ 未在 Windows 上实测），关键是括号里的地址 |
| 企业微信连不上（实测时把地址换成一个不通的 IP） | 等 10 秒后 500，`System.Threading.Tasks.TaskCanceledException: The request was canceled due to the configured HttpClient.Timeout of 10 seconds elapsing.` | 超时设置起作用了。不设的话要等 100 秒 |
| 删掉 `if (errcode != 0) { ... }` 这一段，同时让 CorpID 不对 | 500，`System.NullReferenceException: Object reference not set to an instance of an object.` | 出错时返回里没有 `access_token`，`token[..12]` 就出错了。不先判断 errcode，你只会看到一个莫名其妙的空引用异常，看不出是 CorpID 的问题 |

`ApiBase` 末尾多一个 `/`（`https://qyapi.weixin.qq.com/`）时，网址变成 `https://qyapi.weixin.qq.com//cgi-bin/gettoken`。实测真实服务器照样能识别，返回和正常时一样。但别的服务器不一定这样，所以还是不要加。

---

## 六、常见问题

| 现象 | 在哪里看到 | 原因 | 怎么处理 |
|---|---|---|---|
| 程序起不来：`没有配置 WeCom:CorpId 或 WeCom:Secret` | 控制台 | 用户机密没填，或者键名写错（例如 `WeCom.CorpId`） | 按步骤 1 填，键名用冒号 |
| `{"ok":false,"errcode":40013,...}` | 浏览器 | 企业ID 不对 | 管理后台「我的企业」页面底部核对 |
| `{"ok":false,"errcode":40001,...}` | 浏览器 | Secret 不对，或者不是**这个应用**的 Secret，或者重置过 Secret | 应用详情页重新查看 Secret（第 1 章 1.3 节） |
| `{"ok":false,"errcode":60020,...}` | 浏览器 | 这台电脑的公网 IP 不在企业可信 IP 里 | 4.7 节 |
| `HttpRequestException`，括号里是 `qyapi.weixin.qq.com:443` | 浏览器、控制台 | 这台电脑上不了外网，或者公司防火墙拦了 | 浏览器里能打开 `https://qyapi.weixin.qq.com/cgi-bin/gettoken` 吗？打不开就找网络管理员 |
| 10 秒后报 `TaskCanceledException` | 浏览器、控制台 | 连企业微信超时 | 同上 |
| 改了用户机密没生效 | 浏览器 | 本章代码在程序启动时读一次配置 | 停止程序，重新按 F5 |

## 🎯 练习

**练习 1：认出真实服务器的回答**

在用户机密里把 `WeCom:CorpId` 临时改成 `wwabc1234567890`（编的），运行后打开 `/api/dev/token`。

验收标准：看到 `errcode` 40013，并从 `errmsg` 里找出你电脑的公网出口 IP。做完把 CorpId 改回你自己的。

**练习 2：后端查部门名称**

新增开发用接口 `GET /api/dev/department/{id}`：先取 token，再调 `department/get`，返回 `{"id":部门ID,"name":"部门名称"}`。

验收标准：
- 用你自己的 CorpID、Secret，打开 `/api/dev/department/1` 返回根部门（公司）的名称（⚠ 需要企业可信 IP 已配置，否则是 60020）；
- 取 token 失败时返回 500 和 `{"ok":false,"errcode":…}`；
- `/api/dev/token` 仍然正常。

卡住了看文末参考答案。

## 📌 一句话总结

接口地址放配置、机密放用户机密，`HttpClient` 取回 JSON，先看 errcode。

## 下一章

新增 `/api/me?code=`：后端拿着网页交来的 code，先取 token、再换 userid、最后查数据库，把员工信息返回给网页。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

实测返回（`hint` 每次不同，`from ip` 是发请求那台电脑的公网 IP）：

```json
{"ok":false,"errcode":40013,"errmsg":"invalid corpid, hint: [1797983484406662960244791], from ip: 13.218.55.26, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

`from ip:` 后面就是公网出口 IP。

**练习 2**

思路：照抄 `/api/dev/token` 的写法取 token，再用 token 调 `department/get`。部门名称在返回 JSON 的 `department` 对象里，所以要取两层：`d["department"]["name"]`。

把下面这段加在 `app.Run();` 之前（完整文件在仓库 `code/ch04/answers/Program.cs`）：

```csharp
// 🟨 练习 2：按部门 ID 查部门名称。先取 token，再调 department/get，每一步都看 errcode
app.MapGet("/api/dev/department/{id}", async (int id) =>
{
    var t = await http.GetFromJsonAsync<JsonNode>($"{apiBase}/cgi-bin/gettoken?corpid={corpId}&corpsecret={secret}");
    if ((int)t!["errcode"]! != 0)
    {
        return Results.Json(new { ok = false, errcode = (int)t["errcode"]!, errmsg = (string?)t["errmsg"] }, statusCode: 500);
    }
    string token = (string)t["access_token"]!;

    var d = await http.GetFromJsonAsync<JsonNode>($"{apiBase}/cgi-bin/department/get?access_token={token}&id={id}");
    int errcode = (int)d!["errcode"]!;
    if (errcode != 0)
    {
        return Results.Json(new { ok = false, errcode, errmsg = (string?)d["errmsg"] }, statusCode: 500);
    }
    // department 是一个对象，名称在它下面的 name
    return Results.Ok(new { id, name = (string)d["department"]!["name"]! });
});
```

| 情况 | 结果 | 出处 |
|---|---|---|
| CorpID 不对 | 500，`{"ok":false,"errcode":40013,"errmsg":"invalid corpid, ..."}` | 真实服务器实测 |
| 部门不存在 | 500，`"errcode":60123`（无效的部门 id） | 官方错误码；代码逻辑用测试工具实测 |
| 正常 | `{"id":1,"name":"你的公司名称"}` | ⚠ 未实机验证；代码逻辑用测试工具实测 |

路由参数写成 `(int id)`，网址里的 `1` 会自动转成整数。
