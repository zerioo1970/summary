# 第 7 章 判断有没有发成功

> 返回 [目录](../README.md)

## 这一章解决什么问题

你给张三、孙七发了一条通知，程序没抛异常，HTTP 状态码是 200，errcode 也是 0。第二天孙七说没收到。原因是孙七不在「通知助手」的可见范围内：企业微信照常把消息发给了张三，只在返回结果的 `invaliduser` 里写了一句 `sunqi`，没有报错。

判断一条应用消息有没有发成功，要看三层：HTTP 状态码、errcode、四个 invalid 字段。这一章把这三层讲清楚，最后得到全书每个程序都要用的完整骨架。

## 开始之前

- 前面几章你已经会了：
  - 第 3 章：可见范围决定谁能收到消息，孙七不在「通知助手」的可见范围内（[第 3 章](ch03-visibility.md)）；
  - 第 5 章：取 access_token，`JsonNode` 字段不存在时得到 null，插值后是空字符串（[第 5 章](ch05-access-token.md)）；
  - 第 6 章：`PostAsJsonAsync` + 匿名对象 + json 设置发消息，`ToJsonString(json)` 打印返回（[第 6 章](ch06-post-json.md)）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。新建控制台项目 `D:\wecom-msg\Ch07Demo`，步骤同第 5 章 5.2 节。
- 本章预计用时：60 分钟。

本章的新概念有三个：**errcode 和 errmsg**、**invaliduser / invalidparty / invalidtag / unlicenseduser**、**msgid**。

---

## 7.1 HTTP 200 不等于成功

**白话定义**：企业微信每个接口返回的 JSON 里都有 `errcode` 和 `errmsg`。`errcode` 是错误码（error code），一个数字，**0 表示请求被接受，不是 0 表示出错**；`errmsg` 是给人看的英文说明。

**HTTP 状态码**（HTTP status code）是 HTTP 协议自己的结果码：200 表示请求正常处理了，404 表示地址不存在。你做 WebForm 时设置过 `Response.StatusCode`，就是它。

企业微信的用法和普通网站不一样：只要请求到了一个存在的接口，**不管业务上成没成功，HTTP 状态码基本都是 200**。业务结果放在 JSON 里。发应用消息还多一层：errcode 是 0，也可能有人没收到。

![HTTP 200 只说明请求到了接口，errcode 和 invalid 字段才说明发没发成](images/ch07-01-两层结果.png)

| 层 | 管什么 | 常见的值 | C# 里怎样看 |
|---|---|---|---|
| 第 1 层：HTTP 状态码 | 请求有没有送到一个存在的接口 | 200；地址写错时 404 | `resp.StatusCode` |
| 第 2 层：errcode | 这次请求有没有被接受 | 0；40013、41001、81013 等 | `(int)result["errcode"]!` |
| 第 3 层：invalid 字段 | 接受了，是不是每个接收人都能收到 | 空字符串；`sunqi\|nobody` | `$"{result["invaliduser"]}"` |

官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 开头写明：程序应该根据 errcode 判断出错的情况，不要依赖 errmsg 匹配，因为 errmsg 可能调整（内容已转述）。

### 第 1 步：亲眼看看「200 也会出错」

下面的实验程序做三次调用，每次都打印 HTTP 状态码和正文。它故意**不判断** errcode，正式程序不要这样写。

```csharp
// Ch07Demo\Program.cs（第 1 步：实验，同时看 HTTP 状态码和 errcode 两层结果）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 token。这次用 GetAsync，拿到的是整个 HTTP 回答，能看到状态码
var tokenResp = await http.GetAsync($"gettoken?corpid={corpId}&corpsecret={secret}");
string tokenText = await tokenResp.Content.ReadAsStringAsync();
Console.WriteLine($"① gettoken       HTTP {(int)tokenResp.StatusCode}  {tokenText}");

// 这个实验故意不判断 errcode，看看出错时会怎样。正式程序不要这样写
string? token = (string?)JsonNode.Parse(tokenText)!["access_token"];

// ② 只发给孙七：他不在「通知助手」的可见范围内（第 3 章）
var resp2 = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "sunqi",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "明天上午 9 点消防演练。" },
}, json);
Console.WriteLine($"② message/send   HTTP {(int)resp2.StatusCode}  {await resp2.Content.ReadAsStringAsync()}");

// ③ 接口名拼错：send 多了一个 d
var resp3 = await http.PostAsJsonAsync($"message/sendd?access_token={token}", new { touser = "zhangsan" }, json);
string text3 = await resp3.Content.ReadAsStringAsync();
Console.WriteLine($"③ message/sendd  HTTP {(int)resp3.StatusCode}  正文有 {text3.Length} 个字符：{text3}");
```

连**真实服务器**的结果（✅ 真实服务器，企业 ID 是假的）：

```
① gettoken       HTTP 200  {"errcode":40013,"errmsg":"invalid corpid, hint: [1797465281414942103457477], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
② message/send   HTTP 200  {"errcode":41001,"errmsg":"access_token missing, hint: [1797465282494181817910819], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
③ message/sendd  HTTP 404  正文有 0 个字符：
```

连**模拟接口**的结果（模拟接口实测，企业 ID、Secret 都算对）：

```
① gettoken       HTTP 200  {"errcode": 0, "errmsg": "ok", "access_token": "MOCK_ACCESS_TOKEN_0001_0123456789abcdef", "expires_in": 7200}
② message/send   HTTP 200  {"errcode": 81013, "errmsg": "user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
③ message/sendd  HTTP 200  正文有 166 个字符：{"errcode": 404, "errmsg": "mock: unknown api POST message/sendd, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=404"}
```

### 拆解

| 现象 | 说明 |
|---|---|
| 真实服务器 ① 是 200 + 40013 | 企业 ID 不对，HTTP 照样 200 |
| 真实服务器 ② 是 200 + 41001 | ① 失败了，token 是 null，拼出来的地址是 `access_token=`，服务器认为没带 token。**真正的原因在上一步**，这一步的报错会把你带偏 |
| 模拟接口 ② 是 200 + 81013 | 唯一的接收人孙七不在可见范围内，一个有效接收人都没有。官方文档写明这时返回 81013。⚠ 真实服务器的 81013 要真实企业才能触发，未实测，errmsg 的文字以你看到的为准 |
| 真实服务器 ③ 是 404 + 空正文 | 接口名拼错，token 又是空的，请求没到任何接口，所以没有 JSON，也没有 errcode |
| 模拟接口 ③ 是 200 + errcode 404 | 模拟接口的简化写法，和真实服务器**不一样**。地址拼错的情况以真实服务器为准 |

还有一种情况：接口名拼错、但地址里带了一个假 token（`message/sendd?access_token=FAKE`），真实服务器返回 200 + 40014，不返回 404（✅ 真实服务器，2026-12-16 实测）。它先检查 token，token 不对就不往下看了。

另外，模拟接口返回的 JSON 冒号后面有空格（`"errcode": 0`），真实服务器没有。JSON 里的空格不影响解析，按字段名取值的结果相同。

判断一次调用的顺序：

```mermaid
graph TB
    A["发出请求"] --> B{"HTTP 状态码<br/>是 2xx 吗"}
    B -- 不是 --> C["请求没到接口<br/>先查地址拼写"]
    B -- 是 --> D{"errcode 是 0 吗"}
    D -- 不是 --> E["打印整个返回<br/>结束程序"]
    D -- 是 --> F{"四个 invalid 字段<br/>都是空的吗"}
    F -- 不是 --> G["发出去了<br/>打印没收到的人"]
    F -- 是 --> H["全部接收人<br/>都能收到"]
```

第一个判断由 .NET 替你做：`GetFromJsonAsync` 遇到非 2xx 直接抛 `HttpRequestException`；`PostAsJsonAsync` 不抛，但接着 `ReadFromJsonAsync` 读空正文时会抛 `JsonException`（7.6 节）。你自己要写的是后两个判断。

**什么时候不该只看 errcode**：

| 情况 | 应该看什么 |
|---|---|
| 程序抛了 `HttpRequestException` 或 `JsonException` | 请求没到接口，先打印 `resp.StatusCode`，检查地址 |
| errcode 是 0 | 还要看四个 invalid 字段（7.3 节） |
| 想按错误原因分别处理 | 按 errcode 的**数字**判断，不要按 errmsg 的文字判断 |
| 网络断了、超时 | 连回答都没收到，程序抛异常。第 31 章处理 |

## 7.2 errcode 和 errmsg

| errcode | 意思 | 程序怎么做 |
|---|---|---|
| 0 | 请求被接受了。发消息时表示「至少有一个有效接收人，消息已经交给企业微信投递」 | 接着看 invalid 字段 |
| 不是 0 | 出错了，这次请求什么都没做 | 打印整个返回，结束程序 |

errcode 是 0 不等于「每个人都收到了」，也不等于「对方已读」：同一个成员每分钟超过 30 条的消息会被丢弃，接口不报错（第 29 章）。

### 拆解 errmsg

真实服务器出错时，errmsg 后面还跟着几段辅助信息（✅ 真实服务器，取自 7.1 节的实测）：

```
invalid corpid, hint: [1797465281414942103457477], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013
```

| 段 | 例子 | 你怎么用 |
|---|---|---|
| 错误说明 | `invalid corpid` | 帮你理解原因 |
| hint | `hint: [1797465281414942103457477]` | 这次请求的编号，实测每次都不一样。在开发者社区提问时附上 |
| from ip | `from ip: 54.80.151.121` | 企业微信看到的你的公网 IP。报 60020 时把它加进可信 IP（第 4 章） |
| more info | `more info at https://open.work.weixin.qq.com/devtool/query?e=40013` | 官方错误码查询页，`e=` 后面就是错误码 |

模拟接口的 hint 是 `[mock]`、IP 是 `127.0.0.1`，格式照真实服务器写，内容是假的。

官方全局错误码页还提到一种 errmsg：请求的 JSON 类型不对（比如该传数字的地方传了字符串）时，企业微信可能只解析出一部分参数，errmsg 里会带 `Warning: wrong json format.`（内容已转述）。第 6 章改坏 3 把 `agentid` 写成字符串，真实服务器会不会这样提示 ⚠ 未实测；看到这句提示，先检查请求体里的数字是不是写成了带引号的字符串。

### 没见过的错误码去哪里查

| 办法 | 怎么做 |
|---|---|
| 官方全局错误码页 | 打开 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，按 `Ctrl+F` 搜错误码数字。常见的错误码后面有「查看帮助」，点开是排查清单（✅ 页面公开，不用登录） |
| errmsg 里的 more info 链接 | 复制到浏览器打开。⚠ 需要企业微信扫码登录开发者中心，登录后显示的内容未实机验证 |
| 本书附录 B | 本书遇到的错误码、含义和处理办法 |

## 7.3 errcode 是 0 也可能有人没收到

官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236) 的返回示例（内容已转述）：

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "invaliduser": "userid1|userid2",
  "invalidparty": "partyid1|partyid2",
  "invalidtag": "tagid1|tagid2",
  "unlicenseduser": "userid3|userid4",
  "msgid": "xxxx",
  "response_code": "xyzxyz"
}
```

文档说：部分接收人无权限或不存在时，**发送仍然执行**，返回无效的那部分，常见原因是接收人不在应用的可见范围内；**全部**接收人无效时返回失败，errcode 是 81013。

| 字段 | 内容 | 什么人会出现在这里 |
|---|---|---|
| errcode | 0 表示请求被接受 | |
| errmsg | 成功时是 `ok` | |
| invaliduser | 没收到的成员账号，`\|` 分隔 | 不在可见范围内、账号不存在。官方说返回包里的账号统一转成小写 |
| invalidparty | 无效的部门 ID，`\|` 分隔 | 部门不存在，或不在可见范围内 |
| invalidtag | 无效的标签 ID，`\|` 分隔 | 标签不存在，或没有权限 |
| unlicenseduser | 没收到的成员账号，`\|` 分隔 | 在可见范围内，但没有基础接口许可（包括许可已过期）。第 13 章讲 |
| msgid | 这条消息的 ID | 撤回消息时要用（第 28 章），发送成功就存起来 |
| response_code | 更新模板卡片用的编码 | 只有按钮交互型等几种模板卡片才返回，需要回调地址，见附录 D。本书其他章节用不到 |

### 第 2 步：故意混进几个错的接收人

把对的和错的接收人混在一起发一次，逐个看返回字段。`toparty`（部门）、`totag`（标签）第 10、11 章细讲，这里只看它们的结果：

```csharp
// Ch07Demo\Program.cs（第 2 步：errcode 是 0 也可能有人没收到，逐个看返回字段）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 故意把对的和错的接收人混在一起发（toparty、totag 第 10、11 章细讲）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan|sunqi|nobody",   // 张三；孙七不在可见范围；nobody 这个账号不存在
    toparty = "3|99",                   // 3 华东区；99 这个部门不存在
    totag = "1|9",                      // 1 值班人员；9 这个标签不存在
    msgtype = "text",
    agentid = agentId,
    text = new { content = "明天上午 9 点消防演练。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// 先看整个返回，再逐个字段看
Console.WriteLine(result!.ToJsonString(json));
Console.WriteLine($"errcode        ：{result["errcode"]}");
Console.WriteLine($"invaliduser    ：{result["invaliduser"]}");
Console.WriteLine($"invalidparty   ：{result["invalidparty"]}");
Console.WriteLine($"invalidtag     ：{result["invalidtag"]}");
Console.WriteLine($"unlicenseduser ：{result["unlicenseduser"]}");
Console.WriteLine($"msgid          ：{result["msgid"]}");

// ③ 字段不存在时怎么判断：拿一段没有 invaliduser 字段的 JSON 试
var noField = JsonNode.Parse("""{"errcode":0,"errmsg":"ok","msgid":"abc"}""")!;
Console.WriteLine($"没有这个字段时：节点是 null 吗 {noField["invaliduser"] is null}，插值后和 \"\" 相等吗 {$"{noField["invaliduser"]}" == ""}");
Console.WriteLine($"字段是空字符串时：插值后和 \"\" 相等吗 {$"{JsonNode.Parse("""{"invaliduser":""}""")!["invaliduser"]}" == ""}");
```

### 运行结果

模拟接口实测，启动模拟接口时设 `MOCK_UNLICENSED=zhaoliu`，表示赵六在可见范围内但没有基础接口许可：

```
{"errcode":0,"errmsg":"ok","invaliduser":"sunqi|nobody","invalidparty":"99","invalidtag":"9","unlicenseduser":"zhaoliu","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
errcode        ：0
invaliduser    ：sunqi|nobody
invalidparty   ：99
invalidtag     ：9
unlicenseduser ：zhaoliu
msgid          ：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
没有这个字段时：节点是 null 吗 True，插值后和 "" 相等吗 True
字段是空字符串时：插值后和 "" 相等吗 True
```

模拟接口的投递日志（`SHOWMOCK=1` 实测），收到消息的是这三个人：

```
[收到] zhangsan 张三  text  明天上午 9 点消防演练。
[收到] wangwu 王五  text  明天上午 9 点消防演练。
[收到] lisi 李四  text  明天上午 9 点消防演练。
```

这是模拟接口的日志。真实企业里谁收到了，要在每个人的手机上看（⚠ 未实机验证）。连真实服务器时（✅ 真实服务器）停在取 token，打印 40013。

![一次发送，逐个看返回字段：谁收到了，谁没收到，为什么](images/ch07-02-返回字段逐个看.png)

### 拆解

| 请求里写的 | 结果 | 为什么 |
|---|---|---|
| `zhangsan` | 收到 | 张三在销售部，在可见范围内 |
| `sunqi` | invaliduser | 孙七在根部门，不在「通知助手」的可见范围内（第 3 章） |
| `nobody` | invaliduser | 通讯录里没有这个账号。和「不在可见范围」出现在同一个字段，返回结果分不出是哪一种（第 13 章） |
| 部门 `3` | 王五收到，赵六进 unlicenseduser | 华东区在可见范围内；赵六没有接口许可 |
| 部门 `99` | invalidparty | 部门不存在 |
| 标签 `1` | 李四收到 | 值班人员是李四、赵六；赵六同上，已经记在 unlicenseduser 里 |
| 标签 `9` | invalidtag | 标签不存在 |

记住两点：

| 要点 | 说明 |
|---|---|
| errcode 是 0，四个 invalid 字段却都不是空的 | 只看 errcode 会以为全部发成功了 |
| 返回里只有「没收到的」，没有「收到的」名单 | 收到的人 = 你写的接收人 − invalid 字段里的人（练习 2）。部门和标签展开成了哪些人，返回里看不到 |

⚠ 这一段的规则有两处是模拟接口自己定的：华东区的成员通过部门 3 选中时谁进 unlicenseduser、同一个人被几种方式选中只收一条，官方文档没写，真实服务器未实测。

### 字段不存在和空字符串一样处理

输出的最后两行是第 2 步程序里的本地实验：

| 情况 | `result["invaliduser"]` | `$"{result["invaliduser"]}"` |
|---|---|---|
| 字段是 `"sunqi\|nobody"` | 节点 | `sunqi\|nobody` |
| 字段是空字符串 `""` | 节点 | `""` |
| 返回里根本没有这个字段 | `null` | `""`（null 插值得到空字符串，不抛异常） |

模拟接口成功时总是带着四个 invalid 字段，值是空字符串。真实服务器在没有无效接收人时，这几个字段是空字符串还是干脆不出现，⚠ 未实测（要真实企业才能看到成功的返回）。所以本书一律用 `$"{result[key]}" != ""` 判断：两种情况都按「没有」处理，不会出错。

不要写成 `result["invaliduser"]!.ToString() != ""`：字段不存在时 `result["invaliduser"]` 是 null，`!` 不做任何检查，调用 `ToString()` 抛 `NullReferenceException`。

## 7.4 判断成功的完整写法

把三层判断合起来，就是本书的骨架。第 8 章起，每个程序都用这几行开头，只改 ② 里的请求体。`Program.cs` 整个替换成：

```csharp
// Ch07Demo\Program.cs（第 3 步：判断成功的完整写法，第 8 章起每个程序都用这个骨架开头）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 发消息
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "你的报销单已审批通过。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

注释里的「第 5 章讲过」「第 7 章讲过」是给后面章节准备的：第 8 章起复制这个骨架时，注释原样保留，提醒你这几行在哪一章讲过。

### 运行结果

发给张三（模拟接口实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

把 `touser` 改成 `"zhangsan|sunqi|nobody"`（模拟接口实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invaliduser：sunqi|nobody
```

模拟接口日志里只有 `[收到] zhangsan 张三  text  你的报销单已审批通过。` 一行。

把 `touser` 改成 `"sunqi"`，只发给孙七（模拟接口实测）：

```
发送失败：{"errcode":81013,"errmsg":"user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
```

把 `touser` 改成 `"zhangsan|zhaoliu"`，启动模拟接口时设 `MOCK_UNLICENSED=zhaoliu`（模拟接口实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  unlicenseduser：zhaoliu
```

模拟接口设 `MOCK_BLOCK_IP=1`，演示电脑的公网 IP 不在企业可信IP里（模拟接口实测，第 4 章）：

```
发送失败：{"errcode":60020,"errmsg":"not allow to access from your ip, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60020"}
```

不改代码连真实服务器（✅ 真实服务器）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797465303398982028904238], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

**看到什么算对**：任何一步出错，屏幕上只有一行，就是出错那一步的完整返回；发出去了，第一行是「已发送」和 msgid，有人没收到时下面多几行缩进的名单。⚠ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `if ((int)tokenJson!["errcode"]! != 0) { …; return; }` | 取 token 失败就停下，打印的是**第一个**出错的地方，不会再报误导人的 41001 |
| `if ((int)result!["errcode"]! != 0) { …; return; }` | 发送请求没被接受（81013、40014、60020 等），打印整个返回，结束程序 |
| `Console.WriteLine($"已发送，msgid：{result["msgid"]}")` | 走到这里 errcode 一定是 0，消息至少发给了一个人。msgid 打印出来，第 28 章会把它存进数据库 |
| `foreach (var key in new[] { "invaliduser", … })` | 四个字段写法完全一样，放进数组循环，少写三个 `if` |
| `if ($"{result[key]}" != "")` | 字段不存在、空字符串都算「没有」；有内容才打印 |
| `$"发送失败：{result.ToJsonString(json)}"` | 用 `ToJsonString(json)`，errmsg 里如果有中文也能看懂（第 6 章） |
| `return;` | 顶级语句里的 `return` 就是结束程序。出错了还往下走，后面只会得到更难懂的错误 |

每一次调用都要判断，没有例外。一个程序调两个接口（第 28 章先发后撤回），就写两次判断。

为什么 invalid 字段不为空时不 `return`：消息已经发给了其他人，这时结束程序也撤不回来。正确的做法是把名单打印或记录下来，事后检查可见范围和账号（第 13 章）。**不要自动重发**：重发一次，已经收到的人会再收到一条，而无效的人还是收不到。

## 7.5 改坏一处试试

下面几处都改在第 3 步的骨架上。

### 改坏 1：只判断 HTTP 状态码

很多 Web API 出错时返回 4xx、5xx，所以有人习惯写 `EnsureSuccessStatusCode()`（状态码不是 2xx 就抛异常）。把 errcode 那一行换成它，`touser` 改成只有孙七：

```csharp
    touser = "sunqi",
```

```csharp
resp.EnsureSuccessStatusCode();   // 只看 HTTP 状态码，不是 2xx 才抛异常
```

运行结果（模拟接口实测）：

```
Program.cs(32,32): warning CS8602: Dereference of a possibly null reference.
已发送，msgid：
```

程序说「已发送」，msgid 却是空的。实际是 81013，一个人都没收到：HTTP 状态码是 200，`EnsureSuccessStatusCode()` 不抛异常；返回里没有 msgid 字段，插值得到空字符串。编译器的 CS8602 警告也在提醒：删掉的那一行里有 `result!`，现在没人保证 `result` 不是 null 了。

这是最危险的一种错：没有异常，没有报错。如果后面把这个空 msgid 存进发送记录表（第 30 章），这条通知会被当成「已发送」，再也不会重发。

### 改坏 2：把 (int) 写成 (string) 取 errcode

```csharp
if ((string)result!["errcode"]! != "0") { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
```

运行结果（模拟接口实测，只列异常的前两行）：

```
Unhandled exception. System.InvalidOperationException: An element of type 'Number' cannot be converted to a 'System.String'.
   at System.Text.Json.ThrowHelper.ThrowInvalidOperationException_NodeUnableToConvertElement(JsonValueKind valueKind, Type destinationType)
```

errcode 在 JSON 里是不带引号的数字（`"errcode":0`），`(string)` 转不过去，抛 `InvalidOperationException`。异常信息里的 `'Number' cannot be converted to a 'System.String'` 说得很清楚：JSON 里是数字，你要的是字符串。第 5 章 5.4 节的规则：不带引号的用 `(int)`，带引号的用 `(string)`。

反过来，invaliduser、msgid 在 JSON 里带引号，用 `(int)` 取同样会抛这个异常。本书对它们一律用插值 `$"{…}"`，不做类型转换。

### 改坏 3：只看 errcode，不看 invalid 字段

删掉最后两行 `foreach`，`touser` 改成 `"zhangsan|sunqi"`：

```csharp
    touser = "zhangsan|sunqi",
```

运行结果（模拟接口实测，`SHOWMOCK=1`）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志只有 `[收到] zhangsan 张三  text  你的报销单已审批通过。`。屏幕上一切正常，孙七没收到这件事谁也不知道。这正是本章开头孙七说「没收到」的情况。

## 7.6 出错了怎么办

| 现象或 errcode | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 81013（官方：UserID、部门ID、标签ID 全部非法或无权限） | 所有接收人都不在可见范围、不存在或没有许可 | 检查可见范围（第 3 章）和账号拼写（第 13 章） | 模拟接口；⚠ 真实服务器未实测 |
| errcode 0，invaliduser 有人 | 这些人不在可见范围内，或账号不存在 | 同上。不要自动重发 | 模拟接口；⚠ 真实服务器未实测 |
| errcode 0，unlicenseduser 有人 | 在可见范围内，但没有基础接口许可 | 第 13 章 | 模拟接口；⚠ 真实服务器未实测 |
| errcode 0，invalidparty / invalidtag 有值 | 部门、标签不存在或不在可见范围内 | 第 10、11 章 | 模拟接口；⚠ 真实服务器未实测 |
| 40013 / 41004 / 40001 | 取 token 那一步的错（第 5 章） | 检查企业 ID、Secret | ✅ 真实服务器（40013、41004）；40001 模拟接口（第 5 章），⚠ 真实服务器未实测 |
| 41001，地址里明明写了 `access_token=` | 取 token 失败了没发现 | 取 token 后也要检查 errcode | ✅ 真实服务器 |
| 40014 | token 不对或已失效 | 确认用的是这次 `gettoken` 拿到的 token | ✅ 真实服务器 |
| 60020（官方：不安全的访问 IP） | 公网 IP 不在企业可信IP里 | 把 errmsg 里 `from ip:` 后面的地址加进可信 IP（第 4 章） | 模拟接口；⚠ 真实服务器未实测 |
| -1（官方：系统繁忙） | 服务器暂时不可用 | 官方建议稍后重试，重试不超过 3 次（第 31 章） | ⚠ 未实测 |
| 「已发送」但 msgid 是空的 | 没检查 errcode（改坏 1） | 每次调用后都检查 errcode | 模拟接口；⚠ 真实服务器未实测 |
| `InvalidOperationException: An element of type 'Number' cannot be converted to a 'System.String'` | 用 `(string)` 取了数字字段 | errcode 用 `(int)` | 模拟接口；⚠ 真实服务器未实测 |
| `JsonException: The input does not contain any JSON tokens` | POST 的地址拼错，服务器回 404 空正文，`ReadFromJsonAsync` 读不到 JSON | 在 `ReadFromJsonAsync` 前加 `Console.WriteLine(resp.StatusCode);` 看一眼，对照文档检查地址 | 404 空正文 ✅ 真实服务器（7.1 节 ③）；这个异常本章没有单独运行 |

错误码含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

发应用消息很像公司前台代发快递：

| 企业微信 | 前台代发快递 |
|---|---|
| HTTP 200 | 前台接过了你的快递单（单子送到了前台） |
| errcode 0 | 前台说「好，这批我发了」 |
| errcode 81013 | 前台说「单子上一个能送的人都没有，这批不发」 |
| invaliduser | 前台的回执上写着：「孙七不在本楼，没送；nobody 查无此人，没送」 |
| msgid | 这批快递的单号，要追回时报这个号（第 28 章撤回） |

只看「前台接过单子」就走人，回执上那行「孙七没送」就没人看了。

用 ADO.NET 对照：`ExecuteNonQuery()` 没抛异常相当于 errcode 0；它返回的「受影响行数」比你预期的少，相当于 invaliduser 里有人。只判断有没有异常、不看行数，就会漏掉一部分没更新的数据。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序说成功，有人说没收到 | 只看了 errcode，没看 invaliduser（改坏 3） | 用骨架里的 `foreach` 打印四个 invalid 字段 |
| 程序说成功，谁都没收到，msgid 是空的 | 只看了 HTTP 状态码（改坏 1） | 每次调用后检查 errcode |
| 报错原因和实际问题对不上（报 41001，其实是 40013） | 取 token 失败没发现，带着 null 往下走 | 每一步都检查，第一个错就停 |
| 判断 invaliduser 时偶尔抛 `NullReferenceException` | 写成了 `result["invaliduser"]!.ToString()`，字段不存在时是 null | 用插值 `$"{result[key]}"`，字段不存在和空字符串一样处理 |
| 发现有人没收到，写了循环自动重发 | 重发会让已经收到的人再收一条，无效的人还是收不到 | 记录名单，人工检查可见范围和账号（第 13 章） |
| 用 `errmsg.Contains("invalid")` 判断出错 | 官方说 errmsg 可能调整 | 按 errcode 的数字判断 |

## 🎯 动手练习

### 练习 1：看返回 JSON，说出谁没收到

三条请求和返回（都来自模拟接口，可见范围是销售部，`MOCK_UNLICENSED=zhaoliu`）。说出每一条：请求有没有被接受、谁没收到、为什么。

```
① touser = "zhangsan|lisi"
   {"errcode":0,"errmsg":"ok","invaliduser":"","invalidparty":"","invalidtag":"","unlicenseduser":"","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
② touser = "lisi|sunqi|zhaoliu"
   {"errcode":0,"errmsg":"ok","invaliduser":"sunqi","invalidparty":"","invalidtag":"","unlicenseduser":"zhaoliu","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
③ touser = "sunqi|nobody"
   {"errcode":81013,"errmsg":"user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
```

**验收标准**：每条都说出 errcode 的意思、没收到的人和原因；说出 ③ 为什么没有 msgid。

### 练习 2：输出「成功 N 人，失败名单」

名单是 `zhangsan`、`lisi`、`zhaoliu`、`sunqi`、`nobody` 五个人，用一个数组存。发一条通知给他们，然后输出：成功几人、是谁；失败几人、每人一行，写明是 invaliduser 还是 unlicenseduser。

**验收标准**：

- 用模拟接口（`MOCK_UNLICENSED=zhaoliu`）运行，输出「成功 2 人：zhangsan、lisi」，失败 3 人：sunqi、nobody（invaliduser）、zhaoliu（unlicenseduser）；
- `touser` 由数组拼出来，不手写 `"zhangsan|lisi|…"`；
- 字段不存在时程序不报错（和空字符串一样处理）；
- errcode 不是 0 时输出「发送失败」和整个返回。

提示：`string.Join("|", 数组)` 拼名单；`"a|b".Split('|', StringSplitOptions.RemoveEmptyEntries)` 拆名单，空字符串拆出来是空数组。

卡住了看文末参考答案。

## 📌 一句话总结

先看 errcode 是不是 0，再看四个 invalid 字段，空的才算人人都能收到。

## 下一章

判断结果的骨架已经完整。[第 8 章](ch08-send-to-one.md)正式讲 `message/send`：`touser`、`msgtype`、`agentid`、`text` 每个字段是什么、哪些必填，以及返回的 msgid 有什么用。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1 参考答案

| 返回 | 请求被接受了吗 | 没收到的人 | 原因 |
|---|---|---|---|
| ① | 接受了，errcode 0 | 没有，四个 invalid 字段都是空的 | 张三、李四都在销售部，在可见范围内 |
| ② | 接受了，errcode 0 | 孙七、赵六 | 孙七不在可见范围内（invaliduser）；赵六在可见范围内但没有基础接口许可（unlicenseduser）。只有李四收到 |
| ③ | 没接受，errcode 81013 | 孙七、nobody，也就是全部 | 孙七不在可见范围内，nobody 账号不存在，一个有效接收人都没有 |

③ 没有 msgid：errcode 不是 0 表示这次请求什么都没做，没有产生消息，也就没有消息 ID。出错时返回里只有 errcode 和 errmsg，程序打印整个返回后结束。

②的 errcode 是 0，只看 errcode 会以为三个人都收到了，这正是本章要防的情况。

### 练习 2 参考答案

思路：返回里只有「没收到的」名单，「收到的」要自己算：原名单去掉 invaliduser 和 unlicenseduser 里的人。返回包里的账号统一是小写，比较时把原名单也转成小写。用 `$"{…}"` 取字段，字段不存在时得到空字符串，`Split` 加 `RemoveEmptyEntries` 得到空数组，不用另写判断。

```csharp
// Ch07Demo\Program.cs（练习 2：发给一组人，输出「成功 N 人」和失败名单）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// 要通知的人。实际项目里这份名单来自数据库（第 14 章）
string[] users = ["zhangsan", "lisi", "zhaoliu", "sunqi", "nobody"];

// ② 发消息：多个人用 | 连起来（第 9 章细讲）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", users),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "本月考勤表已出，请在 25 日前确认。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ errcode 不是 0：一个人都没发出去（比如全部无效时的 81013）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }

// 返回包里的账号统一是小写，比较前把名单也转成小写。字段不存在和空字符串一样处理
string[] invalid = $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries);
string[] unlicensed = $"{result["unlicenseduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries);
var ok = users.Where(u => !invalid.Contains(u.ToLower()) && !unlicensed.Contains(u.ToLower())).ToList();

Console.WriteLine($"msgid：{result["msgid"]}");
Console.WriteLine($"成功 {ok.Count} 人：{string.Join("、", ok)}");
Console.WriteLine($"失败 {invalid.Length + unlicensed.Length} 人：");
foreach (var u in invalid) Console.WriteLine($"  {u}（invaliduser：不在可见范围内，或账号不存在）");
foreach (var u in unlicensed) Console.WriteLine($"  {u}（unlicenseduser：没有基础接口许可）");
```

模拟接口实测（`MOCK_UNLICENSED=zhaoliu`）：

```
msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
成功 2 人：zhangsan、lisi
失败 3 人：
  sunqi（invaliduser：不在可见范围内，或账号不存在）
  nobody（invaliduser：不在可见范围内，或账号不存在）
  zhaoliu（unlicenseduser：没有基础接口许可）
```

模拟接口日志里收到消息的是张三和李四（`SHOWMOCK=1` 实测）。连真实服务器时（✅ 真实服务器）打印 40013 后结束。

这里的「成功」是「接口没把他列为无效」。他的手机有没有真的收到，还受发送频率限制影响（第 29 章），接口不会告诉你。`string[] users = [ … ]` 是 C# 12 的集合表达式，和 `new[] { … }` 一样。
