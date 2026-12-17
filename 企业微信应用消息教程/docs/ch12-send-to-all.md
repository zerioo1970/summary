# 第 12 章 发给所有人

> 返回 [目录](../README.md)

## 这一章解决什么问题

机房周六断电检修，行政部要通知所有人。第 9–11 章的办法都要先知道「发给谁」：账号列表、部门 ID 或标签 ID。全员通知时，你不想去凑一份几百人的名单。

`message/send` 的 `touser` 可以写一个特殊值 `@all`，意思是「这个应用的全部成员」。这一章讲清三件事：

1. `@all` 实际发给谁。答案是**应用可见范围内的全部成员**，不一定是全公司；
2. 写了 `@all` 以后，`toparty`、`totag` 会被忽略；
3. `@all` 发出去就到了每个人手机上，测试时怎样用一个开关防止误发。

## 开始之前

- 前面几章你已经会了：
  - 第 3 章：可见范围决定谁能收到消息；本书示例的可见范围是销售部（含华东区），孙七不在范围内；
  - 第 8 章：给一个人发文本消息的完整程序；
  - 第 10、11 章：`toparty`、`totag`，以及不在可见范围时出现的 `invalidparty`。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，第 2–4 章的后台设置（应用、可见范围、可信 IP）。
- 本章预计用时：40 分钟。

本章的新概念只有一个：**`@all`**。

> ⚠ 本章的程序连真实企业运行时，第 1、2 步会发给可见范围内的**每一个人**。先读完 12.6 节，用第 3 步的测试模式运行，或者先把可见范围改成只有你自己（第 3 章）。

---

## 12.1 `@all` 是什么、用在什么场景

**白话定义**：`@all` 是写在 `touser` 里的一个固定值，表示「发给这个应用的全部成员」。「全部成员」就是第 3 章讲的可见范围内的人。

官方文档的说法（[发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)，内容已转述）：

| 字段 | 文档怎么说 |
|---|---|
| `touser` | 成员 ID 列表，用 `\|` 分隔，最多 1000 个。特殊情况：写 `@all` 就发给该企业应用的全部成员 |
| `toparty` | 部门 ID 列表。touser 为 `@all` 时忽略本参数 |
| `totag` | 标签 ID 列表。touser 为 `@all` 时忽略本参数 |

各消息类型的参数说明里，有的写「该企业应用的全部成员」，有的写「关注该企业应用的全部成员」。两种写法本书都理解为可见范围内的成员。成员要不要先在手机上「关注」或打开过应用才算，文档没写清楚（⚠ 未核实）。

**用在什么场景**：

| 场景 | 为什么适合 `@all` |
|---|---|
| 全员通知：停电、放假、系统停机维护 | 本来就该每个人都收到 |
| 专门给某一群人建的应用，例如「销售通知」应用只对销售部可见 | 可见范围就是这群人，`@all` 正好是他们 |
| 名单经常变，但「谁该收」已经由可见范围管好了 | 人员进出由管理员在后台调整可见范围，程序不用改 |

**什么时候不该用**：

| 情况 | 问题 | 更合适的做法 |
|---|---|---|
| 正在开发、调试 | 每运行一次，全员收到一条测试消息 | 12.6 节的测试模式，只发给自己 |
| 可见范围是根部门 | `@all` 就等于全公司，一个错字全公司都看到 | 确认内容后再发；只想发给一个部门时用 `toparty`（第 10 章） |
| 只跟一部分人有关的事，例如「销售部月报」 | 无关的人被打扰，以后就不看这个应用的消息了 | 用 `toparty`、`totag` 或名单 |
| 一天要发很多次，例如每小时一次的提醒 | 每天的人次上限按人头算：发给 500 人就是 500 人次（第 29 章） | 合并成一条汇总通知；或者只发给相关的人 |
| 个人相关的内容，例如「你的报销单已通过」 | 内容不同，不能群发 | 逐个发给本人（第 8 章） |

一句话：`@all` 的范围不由程序决定，而由管理后台的可见范围决定。用它之前，先去后台看一眼可见范围是什么。

## 12.2 原理：`@all` 的实际范围由可见范围决定

![touser = "@all" 发给谁：可见范围内的全部成员，不一定是全公司](images/ch12-01-发给所有人的实际范围.png)

上图：同一个程序，只改了后台里「通知助手」的可见范围，收到的人就不一样。

```mermaid
graph TB
    A["程序：touser = @all"] --> B["企业微信服务器"]
    B --> C["查「通知助手」的可见范围"]
    C --> D["范围内的每个成员<br/>各收到一条"]
    C --> E["范围外的成员<br/>收不到，也不报错"]
    D --> F["返回 errcode 0 和 msgid<br/>没有接收人名单"]
```

| 要点 | 说明 |
|---|---|
| 接收人在服务器那边算出来 | 程序只说「全部」，服务器按可见范围展开成具体的人 |
| 范围外的人不算「无效接收人」 | 程序没有点名要发给孙七，所以返回里不会出现 `invaliduser：sunqi` |
| 返回里没有接收人名单 | 只有 errcode、msgid 和几个 invalid 字段。想知道发给了多少人，要自己去看可见范围（练习 1 用模拟接口查） |
| 改了可见范围，下一次发送就按新范围 | 程序一行不改，接收人变了。这是好处，也是风险（12.6 节） |

## 12.3 接口原始格式

和第 8 章是同一个接口，只是 `touser` 的值不同。

| 项 | 内容 |
|---|---|
| 地址 | `https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN` |
| 方法 | POST，请求体是 JSON |
| 本章用到的参数 | 见下表 |

| 参数 | 必填 | 本章的值 | 说明 |
|---|---|---|---|
| `touser` | 否（三个接收人字段至少写一个） | `"@all"` | 必须是小写的 `@all`，前面有 `@`，单独写，不和账号混在一起（12.7 节） |
| `toparty` | 否 | 不写 | 写了也被忽略 |
| `totag` | 否 | 不写 | 写了也被忽略 |
| `msgtype` | 是 | `"text"` | 其他类型也能用 `@all`；小程序通知消息不支持 `@all`（官方文档写明，附录 D） |
| `agentid` | 是 | `1000002` | 整数 |
| `text.content` | 是 | 通知内容 | 最长 2048 字节（第 15 章） |

请求示例：

```json
{
  "touser": "@all",
  "msgtype": "text",
  "agentid": 1000002,
  "text": { "content": "本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。" }
}
```

返回示例（模拟接口实测）：

```json
{"errcode":0,"errmsg":"ok","invaliduser":"","invalidparty":"","invalidtag":"","unlicenseduser":"","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
```

返回字段和第 7 章讲的一样：

| 字段 | 发 `@all` 时 |
|---|---|
| `errcode` | 0 表示请求被接受 |
| `invaliduser`、`invalidparty`、`invalidtag` | 一般是空的：没有点名任何人、部门、标签 |
| `unlicenseduser` | 可见范围内没有接口许可的成员（第 13 章）。用 `@all` 时会不会列出来，官方文档没写（⚠ 未核实；模拟接口会列出） |
| `msgid` | 撤回时用（第 28 章）。一次 `@all` 只有一个 msgid，撤回时所有人那里一起撤回 |

限制：

| 限制 | 内容 |
|---|---|
| 每天人次 | 每个应用每天不超过「企业账号上限数 × 200」人次。`@all` 发给 300 人，就用掉 300 人次（第 29 章） |
| 同一成员 | 每分钟 30 条、每小时 1000 条，超出的被丢弃、接口不报错（第 29 章） |
| `@all` 和 1000 人上限 | 「最多 1000 个」说的是 touser 里列出的账号数。`@all` 只是一个值，范围内超过 1000 人时是否还要分批，官方文档没写（⚠ 未核实）；模拟接口不限制 |

## 12.4 第 1 步：发给所有人

建项目 `Ch12Demo`（方法同第 5 章），`Program.cs` 整个替换成：

```csharp
// Ch12Demo\Program.cs（第 1 步：touser 写 @all，发给应用可见范围内的全部成员）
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

// ② 发消息：touser 写 "@all"，不用列出任何账号
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "@all",          // 必须是小写的 @all，前面有 @（12.7 节改坏一处）
    msgtype = "text",
    agentid = agentId,
    text = new { content = "本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
// 返回里没有「发给了谁、多少人」，接收人由可见范围决定（12.2 节）
Console.WriteLine("返回里没有接收人名单。谁收到了，由「通知助手」的可见范围决定。");
```

```
PS D:\wecom-msg\Ch12Demo> dotnet run
```

### 运行结果（模拟接口实测，可见范围 = 销售部）

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
返回里没有接收人名单。谁收到了，由「通知助手」的可见范围决定。
```

模拟接口收到的请求和投递日志（`SHOWMOCK=1`，实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"@all","msgtype":"text","agentid":1000002,"text":{"content":"本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。"}}
[收到] zhangsan 张三  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] lisi 李四  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] wangwu 王五  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] zhaoliu 赵六  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
```

`[收到]` 是模拟接口的日志，真实企业里要在每个人的手机上看（⚠ 未实机验证）。

**看到什么算对**：屏幕上只有一个 msgid，没有任何 invalid 行；模拟接口日志里 4 个人收到，**没有孙七**。

### 对比：可见范围改成根部门

程序不改，只把模拟接口的可见范围换成根部门（`MOCK_VISIBLE=party=1`，相当于在管理后台把「通知助手」的可见范围改成「示例科技有限公司」）。屏幕输出和上面一模一样，投递日志多了一行（实测）：

```
[收到] zhangsan 张三  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] lisi 李四  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] wangwu 王五  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] zhaoliu 赵六  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] sunqi 孙七  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
```

| 可见范围 | 程序输出 | 实际收到的人 |
|---|---|---|
| 销售部（含华东区） | `已发送，msgid：…` | 张三、李四、王五、赵六，4 人 |
| 根部门 | `已发送，msgid：…`（一样） | 再加孙七，5 人，等于全公司 |

**程序的输出看不出差别**。这就是 12.1 节说的「先去后台看一眼可见范围」：同一行 `touser = "@all"`，范围是销售部时是部门通知，范围是根部门时就是全公司通知。

⚠ 真实企业的成功输出未实机验证。连真实服务器（✅ 真实服务器，示例企业 ID 是假的，在取 token 这一步停下，不会发出任何消息）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797464790155540954475323], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| `touser = "@all"` | 唯一和第 8 章不同的一行。值是固定的字符串，不是变量 |
| 没写 `toparty`、`totag` | 写了也没用（第 2 步验证） |
| `foreach (var key in …)` 仍然保留 | `@all` 时这几个字段一般是空的，但 `unlicenseduser` 有可能有值（第 13 章）。判断写法全书统一，不为 `@all` 单独改 |
| 最后一行提示 | 提醒自己：返回里没有接收人名单，想知道谁收到了要看可见范围 |

## 12.5 第 2 步：写了 `@all`，`toparty`、`totag` 被忽略

有人会想：「全员通知再加上管理层标签，确保领导一定收到。」这样写没有用。验证一下：同时写 `@all`、`toparty = "1"`（根部门，不在可见范围内）、`totag = "2"`（管理层，里面有孙七）。

```csharp
// Ch12Demo\Program.cs（第 2 步：写了 @all，toparty、totag 就不起作用）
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

// ② 发消息：@all、toparty、totag 三个都写，看谁起作用
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "@all",
    toparty = "1",            // 根部门，不在可见范围内；单独写会出现在 invalidparty（第 10 章）
    totag = "2",              // 管理层，里面有孙七；单独写时孙七收不到（第 11 章）
    msgtype = "text",
    agentid = agentId,
    text = new { content = "本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
// 官方文档：touser 为 @all 时忽略 toparty、totag。所以 invalidparty 是空的，接收人也没有变多
Console.WriteLine("toparty、totag 被忽略，接收人仍是可见范围内的全部成员。");
```

### 运行结果（模拟接口实测）

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
toparty、totag 被忽略，接收人仍是可见范围内的全部成员。
```

投递日志（实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"@all","toparty":"1","totag":"2","msgtype":"text","agentid":1000002,"text":{"content":"本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。"}}
[收到] zhangsan 张三  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] lisi 李四  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] wangwu 王五  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] zhaoliu 赵六  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
```

### 对照：去掉 `@all` 那一行

把 `touser = "@all",` 注释掉，只留 `toparty`、`totag`（`code/ch12/bad/c1-no-all.sed`，实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invalidparty：1
toparty、totag 被忽略，接收人仍是可见范围内的全部成员。
```

```
[收到] zhangsan 张三  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] wangwu 王五  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
```

（最后一行提示是程序写死的，这次不对，忽略它。）

| 写法 | invalidparty | 收到的人 | 说明 |
|---|---|---|---|
| `@all` + toparty 1 + totag 2 | 空 | 张三、李四、王五、赵六 | toparty、totag 被忽略，连「部门 1 无效」都不报 |
| 只有 toparty 1 + totag 2 | `1` | 张三、王五 | 部门 1 不在范围内（第 10 章）；标签 2 里只有范围内的张三、王五收到（第 11 章） |

结论（官方文档写明，模拟接口按文档实现）：

- 写了 `@all`，`toparty`、`totag` **不增加**接收人：孙七在管理层标签里，也没有因此收到；
- 也**不缩小**范围：想「全员里只发给销售部」，直接写 `toparty = "2"`，不要写 `@all`；
- 两个字段里写错的 ID 也不报：这次 invalidparty 是空的。所以写了 `@all` 就别再写另外两个，免得以为它们起了作用。

## 12.6 第 3 步：测试时怎样防止误发

`@all` 最大的风险在开发阶段：改一个字运行一次，全员收到一条。消息发出去可以撤回（第 28 章），但大家可能已经看到了，而且通知栏里还会留下「撤回了一条消息」。

办法是在程序里加一个**测试模式开关**：一个 `bool` 变量，为 true 时只发给你自己，内容前面加「【测试】」。

![测试模式：一个 bool 变量决定发给谁](images/ch12-02-测试模式开关.png)

`Program.cs` 整个替换成：

```csharp
// Ch12Demo\Program.cs（第 3 步：测试模式开关，测试时只发给自己）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 测试模式：true 时只发给 myUserId，内容前加【测试】；确认无误后改成 false 才发给全员
bool testMode = true;
string myUserId = "zhangsan";           // 换成你自己的账号

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

string toUser = testMode ? myUserId : "@all";
string content = "本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。";
if (testMode) content = "【测试】" + content;
Console.WriteLine(testMode ? $"测试模式：只发给 {myUserId}" : "正式发送：发给可见范围内的全部成员");

// ② 发消息：接收人和内容都由 testMode 决定，其余不变
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = toUser,
    msgtype = "text",
    agentid = agentId,
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口实测）

`testMode = true`：

```
测试模式：只发给 zhangsan
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"【测试】本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。"}}
[收到] zhangsan 张三  text  【测试】本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
```

把那一行改成 `bool testMode = false;` 再运行（`code/ch12/bad/0-formal.sed`）：

```
正式发送：发给可见范围内的全部成员
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"@all","msgtype":"text","agentid":1000002,"text":{"content":"本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。"}}
[收到] zhangsan 张三  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] lisi 李四  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] wangwu 王五  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] zhaoliu 赵六  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
```

### 拆解

| 代码 | 为什么这样写 |
|---|---|
| `bool testMode = true;` 默认是 true | 忘了改的后果：true 只打扰你自己，false 打扰全员。默认值选「出错代价小」的那个 |
| `testMode ? myUserId : "@all"` | 只有接收人这一处不同，其余请求完全一样。测试通过的就是正式要发的 |
| 内容前加「【测试】」 | 万一测试消息发给了别人（比如 myUserId 写成了同事的账号），对方一看就知道不用理 |
| 先打印「测试模式」还是「正式发送」 | 运行时在屏幕上一眼看出这次是哪种 |
| 没有做成配置文件、命令行参数 | 本书只讲到一个变量。第 32 章发布成定时任务时，再讲配置放在哪里 |

在 WebForm 里你可能用过类似的做法：`Web.config` 里放一个 `IsTest`，测试环境发邮件只发给开发者。思路一样。

另一种防误发的办法是在管理后台建一个**只对你自己可见的测试应用**，测试时用它的 Secret 和 AgentId。这样就算写了 `@all`，也只有你收到。两种办法可以一起用。

## 12.7 改坏一处试试

下面三处都改在第 1 步的程序上。

### 改坏 1：写成大写 `@ALL`

```csharp
    touser = "@ALL",
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":81013,"errmsg":"user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
```

官方文档写明 userid 不区分大小写，但没说 `@all` 这个特殊值区不区分。模拟接口规定只认小写的 `@all`，`@ALL` 被当成一个叫 `@all` 的账号，账号不存在，没有一个有效接收人，所以 81013（第 13 章）。**这是模拟接口自己定的规则，⚠ 真实服务器未实测**。不管真实服务器认不认，照官方文档写小写 `@all` 就不会出问题。

### 改坏 2：漏了 `@`，写成 `all`

```csharp
    touser = "all",
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":81013,"errmsg":"user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
```

`all` 就是一个普通账号名。你的企业里正好有人的账号叫 `all` 的话，消息只发给他一个人。模拟接口里没有这个账号，所以 81013（⚠ 模拟接口规则，真实服务器未实测）。

### 改坏 3：`@all` 和账号写在一起

想「全员之外再加上李四」，写成：

```csharp
    touser = "@all|lisi",
```

运行结果（模拟接口实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invaliduser：@all
返回里没有接收人名单。谁收到了，由「通知助手」的可见范围决定。
```

```
[收到] lisi 李四  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
```

这一处最危险：errcode 是 0，看起来发成功了，实际**只有李四一个人收到**。模拟接口只在 touser 整个等于 `@all` 时才当作全员，混在名单里的 `@all` 被当成一个不存在的账号，出现在 invaliduser 里（⚠ 模拟接口规则，真实服务器未实测）。官方文档只说「指定为 @all」，没说能不能和账号混写，所以不要混写。李四本来就在可见范围内，`@all` 已经包含他了。

这也说明了第 7 章的规矩为什么重要：errcode 是 0 以后还要看 invalid 字段。`invaliduser：@all` 这一行就是提示。

## 12.8 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 0，但有人说没收到 | 请求被接受 | 那个人不在可见范围内；或者超过了同一成员的频率限制（第 29 章） | 去后台看可见范围（第 3 章） | 模拟接口；⚠ 真实服务器未实测 |
| 0，invaliduser 是 `@all` | `@all` 被当成了账号 | `@all` 和账号混写（改坏 3） | touser 只写 `@all` 一个值 | 模拟接口；⚠ 真实服务器未实测 |
| 81013 | 接收人全部无效 | `@ALL`、`all` 写错（改坏 1、2）；可见范围里一个人都没有 | 写小写 `@all`；检查可见范围 | 模拟接口；⚠ 真实服务器未实测 |
| 40014 | access_token 不合法 | token 写错、过期后没重新取 | 重新取 token（第 5 章） | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 地址里没写 `?access_token=` | 检查请求地址 | ✅ 真实服务器 |
| 40013 | 企业 ID 不合法 | 企业 ID 写错 | 到「我的企业」复制（第 2 章） | ✅ 真实服务器 |

40014、41001 用 curl.exe 直接调真实服务器得到（✅ 真实服务器，2026-12-16）：

```
PS D:\wecom-msg> curl.exe -s -X POST "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=FAKE" -H "Content-Type: application/json" -d '{\"touser\":\"@all\",\"msgtype\":\"text\",\"agentid\":1000002,\"text\":{\"content\":\"test\"}}'
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797464777614672672709680], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
PS D:\wecom-msg> curl.exe -s -X POST "https://qyapi.weixin.qq.com/cgi-bin/message/send" -H "Content-Type: application/json" -d '{\"touser\":\"@all\",\"msgtype\":\"text\",\"agentid\":1000002,\"text\":{\"content\":\"test\"}}'
{"errcode":41001,"errmsg":"access_token missing, hint: [1797464778496741498398175], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

（沙箱里在 Linux 上用 curl 执行，JSON 里的引号没有转义；PowerShell 里要写成上面的 `\"` 形式，⚠ PowerShell 写法未实机验证。）

---

## 🧱 类比

`@all` 像公司前台的**广播喇叭**：

| 广播喇叭 | `@all` |
|---|---|
| 喇叭装在哪几层楼，哪几层的人就听得到 | 可见范围选了哪些部门，哪些人收到 |
| 播音员只管说「请全体员工注意」，不点名 | 程序只写 `@all`，不列账号 |
| 五楼没装喇叭，五楼的人听不到，播音员也不知道 | 孙七不在可见范围，收不到，返回里也不报 |
| 行政把喇叭加装到全楼，同一段广播就变成全公司都听到 | 可见范围改成根部门，同一个程序就变成全公司通知 |
| 试音时关掉外放，只用耳机听 | 测试模式只发给自己 |

用 SQL 对照：`@all` 像 `SELECT * FROM 成员 WHERE 在可见范围内`，那个 WHERE 条件写在管理后台里，不在你的程序里。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 调试时全员收到几条「测试」 | 开发阶段直接用 `@all` 运行 | 加测试模式开关，默认 true；或者用只对自己可见的测试应用 |
| 以为发给销售部，结果全公司都收到 | 有人把应用的可见范围改成了根部门，程序没改 | 用 `@all` 前确认可见范围；只想发一个部门就用 `toparty` |
| 写了 `@all` 又写 `totag`，以为领导一定能收到 | `@all` 时 `toparty`、`totag` 被忽略 | 领导不在可见范围就收不到；要么把他加进可见范围，要么不用 `@all` |
| errcode 是 0，只有一个人收到 | `@all` 和账号混写（改坏 3） | touser 只写 `@all`；看到 `invaliduser：@all` 就是这个原因 |
| 一天发几次全员通知，下午发不出去了 | 每天的人次上限按人头算 | 合并通知；第 29 章 |

## 🎯 动手练习

### 练习 1：发 `@all`，打印实际接收人

在第 1 步的基础上，发送成功后调用模拟接口才有的调试接口 `GET mock/messages`（不需要 access_token，返回 `{"messages":[{"msgid":…,"to":[账号…]}]}`），找到这次的 msgid，打印实际接收人。分别在三种可见范围下运行：`party=2`（默认）、`party=1`、`party=3;user=sunqi`（只选华东区，再单独加孙七）。

**验收标准**：

- 三种范围下分别输出 4 人、5 人、3 人，名单和第 3 章的可见范围规则一致；
- 程序里写清楚注释：这个接口真实服务器没有。

### 练习 2：正式发送前输入 yes 确认

在第 3 步的基础上：`testMode` 为 false 时，先在屏幕上问「确认发给全员？输入 yes 继续：」，只有输入 `yes` 才发送，其他输入都取消。

**验收标准**：

- 输入 `yes`：发送，模拟接口日志里 4 人收到；
- 输入 `y` 或直接回车：输出「已取消，没有发送。」，模拟接口没有收到 `message/send` 请求；
- `testMode` 为 true 时不提问，直接发给自己。

卡住了看文末参考答案。

## 📌 一句话总结

`@all` 发给可见范围内的全部成员；写了它 toparty、totag 被忽略，测试先开测试模式。

## 下一章

本章改坏一处里出现了两次 81013 和一次 `invaliduser：@all`。第 13 章讲 [接收人有误时怎么办](ch13-invalid-receivers.md)：四种无效接收人、部分无效和全部无效的区别，以及拿到无效名单以后做什么。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：发送后用同一个 `HttpClient` 调 `mock/messages`（地址相对于 BaseAddress，测试脚本已把 BaseAddress 换成模拟接口），用 msgid 找到这条消息，取 `to` 数组。

```csharp
// Ch12Demo\Program.cs（练习 1：发 @all，再向模拟接口查实际接收人）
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

// ② 发消息：touser 写 "@all"，不用列出任何账号
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "@all",          // 必须是小写的 @all，前面有 @（12.7 节改坏一处）
    msgtype = "text",
    agentid = agentId,
    text = new { content = "本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");

// ④ 只有模拟接口才有 mock/messages：列出它投递过的消息和接收人。真实服务器没有这个接口
string msgId = (string)result["msgid"]!;
var list = await http.GetFromJsonAsync<JsonNode>("mock/messages");
var msg = list!["messages"]!.AsArray().FirstOrDefault(m => (string)m!["msgid"]! == msgId);
var to = msg!["to"]!.AsArray().Select(x => (string)x!).ToList();
Console.WriteLine($"实际接收人 {to.Count} 个：{string.Join("、", to)}");
```

运行结果（模拟接口实测，三次只改了 `MOCK_VISIBLE`）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
实际接收人 4 个：zhangsan、lisi、wangwu、zhaoliu
```

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
实际接收人 5 个：zhangsan、lisi、wangwu、zhaoliu、sunqi
```

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
实际接收人 3 个：wangwu、zhaoliu、sunqi
```

| 可见范围 | 接收人 | 为什么 |
|---|---|---|
| 销售部 | 4 人 | 销售部含下级部门华东区；孙七在根部门 |
| 根部门 | 5 人 | 根部门含全部下级部门 |
| 华东区 + 孙七 | 3 人 | 张三、李四在销售部本身，不在华东区；孙七是单独加的成员 |

连真实企业时，这个程序发送成功后会在 `mock/messages` 那一行出错，因为真实服务器没有这个接口。真实企业里想知道「`@all` 会发给多少人」，去管理后台看应用的可见范围；用通讯录接口按可见范围统计人数不在本书范围内。

### 练习 2 参考答案

思路：只在 `testMode` 为 false 时提问；`Console.ReadLine()` 可能返回 null（输入被关闭时），用 `answer?.Trim()` 处理；只认完整的 `yes`。

```csharp
// Ch12Demo\Program.cs（练习 2：正式发送前要输入 yes 确认）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 测试模式：true 时只发给 myUserId，内容前加【测试】；确认无误后改成 false 才发给全员
bool testMode = false;   // 这次演示正式发送
string myUserId = "zhangsan";           // 换成你自己的账号

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

string toUser = testMode ? myUserId : "@all";
string content = "本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。";
if (testMode) content = "【测试】" + content;
Console.WriteLine(testMode ? $"测试模式：只发给 {myUserId}" : "正式发送：发给可见范围内的全部成员");

// 正式发送前多问一句。只有输入 yes 才继续，直接回车、输入 y、输入别的都不发
if (!testMode)
{
    Console.Write("确认发给全员？输入 yes 继续：");
    string? answer = Console.ReadLine();
    if (answer?.Trim() != "yes") { Console.WriteLine("已取消，没有发送。"); return; }
}

// ② 发消息：接收人和内容都由 testMode 决定，其余不变
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = toUser,
    msgtype = "text",
    agentid = agentId,
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

输入 `yes`（模拟接口实测）：

```
正式发送：发给可见范围内的全部成员
确认发给全员？输入 yes 继续：已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"@all","msgtype":"text","agentid":1000002,"text":{"content":"本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。"}}
[收到] zhangsan 张三  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] lisi 李四  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] wangwu 王五  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
[收到] zhaoliu 赵六  text  本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。
```

输入 `y`（模拟接口实测）：

```
正式发送：发给可见范围内的全部成员
确认发给全员？输入 yes 继续：已取消，没有发送。
```

这次模拟接口日志里只有 gettoken，没有 `message/send`。（测试时输入是用脚本喂给程序的，所以 `yes` 没有显示在屏幕上；你在键盘上输入时会看到自己打的字。）

为什么要输入完整的 `yes` 而不是 `y`：手指习惯了按 `y` 回车，完整单词能让人停一下。第 32 章用任务计划程序自动运行时没有人输入，到时候要把测试模式关掉、去掉这段确认，改成靠配置决定。
