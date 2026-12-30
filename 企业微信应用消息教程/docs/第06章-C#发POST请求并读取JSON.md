# 第 6 章 C# 发 POST 请求并读取 JSON

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 5 章的 `gettoken` 是 GET 请求，参数都写在地址里。发消息的 `message/send` 是 POST 请求：access_token 写在地址里，「发给谁、发什么」写成 JSON 放在**请求体**里。

这一章讲四件事：

1. 一个 POST 请求由哪几部分组成；
2. 用 C# 匿名对象写请求体，它变成的 JSON 长什么样，嵌套对象怎么写；
3. 用 `PostAsJsonAsync` 发出去，用 `ReadFromJsonAsync` 读返回；
4. 请求体里的中文默认会变成 `\uXXXX`，本书为什么改成原样发送。

演示用 `message/send` 给张三发一条文本消息。**这一章先照抄请求体**，`touser`、`msgtype`、`agentid`、`text` 每个字段的意思，第 8 章逐个讲。

## 开始之前

- 前面几章你已经会了：
  - 第 2 章：「通知助手」的 AgentId 是 `1000002`（[第 2 章](第02章-后台准备一：建自建应用.md)）；
  - 第 3 章：「通知助手」的可见范围是销售部，张三在范围内（[第 3 章](第03章-后台准备二：设置可见范围.md)）；
  - 第 5 章：用 `GetFromJsonAsync` 调 `gettoken`，用 `JsonNode` 按字段名取值（[第 5 章](第05章-第一次调用：取得access_token.md)）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。新建控制台项目 `D:\wecom-msg\Ch06Demo`，步骤同第 5 章 5.2 节。
- 本章预计用时：50 分钟。

本章的新概念有三个：**`PostAsJsonAsync`**、**匿名对象**、**JSON 序列化设置**（`JsonSerializerOptions`）。

> **注意**：换成你自己的企业 ID 和 Secret 运行，张三（换成你企业里的账号）会**真的收到**一条消息。只想看写法的话，连模拟接口就够了。

---

## 6.1 POST 请求由哪几部分组成

**白话定义**：POST 请求（POST request，向服务器提交数据的 HTTP 请求）除了地址，还带一段请求体（request body，地址以外的那部分数据）。企业微信的请求体都是 JSON。

![一次 POST 请求由三部分组成：地址、请求头、请求体](images/ch06-01-POST请求的三部分.png)

| 部分 | `message/send` 里是什么 | 谁来写 |
|---|---|---|
| ① 地址 | `message/send?access_token=…` | 你拼好地址字符串 |
| ② 请求头 | `Content-Type: application/json; charset=utf-8` | `PostAsJsonAsync` 自动加 |
| ③ 请求体 | `{"touser":"zhangsan","msgtype":"text",…}` | 你写一个匿名对象，`PostAsJsonAsync` 把它变成 JSON |

和 WebForm 对照：GET 像 `Request.QueryString["id"]`，POST 像表单提交后的 `Request.Form["name"]`。区别是企业微信的 POST 不是表单格式，而是一整段 JSON。

**企业微信的习惯**：access_token **永远**在地址里，业务数据在请求体里。看官方文档时，「请求地址」一栏 `?` 后面的是地址参数，「请求包体」或「参数说明」里的是请求体字段。把 access_token 放进请求体，服务器认不出来：

```
PS D:\wecom-msg> curl.exe -s -X POST -H "Content-Type: application/json" -d "{\"access_token\":\"abc\",\"touser\":\"zhangsan\"}" "https://qyapi.weixin.qq.com/cgi-bin/message/send"
{"errcode":41001,"errmsg":"access_token missing, hint: [1797464585437732517667979], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

✅ 真实服务器，沙箱里用 curl 实测。⚠ PowerShell 里 `-d` 的引号转义写法未实机验证。

**什么时候不该用 POST**：

| 情况 | 应该怎么做 |
|---|---|
| 接口文档写的是 GET（比如 `gettoken`） | 用 `GetFromJsonAsync`，第 5 章的写法 |
| 要上传图片、文件 | 上传临时素材用 multipart 格式，不是 JSON（第 19 章） |

## 6.2 第 1 步：匿名对象变成 JSON

`message/send` 发一条文本消息，请求体是这样的（官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)，示例已简化）：

```json
{
  "touser": "zhangsan",
  "msgtype": "text",
  "agentid": 1000002,
  "text": { "content": "你的报销单已审批通过。" }
}
```

在 C# 里不需要为它定义一个类，写一个**匿名对象**（anonymous type，`new { … }` 不写类名，编译器自动生成一个只读的类）就行。属性名就是 JSON 的字段名，属性值就是字段值：

![匿名对象的每个属性变成 JSON 的一个字段，嵌套对象变成嵌套的 { }](images/ch06-02-匿名对象变成JSON.png)

**序列化**（serialize，把 C# 对象变成 JSON 文本）这一步不发请求，先看匿名对象变成了什么。`Program.cs` 整个替换成：

```csharp
// Ch06Demo\Program.cs（第 1 步：看看匿名对象变成的 JSON。这一步不发请求，不用 token）
using System.Text.Json;

// 匿名对象：new { … } 不写类名，编译器自动生成一个只读的类。属性名就是 JSON 的字段名
var body = new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = 1000002,                                // C# 的 int 变成 JSON 的数字，不带引号
    text = new { content = "你的报销单已审批通过。" },  // 嵌套的匿名对象变成嵌套的 JSON 对象
};

// JsonSerializerOptions.Web 是 PostAsJsonAsync 默认用的设置，打印出来的就是默认会发出去的内容
Console.WriteLine(JsonSerializer.Serialize(body, JsonSerializerOptions.Web));

// 属性名的写法会不会影响字段名：Web 设置把属性名转成小驼峰（camelCase）
var names = new { ToUser = 1, MsgType = 2, enable_duplicate_check = 3, EnableDuplicateCheck = 4 };
Console.WriteLine(JsonSerializer.Serialize(names, JsonSerializerOptions.Web));
Console.WriteLine(JsonSerializer.Serialize(new { TOUSER = 1 }, JsonSerializerOptions.Web));   // 全大写单独试
```

### 运行结果（实测，不连接口）

```
{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"\u4F60\u7684\u62A5\u9500\u5355\u5DF2\u5BA1\u6279\u901A\u8FC7\u3002"}}
{"toUser":1,"msgType":2,"enable_duplicate_check":3,"enableDuplicateCheck":4}
{"touser":1}
```

**看到什么算对**：第一行的字段名是 `touser`、`msgtype`、`agentid`、`text`，和文档一致；`agentid` 后面是不带引号的数字；`text` 后面是一对花括号。

消息内容变成了 `\u4F60\u7684…`。这是默认设置的行为，不是乱码，6.4 节讲它是什么、本书为什么改掉。

### 拆解：C# 值怎样变成 JSON

| C# | JSON | 说明 |
|---|---|---|
| `touser = "zhangsan"` | `"touser":"zhangsan"` | 字符串带引号 |
| `agentid = 1000002` | `"agentid":1000002` | 数字不带引号 |
| `text = new { content = "…" }` | `"text":{"content":"…"}` | **嵌套对象**：匿名对象里再写一个 `new { }`，JSON 里就多一层花括号 |
| `JsonSerializerOptions.Web` | | `PostAsJsonAsync` 不指定设置时用的就是它，所以这里打印的就是默认会发出去的内容 |

`message/send` 的每种消息类型都是这个结构：外层是接收人和 `msgtype`，再用一个和 `msgtype` 同名的嵌套对象放内容。文本消息是 `text = new { … }`，第 17 章的文本卡片是 `textcard = new { … }`。嵌套几层，就写几层 `new { }`。

### 拆解：属性名的大小写

`JsonSerializerOptions.Web` 有一条规则：属性名转成**小驼峰**（camelCase，首字母小写，后面的单词首字母大写）。第二、三行的实测结果：

| 属性名 | 发出去的字段名（实测） | 和文档一致吗 |
|---|---|---|
| `touser` | `touser` | 一致 |
| `ToUser` | `toUser` | 不一致（6.6 节改坏 1） |
| `MsgType` | `msgType` | 不一致 |
| `TOUSER` | `touser` | 碰巧一致：连续的大写字母整段转小写 |
| `enable_duplicate_check` | `enable_duplicate_check` | 一致，下划线原样保留 |
| `EnableDuplicateCheck` | `enableDuplicateCheck` | 不一致，不会自动加下划线 |

本书的约定：**属性名照抄文档**，企业微信的字段名全是小写加下划线（`touser`、`enable_duplicate_check`、`card_type`），照抄过来经过小驼峰转换不会变。不要按 C# 的习惯写成大写开头。

还有一个实测发现：同一个匿名对象里同时写 `touser` 和 `TOUSER`，序列化时抛 `InvalidOperationException: The JSON property name … collides with another property`，因为两个属性转换后同名。正常写代码不会遇到。

为什么用匿名对象，不定义类：

| | 匿名对象 | 定义一个类 |
|---|---|---|
| 写在哪 | 写在调用的地方，和官方文档逐行对照 | 另写一个类，字段名要加 `[JsonPropertyName("touser")]` 才能和文档对上 |
| 每种消息类型 | 用到哪种写哪种 | 文本、卡片、图文…每种都要定义一个类 |
| 局限 | 字段固定，不能按条件加减字段（要用 `JsonObject`，后面章节遇到再讲） | 没有这个局限 |

## 6.3 第 2 步：PostAsJsonAsync 发出去

把请求体真正发给 `message/send`。`Program.cs` 整个替换成：

```csharp
// Ch06Demo\Program.cs（第 2 步：用 PostAsJsonAsync 把请求体发给 message/send）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② POST：access_token 照旧放在地址里，消息内容写成匿名对象，PostAsJsonAsync 把它序列化成请求体
//    请求体先照抄，第 8 章逐个讲这几个字段
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "你的报销单已审批通过。" },
});

// ③ resp 是整个 HTTP 回答，ReadFromJsonAsync 把回答的正文读成 JsonNode
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
Console.WriteLine($"errcode：{result["errcode"]}，msgid：{result["msgid"]}");
```

### 运行

```
PS D:\wecom-msg\Ch06Demo> dotnet run
```

### 运行结果

连**模拟接口**（模拟接口实测）：

```
{"errcode":0,"errmsg":"ok","invaliduser":"","invalidparty":"","invalidtag":"","unlicenseduser":"","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
errcode：0，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

返回里除了 errcode、errmsg，还有 `invaliduser` 等四个字段和 `msgid`，第 7 章逐个讲。⚠ 真实企业的成功输出未实机验证。

模拟接口收到的请求和投递日志（`SHOWMOCK=1` 实测）。第二行末尾是请求体，第三行是模拟接口的投递记录，表示张三收到了这条消息：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E9%80%9A%E7%9F%A5%E5%8A%A9%E6%89%8B%E7%9A%84Secret
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"\u4F60\u7684\u62A5\u9500\u5355\u5DF2\u5BA1\u6279\u901A\u8FC7\u3002"}}
[收到] zhangsan 张三  text  你的报销单已审批通过。
```

请求体和第 1 步打印的一字不差，中文同样是 `\uXXXX`。模拟接口按 JSON 标准解析，得到的是正常的中文。真实企业里张三在手机上看到什么，⚠ 未实机验证。

不改代码连**真实服务器**（✅ 真实服务器），停在取 token 那一步：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797464979491620977722874], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解

```mermaid
graph TB
    A["匿名对象<br/>new { touser, msgtype, … }"] --> B["PostAsJsonAsync<br/>序列化成 JSON 请求体"]
    B --> C["POST message/send<br/>地址带 access_token"]
    C --> D["服务器返回<br/>HttpResponseMessage"]
    D --> E["ReadFromJsonAsync<br/>正文读成 JsonNode"]
    E --> F["按字段名取 errcode、msgid"]
```

| 代码 | 作用 |
|---|---|
| `int agentId = 1000002;` | 「通知助手」的 AgentId。和企业 ID、Secret 一样放在程序开头，换企业时只改这三行 |
| `http.PostAsJsonAsync(地址, 匿名对象)` | 把匿名对象序列化成 JSON 作为请求体，发 POST 请求，自动加上 `Content-Type` 请求头 |
| `var resp = await …` | 得到 `HttpResponseMessage`：整个 HTTP 回答，里面有状态码和正文，还不是 JSON |
| `await resp.Content.ReadFromJsonAsync<JsonNode>()` | 把回答的正文解析成 `JsonNode`，之后和第 5 章一样按字段名取值 |
| `$"{result["msgid"]}"` | 插值时调用 `ToString()`，得到不带引号的值 |

和 GET 的差别：

| | GET | POST |
|---|---|---|
| 拿到 JsonNode 要几步 | 一步：`GetFromJsonAsync` | 两步：`PostAsJsonAsync` 拿回答，`ReadFromJsonAsync` 读正文 |
| HTTP 状态码不是 2xx 时 | 直接抛 `HttpRequestException` | **不抛**，要到 `ReadFromJsonAsync` 读空正文时才出错（第 7 章） |

`PostAsJsonAsync` 和 `ReadFromJsonAsync` 都在 `System.Net.Http.Json` 命名空间里，所以文件开头的 `using System.Net.Http.Json;` 不能少。

## 6.4 第 3 步：中文为什么要原样发送

### 默认设置会把中文转成 \uXXXX

`System.Text.Json` 默认把所有非英文字符，以及 `<`、`>`、`&`、`'` 这些在 HTML 里有特殊意思的符号，都写成 `\uXXXX`。这样生成的 JSON 可以直接嵌进网页，不会被人利用。

`\uXXXX` 是 JSON 的转义写法（escape，用别的字符代替一个字符）：`\u` 后面的 4 位十六进制数是这个字符的 Unicode 编号，`\u4F60` 就是「你」，`\u003C` 就是 `<`。按 JSON 标准，`"你"` 和 `"\u4F60"` 是同一个字符串，所以这不是乱码。

![请求体里的中文：默认转成 \uXXXX，本书改成原样发出](images/ch06-03-中文转义对照.png)

### 企业微信的错误码表里有一条 40033

官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 里有一条（内容已转述）：

| 错误码 | 说明 | 排查建议 |
|---|---|---|
| 40033 | 不合法的请求字符 | 不能包含 `\uxxxx` 格式的字符 |

文档没有写哪些接口、哪些字段会这样检查。真实服务器收到 `\uXXXX` 写法的消息内容，是正常解析还是返回 40033，要用真实企业带有效 token 才能试出来：带假 token 时服务器先检查 token，直接返回 40014，看不到请求体这一步（✅ 真实服务器：用 curl 发 `{"text":{"content":"\u4f60\u597d"}}` 到 `message/send?access_token=FAKE`，返回 40014）。本书没有真实企业，⚠ 未实测。

所以本书选择**请求体一律原样发出中文**：

| | 默认设置（转义） | 原样发出 |
|---|---|---|
| 符合 JSON 标准吗 | 符合 | 符合 |
| 会不会碰上 40033 | ⚠ 未实测，有这个可能 | 请求体里没有 `\uxxxx`，不会因为这一条出错 |
| 日志、模拟接口记录里看到的 | `\u4F60\u7684…`，要换算才知道是什么字 | 直接是中文 |
| 要多写什么 | 不用 | 开头多一行设置，每次发送多传一个参数 |

### 加上 json 设置

消息内容里故意放了 `<`、`>`、`&`，看看它们怎样变。`Program.cs` 整个替换成：

```csharp
// Ch06Demo\Program.cs（第 3 步：加上 json 设置，请求体里的中文原样发出）
using System.Net.Http.Json;
using System.Text.Encodings.Web;   // JavaScriptEncoder 在这里
using System.Text.Json;            // JsonSerializerOptions、JsonSerializer 在这里
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（6.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）。出错时用 ToJsonString(json) 打印，中文也能看懂
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var body = new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "你的报销单<1024号>已审批通过 & 已付款。" },
};

// 同一个对象，两种设置序列化，对比一下
string escaped = JsonSerializer.Serialize(body, JsonSerializerOptions.Web);   // 第 2 步发出去的样子
string relaxed = JsonSerializer.Serialize(body, json);                         // 加了 json 设置之后发出去的样子
Console.WriteLine($"① 默认设置：{escaped}");
Console.WriteLine($"② json 设置：{relaxed}");

// 按 JSON 标准两种写法是同一个字符串：各自解析回来，比较消息内容
Console.WriteLine($"③ 解析后内容相同：{(string)JsonNode.Parse(escaped)!["text"]!["content"]! == (string)JsonNode.Parse(relaxed)!["text"]!["content"]!}");

// ② 发消息：第三个参数传 json，请求体就是 ② 的样子
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"④ 返回：{result!.ToJsonString(json)}");

// 打印含中文的 JsonNode：不带参数的 ToJsonString() 又会转义，传 json 才是原样
var node = JsonNode.Parse(relaxed)!;
Console.WriteLine($"⑤ ToJsonString()：{node["text"]!.ToJsonString()}");
Console.WriteLine($"⑥ ToJsonString(json)：{node["text"]!.ToJsonString(json)}");
Console.WriteLine($"⑦ 按字段取：{node["text"]!["content"]}");
```

### 运行结果（模拟接口实测）

```
① 默认设置：{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"\u4F60\u7684\u62A5\u9500\u5355\u003C1024\u53F7\u003E\u5DF2\u5BA1\u6279\u901A\u8FC7 \u0026 \u5DF2\u4ED8\u6B3E\u3002"}}
② json 设置：{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"你的报销单<1024号>已审批通过 & 已付款。"}}
③ 解析后内容相同：True
④ 返回：{"errcode":0,"errmsg":"ok","invaliduser":"","invalidparty":"","invalidtag":"","unlicenseduser":"","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
⑤ ToJsonString()：{"content":"\u4F60\u7684\u62A5\u9500\u5355\u003C1024\u53F7\u003E\u5DF2\u5BA1\u6279\u901A\u8FC7 \u0026 \u5DF2\u4ED8\u6B3E\u3002"}
⑥ ToJsonString(json)：{"content":"你的报销单<1024号>已审批通过 & 已付款。"}
⑦ 按字段取：你的报销单<1024号>已审批通过 & 已付款。
```

模拟接口收到的请求体（`SHOWMOCK=1` 实测），和第 2 步比，内容是原样的中文：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"你的报销单<1024号>已审批通过 & 已付款。"}}
[收到] zhangsan 张三  text  你的报销单<1024号>已审批通过 & 已付款。
```

连真实服务器（✅ 真实服务器）同样停在 40013。⚠ 真实企业的成功输出未实机验证。

### 拆解：json 设置这一行

```csharp
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
```

| 部分 | 说明 |
|---|---|
| `JsonSerializerOptions` | 序列化设置（serializer options，控制 C# 对象怎样写成 JSON），在 `System.Text.Json` 命名空间 |
| `new JsonSerializerOptions(JsonSerializerOptions.Web)` | 以 Web 设置为底复制一份。`PostAsJsonAsync` 不传第三个参数时用的就是 Web 设置，所以原来的规则全部保留，包括 6.2 节「属性名转小驼峰」 |
| `{ Encoder = … }` | 只换掉其中一项：编码器（encoder，决定哪些字符要写成 `\uXXXX`） |
| `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` | 在 `System.Text.Encodings.Web` 命名空间。只转义 JSON 必须转义的字符（双引号、反斜杠、换行这些控制字符），中文和 `<`、`>`、`&` 原样写出 |
| 名字里的 `Unsafe` | 指这样的 JSON **直接嵌进 HTML 页面**（比如写进 `<script>` 标签）时可能被利用。发给企业微信服务器的请求体不嵌进网页，没有这个问题 |
| 变量名 `json` | 本书统一叫 `json`，在程序开头定义一次，之后每个 `PostAsJsonAsync` 都传它 |

程序里每一行输出说明什么：

| 行 | 说明 |
|---|---|
| ①② | 同一个对象，默认设置转义中文和 `<`、`>`、`&`，json 设置原样写出。字段名完全一样，说明属性名规则没变 |
| ③ | 两种写法各自解析回来，内容相同：按 JSON 标准它们等价 |
| ④ | `PostAsJsonAsync(地址, body, json)`：第三个参数传 json，发出去的就是 ② |
| ⑤⑥ | 解析出来的 `JsonNode` 用不带参数的 `ToJsonString()` 打印，又被转义了，这只是打印方式。打印含中文的 JSON 时，写 `ToJsonString(json)` |
| ⑦ | 按字段取值插进字符串，本来就是正常中文 |

`<`、`>`、`&` 后面会经常遇到：第 15 章文本消息里的 `<a href="…">` 链接、带 `&` 参数的网址、第 16 章 markdown 的 `<font>` 颜色标签。用了 json 设置，它们都原样发出。

有一个例外要记住：**全角空格「　」（U+3000）用了 json 设置仍然会被转成 `\u3000`**（模拟接口实测，第 23、24 章写到时发现的）。`UnsafeRelaxedJsonEscaping` 把各种空白字符当成需要转义的字符，常用汉字和中文标点不受影响。从 Word、Excel 复制来的文字里常带全角空格，发送前用 `.Replace('　', ' ')` 换成普通空格，或者干脆删掉。

结论（第 8 章起每个程序都这样写）：

| 想做什么 | 怎么做 |
|---|---|
| 给服务器发请求 | 程序开头定义 json，`PostAsJsonAsync(地址, 对象, json)` |
| 出错时打印整个返回 | `result.ToJsonString(json)`，返回里有中文时也能看懂 |
| 打印请求体给人看 | `JsonSerializer.Serialize(body, json)`（练习 2） |

## 6.5 读取返回值

POST 的返回读法第 3 步已经用过，这里集中说一遍：

| 写法 | 得到 | 用在哪 |
|---|---|---|
| `await resp.Content.ReadFromJsonAsync<JsonNode>()` | 正文解析成的 `JsonNode` | 本书统一用这个 |
| `result.ToJsonString(json)` | 整个返回的 JSON 文本 | 调试、出错时打印完整返回 |
| `(int)result["errcode"]!` | errcode 数字 | 判断成功失败（第 7 章） |
| `$"{result["msgid"]}"` | msgid 字符串，字段不存在时是空字符串 | 打印、存数据库（第 28 章） |
| `await resp.Content.ReadAsStringAsync()` | 正文原始文本，不解析 | 正文不是 JSON 时看看到底回了什么（第 7 章） |

第一次调一个接口时，先把整个返回打印出来，对照官方文档的返回示例看一遍字段，再写按字段取值的代码。

## 6.6 改坏一处试试

下面几处都改在第 3 步的程序上。

### 改坏 1：属性名写成 ToUser

C# 程序员习惯属性名大写开头：

```csharp
    ToUser = "zhangsan",
```

运行结果（模拟接口实测，只列 ② 和 ④）：

```
② json 设置：{"toUser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"你的报销单<1024号>已审批通过 & 已付款。"}}
④ 返回：{"errcode":82001,"errmsg":"All touser & toparty & totag invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=82001"}
```

发出去的字段名是 `toUser`。接口只认 `touser`，`toUser` 被当成一个不认识的字段，等于没写接收人。82001 在官方全局错误码里是「指定的成员/部门/标签全部为空」。注意返回里的 errmsg `All touser & toparty & totag invalid` 是模拟接口写的，读起来像「全部无效」（那是 81013，第 7 章），其实这里说的是「全部为空」；⚠ 真实服务器的 errmsg 文字未实测。

⚠ 真实服务器在三个接收人字段都没写时返回哪个错误码未实测，82001 是模拟接口按全局错误码选的。字段名大小写写错时服务器不会提示「字段名不对」，只会按「少了这个字段」报错，所以看到「缺少某某」类的错误，先对照文档检查字段名的大小写。

### 改坏 2：忘了传 json

最容易犯的错：`PostAsJsonAsync` 少写第三个参数：

```csharp
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body);
```

运行结果（模拟接口实测，`SHOWMOCK=1`，只列 ④ 和模拟接口日志）：

```
④ 返回：{"errcode":0,"errmsg":"ok","invaliduser":"","invalidparty":"","invalidtag":"","unlicenseduser":"","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"\u4F60\u7684\u62A5\u9500\u5355\u003C1024\u53F7\u003E\u5DF2\u5BA1\u6279\u901A\u8FC7 \u0026 \u5DF2\u4ED8\u6B3E\u3002"}}
[收到] zhangsan 张三  text  你的报销单<1024号>已审批通过 & 已付款。
```

编译通过，模拟接口也发送成功，问题藏得很深：发出去的请求体又是 `\uXXXX`。模拟接口按 JSON 标准解析，所以没出错；真实服务器会不会因此返回 40033，⚠ 未实测（6.4 节）。程序里 `② json 设置：` 那一行照样打印原样中文，因为那一行是 `Serialize(body, json)` 打印的，和实际发送是两回事。**要确认发出去的是什么，看模拟接口的记录，或者练习 2 的写法。**

### 改坏 3：agentid 写成字符串

从配置文件读出来的 AgentId 是字符串，顺手就这样传了：

```csharp
    agentid = "1000002",
```

运行结果（模拟接口实测，`SHOWMOCK=1`，只列 ② 和模拟接口收到的请求）：

```
② json 设置：{"touser":"zhangsan","msgtype":"text","agentid":"1000002","text":{"content":"你的报销单<1024号>已审批通过 & 已付款。"}}
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":"1000002","text":{"content":"你的报销单<1024号>已审批通过 & 已付款。"}}
```

发出去的是 `"agentid":"1000002"`，带引号的字符串。模拟接口接受了，返回 errcode 0。官方文档写的是「企业应用的 id，整型」，真实服务器是否接受字符串 ⚠ 未实测。不要赌，按文档写成整数：C# 里用 `int agentId = 1000002;`；从配置文件读出字符串时先 `int.Parse`。

## 6.7 出错了怎么办

| 现象或 errcode | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 82001（官方：指定的成员/部门/标签全部为空） | 属性名大小写不对（`ToUser`），接收人字段没发出去 | 属性名照抄文档，全小写 | 模拟接口；⚠ 真实服务器未实测 |
| 41001 access_token missing | access_token 没放在地址里，或 token 是空的 | 地址写成 `message/send?access_token={token}`；确认取 token 那一步成功 | ✅ 真实服务器 |
| 40014 invalid access_token | token 不对 | 先确认取 token 那一步 errcode 是 0 | ✅ 真实服务器 |
| 40033（官方：不合法的请求字符，不能包含 \uxxxx 格式的字符） | 请求体里有 `\uXXXX` 写法（⚠ 哪些接口会检查未核实） | 检查 `PostAsJsonAsync` 有没有传第三个参数 json | ⚠ 未实测 |
| 40056（官方：不合法的 agentid） | agentid 不是整数，或管理端没有这个应用（agentid 是别的应用的，按官方帮助是 301002，见第 2 章 2.6 节） | 回应用详情页核对 AgentId（第 2 章） | 模拟接口（第 2、8 章）；⚠ 真实服务器未实测 |
| 编译报 `error CS0103: The name 'JavaScriptEncoder' does not exist in the current context` | 少了 `using System.Text.Encodings.Web;` | 加上 | ✅ 编译实测 |
| 编译报 `CS1061 … 'PostAsJsonAsync'` | 少了 `using System.Net.Http.Json;` | 加上 | ✅ 编译实测（第 5 章同类错误） |
| 日志或屏幕上的中文是 `\u4F60…` | 发送时没传 json；或打印用了不带参数的 `ToJsonString()` | 发送传 json；打印用 `ToJsonString(json)` 或按字段取值 | 模拟接口；⚠ 真实服务器未实测 |

---

## 🧱 类比

匿名对象做请求体，很像 ADO.NET 里给存储过程加参数：

| 企业微信 POST | ADO.NET |
|---|---|
| 地址 `message/send` | 存储过程名 `usp_SendMessage` |
| 地址里的 `access_token` | 连接字符串里的登录信息 |
| `new { touser = "zhangsan", msgtype = "text" }` | `cmd.Parameters.AddWithValue("@touser", "zhangsan")` |
| 字段名必须和文档一致 | 参数名必须和存储过程的参数名一致 |
| `agentid` 要传整数 | `SqlDbType.Int` 的参数不要传字符串 |
| `PostAsJsonAsync` | `cmd.ExecuteReader()` |
| `ReadFromJsonAsync<JsonNode>()` | `reader.Read()` 读结果 |

不同的是：存储过程参数名写错，SQL Server 立刻报「过程需要参数 @touser」；接口字段名写错，服务器把它当成不认识的字段忽略掉，要看返回的错误码才知道少了什么。

json 设置像连接字符串里的字符集设置：同一句 SQL，客户端和服务器的字符集对不上，中文就可能出问题。本书统一「原样 UTF-8」，免得赌服务器怎么处理。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 明明写了接收人，接口说接收人全部为空 | 属性名写成了 `ToUser`，发出去是 `toUser` | 属性名照抄文档：`touser` |
| 程序打印的请求体是中文，实际发出去的却是 `\u…` | 打印用了 `Serialize(body, json)`，发送时却忘了传 json（改坏 2） | 打印和发送用同一个设置；发送一定传 json |
| 传了 json，请求体里还是出现了 `\u3000` | 文字里有全角空格，json 设置也会转义它 | 发送前 `.Replace('　', ' ')` |
| 按教程运行后，同事收到了一条测试消息 | 换成真实企业 ID 和 Secret 后真的发出去了 | 学习时先连模拟接口；真实测试时 `touser` 写你自己的账号 |
| 41001，地址里明明写了 `access_token=` | token 变量是空的：取 token 那一步失败了没发现 | 取 token 后检查 errcode（第 7 章） |
| 嵌套对象写成了 `content = "…"` 直接放在外层 | 少了一层 `text = new { }`，服务器找不到内容 | 对照文档的层级：内容放在和 `msgtype` 同名的对象里（第 8 章） |

## 🎯 动手练习

### 练习 1：把请求示例 JSON 改写成匿名对象

下面是给值班的李四、赵六发通知的请求体，改写成匿名对象并发给 `message/send`：

```json
{"touser":"lisi|zhaoliu","msgtype":"text","agentid":1000002,"text":{"content":"今晚 20:00 值班交接，请提前 10 分钟到岗。"},"safe":0}
```

**验收标准**：

- 程序打印匿名对象序列化后的 JSON，和上面这段内容一致（字段顺序可以不同）；
- 用代码比较，而不是用眼睛比较：打印 `和示例一致：True`；
- `agentid` 用程序开头的 `agentId` 变量，不写死；
- 模拟接口返回 errcode 0，日志里李四、赵六各收到一条。

提示：`JsonNode.DeepEquals(a, b)` 比较两个 JSON 的内容；`JsonSerializer.SerializeToNode(body, json)` 把对象直接变成 `JsonNode`。

### 练习 2：打印程序实际发出的 JSON

改第 3 步的程序：发请求之前，先打印两遍请求体：一遍是和发送完全相同的一行 JSON，一遍是分行缩进、给人看的格式。再发送，最后打印返回。

**验收标准**：

- 两遍里的中文都是原样的；
- 打印的和发出去的是同一个对象（不要写两遍匿名对象）；
- 第一遍和模拟接口收到的请求体（`SHOWMOCK=1`）一字不差。

提示：`JsonSerializerOptions` 有 `WriteIndented` 属性；`new JsonSerializerOptions(json)` 可以复制一份已有的设置。

卡住了看文末参考答案。

## 📌 一句话总结

POST 用匿名对象写请求体，属性名照抄文档，发送时传 json 让中文原样发出。

## 下一章

这几章的代码里一直有 `if ((int)x["errcode"]! != 0)` 这一行，返回里还有 `invaliduser` 等字段没讲。[第 7 章](第07章-判断有没有发成功.md)讲清楚怎样判断一条消息到底发没发成功：HTTP 200 不等于成功，errcode 是 0 也可能有人没收到。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1 参考答案

思路：JSON 的每个字段对应一个属性，`{ }` 对应 `new { }`，不带引号的数字写成 C# 的数字。比较时把两边都变成 `JsonNode`，用 `JsonNode.DeepEquals` 逐个字段比较值，字段顺序、空格不同不影响结果。

```csharp
// Ch06Demo\Program.cs（练习 1：把一段请求示例 JSON 改写成匿名对象）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（6.4 节）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// 题目给的示例 JSON（C# 11 的原始字符串 """…"""，里面的双引号不用转义）
string sample = """
{"touser":"lisi|zhaoliu","msgtype":"text","agentid":1000002,"text":{"content":"今晚 20:00 值班交接，请提前 10 分钟到岗。"},"safe":0}
""";

// 一个 JSON 字段对应一个属性；{ } 对应 new { }；数字不加引号
var body = new
{
    touser = "lisi|zhaoliu",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "今晚 20:00 值班交接，请提前 10 分钟到岗。" },
    safe = 0,
};

// 序列化成 JsonNode 和示例比较。DeepEquals 逐个字段比较值，不管字段顺序和空格
Console.WriteLine($"匿名对象：{JsonSerializer.Serialize(body, json)}");
Console.WriteLine($"和示例一致：{JsonNode.DeepEquals(JsonNode.Parse(sample), JsonSerializer.SerializeToNode(body, json))}");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString(json)}");
```

模拟接口实测输出：

```
匿名对象：{"touser":"lisi|zhaoliu","msgtype":"text","agentid":1000002,"text":{"content":"今晚 20:00 值班交接，请提前 10 分钟到岗。"},"safe":0}
和示例一致：True
返回：{"errcode":0,"errmsg":"ok","invaliduser":"","invalidparty":"","invalidtag":"","unlicenseduser":"","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
[收到] lisi 李四  text  今晚 20:00 值班交接，请提前 10 分钟到岗。
[收到] zhaoliu 赵六  text  今晚 20:00 值班交接，请提前 10 分钟到岗。
```

`touser` 里用 `|` 分隔多个人，第 9 章细讲；`safe` 是保密消息开关，第 21 章讲。连真实服务器时（✅ 真实服务器）打印 40013 后结束。

### 练习 2 参考答案

思路：把匿名对象先放进变量 `body`，打印和发送都用它。第一遍用 json 设置打印，和发送时的序列化完全相同；第二遍用 `new JsonSerializerOptions(json)` 复制一份设置（中文同样不转义），再打开缩进。

```csharp
// Ch06Demo\Program.cs（练习 2：发请求前先打印程序实际发出的 JSON）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（6.4 节）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// 先把匿名对象放进变量：打印和发送用的是同一个对象，打印出来的就是发出去的
var body = new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "你的报销单已审批通过。" },
};

// ① 和发送完全相同的一行 JSON：设置也是 json
Console.WriteLine($"实际发出的请求体：{JsonSerializer.Serialize(body, json)}");

// ② 给人看的版本：复制一份 json 设置（中文同样不转义），再打开 WriteIndented 分行缩进
var forHuman = new JsonSerializerOptions(json) { WriteIndented = true };
Console.WriteLine(JsonSerializer.Serialize(body, forHuman));

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString(json)}");
```

模拟接口实测输出：

```
实际发出的请求体：{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"你的报销单已审批通过。"}}
{
  "touser": "zhangsan",
  "msgtype": "text",
  "agentid": 1000002,
  "text": {
    "content": "你的报销单已审批通过。"
  }
}
返回：{"errcode":0,"errmsg":"ok","invaliduser":"","invalidparty":"","invalidtag":"","unlicenseduser":"","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
```

模拟接口收到的请求体（`SHOWMOCK=1` 实测）和第一遍一字不差：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"你的报销单已审批通过。"}}
```

连真实服务器时（✅ 真实服务器）打印 40013 后结束。调试时把第一遍那一行留着，出了问题先看发出去的到底是什么。
