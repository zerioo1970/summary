# 第 5 章 后端取 access_token

## 这一章做什么

第 4 章你在浏览器地址栏里手工调了 gettoken。这一章让网站后端自己去调：新增一个开发用的接口 `/api/dev/token`，打开它，后端就向企业微信（现在是模拟企业微信）取一次 access_token，把结果告诉你：

```json
{"ok":true,"tokenStart":"MOCKTOKEN55f...","expiresIn":7200}
```

后面第 6、7 章每调一个企业微信接口，都要先这样取 token，所以这一章把"后端调企业微信接口"的基本写法定下来。

本章实现第 1 章 1.6 节的这个环节：

```mermaid
graph TB
  A["④ 网页把 code 交给后端<br/>第 6 章"] --> B["⑤ 后端用 CorpID + Secret 调 gettoken<br/>本章"]
  B --> C["⑥ 用 access_token + code 换 userid<br/>第 6 章"]
```

本章引入 3 个新概念：

| 概念 | 一句话 |
|---|---|
| 配置节 `WeCom` | CorpID、Secret、接口地址写在 `appsettings.json` 里，换环境只改配置 |
| `HttpClient` 和 `GetFromJsonAsync` | 后端向别的服务器发请求，把返回的 JSON 读进来 |
| `JsonNode` 和 errcode 判断 | 不定义类，按字段名取值；先看 errcode 再取 access_token |

## 开始之前

- 第 4 章你已经有了模拟企业微信 `WeComMock`（5090 端口），并且两个项目能一起启动。
- 本章只改网站项目 `WeComLogin` 的 `appsettings.json` 和 `Program.cs`。
- 本章不需要数据库，但第 3 章的页面还在，SQL Server 开着也没关系。

本章输出都是实测：网站和模拟企业微信在沙箱里同时运行，用 curl 请求。5.7 节还从沙箱直接连了真实的 `qyapi.weixin.qq.com`。

---

## 一、原理

### 5.1 谁去取 token，为什么是后端

```mermaid
graph TB
  A["浏览器打开 /api/dev/token"] --> B["你的后端拼出 gettoken 网址<br/>带上 CorpID 和 Secret"]
  B --> C["后端用 HttpClient 发请求<br/>到 ApiBase/cgi-bin/gettoken"]
  C --> D["企业微信返回 JSON<br/>errcode、access_token、expires_in"]
  D --> E{"errcode 是 0 吗？"}
  E -->|"是"| F["返回 ok：true<br/>只给出 token 开头几位"]
  E -->|"不是"| G["返回 ok：false 和 errcode<br/>HTTP 状态码 500"]
```

第 1 章讲过：Secret 只能放在后端，access_token 也不能交给网页。这一章的接口只是让你确认"后端能取到 token"，所以只返回 token 的开头几位。

### 5.2 后端调别人的接口，和浏览器调有什么不同

| 对比项 | 浏览器地址栏里调（第 4 章） | 后端代码里调（本章） |
|---|---|---|
| 谁发请求 | 你的浏览器 | 你的网站程序 |
| Secret 出现在哪 | 地址栏、浏览器历史记录 | 只在服务器上，浏览器看不到 |
| 请求从哪台电脑发出 | 你的电脑 | 网站所在的服务器。真实企业微信的"企业可信 IP"检查的就是这台服务器的 IP（第 12 章） |
| 结果给谁 | 你看 | 程序拿去用，再决定返回什么给浏览器 |

---

## 二、实现思路

| 要做的事 | 怎么做 | 为什么 |
|---|---|---|
| CorpID、Secret、接口地址放哪 | `appsettings.json` 里新加 `"WeCom"` 节 | 开发和上线用不同的值；第 9 章上线时另写一个 `appsettings.Production.json` 覆盖它们 |
| 接口地址怎么切换 | 只配地址开头 `ApiBase`，路径 `/cgi-bin/gettoken` 写在代码里 | 模拟和真实的路径完全一样（第 4 章 4.1 节） |
| 发请求 | 整个程序只建一个 `HttpClient` | 每次请求都新建一个，连接用完不会马上释放，请求一多会把连接耗尽。微软的文档也建议复用 |
| 读返回 | `GetFromJsonAsync<JsonNode>` | 一行完成"发请求、等结果、把 JSON 读进来"，不用定义类 |
| 判断成败 | 先取 `errcode`，不是 0 就返回错误 | 企业微信出错时 HTTP 也是 200（第 4 章 4.7 节） |

---

## 三、开发步骤

### 步骤 1：配置文件加 `WeCom` 节

把 `WeComLogin` 的 `appsettings.json` 整个替换成（仓库 `code/ch05/WeComLogin/appsettings.json`）：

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
    "ApiBase": "http://localhost:5090",
    "CorpId": "wwmock0000000001",
    "Secret": "mock-secret-1000002"
  }
}
```

这里填的是第 4 章模拟企业微信里写死的企业ID和 Secret。`ApiBase` 末尾**不要加 `/`**，原因见 5.8 节。

### 步骤 2：修改 `Program.cs`

整个替换成下面的内容（仓库 `code/ch05/WeComLogin/Program.cs`）：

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

app.Run();
```

和第 3 章相比改了三处：

| 位置 | 改动 |
|---|---|
| 开头 | 多了 `using System.Text.Json.Nodes;`，`JsonNode` 在这个命名空间里 |
| 读连接串之后 | 读出 `WeCom` 节的三项配置；建一个 `HttpClient` |
| `app.Run()` 之前 | 新增 `/api/dev/token` 接口 |

### 5.3 读懂新代码

**读配置**：

| 写法 | 含义 |
|---|---|
| `builder.Configuration["WeCom:ApiBase"]` | 读 `"WeCom"` 节下的 `"ApiBase"`。冒号表示"下一层"；第 2 章的 `GetConnectionString("HRDB")` 其实等于 `Configuration["ConnectionStrings:HRDB"]` |
| 末尾的 `!` | 告诉编译器这里不会是 null（第 2 章 2.4.2 节） |

**发请求、读 JSON**：

| 写法 | 含义 |
|---|---|
| `$"{apiBase}/cgi-bin/gettoken?corpid={corpId}&corpsecret={secret}"` | 拼出完整网址，和第 4 章 4.4 节你手工输入的一样 |
| `await http.GetFromJsonAsync<JsonNode>(url)` | 发 GET 请求，等返回，把 JSON 读成 `JsonNode`。**返回的 HTTP 状态码不是 2xx 时会直接抛异常**（5.8 节） |
| `json!["errcode"]` | 取 JSON 里的 `errcode` 字段，得到的还是一个 `JsonNode`；字段不存在时是 null |
| `(int)json["errcode"]!` | 把这个 `JsonNode` 转成 `int` |
| `(string?)json["errmsg"]` | 转成字符串；字段不存在时得到 null，不报错 |
| `(string)json["access_token"]!` | 转成字符串；这里确定有这个字段（前面已经判断过 errcode 是 0） |

和 ADO.NET 对照着看：`json["errcode"]` 相当于 `reader["errcode"]`，`(int)` 相当于 `(int)reader["errcode"]`。不同的是，JSON 的字段可能根本不存在，所以要多一个 null 的考虑。

**返回结果**：

| 写法 | 含义 |
|---|---|
| `Results.Json(对象, statusCode: 500)` | 返回 JSON，同时把 HTTP 状态码设成 500。`Results.Ok` 只能是 200 |
| `token[..12]` | 取字符串前 12 个字符 |

### 步骤 3：运行

按 F5（两个项目一起启动），浏览器打开 `http://localhost:5080/api/dev/token`，看到（实测，token 每次不同）：

```json
{"ok":true,"tokenStart":"MOCKTOKEN55f...","expiresIn":7200}
```

就算做对了。

---

## 四、运行和验证

### 5.4 两个控制台窗口里看到什么

网站的控制台（实测）：

```text
info: WeComLogin[0]
      gettoken 返回 errcode=0
```

模拟企业微信的控制台（实测，token 每次不同）：

```text
info: WeComMock[0]
      发出 access_token：MOCKTOKEN55f…
```

两边对得上，说明请求确实从网站发到了模拟企业微信。

### 5.5 请求经过了哪里

浏览器的 F12 网络面板里**只能看到一次请求** `GET /api/dev/token`，看不到后端发给 5090 的那次。后端发出的请求不经过浏览器，所以要看后端日志。

```mermaid
graph TB
  A["浏览器 → 5080<br/>GET /api/dev/token<br/>F12 网络面板能看到"] --> B["5080 → 5090<br/>GET /cgi-bin/gettoken<br/>只在两个控制台里能看到"]
```

### 5.6 各种结果

| 情况 | 浏览器看到（实测） | HTTP 状态码 |
|---|---|---|
| 正常 | `{"ok":true,"tokenStart":"MOCKTOKEN55f...","expiresIn":7200}` | 200 |
| `Secret` 改成 `wrong` | `{"ok":false,"errcode":40001,"errmsg":"invalid credential"}` | 500 |

### 5.7 连一次真实的企业微信

把 `appsettings.json` 里的 `ApiBase` 改成 `https://qyapi.weixin.qq.com`（CorpID 和 Secret 还是模拟的），重新运行，打开 `/api/dev/token`（实测，`hint` 每次不同，`from ip` 是发请求那台电脑的公网 IP）：

```json
{"ok":false,"errcode":40013,"errmsg":"invalid corpid, hint: [1797955502256362590148442], from ip: 3.83.98.63, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

代码一行没改，只换了配置，请求就发到了腾讯的服务器，而且真实服务器认出了"企业ID 不对"。这说明后端代码和模拟、真实两边都能对接。

如果把 CorpID 和 Secret 也换成你第 1 章在管理后台记下的真实值，应该能拿到真实的 access_token（⚠ 未实机验证）。**试完马上改回模拟值**，真实的 Secret 不要留在开发用的 `appsettings.json` 里，第 9 章讲它该放在哪里。

---

## 五、改坏一处试试

### 5.8 三种写错

以下全部实测，"浏览器看到"只截前几行：

| 改法 | 浏览器看到 | 原因 |
|---|---|---|
| `ApiBase` 末尾加 `/`：`"http://localhost:5090/"` | 500，`System.Net.Http.HttpRequestException: Response status code does not indicate success: 404 (Not Found).` | 网址拼成了 `http://localhost:5090//cgi-bin/gettoken`，两个斜杠，模拟企业微信找不到这个地址，返回 404；`GetFromJsonAsync` 遇到非 2xx 就抛异常 |
| 模拟企业微信没启动 | 500，`System.Net.Http.HttpRequestException: Cannot assign requested address (localhost:5090)` | 5090 端口上没有程序。Windows 上异常信息一般是 `No connection could be made because the target machine actively refused it. (localhost:5090)`（⚠ Windows 上未实机验证），关键是括号里的地址和端口 |
| 删掉 `if (errcode != 0) { ... }` 这一段，同时把 Secret 改错 | 500，`System.NullReferenceException: Object reference not set to an instance of an object.` | 出错时返回里没有 `access_token`，`json["access_token"]` 是 null，接着 `token[..12]` 就出错了。**不先判断 errcode，出错时只会看到一个莫名其妙的空引用异常**，看不出是 Secret 错了 |

最后一条说明了为什么一定要先看 errcode：同样是 Secret 错了，判断了 errcode 时你看到的是 `40001 invalid credential`，一眼就知道原因。

---

## 六、常见问题

| 现象 | 在哪里看到 | 原因 | 怎么处理 |
|---|---|---|---|
| `{"ok":false,"errcode":40001,...}` | 浏览器 | Secret 不对 | 核对 `appsettings.json` 里的 `Secret`；连真实企业微信时，确认是**这个应用**的 Secret（第 1 章 1.4 节） |
| `{"ok":false,"errcode":40013,...}` | 浏览器 | 企业ID 不对，或者 `ApiBase` 指向真实服务器、但 CorpID 还是模拟值 | 配置要成套：模拟地址配模拟的 ID 和 Secret，真实地址配真实的 |
| `HttpRequestException ... 404 (Not Found)` | 浏览器、网站控制台 | `ApiBase` 末尾多了 `/`，或者写错了路径 | `ApiBase` 只写到端口或域名为止 |
| `HttpRequestException`，括号里是 `(localhost:5090)` | 浏览器、网站控制台 | 模拟企业微信没在运行 | 启动 `WeComMock`；检查"多个启动项目"设置 |
| 改了 `appsettings.json` 没生效 | 浏览器 | 本章代码在程序启动时读一次配置 | 停止程序，重新按 F5 |
| `NullReferenceException` | 浏览器、网站控制台 | 取了一个不存在的 JSON 字段，后面又直接用了它 | 先判断 errcode；字段名区分大小写，核对拼写 |

## 🎯 练习

**练习 1：认出真实服务器的回答**

把 `ApiBase` 改成 `https://qyapi.weixin.qq.com`，CorpID 留空（`"CorpId": ""`），运行后打开 `/api/dev/token`。

验收标准：写出返回的 `errcode`，说出它的含义，并对照第 1 章 1.5.4 节的实测输出确认。

**练习 2：后端查部门名称**

新增开发用接口 `GET /api/dev/department/{id}`：先取 token，再调 `department/get`，返回 `{"id":3,"name":"华东区"}`。

验收标准：
- `/api/dev/department/3` 返回 `{"id":3,"name":"华东区"}`；
- `/api/dev/department/99` 返回 500 和 `{"ok":false,"errcode":60123,"errmsg":"invalid party id"}`；
- `/api/dev/token` 仍然正常。

卡住了看文末参考答案。

## 📌 一句话总结

接口地址和 Secret 放配置，`HttpClient` 取回 JSON，先看 errcode 再取值。

## 下一章

新增 `/api/me?code=`：后端拿着网页交来的 code，先取 token、再换 userid、最后查数据库，把员工信息返回给网页。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

`errcode` 是 41002，含义是"没传 corpid"。和第 1 章 1.5.4 节"CorpID 留空"的实测输出是同一个错误：

```json
{"errcode":41002,"errmsg":"corpid missing, hint: [...], from ip: ..., more info at https://open.work.weixin.qq.com/devtool/query?e=41002"}
```

本章接口会把它包装成 `{"ok":false,"errcode":41002,"errmsg":"corpid missing, ..."}` 返回。做完记得把 `ApiBase` 和 `CorpId` 改回模拟值。

**练习 2**

思路：照抄 `/api/dev/token` 的写法取 token，再用 token 调 `department/get`。部门名称在返回 JSON 的 `department` 对象里，所以要取两层：`d["department"]["name"]`。

把下面这段加在 `app.Run();` 之前（完整文件在仓库 `code/ch05/answers/Program.cs`）：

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

实测结果：

```text
GET /api/dev/department/3    → 200 {"id":3,"name":"华东区"}
GET /api/dev/department/99   → 500 {"ok":false,"errcode":60123,"errmsg":"invalid party id"}
GET /api/dev/token           → 200 {"ok":true,"tokenStart":"MOCKTOKEN75e...","expiresIn":7200}
```

路由参数写成 `(int id)`，网址里的 `3` 会自动转成整数。
