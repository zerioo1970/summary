# 第 9 章 判断接口有没有出错

## 这一章解决什么问题

你调了一个接口，程序没报异常，HTTP 状态码也是 200，可结果不对：取到的姓名是空的，或者人数是 0。原因是企业微信把「企业 ID 不对」「token 无效」「账号不存在」这些错误放在返回的 JSON 里，HTTP 层照样告诉你「200 成功」。这一章讲怎样看出一次调用到底成没成功：判断 `errcode`。

## 开始之前

- 前面几章你已经会了：
  - 第 5 章：调 `gettoken` 拿 access_token；
  - 第 6、7 章：用 `GetFromJsonAsync`、`PostAsJsonAsync` 发请求，用 `JsonNode` 按字段名取值；
  - 第 8 章：用 `JsonObject` 按条件组装请求体（[第 8 章](ch08-jsonobject-body.md)）。前面几章的代码里已经出现过 `if ((int)x!["errcode"]! != 0)` 这一行，这一章把它讲透。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。
- 关于 Secret：本章示例为了简单只用一个 Secret；在真实企业里读成员详情（`user/get`）要用[第 4A 章](ch04A-app-secret.md)的自建应用 Secret。

本章的新概念有两个：**errcode**（企业微信的错误码）和 **HTTP 状态码**（HTTP status code，HTTP 协议自己的结果码）。

---

## 9.1 errcode 是什么

**白话定义**：企业微信每个接口返回的 JSON 里都有 `errcode` 和 `errmsg` 两个字段。`errcode` 是数字，**0 表示成功，不是 0 表示出错**，不同的数字代表不同的错误；`errmsg` 是给人看的英文说明。

**用在什么场景**：每一次调用企业微信接口之后，都要先判断 `errcode`，然后才能取别的字段。没有例外。

| 场景 | 不判断会怎样 |
|---|---|
| 读一个成员的姓名 | 真实服务器出错时带着空数组，程序输出「在 0 个部门」照样结束（9.8 改坏 2） |
| 取全部成员的账号 | 出错的返回里带着空数组，程序输出「共 0 人」（第 13 章 13.7 改坏 2） |
| 新增、修改成员 | 没改成功，程序却打印「完成」，你以为改好了 |

**什么时候不该只看 errcode**：

| 情况 | 应该看什么 |
|---|---|
| 地址写错（例如 `gettoken` 拼成 `gettokn`） | 根本没到接口，没有 JSON，要看 HTTP 状态码（9.6） |
| 网络断了、超时 | 连回答都没收到，程序会抛异常，见第 11 章 |
| 想按错误原因做不同处理（例如 token 过期就重新取） | 按 `errcode` 的**数字**判断，不要按 `errmsg` 的文字判断（第 10 章） |

## 9.2 原理：一次回答有两层

浏览器打开一个网页，服务器回答的第一行是 HTTP 状态码：200 表示成功，404 表示地址不存在，500 表示服务器内部出错。你做 WebForm 时见得多，`Response.StatusCode` 就是它。

企业微信的回答也有这一层，但它的用法和网页不一样：只要请求到了接口，**不管业务上成没成功，HTTP 状态码基本都是 200**。业务上的结果放在里层的 JSON 正文里，用 `errcode` 表示。

![一次回答有两层：HTTP 状态码管送到没有，errcode 管办成没有](images/ch09-01-两层回答.png)

| 层 | 管什么 | 企业微信里常见的值 | C# 里怎样看 |
|---|---|---|---|
| 外层：HTTP 状态码 | 请求有没有送到一个存在的接口 | 200；地址写错时 404 | `resp.StatusCode` |
| 里层：errcode | 接口有没有把事办成 | 0 成功；40013、40014、60111 等表示失败 | `(int)json["errcode"]` |

所以判断一次调用成没成功，顺序是这样的：

```mermaid
graph TB
    A["发出请求"] --> B{"HTTP 状态码<br/>是 2xx 吗"}
    B -- 不是 --> C["地址写错等问题<br/>GetFromJsonAsync 直接抛异常"]
    B -- 是 --> D{"errcode 是 0 吗"}
    D -- 不是 --> E["打印整个返回<br/>结束程序"]
    D -- 是 --> F["放心取其他字段"]
```

第一个判断 `GetFromJsonAsync` 已经替你做了（9.7 实测），你自己要写的只有第二个判断。

## 9.3 返回的原始格式

### 成功时

以第 5 章的 `gettoken` 为例，成功时的返回（格式依据官方文档 [获取access_token](https://developer.work.weixin.qq.com/document/path/91039)）：

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "access_token": "accesstoken000001",
  "expires_in": 7200
}
```

### 出错时

下面是用假企业 ID 调 `gettoken` 时，真实服务器的返回（✅ 真实服务器，curl 实测）：

```
HTTP/2 200
content-type: application/json; charset=UTF-8
error-code: 40013

{"errcode":40013,"errmsg":"invalid corpid, hint: [1797436279486503861453964], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

第一行 `HTTP/2 200` 就是 HTTP 状态码，是 200；正文里 `errcode` 是 40013，说明出错了。（响应头里的 `error-code` 是企业微信附带的，有的错误有、有的没有，程序不用看它，看正文的 `errcode` 就够了。）

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功，其他值表示出错。**程序只按它判断** |
| errmsg | 字符串 | 成功时是 `ok`；出错时是一串英文，由几段组成，见 9.4 |
| 其他字段 | | 成功时才有意义。出错时可能没有，也可能是空数组（9.8 实测） |

官方全局错误码页面写明：程序应该根据 `errcode` 判断出错的情况，不应该依赖 `errmsg` 去匹配，因为 `errmsg` 可能会调整（来源：[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述）。

## 9.4 errmsg 里的每一段

真实服务器出错时，`errmsg` 不只是一句说明，后面还跟着几段辅助信息：

![真实服务器返回的错误，每一段是什么意思](images/ch09-02-errmsg拆解.png)

| 部分 | 例子 | 你怎么用 |
|---|---|---|
| 错误说明 | `invalid access_token` | 给人看，帮你判断原因 |
| hint | `hint: [1797436277609664085647604]` | 这次请求的编号，实测每次请求都不一样。向企业微信客服或在开发者社区提问时附上 |
| from ip | `from ip: 44.201.86.56` | 企业微信看到的你的**公网 IP**。报 60020（IP 不在企业可信IP里）时，把这个 IP 加进企业可信IP（第 4 章） |
| more info | `more info at https://open.work.weixin.qq.com/devtool/query?e=40014` | 官方的错误码查询页，`e=` 后面就是错误码 |

关于 more info 链接，实测情况是：用 curl 打开，它会跳转到 `https://developer.work.weixin.qq.com/devtool/query?e=40014`，再跳到开发者中心的登录页，页面要求用企业微信扫码登录。⚠️ 登录后页面上显示的内容未实机验证。不想登录的话，直接看 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 文档，里面按错误码列出了说明和排查方法，常见的错误码还有一段详细的「查看帮助」。

本教程里用到的几个错误码，在全局错误码文档里的说明（内容已转述）：

| errcode | 文档里的说明 | 第几章详细讲 |
|---|---|---|
| 40013 | 不合法的 CorpID，到管理后台确认企业 ID | 第 5 章 |
| 40014 | 不合法的 access_token。帮助里列了几种原因：token 已失效、参数里有非法字符、token 类型用错等 | 第 10 章 |
| 41001 | 缺少 access_token 参数。帮助里说明 access_token 要拼在网址里，不能放在请求体里 | 本章 |
| 42001 | access_token 已过期，需要重新获取 | 第 10 章 |
| 45009 | 接口调用超过限制 | 第 12 章 |
| 60111 | UserID 不存在 | 第 14 章 |
| -1 | 系统繁忙，建议稍后重试，重试不超过 3 次 | 第 11 章 |

## 9.5 第 1 步：亲眼看看「200 也会出错」

先写一个实验程序：这次不用 `GetFromJsonAsync`，改用 `GetAsync`，它返回整个 HTTP 回答，能看到状态码。程序做两次调用：取 token，然后读一个不存在的账号 `wangxiaoming`。

### 建项目

在 VS 2026 里新建控制台应用，项目名称 `Ch09Demo`，位置 `D:\wecom-study`，框架选「.NET 10.0」（步骤同第 5 章）。⚠️ VS 界面操作未实机验证（沙箱里没有 VS）。命令行建项目：

```
PS D:\wecom-study> dotnet new console -n Ch09Demo
```

### 代码

```csharp
// Ch09Demo\Program.cs（第 1 步：同时看 HTTP 状态码和返回的 JSON）
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token。这次用 GetAsync，拿到的是整个 HTTP 回答，能看到状态码
var tokenResp = await http.GetAsync($"gettoken?corpid={corpId}&corpsecret={secret}");
string tokenText = await tokenResp.Content.ReadAsStringAsync();
Console.WriteLine($"gettoken  HTTP 状态码：{(int)tokenResp.StatusCode}");
Console.WriteLine(tokenText);

// ② 这一步故意不判断 errcode，看看出错时会怎样
string? token = (string?)JsonNode.Parse(tokenText)!["access_token"];

// ③ 读一个不存在的账号
var userResp = await http.GetAsync($"user/get?access_token={token}&userid=wangxiaoming");
Console.WriteLine($"user/get  HTTP 状态码：{(int)userResp.StatusCode}");
Console.WriteLine(await userResp.Content.ReadAsStringAsync());
```

### 运行结果

```
PS D:\wecom-study\Ch09Demo> dotnet run
```

模拟接口实测（企业 ID、Secret 都对，只是账号不存在）：

```
gettoken  HTTP 状态码：200
{"errcode": 0, "errmsg": "ok", "access_token": "MOCK_ACCESS_TOKEN_0001_0123456789abcdef", "expires_in": 7200}
user/get  HTTP 状态码：200
{"errcode": 60111, "errmsg": "userid not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60111"}
```

真实服务器实测（✅ 真实服务器，企业 ID 是假的 `ww1234567890abcdef`）：

```
gettoken  HTTP 状态码：200
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797436396611672941802680], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
user/get  HTTP 状态码：200
{"errcode":41001,"errmsg":"access_token missing, hint: [1797436396353652846305901], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","department":[],"order":[],"is_leader_in_dept":[],"direct_leader":[]}
```

⚠️ 真实服务器的 60111（账号不存在）需要真实企业才能触发，未实测。

### 拆解

| 代码 / 现象 | 说明 |
|---|---|
| `http.GetAsync(...)` | 返回 `HttpResponseMessage`，就是整个 HTTP 回答，状态码在 `StatusCode` 里 |
| `(int)tokenResp.StatusCode` | `StatusCode` 是枚举，转成 `int` 才是熟悉的 200、404 |
| 四次都是 `HTTP 状态码：200` | 不管成没成功，状态码都是 200。**只看状态码分不出对错** |
| 真实服务器第一次返回 40013 | 企业 ID 是假的。返回里没有 `access_token` 字段，`token` 变成了 `null` |
| 第二次返回 41001 | `token` 是 `null`，拼出来的网址是 `access_token=&userid=...`，企业微信认为没带 token。**真正的原因在上一步**，这一步的报错会把你带偏 |
| 41001 的返回里有 `"department":[]` | 出错时也带了几个空数组。程序如果不判断 `errcode`，会把它当成「这个人不在任何部门」 |

## 9.6 第 2 步：标准写法

全书统一用下面这一行判断，每次调用之后紧跟着写：

```csharp
if ((int)x!["errcode"]! != 0) { Console.WriteLine(x.ToJsonString()); return; }
```

| 写法 | 为什么这样写 |
|---|---|
| `(int)x!["errcode"]!` | `x["errcode"]` 是 JSON 节点，`(int)` 把它转成数字。两个 `!` 是告诉编译器「这里不会是 null」，免得出现可空警告 |
| `!= 0` | 只关心是不是 0。具体是哪个错误码，交给人看打印出来的 JSON |
| `Console.WriteLine(x.ToJsonString())` | 打印**整个**返回，errcode、errmsg、hint、from ip 一个不落，排查时信息最全 |
| `return;` | 顶级语句里的 `return` 就是结束程序。出错了还往下走，后面只会得到更难懂的错误（9.5 的 41001 就是例子） |

把 `Program.cs` 整个替换成：

```csharp
// Ch09Demo\Program.cs（第 2 步：每次调用后先判断 errcode）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token：errcode 不是 0 就打印整个返回，然后结束程序
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 读一个成员：同样先判断 errcode，再取字段
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid=zhangsan");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }

// ③ 走到这里，说明 errcode 是 0，字段一定是有的
Console.WriteLine($"{user["userid"]}  {user["name"]}  {user["mobile"]}  在 {user["department"]!.AsArray().Count} 个部门");
```

### 运行结果

模拟接口实测：

```
zhangsan  张三  13800000001  在 2 个部门
```

⚠️ 真实企业的成功输出未实机验证，格式相同。

把 `userid=zhangsan` 改成 `userid=wangxiaoming`（模拟接口实测）：

```
{"errcode":60111,"errmsg":"userid not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60111"}
```

连真实服务器（✅ 真实服务器，假企业 ID）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797436409022870943023953], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

这次程序在 ① 就停下了，打印的是**第一个**出错的地方 40013，不会再报误导人的 41001。

### 拆解

| 代码 | 作用 |
|---|---|
| ① 的判断 | 企业 ID、Secret、可信 IP 有问题时停在这里 |
| ② 的判断 | 账号不存在、没有权限、token 无效时停在这里 |
| ③ `user["department"]!.AsArray().Count` | 走到这里 `errcode` 一定是 0，`department` 字段一定有，所以可以放心用 `!` |

## 9.7 第 3 步：什么时候要看 HTTP 状态码

地址写错时，请求根本到不了接口。下面故意把 `gettoken` 写成 `gettokn`：

```csharp
// Ch09Demo\Program.cs（第 3 步：地址写错时，HTTP 状态码是多少）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 故意把 gettoken 写成 gettokn，用 GetAsync 看状态码和返回内容
var resp = await http.GetAsync($"gettokn?corpid={corpId}&corpsecret={secret}");
string text = await resp.Content.ReadAsStringAsync();
Console.WriteLine($"HTTP 状态码：{(int)resp.StatusCode} {resp.StatusCode}");
Console.WriteLine($"返回内容有 {text.Length} 个字符");

// ② 同一个错地址换成 GetFromJsonAsync：状态码不是 2xx 时它直接抛异常
var json = await http.GetFromJsonAsync<JsonNode>($"gettokn?corpid={corpId}&corpsecret={secret}");
Console.WriteLine(json!.ToJsonString());
```

### 运行结果（✅ 真实服务器实测）

```
HTTP 状态码：404 NotFound
返回内容有 0 个字符
Unhandled exception. System.Net.Http.HttpRequestException: Response status code does not indicate success: 404 (Not Found).
   at System.Net.Http.HttpResponseMessage.EnsureSuccessStatusCode()
   at System.Net.Http.Json.HttpClientJsonExtensions.<FromJsonAsyncCore>g__Core|12_0[TValue,TJsonOptions](HttpClient client, Task`1 responseTask, Boolean usingResponseHeadersRead, CancellationTokenSource linkedCTS, Func`4 deserializeMethod, TJsonOptions jsonOptions, CancellationToken cancellationToken)
   at Program.<Main>$(String[] args) in D:\wecom-study\Ch09Demo\Program.cs:line 17
   at Program.<Main>(String[] args)
```

（沙箱里实测时，最后的文件路径是 Linux 的临时目录，这里换成了 Windows 的项目路径，其他内容是原样输出。）

### 拆解

| 现象 | 说明 |
|---|---|
| `404 NotFound`，正文 0 个字符 | 企业微信没有 `gettokn` 这个接口，连 JSON 都不给，自然也没有 `errcode` |
| `GetFromJsonAsync` 抛出 `HttpRequestException` | 它内部先调了 `EnsureSuccessStatusCode()`（看调用栈第一行），状态码不是 2xx 就抛异常。所以**用 `GetFromJsonAsync` 时不用自己判断状态码** |
| 异常信息 `Response status code does not indicate success: 404 (Not Found).` | 看到这一句，先检查网址拼写 |

实测还发现两种地址错误，结果不一样（✅ 真实服务器，curl 实测）：

| 写错的地方 | 例子 | 结果 |
|---|---|---|
| 接口名写错、网址里没带 token | `cgi-bin/gettokn?...`、`cgi-bin/user/gett?userid=...` | HTTP 404，正文为空 |
| 接口名写错、网址里带了假 token | `cgi-bin/user/gett?access_token=abc123&...` | HTTP 200，`errcode` 40014。企业微信先检查 token，token 不对就先报这个 |
| `cgi-bin` 写错 | `cgi/gettoken`、`user/get`（少了 `cgi-bin/`） | HTTP 403 Forbidden，正文是一段 HTML |

所以 HTTP 状态码不是 200 时，基本可以断定是**网址本身**有问题，和企业 ID、Secret 无关。

本教程的模拟接口对不存在的接口返回的是 HTTP 200 和 `errcode` 404，和真实服务器不一样，所以这一步只用真实服务器实测。

POST 请求要注意：`PostAsJsonAsync` **不会**因为 404 抛异常，接着调 `ReadFromJsonAsync` 读空正文，抛出的是 JSON 解析异常。下面是把 `user/list_id` 写成 `user/list_idd`、POST 到真实服务器的实测（✅ 真实服务器，网址里没带 token）：

```
HTTP 状态码：404 NotFound
Unhandled exception. System.Text.Json.JsonException: The input does not contain any JSON tokens. Expected the input to start with a valid JSON token, when isFinalBlock is true. Path: $ | LineNumber: 0 | BytePositionInLine: 0.
```

第一行是在 `ReadFromJsonAsync` 前面加了一句 `Console.WriteLine(resp.StatusCode)` 打印出来的。异常本身只说「正文里没有 JSON」，看不出是地址错了。所以 POST 请求遇到 `The input does not contain any JSON tokens`，先打印 `resp.StatusCode` 看一眼，多半是 404。

## 9.8 改坏一处试试

### 改坏 1：去掉 ② 的判断，账号又不存在

在第 2 步的程序里把账号改成 `wangxiaoming`，再删掉 ② 下面那行 `if ((int)user!["errcode"]! != 0) ...`。运行（模拟接口实测）：

```
Unhandled exception. System.NullReferenceException: Object reference not set to an instance of an object.
   at Program.<Main>$(String[] args) in D:\wecom-study\Ch09Demo\Program.cs:line 19
   at Program.<Main>(String[] args)
```

（文件路径同样换成了 Windows 的写法。）

出错的返回里没有 `department` 字段，`user["department"]` 是 `null`，`!` 只是骗过了编译器，运行时 `.AsArray()` 照样抛 `NullReferenceException`。异常只告诉你「某个东西是 null」，看不出是账号写错了。

编译时还会出现一条警告 `warning CS8602: Dereference of a possibly null reference.`，这正是编译器在提醒你没检查就用了。

### 改坏 2：两个判断都去掉，连真实服务器

把 ① 和 ② 下面的判断都删掉，账号用回 `zhangsan`，连真实服务器（✅ 真实服务器实测）：

```
      在 0 个部门
```

没有异常，没有报错，只有一行几乎是空的输出。真实服务器出错时带了 `"department":[]`，所以 `.AsArray().Count` 是 0。这比改坏 1 更危险：程序「成功」结束了，结果是错的。

### 改坏 3：只去掉 ① 的判断

只删掉 ① 下面的判断，连真实服务器（✅ 真实服务器实测）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797436459038292920289452], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","department":[],"order":[],"is_leader_in_dept":[],"direct_leader":[]}
```

程序报的是「缺少 access_token」，你会去检查网址里的 `access_token=` 拼写，其实拼写没错，真正的原因是企业 ID 不对（40013）。**每一步都判断，打印出来的才是第一个出错的地方。**

## 9.9 出错了怎么办

| 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 打印出 `errcode` 不是 0 的 JSON | 业务错误 | 看错误码，查 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，或打开 errmsg 里的 more info 链接 | ✅ 真实服务器（40013、40014、41001） |
| 40013 invalid corpid | 企业 ID 填错 | 到管理后台「我的企业」页面复制企业 ID | ✅ 真实服务器 |
| 40014 invalid access_token | token 不对或已失效 | 重新取 token，见第 10 章 | ✅ 真实服务器 |
| 41001 access_token missing | 网址里没有 token；或者上一步取 token 失败了没发现 | 先确认取 token 那一步判断了 errcode | ✅ 真实服务器 |
| 60111 userid not found | 账号不存在 | 检查账号拼写，见第 14 章 | ⚠️ 未实测（模拟接口返回） |
| `HttpRequestException: Response status code does not indicate success: 404 (Not Found).` | 接口名写错 | 对照官方文档检查网址 | ✅ 真实服务器 |
| `NullReferenceException` | 没判断 errcode 就取字段 | 每次调用后加上判断 | ✅ 模拟接口 |

---

## 🧱 类比

`errcode` 很像 SQL Server 存储过程的**返回值**。你在 ADO.NET 里执行存储过程，`ExecuteNonQuery()` 没抛异常，只说明命令送到了数据库并执行完了；存储过程里 `RETURN -1` 表示「业务上不行」（比如库存不够），要你自己读 `@ReturnValue` 去判断。

| 企业微信 | ADO.NET + 存储过程 |
|---|---|
| HTTP 状态码 200 | `ExecuteNonQuery()` 正常返回，没有 `SqlException` |
| HTTP 404 / 异常 | 存储过程名写错，`SqlException: Could not find stored procedure` |
| `errcode` 不是 0 | 存储过程 `RETURN` 了一个表示失败的值 |
| 判断 `errcode` | `if ((int)cmd.Parameters["@ReturnValue"].Value != 0)` |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序没报错，取到的姓名是空的、人数是 0 | 出错的返回里没有这些字段，或者是空数组（9.8 改坏 2） | 每次调用后先判断 `errcode` |
| 报 41001，但网址里明明写了 `access_token=` | 取 token 那一步失败了，没判断就往下走，token 是 null（9.8 改坏 3） | 取 token 后也要判断 `errcode` |
| 用 `errmsg.Contains("invalid")` 判断出错 | 官方说明 errmsg 可能调整，不能靠文字匹配 | 只按 `errcode` 的数字判断 |
| 只判断 `resp.IsSuccessStatusCode` 就以为成功了 | 业务错误时 HTTP 状态码也是 200（9.5） | 状态码只说明送到了，还要判断 `errcode` |

## 🎯 动手练习

### 练习 1：把错误信息拆开打印

改第 2 步的程序：取 token 出错时，不打印整个 JSON，而是分三行打印错误码、错误说明（errmsg 第一个逗号前面的部分）和查询链接（`more info at ` 后面的部分）。

**验收标准**（连真实服务器，用假企业 ID）：

```
错误码：40013
说明：invalid corpid
查询：https://open.work.weixin.qq.com/devtool/query?e=40013
```

- errmsg 里没有 `more info at ` 时，「查询：」后面为空，程序不能报错。

### 练习 2：读几个人，一个出错不影响其他人

改第 2 步的程序：依次读 `zhangsan`、`wangxiaoming`、`lisi` 三个账号，每人输出一行「账号  姓名」。某个账号读取失败时，打印这个账号和整个返回，然后**继续读下一个**。

**验收标准**（连模拟接口）：

- 输出 3 行，第 2 行是 `wangxiaoming 读取失败：` 加 60111 的 JSON；
- 李四照常输出；
- 取 token 失败时仍然直接结束程序。

提示：循环里出错时用 `continue` 代替 `return`。

卡住了看文末参考答案。

## 📌 一句话总结

HTTP 200 只说明送到了，每次调用后都要判断 errcode 是不是 0。

## 下一章

errcode 里最常见的一类错误和 access_token 有关。token 只有 2 小时有效期，过期了怎么办？第 10 章讲 42001 和 40014。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`errmsg` 是一个字符串，用 `Split(',')[0]` 取第一个逗号前的部分；用 `IndexOf("more info at ")` 找链接的起点，找不到时是 -1，留空。

```csharp
// Ch09Demo\Program.cs（练习 1 参考答案：出错时分行打印错误码、说明和查询链接）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0)
{
    string errmsg = (string)tokenJson["errmsg"]!;
    // errmsg 的第一个逗号前面是错误说明；链接在「more info at 」后面，没有就留空
    string reason = errmsg.Split(',')[0];
    int at = errmsg.IndexOf("more info at ");
    string link = at >= 0 ? errmsg.Substring(at + "more info at ".Length) : "";
    Console.WriteLine($"错误码：{tokenJson["errcode"]}");
    Console.WriteLine($"说明：{reason}");
    Console.WriteLine($"查询：{link}");
    return;
}
Console.WriteLine("取得 access_token，errcode 是 0");
```

真实服务器实测输出（✅ 真实服务器）：

```
错误码：40013
说明：invalid corpid
查询：https://open.work.weixin.qq.com/devtool/query?e=40013
```

连模拟接口（企业 ID 正确）时输出 `取得 access_token，errcode 是 0`。

这个练习只是为了让你熟悉 errmsg 的结构。正式程序里还是用 9.6 的标准写法，打印整个 JSON，信息最全。

### 练习 2 参考答案

思路：判断的写法不变，只是把 `return` 换成 `continue`。取 token 那一步不能换：token 都没有，后面每个人都会失败。

```csharp
// Ch09Demo\Program.cs（练习 2 参考答案：读几个账号，某个出错时跳过它继续读下一个）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// token 都取不到，后面一个也读不了，所以这里仍然是 return
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

string[] userIds = ["zhangsan", "wangxiaoming", "lisi"];
foreach (var id in userIds)
{
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={id}");
    // 一个人读不到，不影响其他人：打印出错的账号和返回，continue 跳到下一个
    if ((int)user!["errcode"]! != 0) { Console.WriteLine($"{id} 读取失败：{user.ToJsonString()}"); continue; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}");
}
```

模拟接口实测输出：

```
zhangsan  张三
wangxiaoming 读取失败：{"errcode":60111,"errmsg":"userid not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60111"}
lisi  李四
```

第 27 章逐个读全部成员时用的就是这个写法：读某人失败时跳过并记录。
