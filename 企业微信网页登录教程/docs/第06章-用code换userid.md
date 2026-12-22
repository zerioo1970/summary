# 第 6 章 用 code 换 userid

## 这一章做什么

这是全书最关键的一章：后端新增接口 `GET /api/me?code=...`。网页把企业微信给的 code 交过来，后端先取 access_token，再用 code 换出 userid，最后按 userid 查 `HRDB.dbo.Employee`，把"你是谁"返回给网页：

```json
{"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}
```

本章把第 2 章（查库）和第 5 章（取 token）接起来，实现第 1 章 1.6 节的三个环节：

```mermaid
graph TB
  A["④ 网页把 code 交给后端<br/>本章：GET /api/me?code=..."] --> B["⑤ 取 access_token<br/>第 5 章的写法"]
  B --> C["⑥ 用 access_token + code 换 userid<br/>本章：auth/getuserinfo"]
  C --> D["⑦ 按 userid 查 HRDB.dbo.Employee<br/>第 2 章的写法"]
```

本章引入 3 个新概念：

| 概念 | 一句话 |
|---|---|
| `auth/getuserinfo` | 用 access_token + code 问企业微信"这是谁"，企业成员得到 userid，外部人员只有 openid |
| 用状态码区分失败原因 | 400 缺 code、401 code 无效、403 不是企业成员、404 员工表里没有、500 服务器出错 |
| 分步日志 | 每走一步写一行 `1/4`、`2/4`……，出错时一眼看出停在哪一步 |

## 开始之前

- 第 4 章：模拟企业微信能发 code、能换 userid。
- 第 5 章：后端能取到 access_token。
- 本章只改 `WeComLogin` 的 `Program.cs`，两个项目一起启动，SQL Server 要在运行。

本章输出都是实测：网站、模拟企业微信、SQL Server 在沙箱里同时运行，用无头 Chromium 在模拟授权页上点选员工。

---

## 一、原理

### 6.1 一次 `/api/me` 里发生了什么

```mermaid
graph TB
  A["浏览器：GET /api/me?code=MOCKCODE..."] --> B["1/4 收到 code"]
  B --> C["2/4 调 gettoken<br/>拿到 access_token"]
  C --> D["3/4 调 auth/getuserinfo<br/>拿到 userid = zhangsan"]
  D --> E["4/4 查 dbo.Employee<br/>WHERE LoginName = 'zhangsan'"]
  E --> F["返回 200<br/>登录名、姓名、手机号"]
```

浏览器只发了一次请求，后端在回答之前，先后调了企业微信两次、查了数据库一次。

### 6.2 为什么 userid 必须由后端问出来

第 1 章 1.6.1 节讲过：如果网页直接告诉后端"我是 zhangsan"，谁都能改成 lisi。本章的接口**只收 code，不收 userid**。code 是企业微信发的，一次有效、5 分钟过期，后端拿它去企业微信问出来的 userid 才可信。

第 2 章的 `/api/employees/{loginName}` 恰好就是"网址里写谁就查谁"，所以它只能在开发时用，第 8 章会把它关掉。

### 6.3 每种失败返回什么

```mermaid
graph TB
  A["收到请求"] --> B{"有 code 吗？"}
  B -->|"没有"| X1["400 缺少 code"]
  B -->|"有"| C{"gettoken 成功吗？"}
  C -->|"失败"| X2["500 服务器取 access_token 失败<br/>例如 Secret 配错了"]
  C -->|"成功"| D{"getuserinfo 成功吗？"}
  D -->|"失败"| X3["401 身份验证失败<br/>40029 code 用过或过期、50001 域名不对"]
  D -->|"成功"| E{"返回里有 userid 吗？"}
  E -->|"没有，只有 openid"| X4["403 不是本企业成员"]
  E -->|"有"| F{"员工表里有吗？"}
  F -->|"没有"| X5["404 系统里没有你的员工资料"]
  F -->|"有"| OK["200 员工信息"]
```

| 状态码 | 含义 | 本章用在 | 员工该怎么办 |
|---|---|---|---|
| 400 Bad Request | 请求本身不对 | 没带 code | 从企业微信里打开 |
| 401 Unauthorized | 身份没验证通过 | code 无效（40029）、域名不对（50001） | 回企业微信重新打开 |
| 403 Forbidden | 认出来了，但不允许 | 不是本企业成员 | 无法使用 |
| 404 Not Found | 找不到 | 企业微信里有这个人，员工表里没有 | 联系管理员补资料 |
| 500 Internal Server Error | 服务器自己出了问题 | gettoken 失败（Secret 配错等） | 联系管理员 |

为什么要分这么细：第 8 章的网页按状态码显示不同的提示；管理员看到 404 就知道是员工表少了人，看到 500 就知道是服务器配置问题，不用去翻日志猜。

---

## 二、实现思路

| 要做的事 | 怎么做 | 为什么 |
|---|---|---|
| 新接口 | `app.MapGet("/api/me", async (string? code) => ...)` | 参数写成 `string?`，网址里没有 `code` 时得到 null，自己返回 400。写成 `string` 的话，ASP.NET Core 会直接返回它自己的 400，看不到你的说明 |
| 取 token | 照抄第 5 章 `/api/dev/token` 那一段 | 每次都重新取，不缓存（保持代码最简；访问量大时再考虑缓存，见附录 B） |
| 换 userid | 调 `{apiBase}/cgi-bin/auth/getuserinfo?access_token=...&code=...` | 官方接口，第 4 章 4.5 节手工调过 |
| code 拼进网址前编码 | `Uri.EscapeDataString(code)` | code 来自浏览器，不能信任。万一里面带 `&` 之类的字符，不编码就会改变网址的意思 |
| 查库 | 照抄第 2 章的 ADO.NET 代码，参数换成 userid | 查法完全一样 |
| 每一步写日志 | `1/4` 到 `4/4` | 一次请求里有三次外部调用，只看浏览器分不清卡在哪一步 |

---

## 三、开发步骤

### 步骤 1：新增 `/api/me` 接口

把 `WeComLogin` 的 `Program.cs` 整个替换成下面的内容（仓库 `code/ch06/WeComLogin/Program.cs`）。和第 5 章相比，只是在 `app.Run();` 前面多了 `/api/me` 这一整段：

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

// 调企业微信用的三项配置，来自 appsettings.json 的 "WeCom" 节
// 开发时 ApiBase 指向模拟企业微信，上线时改成 https://qyapi.weixin.qq.com
string apiBase = builder.Configuration["WeCom:ApiBase"]!;
string corpId = builder.Configuration["WeCom:CorpId"]!;
string secret = builder.Configuration["WeCom:Secret"]!;

// 整个网站只建一个 HttpClient，所有请求共用（每次 new 一个会耗尽连接）
var http = new HttpClient();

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

// 开发时检查"能不能取到 access_token"。第 8 章会改成只在开发环境开放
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

### 6.4 读懂 `/api/me`

前面一半（取 token）和第 5 章一样，后面一半（查库）和第 2 章一样。新东西只有中间这几行：

| 写法 | 含义 |
|---|---|
| `async (string? code) =>` | 从查询字符串 `?code=...` 取值；没有时是 null |
| `Uri.EscapeDataString(code)` | 把 code 编码后再拼进网址（第 1 章 1.3.3 节讲过编码） |
| `errcode = (int)u!["errcode"]!;` | 复用前面声明的 `errcode` 变量，不用再写 `int` |
| `string? userid = (string?)u["userid"];` | 外部人员的返回里没有 `userid` 字段，这里得到 null，不报错 |
| `Results.Json(new { message, errcode }, statusCode: 401)` | 匿名对象里直接写变量名，等于 `message = message, errcode = errcode` |

### 步骤 2：运行

两个项目一起按 F5。这一章先不改网页，直接用浏览器走一遍：把下面这条授权链接复制到地址栏。它和第 4 章的链接只差一处：`redirect_uri` 是 `http://localhost:5080/api/me`（编码后是 `http%3A%2F%2Flocalhost%3A5080%2Fapi%2Fme`），让模拟企业微信直接把 code 送到新接口上：

```text
http://localhost:5090/connect/oauth2/authorize?appid=wwmock0000000001&redirect_uri=http%3A%2F%2Flocalhost%3A5080%2Fapi%2Fme&response_type=code&scope=snsapi_base&state=me&agentid=1000002#wechat_redirect
```

在授权页上点"张三（zhangsan）"，浏览器跳到 `http://localhost:5080/api/me?code=MOCKCODE...&state=me`，显示（实测）：

```json
{"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}
```

看到这个就算做对了：**整个过程你没有在任何地方输入过 zhangsan**，后端是从 code 问出来的。

网址里的 `state=me` 后端没有用到，ASP.NET Core 会忽略多出来的参数。

---

## 四、运行和验证

### 6.5 网站控制台里的分步日志

点张三以后，网站控制台里是（实测，code 每次不同）：

```text
info: WeComLogin[0]
      1/4 收到 code：MOCKCODE4450b2b96d354b739e4e629908d91add
info: WeComLogin[0]
      2/4 取到 access_token
info: WeComLogin[0]
      3/4 code 换出 userid：zhangsan
info: WeComLogin[0]
      4/4 查到员工：zhangsan
```

模拟企业微信的控制台里对应的是（实测）：

```text
info: WeComMock[0]
      发出 code：MOCKCODE4450b2b96d354b739e4e629908d91add，对应 zhangsan
info: WeComMock[0]
      发出 access_token：MOCKTOKENb51d0abd3ee241c2a1070b7343d6a91c
info: WeComMock[0]
      code 换出：zhangsan
```

两边的 code 是同一个，能对上。

### 6.6 每种情况都试一遍

每次都从授权链接开始，点选不同的人（全部实测）：

| 操作 | 状态码 | 浏览器显示 | 网站控制台最后一条 |
|---|---|---|---|
| 点张三 | 200 | `{"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}` | `4/4 查到员工：zhangsan` |
| 点张三之后按 F5 刷新 | 401 | `{"message":"身份验证失败，请从企业微信重新打开","errcode":40029}` | `warn` `3/4 code 换 userid 失败：40029 invalid code` |
| 点王五 | 200 | `{"loginName":"wangwu","empName":"王五","mobile":null}` | `4/4 查到员工：wangwu` |
| 点孙七 | 404 | `{"message":"系统里没有你的员工资料（sunqi），请联系管理员"}` | `warn` `4/4 员工表里没有：sunqi` |
| 点公司外部人员 | 403 | `{"message":"你不是本企业成员，不能使用"}` | `warn` `3/4 不是企业成员，openid=oMOCK5d375086` |
| 授权链接的 `redirect_uri` 改成 `http%3A%2F%2F127.0.0.1%3A5080%2Fapi%2Fme`，点张三 | 401 | `{"message":"身份验证失败，请从企业微信重新打开","errcode":50001}` | `3/4 code 换 userid 失败：50001 ...` |
| `appsettings.json` 里 Secret 改成 `wrong`，点张三 | 500 | `{"message":"服务器取 access_token 失败","errcode":40001}` | `fail` `2/4 取 access_token 失败：40001 invalid credential` |
| 直接打开 `http://localhost:5080/api/me` | 400 | `{"message":"缺少 code，请从企业微信里打开"}` | 没有日志 |

刷新报 40029 这一行，就是第 1 章说的"刷新页面报 40029"。第 8 章在网页里解决它。

### 6.7 怎样按日志判断卡在哪一步

| 最后一条日志 | 卡在哪 | 先查什么 |
|---|---|---|
| 一条都没有 | 请求没到 `/api/me` | 网址对不对、网站有没有运行 |
| `1/4 收到 code` 后面是 `fail` | 取 token 时连不上企业微信 | `ApiBase` 配置、模拟企业微信有没有运行（第 5 章 5.8 节） |
| `2/4 取 access_token 失败` | token 没取到 | CorpID、Secret |
| `3/4 code 换 userid 失败` | code 有问题 | 40029：code 用过或过期；50001：域名 |
| `3/4 不是企业成员` | 打开的人不是企业成员 | 正常拒绝 |
| `4/4 员工表里没有` | 员工表少了这个人，或者 LoginName 和企业微信账号不一致 | 查 `dbo.Employee` |

---

## 五、改坏一处试试

**去掉 `if (userid == null) { ... }` 这一段**，再点"公司外部人员"。实测返回 500，浏览器里是开发环境的异常页面，核心一行是：

```text
SqlException: The parameterized query '(@LoginName varchar(64))SELECT LoginName, EmpName, Mobile FROM d' expects the parameter '@LoginName', which was not supplied.
```

原因：外部人员没有 userid，`userid` 是 null，参数值是 null 时 ADO.NET 根本不会把这个参数发给 SQL Server，于是报"参数没有提供"。

这个报错和"不是企业成员"看起来毫无关系，不先判断 userid，就要绕很大的弯才能找到原因。这一点在 WebForm 里你也遇到过：给 `SqlParameter` 赋 null 要写 `DBNull.Value`。

**把参数写成 `string code`（去掉问号）**，直接打开 `/api/me`：ASP.NET Core 自己返回 400，浏览器显示的是它的异常 `Microsoft.AspNetCore.Http.BadHttpRequestException: Required parameter "string code" was not provided from query string.`（实测），而不是你写的中文提示（第 2 章 2.3.5 节同类问题）。

---

## 六、常见问题

| 现象 | 在哪里看到 | 原因 | 怎么处理 |
|---|---|---|---|
| 401，`errcode` 40029 | 浏览器 | code 用过了（刷新、后退再前进），或者超过 5 分钟 | 从授权链接重新开始；第 8 章在网页里处理 |
| 401，`errcode` 50001 | 浏览器 | 跳回的域名和可信域名不完全一样，例如 `127.0.0.1` 和 `localhost` | 授权链接里的 `redirect_uri` 用 `localhost` |
| 404，系统里没有你的员工资料 | 浏览器 | 企业微信账号在员工表里没有，或者写法不一致 | 在 `dbo.Employee` 补上这个人，`LoginName` 填企业微信的账号 |
| 500，服务器取 access_token 失败 | 浏览器 | CorpID 或 Secret 配错 | 看 errcode：40001 是 Secret，40013 是 CorpID |
| 浏览器里是一大页英文异常 | 浏览器 | 代码里有没处理的异常；浏览器请求时显示的是开发环境的异常页面 | 看网站控制台的 `fail`，找最后一条 `1/4`…`4/4` |
| 授权页点了人以后打不开，地址是 `localhost:5080/api/me?code=...` | 浏览器 | 网站没在运行 | 两个项目一起启动 |

## 🎯 练习

**练习 1：40029 和 50001 给不同的提示**

现在两种情况都显示"身份验证失败，请从企业微信重新打开"。改成：

- 40029 显示"链接已失效，请回到企业微信重新打开"；
- 50001 显示"网站域名不在企业微信可信域名里，请联系管理员"；
- 其他错误码还是原来那句。

验收标准：点张三后刷新，看到 `{"message":"链接已失效，请回到企业微信重新打开","errcode":40029}`；用 `127.0.0.1` 的授权链接点张三，看到 `{"message":"网站域名不在企业微信可信域名里，请联系管理员","errcode":50001}`。

**练习 2：对着日志说出原因**

不看本章 6.6 节的表，自己依次点选孙七和公司外部人员，只看网站控制台，说出每次停在哪一步、为什么。

验收标准：孙七停在 `4/4`，原因是员工表里没有；外部人员停在 `3/4`，原因是不是企业成员、没有 userid。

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

把 `/api/me` 里 `3/4 code 换 userid 失败` 那个 `if` 换成下面这样（完整文件在仓库 `code/ch06/answers/Program.cs`）：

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

```text
点张三后刷新              → 401 {"message":"链接已失效，请回到企业微信重新打开","errcode":40029}
127.0.0.1 授权链接点张三   → 401 {"message":"网站域名不在企业微信可信域名里，请联系管理员","errcode":50001}
点张三                    → 200 {"loginName":"zhangsan","empName":"张三","mobile":"13800000001"}
```

**练习 2**

| 点选 | 网站控制台最后一条（实测） | 停在哪 | 原因 |
|---|---|---|---|
| 孙七 | `warn: WeComLogin[0]` `4/4 员工表里没有：sunqi` | 第 4 步查库 | 企业微信里有孙七，`dbo.Employee` 里没有 |
| 公司外部人员 | `warn: WeComLogin[0]` `3/4 不是企业成员，openid=oMOCK...` | 第 3 步换 userid | 企业微信只返回了 openid，没有 userid |
