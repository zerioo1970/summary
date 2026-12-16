# 第 6 章 判断接口有没有出错

## 这一章解决什么问题

你调了一次建群接口，程序没抛异常，HTTP 状态码也是 200，可群并没有建出来。原因是企业微信把「成员太少」「token 无效」「可见范围不对」这些错误放在返回的 JSON 里，HTTP 这一层照样告诉你「200 成功」。

前几章的代码里一直有 `if ((int)x["errcode"]! != 0)` 这一行。这一章把它讲透：一次调用怎样才算成功，errmsg 里每一段是什么，群聊接口常见的错误码有哪些，没见过的错误码去哪里查。

## 开始之前

- 前面几章你已经会了：
  - 第 4 章：用 `GetFromJsonAsync` 调 `gettoken`，用 `JsonNode` 按字段名取值；
  - 第 5 章：用 `PostAsJsonAsync` 发 POST 请求，用 `ReadFromJsonAsync` 读返回（[第 5 章](ch05-post-json.md)）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。新建控制台项目 `Ch06Demo`，步骤同第 4 章 4.2 节。
- 本章预计用时：50 分钟。

本章的新概念有三个：**errcode 和 errmsg**、**HTTP 状态码和业务错误的区别**、**错误码查询**。

---

## 6.1 两层结果

**白话定义**：企业微信每个接口返回的 JSON 里都有 `errcode` 和 `errmsg`。`errcode` 是错误码（error code），一个数字，**0 表示成功，不是 0 表示出错**；`errmsg` 是给人看的英文说明。

**HTTP 状态码**（HTTP status code）是 HTTP 协议自己的结果码：200 表示请求正常处理了，404 表示地址不存在。你做 WebForm 时设置过 `Response.StatusCode`，就是它。

企业微信的用法和普通网站不一样：只要请求到了接口，**不管业务上成没成功，HTTP 状态码基本都是 200**。业务结果放在里层的 errcode 里。

![一次回答有两层：HTTP 200 只代表送到了，errcode 才代表办成了](images/ch06-01-两层结果.png)

| 层 | 管什么 | 常见的值 | C# 里怎样看 |
|---|---|---|---|
| 外层：HTTP 状态码 | 请求有没有送到一个存在的接口 | 200；地址写错时 404 | `resp.StatusCode` |
| 里层：errcode | 接口有没有把事办成 | 0 成功；40013、86006 等失败 | `(int)result["errcode"]!` |

官方 [开发前必读](https://developer.work.weixin.qq.com/document/path/90664) 写明：所有接口调用失败时返回包里都有 errcode 和 errmsg，要根据 errcode 存在且不为 0 判断失败；errmsg 只作参考，以后可能变动，不能作为是否成功的判据（内容已转述）。

### 亲眼看看「200 也会出错」

下面的实验程序做三次调用，每次都打印 HTTP 状态码和正文。它故意**不判断** errcode，正式程序不要这样写。

```csharp
// Ch06Demo\Program.cs（实验：同时看 HTTP 状态码和 errcode 两层结果）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 token。这次用 GetAsync，拿到的是整个 HTTP 回答，能看到状态码
var tokenResp = await http.GetAsync($"gettoken?corpid={corpId}&corpsecret={secret}");
string tokenText = await tokenResp.Content.ReadAsStringAsync();
Console.WriteLine($"① gettoken       HTTP {(int)tokenResp.StatusCode}  {tokenText}");

// 这个实验故意不判断 errcode，看看出错时会怎样。正式程序不要这样写
string? token = (string?)JsonNode.Parse(tokenText)!["access_token"];

// ② 建群，成员只放 1 个人（文档要求至少 2 人）
var resp2 = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "测试群",
    userlist = new[] { "zhangsan" },
}, json);
Console.WriteLine($"② appchat/create HTTP {(int)resp2.StatusCode}  {await resp2.Content.ReadAsStringAsync()}");

// ③ 接口名拼错：create 少了一个 e
var resp3 = await http.PostAsJsonAsync($"appchat/creat?access_token={token}", new { name = "测试群" }, json);
string text3 = await resp3.Content.ReadAsStringAsync();
Console.WriteLine($"③ appchat/creat  HTTP {(int)resp3.StatusCode}  正文有 {text3.Length} 个字符：{text3}");
```

连**真实服务器**的结果（✅ 真实服务器，企业 ID 是假的）：

```
① gettoken       HTTP 200  {"errcode":40013,"errmsg":"invalid corpid, hint: [1797455817194830941600807], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
② appchat/create HTTP 200  {"errcode":41001,"errmsg":"access_token missing, hint: [1797455817196731661397067], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
③ appchat/creat  HTTP 404  正文有 0 个字符：
```

连**模拟接口**的结果（模拟接口实测，企业 ID、Secret 都算对）：

```
① gettoken       HTTP 200  {"errcode": 0, "errmsg": "ok", "access_token": "MOCK_ACCESS_TOKEN_0001_0123456789abcdef", "expires_in": 7200}
② appchat/create HTTP 200  {"errcode": 86006, "errmsg": "invalid chat member count, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86006"}
③ appchat/creat  HTTP 200  正文有 166 个字符：{"errcode": 404, "errmsg": "mock: unknown api POST appchat/creat, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=404"}
```

### 拆解

| 现象 | 说明 |
|---|---|
| 真实服务器 ① 是 200 + 40013 | 企业 ID 不对，HTTP 照样 200 |
| 真实服务器 ② 是 200 + 41001 | ① 失败了，token 是 null，拼出来的地址是 `access_token=`，服务器认为没带 token。**真正的原因在上一步**，这一步的报错会把你带偏 |
| 模拟接口 ② 是 200 + 86006 | 成员只有 1 个人，文档要求至少 2 人。官方全局错误码 86006 是「群成员数过多或过少」。⚠ 真实服务器的这种情况未实测 |
| 真实服务器 ③ 是 404 + 空正文 | 接口名拼错，请求根本没到接口，所以没有 JSON，也没有 errcode |
| 模拟接口 ③ 是 200 + errcode 404 | 模拟接口的简化写法，和真实服务器**不一样**。地址拼错的情况以真实服务器为准 |

还有一种情况第 1 章见过：接口名拼错、但地址里带了一个假 token，真实服务器返回 200 + 40014，不返回 404。它先检查 token，token 不对就不往下看了。

所以判断一次调用的顺序是：

```mermaid
graph TB
    A["发出请求"] --> B{"HTTP 状态码<br/>是 2xx 吗"}
    B -- 不是 --> C["请求没到接口<br/>先查地址拼写"]
    B -- 是 --> D{"errcode 是 0 吗"}
    D -- 不是 --> E["打印整个返回<br/>结束程序"]
    D -- 是 --> F["放心取其他字段"]
```

第一个判断由 .NET 替你做：`GetFromJsonAsync` 遇到非 2xx 直接抛 `HttpRequestException`；`PostAsJsonAsync` 不抛，但接着 `ReadFromJsonAsync` 读空正文时会抛 `JsonException`（6.6 节改坏 2）。你自己要写的只有第二个判断。

**什么时候不该只看 errcode**：

| 情况 | 应该看什么 |
|---|---|
| 程序抛了 `HttpRequestException` 或 `JsonException` | 请求没到接口，先打印 `resp.StatusCode`，检查地址 |
| 网络断了、超时 | 连回答都没收到，程序抛异常。本书第 30 章处理 |
| 想按错误原因分别处理 | 按 errcode 的**数字**判断，不要按 errmsg 的文字判断 |

## 6.2 第 1 步：每次调用后检查 errcode

全书统一用这一行，每次调用之后紧跟着写：

```csharp
if ((int)x!["errcode"]! != 0) { Console.WriteLine(x.ToJsonString()); return; }
```

| 写法 | 为什么这样写 |
|---|---|
| `(int)x!["errcode"]!` | 取 errcode 转成数字。两个 `!` 告诉编译器这里不会是 null（第 4 章 4.4 节） |
| `!= 0` | 只关心是不是 0，具体是哪个错误码交给人看 |
| `Console.WriteLine(x.ToJsonString())` | 打印**整个**返回：errcode、errmsg、hint、from ip 一个不落，排查时信息最全 |
| `return;` | 顶级语句里的 `return` 就是结束程序。出错了还往下走，后面只会得到更难懂的错误（6.1 节真实服务器的 ②） |

把 `Program.cs` 整个替换成：

```csharp
// Ch06Demo\Program.cs（第 1 步：每次调用后检查 errcode，不是 0 就打印并结束）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token。企业 ID、Secret、应用停用等问题停在这里
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 建群。可见范围、可信 IP、成员账号等问题停在这里
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "2026年超声项目群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ③ 走到这里 errcode 一定是 0，chatid 字段一定有
Console.WriteLine($"建群成功，chatid：{result["chatid"]}");
```

### 运行结果

模拟接口实测：

```
建群成功，chatid：wrMockChat000001
```

连真实服务器（✅ 真实服务器，假企业 ID）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797455826494183319562176], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

这次程序在 ① 就停下了，打印的是**第一个**出错的地方 40013，不会再报误导人的 41001。

把成员改成只有 `zhangsan` 一个人（模拟接口实测）：

```
{"errcode":86006,"errmsg":"invalid chat member count, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86006"}
```

**看到什么算对**：任何一步出错，屏幕上只有一行 JSON，就是出错那一步的完整返回；都成功时，只有最后一行「建群成功」。

### 拆解

| 判断 | 拦住的是哪类问题 |
|---|---|
| ① 取 token 之后 | 企业 ID、Secret 不对，应用停用，Secret 错太多次被限制 |
| ② 建群之后 | 可见范围不是根部门、可信 IP 没配、成员账号不对、人数不够 |
| ③ 走到这里 | errcode 一定是 0，`chatid` 字段一定有，可以放心取 |

每一次调用都要判断，没有例外。一个程序调三个接口，就写三次这一行。

## 6.3 拆解 errmsg

真实服务器出错时，errmsg 不只是一句说明，后面还跟着几段辅助信息：

![真实服务器的 errmsg：四段各是什么](images/ch06-02-errmsg拆解.png)

| 段 | 例子 | 你怎么用 |
|---|---|---|
| 错误说明 | `invalid access_token` | 帮你理解原因 |
| hint | `hint: [1797454511016364087045264]` | 这次请求的编号，实测每次都不一样。在开发者社区提问时附上 |
| from ip | `from ip: 3.93.4.231` | 企业微信看到的你的公网 IP。报 60020 时把它加进可信 IP（第 3 章） |
| more info | `more info at https://open.work.weixin.qq.com/devtool/query?e=40014` | 官方错误码查询页，`e=` 后面就是错误码（6.5 节） |

几点实测发现：

| 发现 | 说明 |
|---|---|
| 不是每个报错都有后三段 | 用 43 位长的假 token 调接口，errmsg 只有 `invalid access_token`（第 3 章 3.5 节） |
| 有的报错带响应头 `error-code` | 实测假企业 ID 调 `gettoken` 时，响应头里有 `error-code: 40013`，建群的 40014 没有。程序不用看它，看正文的 errcode |
| 模拟接口的 hint 是 `[mock]`、IP 是 `127.0.0.1` | 格式照真实服务器写，内容是假的 |

不要在程序里用 `errmsg.Contains("invalid")` 判断出错，官方说 errmsg 可能调整。

## 6.4 群聊接口常见的错误码

![群聊接口的错误码：分四类查](images/ch06-03-错误码分几类.png)

错误码的数字不能按开头几位分类：同样是 40 开头，40013 是企业 ID 不对，40008 是消息类型不对。图里按「出错的是哪一步」分成四类，具体含义查下表。

下表取自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。86xxx 一段需要真实企业才会出现，本书都**没有在真实服务器上实测**；模拟接口按这张表返回，正文里遇到时标「⚠ 未实测」。

| errcode | 官方说明 | 常见原因 | 详细讲的章节 |
|---|---|---|---|
| 40013 | 不合法的 CorpID | 企业 ID 不对 | 第 2、4 章（✅ 真实服务器） |
| 40001 | 不合法的 secret 参数 | Secret 不对、被重置、应用停用 | 第 2、4 章 |
| 40014 | 不合法的 access_token | token 不对或已失效 | 第 1、4 章（✅ 真实服务器） |
| 41001 | 缺少 access_token 参数 | 地址里没 token，或 token 是空的 | 本章（✅ 真实服务器） |
| 42001 | access_token 已过期 | 超过有效期 | 第 4 章 |
| 48002 | API 接口无权限调用 | 用了通讯录同步的 Secret；可见范围不是根部门 | 第 2 章 |
| 60020 | 不安全的访问 IP | 公网 IP 不在可信 IP 里 | 第 3 章 |
| 86001 | 参数 chatid 不合法 | chatid 有横线等不允许的字符 | 第 8 章 |
| 86003 | 参数 chatid 不存在 | chatid 写错 | 第 10、11 章 |
| 86004 | 参数 群名不合法 | ⚠ 什么样的群名不合法，文档没写 | 第 15 章 |
| 86005 | 参数 群主不合法 | 新群主不在群里；移出群主时没指定新群主 | 第 16 章 |
| 86006 | 群成员数过多或过少 | 建群少于 2 人，或超过 2000 人 | 第 7、13 章 |
| 86007 | 不合法的群成员 | 账号不存在 | 第 7、13 章 |
| 86008 | 非法操作非自己创建的群 | 操作了别的应用建的群 | 第 11 章 |
| 86201 | 参数 需要 chatid | 没传 chatid | 第 11 章 |
| 86204 | 参数 需要群成员 | 没传 userlist，或字段名、格式不对 | 第 5、7 章 |
| 86205 | 参数 字符串 chatid 过长 | chatid 超过 32 个字符 | 第 8 章 |
| 86207 | 群主不在群成员列表 | owner 不在 userlist 里 | 第 7 章 |
| 86215 | 会话ID已经存在 | 自己指定的 chatid 重复了 | 第 8 章 |
| 86216 | 存在非法会话成员ID | 官方帮助写了两种情况：添加时成员不在通讯录、删除时成员不在会话中；群聊接口在这两种情况下是否返回它 ⚠ 未核实（模拟接口加不存在的人返回 86007，移出不在群里的人返回 0） | 第 13、14 章 |
| 40008 | 不合法的 msgtype 参数 | 消息类型写错 | 第 19 章 |
| 44004 | 文本消息 content 参数为空 | 消息内容是空的 | 第 19 章 |
| 45002 | 消息内容大小超过限制 | 文本超过 2048 字节 | 第 19 章 |
| 40007 | 不合法的 media_id 参数 | media_id 写错或过期 | 第 25 章 |
| 45009 | 接口调用超过限制 | 调用太频繁 | 第 29 章 |
| -1 | 系统繁忙 | 服务器暂时不可用，官方建议稍后重试，不超过 3 次 | 第 30 章 |

模拟接口里演示后台没配好的两种情况（模拟接口实测，第 2 步的程序不改，启动模拟接口时加环境变量）：

```
MOCK_NOT_ROOT=1：{"errcode":48002,"errmsg":"api forbidden, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=48002"}
MOCK_BLOCK_IP=1：{"errcode":60020,"errmsg":"not allow to access from your ip, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60020"}
```

⚠ 真实服务器的 48002、60020 未实测，errmsg 的文字以你看到的为准。

## 6.5 怎样查一个没见过的错误码

| 办法 | 怎么做 | 实测情况 |
|---|---|---|
| 官方全局错误码页 | 打开 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，按 `Ctrl+F` 搜错误码数字。常见的错误码后面有「查看帮助」，点开是详细的排查清单 | ✅ 页面公开，不用登录（本书的错误码说明都取自这里） |
| errmsg 里的 more info 链接 | 复制 `more info at` 后面的地址到浏览器打开 | 实测 curl 打开会 302 跳到 `developer.work.weixin.qq.com/devtool/query?e=40014`，再跳到开发者中心登录页，要用企业微信扫码登录。⚠ 登录后显示的内容未实机验证 |
| 开发者中心的接口调试工具 | 每篇接口文档标题旁有「调试工具」入口，在网页上填参数直接调接口，能排除「是不是我代码写错了」 | ⚠ 未实机验证，需要登录 |
| 开发者社区搜索 | 在开发者社区搜错误码数字，看别人遇到的情况 | 社区内容不是官方说明，本书引用时都注明来源 |

查错误码的顺序建议：先看 errmsg 的错误说明猜个大概 → 到全局错误码页看官方说明和「查看帮助」 → 对照本书的错误码表 → 还解决不了，带上 hint 去社区提问。

## 6.6 改坏一处试试

### 改坏 1：不检查 errcode 直接取 chatid

删掉第 2 步程序里 ② 下面那行检查，同时把成员改成只有 `zhangsan` 一个人（让建群一定失败）。运行（模拟接口实测）：

```
建群成功，chatid：
```

程序说「建群成功」，chatid 却是空的。出错的返回里没有 `chatid` 字段，`result["chatid"]` 是 null，插进字符串变成空。编译时还有一条警告（实测）：

```
Program.cs(29,34): warning CS8602: Dereference of a possibly null reference.
```

这是最危险的一种：没有异常，没有报错。如果后面的代码把这个空 chatid 存进数据库（第 9 章），再拿去发消息（第 19 章），会在几步之后才报一个看不出原因的错。**出错的地方和报错的地方隔得越远，越难查。**

### 改坏 2：不检查 token，接口名又拼错了

删掉 ① 下面那行检查，再把 `appchat/create` 写成 `appchat/creat`。连真实服务器（✅ 真实服务器，只列异常的前两行）：

```
Unhandled exception. System.Text.Json.JsonException: The input does not contain any JSON tokens. Expected the input to start with a valid JSON token, when isFinalBlock is true. Path: $ | LineNumber: 0 | BytePositionInLine: 0.
 ---> System.Text.Json.JsonReaderException: The input does not contain any JSON tokens. Expected the input to start with a valid JSON token, when isFinalBlock is true. LineNumber: 0 | BytePositionInLine: 0.
```

异常说「正文里没有 JSON」，看不出是地址错了。真实服务器对拼错的地址回了 404 和空正文（6.1 节 ③），`PostAsJsonAsync` 不因 404 抛异常，`ReadFromJsonAsync` 读空正文才抛 `JsonException`。

POST 请求遇到 `The input does not contain any JSON tokens`，先在 `ReadFromJsonAsync` 前面加一行 `Console.WriteLine(resp.StatusCode);` 看一眼，多半是 `NotFound`。

### 改坏 3：只删掉取 token 后的检查

只删掉 ① 下面那行检查，其他不动。连真实服务器（✅ 真实服务器）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797455839550094173021424], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

程序报的是「缺少 access_token」，你会去检查地址里 `access_token=` 的拼写，其实拼写没错，真正的原因是企业 ID 不对（40013）。**每一步都检查，打印出来的才是第一个出错的地方。**

## 6.7 出错了怎么办

| 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 打印出一行 errcode 不是 0 的 JSON | 业务错误 | 查 6.4 节的表；没有的查官方全局错误码页 | ✅ 真实服务器（40013、41001） |
| 41001，但地址里明明写了 `access_token=` | 取 token 那一步失败了没发现 | 取 token 后也要检查 errcode | ✅ 真实服务器 |
| 「成功」了，但 chatid 是空的 | 没检查 errcode 就取值 | 每次调用后都检查 | ✅ 模拟接口 |
| `JsonException: The input does not contain any JSON tokens` | POST 的地址拼错，服务器回 404 空正文 | 打印 `resp.StatusCode`，对照文档检查地址 | ✅ 真实服务器 |
| `HttpRequestException: Response status code does not indicate success: 404 (Not Found).` | GET 的地址拼错 | 对照文档检查地址 | ✅ 真实服务器（把 `gettoken` 拼成 `gettokenn` 实测） |
| warning CS8602 | 编译器提醒这里可能是 null | 多半是少了一次 errcode 检查 | ✅ 编译实测 |

---

## 🧱 类比

errcode 很像 SQL Server 存储过程的**返回值**。在 ADO.NET 里执行存储过程，`ExecuteNonQuery()` 没抛异常，只说明命令送到了数据库并执行完了；存储过程里 `RETURN -1` 表示「业务上不行」（比如库存不够），要你自己读返回值判断。

| 企业微信 | ADO.NET + 存储过程 |
|---|---|
| HTTP 状态码 200 | `ExecuteNonQuery()` 正常返回，没有 `SqlException` |
| HTTP 404、`JsonException` | 存储过程名写错，`SqlException: Could not find stored procedure` |
| errcode 不是 0 | 存储过程 `RETURN` 了一个表示失败的值 |
| `if ((int)x["errcode"]! != 0)` | `if ((int)cmd.Parameters["@ReturnValue"].Value != 0)` |
| errmsg | `RAISERROR` 的消息文字：给人看，程序按编号判断 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序说成功，企业微信里什么都没发生 | 只看了 HTTP 200，没看 errcode | 每次调用后检查 errcode |
| 报错原因和实际问题对不上（报 41001，其实是 40013） | 前一步失败没发现，带着 null 往下走 | 每一步都检查，第一个错就停 |
| 用 `errmsg.Contains(…)` 判断错误类型，某天突然不灵了 | 官方说 errmsg 可能调整 | 按 errcode 的数字判断 |
| 用模拟接口测「地址拼错」，结果和真实服务器不一样 | 模拟接口对未知地址回 200 + errcode 404，真实服务器回 HTTP 404 | 地址错误以真实服务器为准 |
| 遇到 -1 系统繁忙，写了个死循环重试 | 官方建议重试不超过 3 次 | 重试有上限，第 30 章 |

## 🎯 动手练习

### 练习 1：把检查 errcode 写成本地函数

第 2 步的程序里，检查 errcode 的那一行写了两遍。把它写成一个本地函数 `Failed(string step, JsonNode? r)`：成功返回 `false`；失败时打印「【哪一步】失败：」加整个返回，返回 `true`。在取 token 和建群两处调用它。

**验收标准**：

- 连真实服务器（假企业 ID）时输出 `【取 token】失败：{"errcode":40013,…}`；
- 连模拟接口、成员只有 1 人时输出 `【建群】失败：{"errcode":86006,…}`；
- 连模拟接口、正常成员时输出「建群成功」和 chatid。

提示：顶级语句的程序里，本地函数写在文件最后。想一想 `return;` 为什么不能写在函数里。

### 练习 2：看 errmsg 说原因

下面三条返回都来自本书前几章，说出每一条的原因和处理办法：

```
① {"errcode":41004,"errmsg":"corpsecret missing, hint: [1797454614398980171396198], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41004"}
② {"errcode":60020,"errmsg":"not allow to access from your ip, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60020"}
③ {"errcode":86006,"errmsg":"invalid chat member count, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86006"}
```

**验收标准**：每条都说出出错的是哪一步（取 token 还是调群聊接口）、原因、处理办法，并且说出 ② 里哪一段信息能直接用来处理。

卡住了看文末参考答案。

## 📌 一句话总结

HTTP 200 只说明送到了，每次调用后都要检查 errcode 是不是 0。

## 下一章

原理和准备都讲完了。[第 7 章](ch07-create-chat.md)正式建群：`appchat/create` 的每个参数、群主怎么定、人数限制，以及建群成功后返回的 chatid。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：函数只负责「判断 + 打印」，结束程序的 `return` 留在调用的地方。函数里的 `return` 只能结束函数本身，结束不了 `Main`。

```csharp
// Ch06Demo\Program.cs（练习 1：把检查 errcode 的几行写成本地函数，用在两次调用上）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if (Failed("取 token", tokenJson)) return;
string token = (string)tokenJson!["access_token"]!;

var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "2026年超声项目群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if (Failed("建群", result)) return;

Console.WriteLine($"建群成功，chatid：{result!["chatid"]}");

// 本地函数：顶级语句的程序里，函数写在文件最后。
// 出错时打印「哪一步」和整个返回，返回 true；成功返回 false。
// return 不能写在函数里：函数里的 return 只结束函数，结束不了程序，所以由调用的地方 return
bool Failed(string step, JsonNode? r)
{
    if ((int)r!["errcode"]! == 0) return false;
    Console.WriteLine($"【{step}】失败：{r.ToJsonString()}");
    return true;
}
```

真实服务器实测（✅ 真实服务器）：

```
【取 token】失败：{"errcode":40013,"errmsg":"invalid corpid, hint: [1797455899025434015700149], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

模拟接口实测，成员只有 zhangsan 时：

```
【建群】失败：{"errcode":86006,"errmsg":"invalid chat member count, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86006"}
```

模拟接口实测，正常成员时：

```
建群成功，chatid：wrMockChat000001
```

本书后面的章节仍然用一行 `if` 的写法，不用这个函数：每章的程序都要能单独复制运行，少一个函数就少一处要对照的地方。你自己的项目里可以用这个函数。

### 练习 2 参考答案

| 返回 | 出错的步骤 | 原因 | 处理办法 |
|---|---|---|---|
| ① 41004 corpsecret missing | 取 token | 没传 Secret：Secret 变量是空的，或参数名不是 `corpsecret` | 检查 `corpsecret=` 的拼写和 Secret 有没有粘贴上（第 2 章改坏 2） |
| ② 60020 not allow to access from your ip | 调群聊接口 | 请求的公网 IP 不在「群通知助手」的企业可信IP里 | 把 errmsg 里 **`from ip:` 后面的地址**加进可信 IP，等 1 分钟再试（第 3 章） |
| ③ 86006 invalid chat member count | 调群聊接口（建群） | 成员人数不对：少于 2 人或超过 2000 人 | 检查 userlist，至少放 2 个人（第 7 章） |

② 和 ③ 是模拟接口的返回（hint 是 `[mock]`、IP 是 `127.0.0.1`），⚠ 真实服务器的这两种报错未实测。

