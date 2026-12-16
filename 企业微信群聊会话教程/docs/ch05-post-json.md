# 第 5 章 C# 发 POST 请求并读取 JSON

## 这一章解决什么问题

第 4 章的 `gettoken` 是 GET 请求，参数都写在地址里。群聊会话的 4 个接口里，建群 `create`、改群 `update`、发消息 `send` 都是 POST：access_token 写在地址里，群名、成员这些业务数据写成 JSON 放在**请求体**里。

这一章讲三件事：用匿名对象写请求体，它序列化成的 JSON 长什么样；用 `PostAsJsonAsync` 发出去、用 `ReadFromJsonAsync` 读返回；请求体里的中文为什么会变成 `\uXXXX`。演示用的接口是 `appchat/create`，接口本身第 7 章细讲。

## 开始之前

- 前面几章你已经会了：
  - 第 1 章：一个请求由方法、地址、查询字符串、请求体组成；
  - 第 4 章：用 `GetFromJsonAsync` 调 `gettoken`，用 `JsonNode` 按字段名取值（[第 4 章](ch04-access-token.md)）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。新建控制台项目 `Ch05Demo`，步骤同第 4 章 4.2 节。
- 本章预计用时：50 分钟。

本章的新概念有三个：**POST 请求体**、**匿名对象转 JSON**、**`PostAsJsonAsync`**。

---

## 5.1 GET 和 POST 的区别

**白话定义**：POST 请求（POST request，向服务器提交数据的 HTTP 请求）除了地址，还带一段请求体（request body，地址以外的那部分数据）。企业微信的请求体都是 JSON。

![GET 和 POST：业务数据放在哪里](images/ch05-01-GET和POST的区别.png)

| | GET | POST |
|---|---|---|
| 参数放在哪 | 全在地址的 `?` 后面 | access_token 在地址里，业务数据在请求体里 |
| 有没有请求体 | 没有 | 有，是 JSON |
| 能放什么样的数据 | 简单的值：token、chatid | 数组、嵌套对象：成员列表、消息内容 |
| 群聊接口里的例子 | `gettoken`、`appchat/get` | `appchat/create`、`update`、`send` |
| C# 写法 | `GetFromJsonAsync<JsonNode>(地址)` | `PostAsJsonAsync(地址, 匿名对象)` |

和 WebForm 对照：GET 像 `Request.QueryString["id"]`，POST 像表单提交后的 `Request.Form["name"]`。区别是企业微信的 POST 不是表单格式，而是一整段 JSON。

**企业微信的习惯**：access_token **永远**在地址里，业务数据在请求体里。看官方文档时，「请求地址」一栏 `?` 后面的是地址参数，「请求包体」一栏是请求体。把 access_token 放进请求体，服务器认不出来（✅ 真实服务器：用 curl 把 `"access_token":"abc123"` 写进请求体调 `appchat/create`，返回 41001「缺少 access_token」）。官方 41001 的帮助里也写着：access_token 要拼在地址里，不能放在请求包体里。

**什么时候不该用 POST**：

| 情况 | 应该怎么做 |
|---|---|
| 接口文档写的是 GET（比如 `appchat/get`） | 用 `GetFromJsonAsync`。方法不对，服务器不会按你想的处理（官方 40058 的帮助：接口要求 POST 却用了 GET，会因为取不到请求体参数而报错） |
| 要上传图片、文件 | 上传临时素材用的是 multipart 格式，不是 JSON（第 24 章） |

## 5.2 第 1 步：用匿名对象写请求体

`appchat/create` 要的请求体是这样的（官方文档 [创建群聊会话](https://developer.work.weixin.qq.com/document/path/90245)）：

```json
{
  "name": "NAME",
  "owner": "userid1",
  "userlist": ["userid1", "userid2", "userid3"],
  "chatid": "CHATID"
}
```

在 C# 里不需要为它定义一个类，写一个**匿名对象**（anonymous type，`new { … }` 不写类名，编译器自动生成一个只读的类）就行。属性名就是 JSON 的字段名，属性值就是字段值：

![匿名对象的每个属性，变成 JSON 的一个字段](images/ch05-02-匿名对象变成请求体.png)

**序列化**（serialize）就是把 C# 对象变成 JSON 文本。这一步不发请求，只看匿名对象序列化成了什么。`Program.cs` 整个替换成：

```csharp
// Ch05Demo\Program.cs（第 1 步：看看匿名对象变成的 JSON。这一步不发请求，不用 token）
using System.Text.Json;

// 匿名对象：new { … } 不写类名，编译器自动生成一个只读的类。属性名就是 JSON 的字段名
var body = new
{
    name = "2026年超声项目群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },   // C# 数组变成 JSON 数组
};

// JsonSerializerOptions.Web 是 PostAsJsonAsync 默认用的设置，打印出来的就是会发出去的内容
string json = JsonSerializer.Serialize(body, JsonSerializerOptions.Web);
Console.WriteLine(json);

// 再看一个带数字和 bool 的例子：数字和 true/false 不带引号
var body2 = new { chatid = "proj2026", safe = 0, debug = false };
Console.WriteLine(JsonSerializer.Serialize(body2, JsonSerializerOptions.Web));
```

### 运行结果（实测，不连接口）

```
{"name":"2026\u5E74\u8D85\u58F0\u9879\u76EE\u7FA4","owner":"zhangsan","userlist":["zhangsan","lisi","wangwu"]}
{"chatid":"proj2026","safe":0,"debug":false}
```

**看到什么算对**：字段名是 `name`、`owner`、`userlist`，和文档一致；`userlist` 后面是方括号的数组。

群名里的中文变成了 `\u5E74` 这样的写法，这是正常的，5.4 节讲。

### 拆解

| C# | JSON | 说明 |
|---|---|---|
| `name = "…"` | `"name":"…"` | 字符串带引号 |
| `userlist = new[] { "zhangsan", … }` | `"userlist":["zhangsan",…]` | C# 数组变成 JSON 数组 |
| `safe = 0` | `"safe":0` | 数字不带引号 |
| `debug = false` | `"debug":false` | bool 变成 true / false |
| `JsonSerializerOptions.Web` | | `PostAsJsonAsync` 不指定设置时用的就是它，所以这里打印的就是会发出去的内容 |

**字段名大小写必须和文档一致**。Web 设置有一条规则：属性名的**首字母**转成小写（小驼峰）。所以：

| 属性名 | 发出去的字段名（实测） | 和文档的 `userlist` 一致吗 |
|---|---|---|
| `userlist` | `userlist` | 一致 |
| `Userlist` | `userlist` | 碰巧一致 |
| `UserList` | `userList` | 不一致 |
| `userList` | `userList` | 不一致 |
| `add_user_list` | `add_user_list` | 下划线原样保留 |

本书的约定：**属性名照抄文档，全部小写，带下划线的照写**。不要依赖首字母转换。

为什么用匿名对象而不定义类：每个接口的请求体都不一样，用一次就扔。定义类要多写一个文件，属性名还要加 `[JsonPropertyName("userlist")]` 才能和文档对上。匿名对象写在调用的地方，一眼就能和文档对照。

## 5.3 第 2 步：PostAsJsonAsync 发出去

把请求体真正发给 `appchat/create`。`Program.cs` 整个替换成：

```csharp
// Ch05Demo\Program.cs（第 2 步：用 PostAsJsonAsync 把请求体发给 appchat/create）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② POST：access_token 照旧放在地址里，业务数据写成匿名对象，PostAsJsonAsync 把它序列化成请求体
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "2026年超声项目群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
});

// ③ resp 是整个 HTTP 回答，ReadFromJsonAsync 把回答的正文读成 JsonNode
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());

if ((int)result["errcode"]! != 0) return;   // 出错时上一行已经打印了原因
Console.WriteLine($"建群成功，chatid：{result["chatid"]}");
```

### 运行

```
PS D:\wecom-chat\Ch05Demo> dotnet run
```

### 运行结果

连**模拟接口**（模拟接口实测）：

```
{"errcode":0,"errmsg":"ok","chatid":"wrMockChat000001"}
建群成功，chatid：wrMockChat000001
```

没有指定 chatid，模拟接口生成了 `wrMockChat000001`。⚠ 真实服务器生成的 chatid 格式、真实企业的成功输出未实机验证。

**注意**：换成你的企业 ID 和 Secret 运行，会在你的企业里**真的建一个群**，张三、李四、王五要换成你企业里存在的账号。这一章只是演示 POST 的写法，不想建群的话，连模拟接口看结果就够了；第 7 章正式讲建群。

模拟接口收到的请求（`SHOWMOCK=1` 实测），第二行末尾是请求体：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E8%87%AA%E5%BB%BA%E5%BA%94%E7%94%A8%E7%9A%84Secret
POST /cgi-bin/appchat/create?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"name":"2026\u5E74\u8D85\u58F0\u9879\u76EE\u7FA4","owner":"zhangsan","userlist":["zhangsan","lisi","wangwu"]}
```

请求体和第 1 步打印的一字不差。

不改代码连**真实服务器**（✅ 真实服务器），停在取 token 那一步：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797455522593753694505296], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解

```mermaid
graph TB
    A["匿名对象<br/>new { name, owner, userlist }"] --> B["PostAsJsonAsync<br/>序列化成 JSON 请求体"]
    B --> C["POST appchat/create<br/>地址带 access_token"]
    C --> D["服务器返回<br/>HttpResponseMessage"]
    D --> E["ReadFromJsonAsync<br/>正文读成 JsonNode"]
    E --> F["按字段名取 errcode、chatid"]
```

| 代码 | 作用 |
|---|---|
| `http.PostAsJsonAsync(地址, 匿名对象)` | 把匿名对象序列化成 JSON 作为请求体，发 POST 请求，自动加上 `Content-Type: application/json; charset=utf-8` |
| `var resp = await …` | 得到 `HttpResponseMessage`，整个 HTTP 回答，里面有状态码和正文，还不是 JSON |
| `await resp.Content.ReadFromJsonAsync<JsonNode>()` | 把回答的正文解析成 `JsonNode`，之后和第 4 章一样按字段名取值 |
| `result["chatid"]` | 直接插进字符串时会调用 `ToString()`，得到不带引号的值 |

和 GET 的差别：

| | GET | POST |
|---|---|---|
| 拿到 JsonNode 要几步 | 一步：`GetFromJsonAsync` | 两步：`PostAsJsonAsync` 拿回答，`ReadFromJsonAsync` 读正文 |
| HTTP 状态码不是 2xx 时 | 直接抛 `HttpRequestException` | **不抛**，要到 `ReadFromJsonAsync` 读空正文时才出错（第 6 章） |

`PostAsJsonAsync` 和 `ReadFromJsonAsync` 都在 `System.Net.Http.Json` 命名空间里，所以文件开头的 `using System.Net.Http.Json;` 不能少。

## 5.4 拆解：中文会不会乱码

第 1 步看到，群名「2026年超声项目群」发出去变成了 `2026\u5E74\u8D85…`。这是 `System.Text.Json` 的默认行为：为了安全，它把非英文字符转义成 `\uXXXX`。

![请求体里的中文：发出去是 \uXXXX，读回来还是中文](images/ch05-03-中文变成转义.png)

`\u` 后面的 4 位十六进制数是这个字的 Unicode 编号，`\u6D4B` 就是「测」。按 JSON 标准，`"测试群"` 和 `"\u6D4B\u8BD5\u7FA4"` 是同一个字符串，接收方解析 JSON 后得到的都是「测试群」。

下面的程序验证这一点，并演示两种「给人看中文」的办法。`Program.cs` 整个替换成：

```csharp
// Ch05Demo\Program.cs（第 3 步：请求体里的中文会变成 \uXXXX，服务器能不能认出来）
using System.Net.Http.Json;
using System.Text.Encodings.Web;   // JavaScriptEncoder 在这里
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var body = new { name = "测试群", userlist = new[] { "zhangsan", "lisi" } };

// ① 默认设置：中文被转成 \uXXXX。这就是 PostAsJsonAsync 实际发出去的样子
Console.WriteLine($"① 默认：{JsonSerializer.Serialize(body, JsonSerializerOptions.Web)}");

// ② 只为了给人看：换一个不转义中文的编码器。发请求时不需要这样做
var forHuman = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
Console.WriteLine($"② 给人看：{JsonSerializer.Serialize(body, forHuman)}");

// ③ 照默认方式发出去，再用 appchat/get 把群名读回来，看服务器存下的是什么
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
string chatid = (string)result["chatid"]!;

var info = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatid}");
if ((int)info!["errcode"]! != 0) { Console.WriteLine(info.ToJsonString()); return; }

// ④ 同一个返回，两种打印方式：ToJsonString() 又会转义；按字段取出来是正常中文
Console.WriteLine($"③ ToJsonString()：{info["chat_info"]!.ToJsonString()}");
Console.WriteLine($"④ 按字段取：群名 = {info["chat_info"]!["name"]}");

// ⑤ PostAsJsonAsync 的第三个参数可以指定序列化设置。传 forHuman，发出去的请求体里就是原样的中文
var resp2 = await http.PostAsJsonAsync($"appchat/create?access_token={token}", body, forHuman);
var result2 = await resp2.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"⑤ 不转义中文再建一个群：{result2!.ToJsonString()}");
```

### 运行结果（模拟接口实测）

```
① 默认：{"name":"\u6D4B\u8BD5\u7FA4","userlist":["zhangsan","lisi"]}
② 给人看：{"name":"测试群","userlist":["zhangsan","lisi"]}
③ ToJsonString()：{"chatid":"wrMockChat000001","name":"\u6D4B\u8BD5\u7FA4","owner":"zhangsan","userlist":["zhangsan","lisi"],"chat_type":0}
④ 按字段取：群名 = 测试群
⑤ 不转义中文再建一个群：{"errcode":0,"errmsg":"ok","chatid":"wrMockChat000002"}
```

模拟接口收到的两次建群请求（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/appchat/create?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"name":"\u6D4B\u8BD5\u7FA4","userlist":["zhangsan","lisi"]}
POST /cgi-bin/appchat/create?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"name":"测试群","userlist":["zhangsan","lisi"]}
```

### 拆解

| 行 | 说明 |
|---|---|
| ① | 默认设置，中文被转义。`PostAsJsonAsync` 实际发出去的就是这样 |
| ② | `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` 不转义中文。名字里的 Unsafe 指的是：这样的 JSON 直接嵌进 HTML 页面时可能有安全问题。发给企业微信不涉及网页，没有这个问题 |
| ③ | 读回来的 `JsonNode` 再用 `ToJsonString()` 打印，又被转义了。这只是打印方式的问题 |
| ④ | 按字段取出来是正常的中文：模拟接口把 `\uXXXX` 正确解析成了「测试群」 |
| ⑤ | `PostAsJsonAsync` 的第三个参数可以传序列化设置，传 ② 的设置，请求体里就是原样的中文 |

结论和用法：

| 想做什么 | 怎么做 |
|---|---|
| 给服务器发请求 | 用默认设置就行，本书的程序都这样写 |
| 打印请求体给人看 | 用 ② 的写法（练习 1） |
| 打印返回里的中文 | 按字段取值打印（④），或者 `await resp.Content.ReadAsStringAsync()` 打印服务器回的原文 |

⚠ **还没核实的一点**：真实的企业微信服务器能不能正确解析 `\uXXXX`，需要真实企业建一个中文名的群才能确认，本书未实测（用假 token 时服务器先报 40014，看不到这一步）。官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 里有一条 40033「不合法的请求字符，不能包含\uxxxx格式的字符」，开发者社区里见到的例子是微信公众号的菜单接口，群聊接口会不会这样，未核实。如果你建群时遇到 40033，或者群名在手机上显示成了 `\u6D4B…`，就把设置传给第三个参数：

```csharp
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", body, forHuman);
```

## 5.5 改坏一处试试

下面几处都改在第 2 步的程序上。

### 改坏 1：字段名写成 userList

C# 程序员习惯小驼峰，把 `userlist` 写成 `userList`：

```csharp
    userList = new[] { "zhangsan", "lisi", "wangwu" },
```

运行结果（模拟接口实测）：

```
{"errcode":86204,"errmsg":"userlist required, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86204"}
```

模拟接口收到的请求体是 `{…,"userList":["zhangsan","lisi","wangwu"]}`。接口只认 `userlist`，`userList` 被当成一个不认识的字段，等于没传成员。86204 在官方全局错误码里是「参数 需要群成员」。

实测写成 `UserList`（首字母大写）结果一样：Web 设置只把首字母变小写，发出去还是 `userList`。写成 `Userlist` 倒是能成功，因为首字母变小写后正好是 `userlist`。别依赖这种巧合。

⚠ 真实服务器缺少 userlist 时返回哪个错误码未实测，模拟接口按全局错误码选了 86204。用假 token 调真实服务器时（✅ 真实服务器，curl 实测），请求体写成 `{"userList":"zhangsan,lisi"}` 返回的是 40014：服务器先检查 token，看不到请求体这一步。

### 改坏 2：数组写成逗号分隔的字符串

在 WebForm 里常把多选的值拼成 `"zhangsan,lisi,wangwu"` 存起来，顺手就这样传了：

```csharp
    userlist = "zhangsan,lisi,wangwu",
```

运行结果（模拟接口实测）：

```
{"errcode":86204,"errmsg":"userlist required, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86204"}
```

模拟接口收到的是 `"userlist":"zhangsan,lisi,wangwu"`：一个字符串，不是数组。文档要求的是数组，字符串不算。官方 40035 的帮助里也专门提醒过发消息接口的 userlist：要写成 `["user1","user2"]` 的数组格式，不是字符串（内容已转述）。⚠ 真实服务器对 `appchat/create` 返回哪个错误码未实测。

从数据库读出逗号分隔的字符串时，先 `Split(',')` 变成数组再放进匿名对象。

### 改坏 3：access_token 放进请求体

把 token 从地址里拿掉，放进匿名对象：

```
PS D:\wecom-chat> curl.exe -s -X POST -H "Content-Type: application/json" -d "{\"access_token\":\"abc123\",\"name\":\"x\"}" "https://qyapi.weixin.qq.com/cgi-bin/appchat/create"
```

运行结果（✅ 真实服务器，沙箱里用 curl 实测，⚠ PowerShell 里 `-d` 的引号转义写法未实机验证，也可以按第 1 章的办法把 JSON 放进文件）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797454514598873593460872], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

服务器只在地址里找 access_token，请求体里的它看不见。

## 5.6 出错了怎么办

| 现象或 errcode | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 86204（模拟接口） | 字段名大小写不对（`userList`），或数组写成了字符串 | 字段名照抄文档；数组用 `new[] { … }` | 模拟接口；⚠ 真实服务器未实测 |
| 41001 access_token missing | access_token 没放在地址里 | 地址写成 `appchat/create?access_token={token}` | ✅ 真实服务器 |
| 40014 invalid access_token | token 不对 | 先确认取 token 那一步 errcode 是 0 | ✅ 真实服务器 |
| 40033（官方：不能包含 \uxxxx 格式的字符） | 服务器不接受转义的中文（⚠ 群聊接口会不会这样未核实） | `PostAsJsonAsync` 第三个参数传不转义中文的设置（5.4 节） | ⚠ 未实测 |
| 编译报 `'HttpClient' does not contain a definition for 'PostAsJsonAsync'` | 少了 `using System.Net.Http.Json;` | 加上 | ✅ 编译实测（第 4 章同类错误） |
| 打印出来的中文是 `\u6D4B…` | `ToJsonString()` 默认转义 | 按字段取值再打印 | ✅ 模拟接口 |

---

## 🧱 类比

匿名对象做请求体，很像 ADO.NET 里给 `SqlCommand` 加参数：

| 企业微信 POST | ADO.NET |
|---|---|
| 地址 `appchat/create` | 存储过程名 `usp_CreateChat` |
| 地址里的 `access_token` | 连接字符串里的登录信息 |
| `new { name = "…", owner = "zhangsan" }` | `cmd.Parameters.AddWithValue("@name", "…")` |
| 字段名必须和文档一致 | 参数名必须和存储过程的参数名一致 |
| `userlist` 要传数组 | 表值参数（TVP）要传 `DataTable`，不能传逗号分隔的字符串 |
| `PostAsJsonAsync` | `cmd.ExecuteReader()` |
| `ReadFromJsonAsync<JsonNode>()` | `reader.Read()` 读结果 |

不同的是：存储过程参数名写错，SQL Server 立刻报「过程需要参数 @name」；接口字段名写错，服务器把它当成不认识的字段，要看返回的错误码才知道。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 明明传了成员，接口说缺少成员 | 属性名写成了 `UserList` 或 `userList`，发出去是 `userList` | 属性名照抄文档：`userlist` |
| 成员列表从数据库读出来直接传，接口报错 | 数据库里是 `"zhangsan,lisi"`，传成了字符串 | `Split(',')` 成数组再传 |
| 日志里的请求体中文全是 `\u…`，以为乱码了 | 默认序列化会转义中文，这不是乱码 | 打印时用不转义的设置（练习 1） |
| 按教程运行后，企业里多了一个测试群 | 第 2 步连真实服务器时真的建了群 | 学习时先连模拟接口；建错的群接口不能解散，要群主在手机上解散（第 18 章） |
| 41001，地址里明明写了 `access_token=` | token 变量是空的：取 token 那一步失败了没发现 | 取 token 后检查 errcode（第 6 章） |

## 🎯 动手练习

### 练习 1：打印出发送的请求体

改第 2 步的程序：发请求之前，先把请求体以**分行缩进、中文不转义**的格式打印出来，再发送，最后打印返回。

**验收标准**：

- 打印出的请求体里，群名是正常的中文，每个字段一行；
- 打印的和发出去的是同一个对象（不要写两遍匿名对象）；
- 模拟接口返回 errcode 0。

提示：`JsonSerializerOptions` 有 `WriteIndented` 属性。

### 练习 2：写出 appchat/update 的请求体

`appchat/update`（修改群聊会话，官方文档 [98913](https://developer.work.weixin.qq.com/document/path/98913)）的请求体字段有 `chatid`、`name`、`owner`、`add_user_list`、`del_user_list`。用匿名对象写一个请求体：把 `proj2026` 的群名改成「2026年超声项目群（二期）」，同时把赵六 `zhaoliu` 加进群。打印请求体，发给 `appchat/update`，打印返回。

**验收标准**：

- 请求体是 `{"chatid":"proj2026","name":"2026年超声项目群（二期）","add_user_list":["zhaoliu"]}`；
- 没有用到的 `owner`、`del_user_list` 不出现在请求体里；
- 模拟接口返回 `{"errcode":0,"errmsg":"ok"}`。

卡住了看文末参考答案。

## 📌 一句话总结

POST 用匿名对象写请求体，属性名照抄文档，token 放在地址里。

## 下一章

这几章的代码里一直有 `if ((int)x["errcode"]! != 0)` 这一行。HTTP 是 200 也可能出错，第 6 章讲清楚怎样判断一次调用到底成没成功。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：把匿名对象先放进变量 `body`，打印和发送都用它。打印用一个单独的 `JsonSerializerOptions`：基于 Web 设置，换编码器、打开缩进。发送时不传这个设置，照默认方式发。

```csharp
// Ch05Demo\Program.cs（练习 1：发请求前先打印请求体 JSON）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 先把匿名对象放进变量，打印和发送用的是同一个对象，打印出来的就是发出去的
var body = new
{
    name = "2026年超声项目群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
};

// 打印时不转义中文，方便人看；WriteIndented 让 JSON 分行缩进
var forHuman = new JsonSerializerOptions(JsonSerializerOptions.Web)
{
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    WriteIndented = true,
};
Console.WriteLine("要发送的请求体：");
Console.WriteLine(JsonSerializer.Serialize(body, forHuman));

var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString()}");
```

模拟接口实测输出：

```
要发送的请求体：
{
  "name": "2026年超声项目群",
  "owner": "zhangsan",
  "userlist": [
    "zhangsan",
    "lisi",
    "wangwu"
  ]
}
返回：{"errcode":0,"errmsg":"ok","chatid":"wrMockChat000001"}
```

模拟接口收到的请求体是一行、中文转义的：`{"name":"2026\u5E74\u8D85…","owner":"zhangsan","userlist":[…]}`。打印的格式和发送的格式不同，内容相同。连真实服务器时（✅ 真实服务器）打印 40013 后结束。

### 练习 2 参考答案

思路：只写要改的字段。匿名对象里没有的属性，序列化后就没有这个字段，服务器就不改它。字段名带下划线的照抄。

```csharp
// Ch05Demo\Program.cs（练习 2：用匿名对象写 appchat/update 的请求体）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 字段名照抄官方文档「修改群聊会话」：chatid、name、add_user_list，带下划线、全小写
var body = new
{
    chatid = "proj2026",
    name = "2026年超声项目群（二期）",
    add_user_list = new[] { "zhaoliu" },
};

var forHuman = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
Console.WriteLine($"请求体：{JsonSerializer.Serialize(body, forHuman)}");

var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString()}");
```

模拟接口实测输出：

```
请求体：{"chatid":"proj2026","name":"2026年超声项目群（二期）","add_user_list":["zhaoliu"]}
返回：{"errcode":0,"errmsg":"ok"}
```

匿名对象的局限：每个属性都会被发出去。如果「改不改群名」要看条件决定，匿名对象做不到，要用 `JsonObject` 按条件加字段，后面的章节遇到时再讲。`appchat/update` 的细节在第 13–16 章。

