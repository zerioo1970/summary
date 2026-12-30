# 第 5 章 用 code 换 userid

## 这一章做什么

这是全书最关键的一章：后端新增接口 `GET /api/me?code=...`。网页把企业微信给的 code 交过来，后端先取 access_token，再用 code 换出 userid，最后按 userid 查 `HRDB.dbo.Employee`，把"你是谁"返回给网页：

```json
{"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}
```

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
    rect rgb(255, 224, 178)
        P->>S: 请求 /api/me?code=CODE
    end
    S->>W: gettoken：CorpID + Secret
    W-->>S: access_token
    rect rgb(255, 224, 178)
        S->>W: auth/getuserinfo：access_token + code
        W-->>S: userid = zhangsan
    end
    Note over P,W: 第三段：查部门、查数据库，返回结果
    S->>W: user/get：access_token + userid
    W-->>S: department = [2]（部门 ID）
    S->>W: department/get：access_token + 部门 ID
    W-->>S: name = 销售部
    rect rgb(255, 224, 178)
        Note over S: 查 HRDB.dbo.Employee<br/>得到姓名、手机号
    end
    S-->>P: JSON：登录名、姓名、手机号、部门
    Note over P: 网页显示员工信息
```

| 步骤 | 做什么 | 本章怎么做 |
|---|---|---|
| 10 | 后台收到网页交来的 code | 新接口 `GET /api/me?code=`（步骤 1）。网页这一侧在第 7 章写 |
| 11、12 | 取 access_token | 照抄第 4 章的写法 |
| 13 | 后台带上 access_token + code 调 `auth/getuserinfo` | 5.4 节 |
| 14 | 企业微信返回 userid（外部人员只有 openid） | 判断有没有 userid（5.3、5.4 节） |
| 查库 | 按 userid 查 `HRDB.dbo.Employee` | 照抄第 2 章的写法，参数换成 userid |

本章引入 3 个新概念：

| 概念 | 一句话 |
|---|---|
| `auth/getuserinfo` | 用 access_token + code 问企业微信"这是谁"，企业成员得到 userid，外部人员只有 openid |
| 用状态码区分失败原因 | 400 缺 code、401 code 无效、403 不是企业成员、404 员工表里没有、500 服务器出错 |
| 分步日志 | 每走一步写一行 `1/4`、`2/4`……，出错时一眼看出停在哪一步 |

## 开始之前

- 第 4 章：后端能取到 access_token，CorpID、Secret 在用户机密里。
- 本章只改 `WeComLogin` 的 `Program.cs`，SQL Server 要在运行。

**先说清楚本章能看到什么。** 真实的 code 只有手机企业微信能拿到，而且要求网站有已备案的可信域名（第 10、11 章）。所以在你的开发电脑上，本章的接口只能走到"用 code 换 userid"这一步，看到的是"code 无效"（40029）或"IP 不可信"（60020）。**这两个都说明你的代码写对了**：请求到了企业微信，CorpID、Secret 也对，只是缺真 code 或缺企业可信 IP。"换出 userid、查到员工"要到第 11 章在手机上才能看到。

本章的输出分两种，表格里都注明了：

| 标注 | 含义 |
|---|---|
| 真实服务器实测 | 网站在沙箱里运行，直接连 `qyapi.weixin.qq.com` 得到的结果（用的是编造的 CorpID，所以真实服务器只能回答到"企业ID 不对"这一步） |
| 测试工具验证 | 成功、外部人员、员工表里没有这些情况，真实服务器上没法制造。本书作者用一个按官方返回格式写的测试程序（在仓库 `tools/mock/`，读者不需要）代替企业微信，验证了代码在每种情况下的反应。⚠ 真实服务器未实测 |

---

## 一、原理

### 5.1 一次 `/api/me` 里发生了什么

```mermaid
graph TB
  A["浏览器：GET /api/me?code=..."] --> B["1/4 收到 code"]
  B --> C["2/4 调 gettoken<br/>拿到 access_token"]
  C --> D["3/4 调 auth/getuserinfo<br/>拿到 userid = zhangsan"]
  D --> E["4/4 查 dbo.Employee<br/>WHERE LoginName = 'zhangsan'"]
  E --> F["返回 200<br/>登录名、姓名、手机号"]
```

浏览器只发了一次请求，后端在回答之前，先后调了企业微信两次、查了数据库一次。

### 5.2 为什么 userid 必须由后端问出来

第 1 章 1.6.2 节讲过：如果网页直接告诉后端"我是 zhangsan"，谁都能改成 lisi。本章的接口**只收 code，不收 userid**。code 是企业微信发的，一次有效、5 分钟过期，后端拿它去企业微信问出来的 userid 才可信。

第 2 章的 `/api/employees/{loginName}` 恰好就是"网址里写谁就查谁"，所以它只能在开发时用，第 7 章会把它关掉。

### 5.3 每种失败返回什么

```mermaid
graph TB
  A["收到请求"] --> B{"有 code 吗？"}
  B -->|"没有"| X1["400 缺少 code"]
  B -->|"有"| C{"gettoken 成功吗？"}
  C -->|"失败"| X2["500 服务器取 access_token 失败<br/>例如 Secret 配错、60020 IP 不可信"]
  C -->|"成功"| D{"getuserinfo 成功吗？"}
  D -->|"失败"| X3["401 身份验证失败<br/>40029 code 无效、50001 域名不对<br/>60020 IP 不可信"]
  D -->|"成功"| E{"返回里有 userid 吗？"}
  E -->|"没有，只有 openid"| X4["403 不是本企业成员"]
  E -->|"有"| F{"员工表里有吗？"}
  F -->|"没有"| X5["404 系统里没有你的员工资料"]
  F -->|"有"| OK["200 员工信息"]
```

| 状态码 | 含义 | 本章用在 | 员工该怎么办 |
|---|---|---|---|
| 400 Bad Request | 请求本身不对 | 没带 code | 从企业微信里打开 |
| 401 Unauthorized | 身份没验证通过 | code 无效（40029）、域名不对（50001）、服务器 IP 不在企业可信 IP 里（60020） | 40029：回企业微信重新打开；50001、60020 是配置问题，重新打开也没用，要联系管理员 |
| 403 Forbidden | 认出来了，但不允许 | 不是本企业成员 | 无法使用 |
| 404 Not Found | 找不到 | 企业微信里有这个人，员工表里没有 | 联系管理员补资料 |
| 500 Internal Server Error | 服务器自己出了问题 | gettoken 失败（Secret 配错、IP 不可信等） | 联系管理员 |

60020（IP 不可信）在哪一步出现，取决于企业微信在哪个接口检查 IP：可能在取 token 时（500），也可能在换 userid 时（401），官方没有写清楚（第 4 章 4.7 节）。所以两处都列了它。本书的提示语写的是"请从企业微信重新打开"，对 50001、60020 不准确；练习 1 会把 40029 和 50001 分开提示，60020 可以照同样的写法加一句"请联系管理员"。

为什么要分这么细：第 7 章的网页按状态码显示不同的提示；管理员看到 404 就知道是员工表少了人，看到 500 就知道是服务器配置问题，不用去翻日志猜。

---

## 二、实现思路

| 要做的事 | 怎么做 | 为什么 |
|---|---|---|
| 新接口 | `app.MapGet("/api/me", async (string? code) => ...)` | 参数写成 `string?`，网址里没有 `code` 时得到 null，自己返回 400。写成 `string` 的话，ASP.NET Core 会直接返回它自己的 400，看不到你的说明 |
| 取 token | 照抄第 4 章 `/api/dev/token` 那一段 | 每次都重新取，不缓存（保持代码最简；访问量大时再考虑缓存，见附录 B） |
| 换 userid | 调 `{apiBase}/cgi-bin/auth/getuserinfo?access_token=...&code=...` | 官方接口（《获取访问用户身份》91023），第 1 章 1.5.5 节讲过 |
| code 拼进网址前编码 | `Uri.EscapeDataString(code)` | code 来自浏览器，不能信任。万一里面带 `&` 之类的字符，不编码就会改变网址的意思 |
| 查库 | 照抄第 2 章的 ADO.NET 代码，参数换成 userid | 查法完全一样 |
| 每一步写日志 | `1/4` 到 `4/4` | 一次请求里有三次外部调用，只看浏览器分不清卡在哪一步 |

---

## 三、开发步骤

### 步骤 1：新增 `/api/me` 接口

把 `WeComLogin` 的 `Program.cs` 整个替换成下面的内容（仓库 `code/ch05/WeComLogin/Program.cs`）。和第 4 章相比，只是在 `app.Run();` 前面多了 `/api/me` 这一整段：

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

// 网页拿着企业微信给的 code 来问"我是谁"
// 流程：取 access_token → 用 code 换 userid → 按 userid 查 HRDB.dbo.Employee
app.MapGet("/api/me", async (string? code) =>
{
    if (string.IsNullOrEmpty(code))
    {
        return Results.Json(new { message = "缺少 code，请从企业微信里打开" }, statusCode: 400);
    }
    app.Logger.LogInformation("1/4 收到 code：{Code}", code);

    // 第 1 次调企业微信：取 access_token（和 /api/dev/token 一样）
    var t = await http.GetFromJsonAsync<JsonNode>($"{apiBase}/cgi-bin/gettoken?corpid={corpId}&corpsecret={secret}");
    int errcode = (int)t!["errcode"]!;
    if (errcode != 0)
    {
        app.Logger.LogError("2/4 取 access_token 失败：{Errcode} {Errmsg}", errcode, (string?)t["errmsg"]);
        return Results.Json(new { message = "服务器取 access_token 失败", errcode }, statusCode: 500);
    }
    string token = (string)t["access_token"]!;
    app.Logger.LogInformation("2/4 取到 access_token");

    // 第 2 次调企业微信：用 code 换 userid
    // code 是从浏览器传来的，用 EscapeDataString 编码后再拼进网址，防止里面带 & 之类的字符
    var u = await http.GetFromJsonAsync<JsonNode>(
        $"{apiBase}/cgi-bin/auth/getuserinfo?access_token={token}&code={Uri.EscapeDataString(code)}");
    errcode = (int)u!["errcode"]!;
    if (errcode != 0)
    {
        // 最常见的是 40029：code 用过了（刷新页面）或者过期了
        app.Logger.LogWarning("3/4 code 换 userid 失败：{Errcode} {Errmsg}", errcode, (string?)u["errmsg"]);
        return Results.Json(new { message = "身份验证失败，请从企业微信重新打开", errcode }, statusCode: 401);
    }
    // 企业成员返回 userid；不是企业成员只返回 openid，没有 userid
    string? userid = (string?)u["userid"];
    if (userid == null)
    {
        app.Logger.LogWarning("3/4 不是企业成员，openid={Openid}", (string?)u["openid"]);
        return Results.Json(new { message = "你不是本企业成员，不能使用" }, statusCode: 403);
    }
    app.Logger.LogInformation("3/4 code 换出 userid：{UserId}", userid);

    // 按 userid 查库：userid 就是 LoginName，查法和 /api/employees/{loginName} 一样
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new SqlCommand(
        "SELECT LoginName, EmpName, Mobile FROM dbo.Employee WHERE LoginName = @LoginName", conn);
    cmd.Parameters.Add("@LoginName", SqlDbType.VarChar, 64).Value = userid;
    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        app.Logger.LogWarning("4/4 员工表里没有：{UserId}", userid);
        return Results.Json(new { message = $"系统里没有你的员工资料（{userid}），请联系管理员" }, statusCode: 404);
    }
    app.Logger.LogInformation("4/4 查到员工：{UserId}", userid);

    return Results.Ok(new
    {
        loginName = reader.GetString(0),
        empName = reader.GetString(1),
        mobile = reader.IsDBNull(2) ? null : reader.GetString(2)
    });
});

app.Run();
```

### 5.4 读懂 `/api/me`

前面一半（取 token）和第 4 章一样，后面一半（查库）和第 2 章一样。新东西只有中间这几行：

| 写法 | 含义 |
|---|---|
| `async (string? code) =>` | 从查询字符串 `?code=...` 取值；没有时是 null |
| `Uri.EscapeDataString(code)` | 把 code 编码后再拼进网址（第 1 章 1.4.3 节讲过编码） |
| `errcode = (int)u!["errcode"]!;` | 复用前面声明的 `errcode` 变量，不用再写 `int` |
| `string? userid = (string?)u["userid"];` | 外部人员的返回里没有 `userid` 字段，这里得到 null，不报错 |
| `Results.Json(new { message, errcode }, statusCode: 401)` | 匿名对象里直接写变量名，等于 `message = message, errcode = errcode` |

### 步骤 2：运行

按 F5，浏览器打开（`code=test` 是随便写的）：

```text
http://localhost:5080/api/me?code=test
```

根据你的配置，会看到下面其中一种：

| 看到 | 说明 | 出处 |
|---|---|---|
| 401，`{"message":"身份验证失败，请从企业微信重新打开","errcode":40029}` | **这就算做对了。** access_token 取到了，企业微信也检查了 code，只是 `test` 不是真 code | ⚠ 未实机验证（需要真实 CorpID 和 Secret） |
| 500，`{"message":"服务器取 access_token 失败","errcode":40013}` | CorpID 不对 | 真实服务器实测 |
| 500，`errcode` 40001 | Secret 不对 | 官方错误码 |
| 401，`{"message":"身份验证失败，请从企业微信重新打开","errcode":60020}` | **这也算做对了。** access_token 取到了，换 userid 时企业微信说这台电脑的公网 IP 不在企业可信 IP 里（第 4 章 4.7 节）。开发阶段多数是这一行，第 11 章配好企业可信 IP 后会变成 40029 | 官方错误码；⚠ 未实机验证 |
| 500，`{"message":"服务器取 access_token 失败","errcode":60020}` | 取 token 这一步就要求企业可信 IP。代码同样没问题，等第 11 章 | 官方错误码；⚠ 未实机验证 |
| 400，`{"message":"缺少 code，请从企业微信里打开"}` | 网址里没写 `?code=` | 测试工具验证 |

---

## 四、运行和验证

### 5.5 网站控制台里的分步日志

打开 `/api/me?code=test`，网站控制台里是（真实服务器实测，用的是编造的 CorpID）：

```text
info: WeComLogin[0]
      1/4 收到 code：test
fail: WeComLogin[0]
      2/4 取 access_token 失败：40013 invalid corpid, hint: [1797983741560333401441068], from ip: 13.218.55.26, more info at https://open.work.weixin.qq.com/devtool/query?e=40013
```

CorpID 和 Secret 都对时，日志会走到 `3/4`，后面是 `code 换 userid 失败：40029 invalid code`，或者 `code 换 userid 失败：60020 not allow to access from your ip`（⚠ 未实机验证）。两种都说明前面的代码是对的。

到第 11 章在手机上打开时，一次成功的请求会是这四行（测试工具验证的格式）：

```text
info: WeComLogin[0]
      1/4 收到 code：（真实的 code）
info: WeComLogin[0]
      2/4 取到 access_token
info: WeComLogin[0]
      3/4 code 换出 userid：zhangsan
info: WeComLogin[0]
      4/4 查到员工：zhangsan
```

### 5.6 每种情况的结果

下表是 `/api/me` 对每种情况的回答。这些 JSON 是你写的代码产生的，第 11 章在手机上会看到同样的内容：

| 情况 | 状态码 | 返回 | 网站控制台最后一条 | 出处 |
|---|---|---|---|---|
| 员工张三从企业微信打开 | 200 | `{"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}` | `4/4 查到员工：zhangsan` | 测试工具验证 |
| 同一个 code 用第二次（刷新页面） | 401 | `{"message":"身份验证失败，请从企业微信重新打开","errcode":40029}` | `warn` `3/4 code 换 userid 失败：40029 invalid code` | 测试工具验证 |
| 员工表里没有手机号的王五 | 200 | `{"loginName":"wangwu","empName":"王五","mobile":null}` | `4/4 查到员工：wangwu` | 测试工具验证 |
| 企业微信里有、员工表里没有的人（例如 sunqi） | 404 | `{"message":"系统里没有你的员工资料（sunqi），请联系管理员"}` | `warn` `4/4 员工表里没有：sunqi` | 测试工具验证 |
| 不是企业成员的人 | 403 | `{"message":"你不是本企业成员，不能使用"}` | `warn` `3/4 不是企业成员，openid=…` | 测试工具验证 |
| 跳回的域名和可信域名不一致 | 401 | `{"message":"身份验证失败，请从企业微信重新打开","errcode":50001}` | `3/4 code 换 userid 失败：50001 ...` | 测试工具验证 |
| CorpID 不对 | 500 | `{"message":"服务器取 access_token 失败","errcode":40013}` | `fail` `2/4 取 access_token 失败：40013 ...` | 真实服务器实测 |
| Secret 不对 | 500 | `{"message":"服务器取 access_token 失败","errcode":40001}` | `fail` `2/4 取 access_token 失败：40001 ...` | 测试工具验证 |
| 网址里没有 code | 400 | `{"message":"缺少 code，请从企业微信里打开"}` | 没有日志 | 测试工具验证 |

刷新报 40029 这一行，就是第 1 章说的"刷新页面报 40029"。第 7 章在网页里解决它。

### 5.7 怎样按日志判断卡在哪一步

| 最后一条日志 | 卡在哪 | 先查什么 |
|---|---|---|
| 一条都没有 | 请求没到 `/api/me` | 网址对不对、网站有没有运行 |
| `1/4 收到 code` 后面是 `fail` 加 `HttpRequestException` 或 `TaskCanceledException` | 连不上企业微信 | 这台电脑能不能上外网、`ApiBase` 配置（第 4 章 4.8 节） |
| `2/4 取 access_token 失败` | token 没取到 | 40013 是 CorpID，40001 是 Secret，60020 是 IP |
| `3/4 code 换 userid 失败` | code 有问题，或者 IP 不可信 | 40029：code 用过或过期，或者是假的；50001：域名；60020：这台电脑或服务器的公网 IP 不在企业可信 IP 里 |
| `3/4 不是企业成员` | 打开的人不是企业成员 | 正常拒绝 |
| `4/4 员工表里没有` | 员工表少了这个人，或者 LoginName 和企业微信账号不一致 | 查 `dbo.Employee` |

---

## 五、改坏一处试试

**去掉 `if (userid == null) { ... }` 这一段**，然后让一个不是企业成员的人打开。测试工具验证的结果是 500，浏览器里是开发环境的异常页面，核心一行是：

```text
SqlException: The parameterized query '(@LoginName varchar(64))SELECT LoginName, EmpName, Mobile FROM d' expects the parameter '@LoginName', which was not supplied.
```

原因：外部人员没有 userid，`userid` 是 null，参数值是 null 时 ADO.NET 根本不会把这个参数发给 SQL Server，于是报"参数没有提供"。

这个报错和"不是企业成员"看起来毫无关系，不先判断 userid，就要绕很大的弯才能找到原因。这一点在 WebForm 里你也遇到过：给 `SqlParameter` 赋 null 要写 `DBNull.Value`。

**把参数写成 `string code`（去掉问号）**，直接打开 `/api/me`：ASP.NET Core 自己返回 400，浏览器显示的是它的异常 `Microsoft.AspNetCore.Http.BadHttpRequestException: Required parameter "string code" was not provided from query string.`（实测），而不是你写的中文提示（第 2 章 2.7.1 节同类问题）。

---

## 六、常见问题

| 现象 | 在哪里看到 | 原因 | 怎么处理 |
|---|---|---|---|
| 401，`errcode` 40029 | 浏览器 | code 用过了（刷新、后退再前进），或者超过 5 分钟 | 从授权链接重新开始；第 7 章在网页里处理 |
| 401，`errcode` 50001 | 浏览器 | 跳回的域名和可信域名不完全一样，例如 `www.abc.com` 和 `hr.abc.com` | 第 11 章：可信域名和 `RedirectUri` 写成同一个域名 |
| 404，系统里没有你的员工资料 | 浏览器 | 企业微信账号在员工表里没有，或者写法不一致 | 在 `dbo.Employee` 补上这个人，`LoginName` 填企业微信的账号 |
| 500，服务器取 access_token 失败 | 浏览器 | CorpID、Secret 配错，或者 IP 不可信 | 看 errcode：40001 是 Secret，40013 是 CorpID，60020 是 IP |
| 浏览器里是一大页英文异常 | 浏览器 | 代码里有没处理的异常；开发环境会显示详细的异常页面 | 看网站控制台的 `fail`，找最后一条 `1/4`…`4/4` |
| 开发电脑上一直是 40029 或 60020 | 浏览器 | 正常：电脑上没有真 code，电脑的 IP 也多半不在企业可信 IP 里 | 第 11 章在手机上测 |

## 🎯 练习

**练习 1：40029 和 50001 给不同的提示**

现在两种情况都显示"身份验证失败，请从企业微信重新打开"。改成：

- 40029 显示"链接已失效，请回到企业微信重新打开"；
- 50001 显示"网站域名不在企业微信可信域名里，请联系管理员"；
- 其他错误码还是原来那句。

验收标准：编译通过；用你真实的 CorpID 和 Secret 打开 `/api/me?code=test`：

- 看到的是 40029 时，提示是 `{"message":"链接已失效，请回到企业微信重新打开","errcode":40029}`；
- 看到的是 60020 时（电脑 IP 不可信，开发阶段常见），提示还是"身份验证失败，请从企业微信重新打开"，说明"其他错误码不变"这一条做对了。40029 那一条到第 11 章配好企业可信 IP 后再看。

**练习 2：对着日志说出原因**

不看本章 5.6、5.7 节的表，读下面三段日志，说出每次停在哪一步、为什么、该怎么处理：

```text
（甲）
info: WeComLogin[0]
      1/4 收到 code：…
info: WeComLogin[0]
      2/4 取到 access_token
info: WeComLogin[0]
      3/4 code 换出 userid：sunqi
warn: WeComLogin[0]
      4/4 员工表里没有：sunqi

（乙）
info: WeComLogin[0]
      1/4 收到 code：…
info: WeComLogin[0]
      2/4 取到 access_token
warn: WeComLogin[0]
      3/4 不是企业成员，openid=o…

（丙）
info: WeComLogin[0]
      1/4 收到 code：test
fail: WeComLogin[0]
      2/4 取 access_token 失败：40013 invalid corpid, ...
```

验收标准：三段都说对停在第几步、原因和处理办法。

卡住了看文末参考答案。

## 📌 一句话总结

后端只收 code：取 token、换 userid、查库，每种失败给一个状态码。

## 下一章

在 `/api/me` 里再调两个企业微信接口：`user/get` 拿部门 ID，`department/get` 拿部门名称，用顿号连起来一起返回。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

思路：在 errcode 不为 0 的分支里，按 errcode 选一句说明。C# 的 `switch` 表达式写起来最短，`_` 表示"其他情况"。

把 `/api/me` 里 `3/4 code 换 userid 失败` 那个 `if` 换成下面这样（完整文件在仓库 `code/ch05/answers/Program.cs`）：

```csharp
    if (errcode != 0)
    {
        // 最常见的是 40029：code 用过了（刷新页面）或者过期了
        app.Logger.LogWarning("3/4 code 换 userid 失败：{Errcode} {Errmsg}", errcode, (string?)u["errmsg"]);
        // 🟨 练习 1：按错误码给出不同的说明
        string message = errcode switch
        {
            40029 => "链接已失效，请回到企业微信重新打开",
            50001 => "网站域名不在企业微信可信域名里，请联系管理员",
            _ => "身份验证失败，请从企业微信重新打开"
        };
        return Results.Json(new { message, errcode }, statusCode: 401);
    }
```

实测：

| 情况 | 返回 | 出处 |
|---|---|---|
| 同一个 code 用第二次 | 401 `{"message":"链接已失效，请回到企业微信重新打开","errcode":40029}` | 测试工具验证 |
| 跳回的域名不是可信域名 | 401 `{"message":"网站域名不在企业微信可信域名里，请联系管理员","errcode":50001}` | 测试工具验证 |
| 正常 | 200 `{"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}` | 测试工具验证 |

**练习 2**

| 日志 | 停在哪 | 原因 | 处理 |
|---|---|---|---|
| 甲 | 第 4 步查库 | 企业微信里有 sunqi，`dbo.Employee` 里没有 | 在员工表里补上 sunqi |
| 乙 | 第 3 步换 userid | 企业微信只返回了 openid，打开的人不是企业成员 | 正常拒绝，不用处理 |
| 丙 | 第 2 步取 token | CorpID 不对（40013） | 核对用户机密或 `appsettings.Production.json` 里的 CorpId |
