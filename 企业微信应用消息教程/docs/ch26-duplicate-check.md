# 第 26 章 防止重复发送

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 8–25 章的程序都是「运行一次，发一条」。放到正式环境里，同一条通知被发两次的情况比你想的多：程序出错后你又手工跑了一遍，任务计划程序重复触发，网络慢时程序超时又重发了一次。张三的手机上就会出现两条一模一样的「销售例会」通知。

`message/send` 有一个现成的开关：**重复消息检查**。打开以后，一段时间内同样的请求只投递一次。这一章讲清它怎样判断「同样」、能挡住哪些重复、挡不住哪些，以及为什么它不能代替第 30 章的数据库发送记录。

## 开始之前

- 前面几章你已经会了：
  - 第 8 章：`message/send` 给张三发一条文本消息；
  - 第 7 章：先看 errcode，再看 invaliduser 等字段。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。不需要 SQL Server。
- 本章新建项目 `D:\wecom-msg\Ch26Demo`（建项目的步骤见第 5 章，⚠ VS 界面操作未实机验证）。
- 本章预计用时：40 分钟。

本章的新概念只有一个：**重复消息检查**（duplicate check，企业微信服务器替你记住最近发过的请求，同样的请求在一段时间内不再投递）。

---

## 26.1 为什么会重复发

![同一条通知为什么会发两次](images/ch26-01-三种重复发送.png)

示意图，实际界面以企业微信为准。

| 原因 | 具体怎样发生 | 程序自己知不知道 |
|---|---|---|
| 程序重跑 | 消息发出去了，后面写日志或写库时出错，程序退出。你看到报错，以为没发成功，又运行了一次 | 不知道，第二次运行时它不记得第一次 |
| 任务计划程序重复触发 | 任务设置了「失败后重新启动」，或者同一个任务被建了两份，8:00 跑了两遍（第 32 章） | 不知道，两个进程互相看不见 |
| 超时后重试 | 服务器已经投递了，返回在网络上慢了；程序等到超时，判定「失败」，又发一次（练习 2 实测） | 不知道，超时就是「不知道结果」 |

三种情况有一个共同点：**两次请求的 JSON 一字不差**。程序用同样的代码、同样的数据生成请求，结果当然一样。重复消息检查正是按这一点来拦的。

**用在什么场景**：

| 场景 | 为什么适合 |
|---|---|
| 定时提醒（日报、到期提醒、值班通知） | 任务计划程序重复触发、人工补跑都会生成同样的请求 |
| 有超时重试的程序（第 31 章） | 重发的请求和第一次一样，服务器已经投递过就不再投递 |
| 审批结果通知 | 审批系统回调偶尔会重复触发，同一个结果发两次让人困惑 |

**什么时候不该开**：

| 情况 | 原因 |
|---|---|
| 同样的内容本来就要发多次，例如每 10 分钟提醒一次「服务器 CPU 超过 90%」 | 间隔内第二次起就被拦了，张三看不到后面的提醒。要么不开，要么把间隔调到比 10 分钟短 |
| 想靠它保证「每张单子只通知一次」 | 它最多管 4 小时，内容一变就不认识了。业务上的「发过没有」要记在数据库里（26.6 节、第 30 章） |

## 26.2 接口原始格式

重复检查不是一个新接口，是 `message/send` 请求体里的两个参数。地址和第 8 章一样：

| 项 | 内容 |
|---|---|
| 地址 | `https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN` |
| 方法 | POST，请求体是 JSON |

| 参数 | 必须 | 说明 |
|---|---|---|
| `enable_duplicate_check` | 否 | 是否开启重复消息检查，0 否、1 是，默认 0 |
| `duplicate_check_interval` | 否 | 检查的时间间隔，单位秒，默认 1800（半小时），最长不超过 4 小时（14400 秒） |

来源：[发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)（内容已转述）。官方文档的说法是：开启以后，在一定时间间隔内，**同样内容（请求json）**的消息不会重复收到。

| 要点 | 说明 |
|---|---|
| 「同样」的标准 | 整个请求 JSON 相同，不只是 `content`。接收人、消息类型、`safe`、两个检查参数本身，任何一处不同都算两个请求 |
| 支持哪些消息类型 | 官方文档里 text、image、voice、video、file、textcard、news、mpnews、markdown、小程序通知、模板卡片的参数表都列了这两个参数 |
| 间隔从什么时候算 | 文档没写。按字面理解从「上一次同样的请求」算起（⚠ 未核实） |
| 填了超过 14400 怎么办 | 文档只写「最大不超过 4 小时」，没说超过时是报错还是按 4 小时算（⚠ 未实测）。模拟接口按 4 小时算 |
| 被拦下时返回什么 | 文档没写（⚠ 真实服务器未实测）。模拟接口返回 errcode 0 和第一次的 msgid |

请求示例（本章第 1 步发出的请求体）：

```json
{
  "touser": "zhangsan",
  "msgtype": "text",
  "agentid": 1000002,
  "text": { "content": "3 月 5 日 9:00 销售例会，请准时参加。" },
  "enable_duplicate_check": 1,
  "duplicate_check_interval": 1800
}
```

返回格式和第 8 章一样：`errcode`、`errmsg`、`invaliduser`、`invalidparty`、`invalidtag`、`unlicenseduser`、`msgid`，没有新增「是否重复」的字段。

![重复检查比的是整个请求 JSON](images/ch26-02-怎样判断重复.png)

**两个问题要先想清楚**：

| 问题 | 回答 |
|---|---|
| 服务器怎样比较「JSON 相同」？字段顺序不同算不算同一个？ | 文档没写（⚠ 未核实）。模拟接口把字段排好序再比较，顺序不同也算相同。你的程序每次用同一段代码生成请求，字段顺序本来就一样，不用担心这一点 |
| 被拦下的那一次，程序怎样知道？ | 按模拟接口的规则，返回和正常成功一样，程序分不出来（⚠ 真实服务器未实测）。所以不要在程序里写「被拦了就怎样」的逻辑，只把它当成一道安全网 |

## 26.3 第 1 步：同样的内容连发两次

真实环境里，「重复」是两次运行程序。模拟接口每次运行都会重新启动、忘掉之前的请求，所以这里在一个程序里循环两次，模拟「运行了两次」：两次的请求体一模一样，效果相同。

### 代码

新建项目 `Ch26Demo`，`Program.cs` 整个替换成：

```csharp
// Ch26Demo\Program.cs（第 1 步：打开重复消息检查，同样的内容连发两次）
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

// ② 连发两次，模拟「程序被运行了两次」。两次的请求体一模一样
for (int i = 1; i <= 2; i++)
{
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = "zhangsan",
        msgtype = "text",
        agentid = agentId,
        text = new { content = "3 月 5 日 9:00 销售例会，请准时参加。" },
        enable_duplicate_check = 1,        // 打开重复消息检查
        duplicate_check_interval = 1800,   // 1800 秒（半小时）内，同样的请求只投递一次
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 次发送失败：{result.ToJsonString(json)}"); return; }
    Console.WriteLine($"第 {i} 次：errcode 0，msgid：{result["msgid"]}");
    foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
        if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
}
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-msg\Ch26Demo> dotnet run
第 1 次：errcode 0，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
第 2 次：errcode 0，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求和投递日志（`SHOWMOCK=1` 实测，access_token 的那一行省略）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"3 月 5 日 9:00 销售例会，请准时参加。"},"enable_duplicate_check":1,"duplicate_check_interval":1800}
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会，请准时参加。
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"3 月 5 日 9:00 销售例会，请准时参加。"},"enable_duplicate_check":1,"duplicate_check_interval":1800}
[不重复投递] 与 0 秒前的 MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9 内容相同（间隔 1800 秒内），这次不投递
```

**看到什么算对**：

| 位置 | 看到什么 |
|---|---|
| 程序输出 | 两次都是 errcode 0，**msgid 相同** |
| 模拟接口日志 | 第 1 次 `[收到]`，第 2 次 `[不重复投递]`。张三只收到一条 |

两个请求体逐字相同，所以第 2 次没有投递。日志是模拟接口自己打印的，真实企业里要在张三的手机上数消息条数（⚠ 未实机验证）。

两次返回的 msgid 相同、errcode 都是 0，是**模拟接口的规则**（h_50_message.py 里标了 ⚠）。真实服务器被拦下时返回什么，官方文档没写，用假 token 也测不出来（⚠ 未实测）。所以不要用「msgid 和上次一样」来判断是否被拦。

连真实服务器（✅ 真实服务器）：示例企业 ID 是假的，程序在取 token 时停下：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797465915611670428632578], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

用 curl 带假 access_token 发同样的请求体，返回 40014（✅ 真实服务器）。这说明服务器先检查凭证，带不带重复检查参数都一样：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"3 月 5 日 9:00 销售例会，请准时参加。"},"enable_duplicate_check":1,"duplicate_check_interval":1800}' "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=FAKE"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797465916414942222431972], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| `for (int i = 1; i <= 2; i++)` | 只为演示，模拟「运行了两次」。正式程序里不会自己连发两次 |
| `enable_duplicate_check = 1` | 打开检查。写 1 不写 `true`：文档写的是「0 表示否，1 表示是」，是整数 |
| `duplicate_check_interval = 1800` | 和默认值一样，可以不写。写出来是让看代码的人知道是半小时 |
| 两个参数放在请求体最外层 | 和 `touser`、`msgtype` 同一级，不在 `text` 里面 |
| 匿名对象的属性名直接写下划线 | `JsonSerializerOptions.Web` 转小驼峰时，全小写带下划线的名字原样不变（第 6 章） |

## 26.4 第 2 步：改一个字再发

只要请求 JSON 有一处不同，就是一个新请求。把第 2 次的「5 日」改成「6 日」。`Program.cs` 整个替换成：

```csharp
// Ch26Demo\Program.cs（第 2 步：改一个字再发，重复检查不再拦）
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

// ② 先发原来的通知，再发一条只改了一个字（5 日改成 6 日）的通知
string[] contents =
{
    "3 月 5 日 9:00 销售例会，请准时参加。",
    "3 月 6 日 9:00 销售例会，请准时参加。",
};
for (int i = 1; i <= contents.Length; i++)
{
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = "zhangsan",
        msgtype = "text",
        agentid = agentId,
        text = new { content = contents[i - 1] },
        enable_duplicate_check = 1,        // 打开重复消息检查
        duplicate_check_interval = 1800,   // 1800 秒（半小时）内，同样的请求只投递一次
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 次发送失败：{result.ToJsonString(json)}"); return; }
    Console.WriteLine($"第 {i} 次：errcode 0，msgid：{result["msgid"]}");
    foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
        if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
}
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-msg\Ch26Demo> dotnet run
第 1 次：errcode 0，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
第 2 次：errcode 0，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"3 月 5 日 9:00 销售例会，请准时参加。"},"enable_duplicate_check":1,"duplicate_check_interval":1800}
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会，请准时参加。
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"3 月 6 日 9:00 销售例会，请准时参加。"},"enable_duplicate_check":1,"duplicate_check_interval":1800}
[收到] zhangsan 张三  text  3 月 6 日 9:00 销售例会，请准时参加。
```

两条都投递了，msgid 也不同。这是你想要的：例会改了日期，发一条更正，不该被当成重复拦掉。

反过来说，这也是重复检查的边界：它只认「一字不差」。哪怕只是末尾多一个空格、换了一个标点，服务器都当作新消息（⚠ 真实服务器按官方「同样内容（请求json）」的说法推断，未实测）。

## 26.5 改坏一处试试

改坏 1–3 都改在第 1 步的程序上，每处都用模拟接口实测（`SHOWMOCK=1`，只贴程序输出和投递日志）。

### 改坏 1：忘了写 enable_duplicate_check

删掉 `enable_duplicate_check = 1,` 和 `duplicate_check_interval = 1800,` 两行：

```
第 1 次：errcode 0，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
第 2 次：errcode 0，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
--- mock log
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会，请准时参加。
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会，请准时参加。
```

默认是 0，不检查。张三收到两条。只删 `enable_duplicate_check` 这一行、保留 `duplicate_check_interval` 也一样（模拟接口实测，两行 `[收到]`）：间隔只在开关为 1 时才有意义。真实服务器按文档「开关默认 0」推断相同（⚠ 未实测）。

### 改坏 2：内容里带发送时间

很多人习惯在通知末尾加上发送时间。把内容改成：

```csharp
        text = new { content = $"3 月 5 日 9:00 销售例会，请准时参加。（发送时间 {DateTime.Now:HH:mm:ss.fff}）" },
```

```
第 1 次：errcode 0，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
第 2 次：errcode 0，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
--- mock log
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会，请准时参加。（发送时间 00:03:56.426）
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会，请准时参加。（发送时间 00:03:56.454）
```

两次只差 28 毫秒，内容已经不同了，重复检查拦不住。**开了重复检查的消息，内容里不要放「当前时刻」**，也不要放随机数、自增序号这类每次都变的东西。要写时间，写和业务有关的固定时间：例会时间、单据日期、报表日期（练习 1）。接收人本来就能在手机上看到每条消息的接收时间（⚠ 未实机验证）。

### 改坏 3：两次之间超过了间隔

把间隔改成 1 秒，两次之间等 2 秒：

```csharp
        duplicate_check_interval = 1,      // 改坏：间隔只有 1 秒
    …
    await Task.Delay(2000);   // 改坏：两次之间隔 2 秒
```

```
第 1 次：errcode 0，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
第 2 次：errcode 0，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
--- mock log
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会，请准时参加。
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会，请准时参加。
```

过了间隔，同样的请求照常投递。真实场景是：默认间隔半小时，上午 8:00 发过一次，10:00 有人手工补跑，张三又收到一条。间隔最长只能设 4 小时，所以「今天上午发过，下午又跑了一次」它是挡不住的。

## 26.6 它不能代替什么

把 26.5 的三处改坏连起来看，重复检查的能力边界很清楚：

![重复检查和发送记录各管什么](images/ch26-03-两道防线.png)

| 情况 | 重复检查能不能挡住 | 原因 |
|---|---|---|
| 超时后马上重发 | 能 | 几秒之内，请求一模一样（练习 2） |
| 任务计划程序同一分钟触发两次 | 能 | 同上 |
| 同一天上午、下午各跑一次 | 不能 | 超过 4 小时 |
| 内容里带当前时刻、序号 | 不能 | JSON 每次都不一样 |
| 第二次运行时接收人多了一个（员工表新增了一个人） | 不能 | `touser` 变了，整条请求就不同 |
| 想知道「这张单子发过没有」 | 不能 | 服务器不告诉你，返回里没有「是否重复」 |

业务上的防重复，要靠你自己的数据库：通知表里每条通知有状态（待发送、已发送），发之前查状态，发成功立即改状态（第 30 章）。这是 WebForm 里防止「用户连点两次提交按钮」的老办法，换到了定时程序上。

两样配合起来用：

| 防线 | 挡住什么 |
|---|---|
| 数据库发送记录（第 30 章） | 业务上已经发过的通知，不管隔了多久 |
| 重复消息检查（本章） | 发出去了却没拿到返回、状态没来得及改的那几秒钟 |

第 30 章的程序会同时用这两样。

## 26.7 出错了怎么办

重复检查本身没有专门的错误码，常见问题都表现为「张三收到了两条」或「张三没收到」：

| errcode / 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 开了检查，张三还是收到两条一样的 | 两次请求 JSON 有不同（时间、空格、接收人顺序）；或者隔了超过间隔 | 打印两次的请求体比一比；内容里去掉当前时刻 | 模拟接口；⚠ 真实服务器未实测 |
| 只写了 `duplicate_check_interval` | 开关默认 0 | 加上 `enable_duplicate_check = 1` | 模拟接口；⚠ 真实服务器未实测 |
| 每 10 分钟的告警，张三只收到第一条 | 间隔 1800 秒内同样内容被拦 | 告警类消息不开检查，或间隔设成 300 秒 | 模拟接口；⚠ 真实服务器未实测 |
| `duplicate_check_interval` 填了 86400（1 天） | 超过 4 小时上限 | 不要超过 14400。超过时报错还是按 4 小时算，文档没写 | ⚠ 未实测 |
| 40014 不合法的 access_token | token 不对 | 见第 5 章 | ✅ 真实服务器 |
| 41001 缺少 access_token 参数 | 地址里没带 token | 见第 5 章 | ✅ 真实服务器 |

---

## 🧱 类比

重复检查像公司前台收快递时的一个习惯：半小时内同一个快递员送来一个**面单一模一样**的包裹，前台说「这个刚收过了」，不再往楼上送。

| 前台 | 企业微信 |
|---|---|
| 面单一模一样才认 | 请求 JSON 一模一样才认 |
| 只记得最近半小时 | 默认 1800 秒，最长 4 小时 |
| 面单上多写了一个字，就当新包裹 | 内容改一个字，就是新消息 |
| 前台不会打电话告诉寄件人「你寄重了」 | 返回里没有「是否重复」 |

用 SQL Server 对照：重复检查像一张只保留 4 小时数据的表上的唯一索引，键是整个请求 JSON；你自己的通知表加「状态」列，才是按通知编号的业务主键约束。前者挡住「同一条 INSERT 执行了两次」，后者挡住「同一张单子录入了两次」。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 开了检查，补跑时还是重复了 | 内容里带了 `DateTime.Now`，每次都不同 | 内容只写业务时间（单据日期、例会时间） |
| 以为开了检查就不用记发送状态 | 它最多 4 小时，不告诉你被拦了没有 | 状态记在数据库里（第 30 章），检查只当安全网 |
| 每天定时的告警，只有第一条到了 | 间隔内同样内容被拦 | 告警、心跳这类「本来就要重复发」的消息不要开 |
| 一次发给 `zhangsan\|lisi`，补跑时成了 `lisi\|zhangsan` | 接收人顺序变了，JSON 不同（模拟接口按字符串比较；真实服务器 ⚠ 未实测） | 从数据库读接收人时加 `ORDER BY`（第 14 章），每次顺序一致 |
| 看到 msgid 和上次一样，写日志「被拦截」 | 这是模拟接口的规则，真实服务器未实测 | 不要靠 msgid 判断是否重复 |

## 🎯 动手练习

### 练习 1：日报提醒里写日期，不写时刻

改第 1 步：内容写成「2026-12-17 的销售日报已生成，请在 10:00 前查看。」，其中日期用程序里的「今天」生成；间隔设成最长的 4 小时。连发两次，模拟任务计划程序同一天上午触发了两次。

**验收标准**：

- 内容里的日期是运行当天，不带时分秒；
- 模拟接口日志里第 1 次 `[收到]`，第 2 次 `[不重复投递]`；
- 能说出：第二天运行时为什么照常发出。

### 练习 2：超时以后重发一次

网络慢时，服务器已经投递了，返回却迟迟不到。模拟接口有一个开关演示这种情况：`MOCK_SLOW_REPLY=1` 让第 1 个 `message/send` 请求先投递、再等 3 秒才回复（本书新加的开关，见 `tools/mock/h_61_slow_reply.py`）。

写一个程序：`HttpClient` 等 2 秒拿不到返回就算超时，超时就重发一次，最多发两次。

**验收标准**：

- 程序输出「第 1 次：等了 2 秒没有返回（超时）」，然后「已发送，msgid：…」；
- 开了重复检查：模拟接口日志里只有一行 `[收到]`，另一次是 `[不重复投递]`；
- 去掉 `enable_duplicate_check` 再跑：日志里有两行 `[收到]`，张三收到两条。

卡住了看文末参考答案。

## 📌 一句话总结

重复检查按整个请求 JSON 拦，最长 4 小时；业务防重复靠数据库。

## 下一章

下一章讲 `message/send` 的另一个开关 `enable_id_trans`：消息里写成员账号，接收人看到的是姓名：[第 27 章 消息里显示成员姓名](ch27-id-trans.md)。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

思路：「今天」用 `DateTime.Today`，格式化成 `yyyy-MM-dd`，同一天里生成的内容都一样；间隔写 14400（4 小时）。

```csharp
// Ch26Demo\Program.cs（练习 1：日报提醒里写日期，不写时刻）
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

// ② 连发两次，模拟任务计划程序同一天触发了两次。
//    内容里只写日期：同一天里两次生成的内容一样，重复检查能拦住；第二天日期变了，照常发出
string content = $"{DateTime.Today:yyyy-MM-dd} 的销售日报已生成，请在 10:00 前查看。";
for (int i = 1; i <= 2; i++)
{
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = "zhangsan",
        msgtype = "text",
        agentid = agentId,
        text = new { content = content },
        enable_duplicate_check = 1,        // 打开重复消息检查
        duplicate_check_interval = 14400,  // 最长 4 小时，覆盖「上午重跑了一次」
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 次发送失败：{result.ToJsonString(json)}"); return; }
    Console.WriteLine($"第 {i} 次：errcode 0，msgid：{result["msgid"]}");
    foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
        if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
}
```

模拟接口实测（`SHOWMOCK=1`，运行日期 2026-12-17）：

```
第 1 次：errcode 0，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
第 2 次：errcode 0，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
--- mock log
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"2026-12-17 的销售日报已生成，请在 10:00 前查看。"},"enable_duplicate_check":1,"duplicate_check_interval":14400}
[收到] zhangsan 张三  text  2026-12-17 的销售日报已生成，请在 10:00 前查看。
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"2026-12-17 的销售日报已生成，请在 10:00 前查看。"},"enable_duplicate_check":1,"duplicate_check_interval":14400}
[不重复投递] 与 0 秒前的 MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9 内容相同（间隔 14400 秒内），这次不投递
```

第二天日期变成 2026-12-18，内容不同；而且距离上一次已经超过 4 小时。两个原因都会让它照常发出，这正是你想要的。

注意：这只能挡住 4 小时以内的重复。8:00 发过、13:00 又补跑一次，还是会收到两条，要靠第 30 章的状态列。

### 练习 2 参考答案

思路：`HttpClient` 的 `Timeout` 设成 2 秒，超时时 `PostAsJsonAsync` 抛 `TaskCanceledException`。请求体放进变量 `body`，第一次和重发用同一个对象，保证两次 JSON 一样。

```csharp
// Ch26Demo\Program.cs（练习 2：超时以后重发一次，靠重复检查避免张三收到两条）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 等 2 秒拿不到返回就算超时（HttpClient 默认等 100 秒，这里改短是为了演示）
var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/"), Timeout = TimeSpan.FromSeconds(2) };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 请求体先放进变量：重发时用同一个对象，保证两次的 JSON 一字不差
var body = new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "3 月 5 日 9:00 销售例会，请准时参加。" },
    enable_duplicate_check = 1,
    duplicate_check_interval = 1800,
};

JsonNode? result = null;
for (int attempt = 1; attempt <= 2 && result == null; attempt++)
{
    try
    {
        var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
        result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    }
    catch (TaskCanceledException)
    {
        // 超时：不知道服务器有没有收到、有没有投递，只能重发
        Console.WriteLine($"第 {attempt} 次：等了 2 秒没有返回（超时）");
    }
}
if (result == null) { Console.WriteLine("重发后还是超时，停下来人工查"); return; }

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

运行（`MOCK_SLOW_REPLY=1`，`SHOWMOCK=1`，模拟接口实测）：

```
第 1 次：等了 2 秒没有返回（超时）
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
--- mock log
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"3 月 5 日 9:00 销售例会，请准时参加。"},"enable_duplicate_check":1,"duplicate_check_interval":1800}
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会，请准时参加。
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"3 月 5 日 9:00 销售例会，请准时参加。"},"enable_duplicate_check":1,"duplicate_check_interval":1800}
[不重复投递] 与 1 秒前的 MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9 内容相同（间隔 1800 秒内），这次不投递
```

第 1 次的请求服务器已经处理了（日志里有 `[收到]`），只是回复晚了；程序等不及，又发了一次，第 2 次被重复检查拦下。张三只收到一条。

去掉 `enable_duplicate_check = 1,` 和 `duplicate_check_interval = 1800,` 两行再跑（模拟接口实测）：

```
第 1 次：等了 2 秒没有返回（超时）
已发送，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
--- mock log
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会，请准时参加。
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会，请准时参加。
```

张三收到两条。程序拿到的是第 2 次的 msgid，第 1 条的 msgid 它根本不知道，以后想撤回（第 28 章）也撤不回那一条。

| 写法 | 为什么 |
|---|---|
| `Timeout = TimeSpan.FromSeconds(2)` | 只为演示。`HttpClient` 默认 100 秒，正式程序用 10–30 秒比较合适（⚠ 合适的值和你的网络有关，未实测） |
| `catch (TaskCanceledException)` | .NET 里 `HttpClient` 超时抛的是这个异常 |
| `attempt <= 2 && result == null` | 拿到返回就停；最多发两次，不无限重试 |
| 重发用同一个 `body` | 请求 JSON 一样，重复检查才认得出 |
