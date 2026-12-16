# 第 29 章 发送频率限制

## 这一章解决什么问题

第 19–28 章每次只发一条消息。到了第 30 章，程序要从数据库里读出一批通知，一条接一条发到各个群。批量发送时有两件事要先弄清楚：

1. 企业微信按「**人次**」限制每分钟能发多少，群越大，额度用得越快；
2. 每个成员每分钟最多收同一个应用 200 条，超出的消息**被丢弃，接口却返回成功**。程序和日志里都看不出来。

第 2 条是这一章的重点：它不报错，所以没法靠判断 errcode 来发现，只能在发送时自己控制速度。这一章讲清三条限制怎么算，写一个按群人数自动等待的批量发送程序，再加上遇到 45009 时等 60 秒重发。

## 开始之前

- 前面几章你已经会了：
  - 第 6 章：判断 errcode；
  - 第 11 章：`appchat/get` 查群成员；
  - 第 19 章：`appchat/send` 发文本消息。
- 本章往模拟接口里已有的群 `proj2026`（3 人）和 `notice01`（3 人）发消息。王五在两个群里都在，正好用来说明「按人算」。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：45 分钟，其中第 2 步的程序要等 60 秒。

本章的新概念有两个：**人次**（发一条消息给几个人就算几人次）、**被丢弃不报错**（超出成员限额的消息不下发，接口照样返回 0）。

---

## 29.1 三条限制

**白话定义**：频率限制（rate limit）是企业微信给发消息设的上限，防止程序出错时短时间内把大量消息推到员工手机上。往群里发消息有三条，前两条按企业算，第三条按每个成员算：

![往群里发消息的三条限制](images/ch29-01-三条限制.png)

| 限制 | 数字 | 超过以后 | 来源 |
|---|---|---|---|
| ① 每个企业每分钟 | 所有应用加起来不超过 2 万人次 | 接口返回 45009，拦截 60 秒 | 90248、90312 |
| ② 每个企业每小时 | 未认证或小型企业 15 万人次，中型 35 万，大型 70 万 | 拦截 60 分钟（⚠ 返回的错误码未实测，应该也是 45009） | 90248 |
| ③ 每个成员 | 在群里收到同一个应用的消息不超过每分钟 200 条、每天 1 万条 | **消息被丢弃，接口不报错** | 90248、90312 |

来源：[应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)、[访问频率限制](https://developer.work.weixin.qq.com/document/path/90312)（内容已转述）。

两篇文档有一处不一致：90312 写的是每企业每小时不超过 30 万人次，没有按企业规模分档；90248 按规模分成 15 万、35 万、70 万（⚠ 未核实以哪个为准，按小的 15 万规划最稳妥）。拦截时长取自 90312：按分钟拦截的屏蔽 60 秒，按小时的屏蔽 60 分钟，按天的屏蔽一天。

**容易混淆的一条**：90312 里还有「发送应用消息频率：每应用对同一个成员不超过 30 次/分钟、1000 次/小时」。那是 `message/send`（应用消息直接发给个人，第 1 章 1.4 节）的限制，不是群聊。群聊按上表的 200 条/分。

**用在什么场景**：

| 场景 | 要不要关心 |
|---|---|
| 每天早上往几个群各发一条日报 | 基本碰不到，但写批量程序时照样加等待 |
| 第 30 章：业务系统一次积压了几百条通知，程序一口气发完 | 要。同一个群连发几百条，群里每个人都会超过 200 条/分 |
| 往几十个 500 人以上的大群同时发通知 | 要算人次：每个 2000 人的群发一条就是 2000 人次，一分钟只能发 10 条 |
| 程序出了 bug，在循环里反复发同一条 | 限制会拦住一部分，但成员手机上已经收到了 200 条。程序要自己防住 |

**什么时候不该用「加等待」解决**：

| 情况 | 更合适的做法 |
|---|---|
| 一分钟内要给同一个群发几十条通知 | 合并成一条（例如用 markdown 列出 10 条通知，第 21 章），既省额度，成员也不会被刷屏 |
| 每天要给同一批人发上万条 | 这是设计问题，不是速度问题。官方在 45009 的说明里也提醒：一个成员一天收到大量推送，体验不好 |
| 遇到 45009 就马上重发，一直重发 | 拦截期间每次都是 45009（29.7 改坏 2） |

## 29.2 「人次」怎么算

**白话定义**：人次（person-time）是「收到消息的人数」的累计。往一个 100 人的群发 1 条，100 个人各收到 1 条，算 100 人次；发 2 条算 200 人次。

![「人次」怎么算：群里有几个人，发 1 条就算几人次](images/ch29-02-人次怎么算.png)

两种额度按不同的方式数：

| 额度 | 数什么 | 图里的例子 |
|---|---|---|
| 企业的 2 万人次/分 | 所有群的「群人数 × 条数」加起来 | proj2026 发 1 条（3 人次）+ notice01 发 2 条（6 人次）= 9 人次 |
| 成员的 200 条/分 | 每个人收到的条数，不管来自哪个群 | 王五两个群都在，收到 1 + 2 = 3 条 |

官方文档举的例子（90248，内容已转述）：应用建了两个群，张三在两个群里，往第一个群发 1 条、第二个群发 2 条，张三累计收到 3 条。

用这两个算法推一下，发送速度的上限是多少：

| 情况 | 按企业 2 万人次/分 | 按成员 200 条/分 | 起作用的是 |
|---|---|---|---|
| 3 人的群（proj2026） | 每分钟 6666 条 | 每分钟 200 条 | 成员限制：每条至少隔 0.3 秒 |
| 100 人的群 | 每分钟 200 条 | 每分钟 200 条 | 两个一样 |
| 300 人的群 | 每分钟 66 条 | 每分钟 200 条 | 企业限制：每条至少隔 0.9 秒 |
| 2000 人的群（上限） | 每分钟 10 条 | 每分钟 200 条 | 企业限制：每条至少隔 6 秒 |

规律：**群在 100 人以内，看成员限制；超过 100 人，看企业限制**。写成公式就是每条之间至少隔 `max(300, 群人数 × 3)` 毫秒：

| 公式里的数 | 怎么来的 |
|---|---|
| 300 | 60000 毫秒 ÷ 200 条，成员限制 |
| 群人数 × 3 | 60000 毫秒 × 群人数 ÷ 20000 人次，企业限制 |

这个间隔是**刚好不超**的值。2 万人次是全企业所有应用共用的，你的程序不能一个人用光，所以第 1 步再乘 2，只用一半额度。

## 29.3 被丢弃却不报错

第 ③ 条限制的处理方式和前两条不一样：超出的消息**不下发**，接口照样返回 `{"errcode":0,"errmsg":"ok"}`。

![同一分钟里给王五发了 250 条：后 50 条被丢弃，接口照样返回 0](images/ch29-03-被丢弃不报错.png)

这意味着：

| 你平时靠的办法 | 对这条限制有没有用 |
|---|---|
| 判断 errcode（第 6 章） | 没用，errcode 是 0 |
| 发送记录表里记「成功」（第 30 章） | 记下的是「成功」，其实成员没收到 |
| 遇到错误重试（第 2 步） | 没有错误，不会触发重试 |
| **发送时控制速度，从源头上不超** | 有用，这是唯一能做的 |

为什么企业微信这样设计？官方文档的原话是「出于对成员的保护」（90248）。它要保护的是员工的手机不被刷屏，所以多出来的消息直接不推；而对调用方来说，这次调用本身是合法的，所以不报错。⚠ 这是按文档的推测，丢弃的具体规则（按自然分钟还是滑动 60 秒、从第几条开始丢）未核实。

**本书的模拟接口演示不了丢弃**：模拟接口不模拟「手机收没收到」，所有消息都返回 0（29.7 改坏 3 会看到 250 条全部「成功」）。真实企业里怎样确认丢弃，只能看成员手机上的消息条数，⚠ 未实机验证。

只要每条之间至少隔 0.3 秒，**不管发到几个群**，同一个人一分钟最多收到 200 条：程序是一条一条按顺序发的，一分钟内整个程序最多发 200 条，任何人收到的都不会比这更多。这就是第 1 步把 300 毫秒当下限的原因。

每天 1 万条的限制也用同一个思路：按 0.6 秒一条不停地发，100 分钟就会发满 1 万条。正常的通知量远到不了，但第 31 章定时运行的程序如果有 bug、每 5 分钟把全部通知重发一遍，是可能碰到的。

## 29.4 接口原始格式

本章不涉及新接口，用的是第 11 章的 `appchat/get` 和第 19 章的 `appchat/send`。超过企业的每分钟、每小时限制时，返回第 6 章的错误格式：

```json
{
  "errcode": 45009,
  "errmsg": "api freq out of limit, hint: [...], from ip: ..., more info at https://open.work.weixin.qq.com/devtool/query?e=45009"
}
```

| 字段 | 说明 |
|---|---|
| errcode | 45009，全局错误码文档里的说明是「接口调用超过限制」 |
| errmsg | ⚠ `api freq out of limit` 是模拟接口的写法，真实服务器的原文未核实（要真的触发限制才能看到，不应该故意去压企业微信的服务器） |

全局错误码文档里 45009 的帮助还有几条和本章有关（[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述）：

| 要点 | 内容 |
|---|---|
| 解除时间 | 拦截时长一般和限制的时长相同，分钟级的限制 1 分钟后自动解除 |
| 什么时候重试 | 只有系统失败才需要重试，其他错误码应该先查原因 |
| 发消息 | 要控制合理的调用量，一个成员一天收到大量推送，体验不好 |
| `debug=1` | 地址里加了 `debug=1` 时频率限制很小，每分钟只有 5 次，上线前要去掉 |

## 29.5 第 1 步：批量发送时加等待

程序先用 `appchat/get` 查群人数，按 29.2 节的公式算出每条之间等多久，然后连续发 5 条，打印用时和累计人次。

### 建项目

```
PS D:\wecom-chat> dotnet new console -n Ch29Demo
```

（在 VS 2026 里建项目的步骤见第 4 章，⚠ VS 界面操作未实机验证。）

### 代码

```csharp
// Ch29Demo\Program.cs（第 1 步：连续发 5 条，每条之间按群人数等待）
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
var watch = Stopwatch.StartNew();

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先查群里有几个人（第 11 章）：往这个群发一条消息，就算这么多「人次」
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
int members = chat["chat_info"]!["userlist"]!.AsArray().Count;

// ③ 每条之间等多久：
//    每个成员每分钟最多收 200 条   → 至少隔 60000 / 200 = 300 毫秒
//    每个企业每分钟最多 2 万人次   → 一条算 members 人次，至少隔 60000 × members / 20000 = members × 3 毫秒
//    两个取大的，再乘 2，给同一企业的其他程序留一半额度
int waitMs = Math.Max(300, members * 3) * 2;
Console.WriteLine($"{chatId} 有 {members} 人，每条算 {members} 人次，每条之间等 {waitMs} 毫秒");

// ④ 连续发 5 条
int total = 5;
int personTimes = 0;
for (int i = 1; i <= total; i++)
{
    var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = chatId,
        msgtype = "text",
        text = new { content = $"第 {i}/{total} 条：设备巡检提醒，请在今天下班前填写巡检表" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 条发送失败：{result.ToJsonString()}"); return; }

    personTimes += members;
    Console.WriteLine($"[{watch.Elapsed.TotalSeconds:F1} 秒] 第 {i} 条已发，累计 {personTimes} 人次");
    if (i < total) await Task.Delay(waitMs);   // 最后一条发完不用再等
}
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-chat\Ch29Demo> dotnet run
proj2026 有 3 人，每条算 3 人次，每条之间等 600 毫秒
[0.1 秒] 第 1 条已发，累计 3 人次
[0.7 秒] 第 2 条已发，累计 6 人次
[1.3 秒] 第 3 条已发，累计 9 人次
[1.9 秒] 第 4 条已发，累计 12 人次
[2.5 秒] 第 5 条已发，累计 15 人次
```

每两条之间隔 0.6 秒，和算出来的一样。模拟接口在本机，几乎不耗时；连真实服务器时还要加上每次请求的往返时间。在沙箱（美国）用 curl 连真实服务器实测，每次 `appchat/send` 往返 0.64 ~ 1.3 秒（✅ 真实服务器，带假 token）；国内网络会快一些（⚠ 未实测）。⚠ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `chat["chat_info"]!["userlist"]!.AsArray().Count` | 群成员人数（第 11 章）。发一条就是这么多人次 |
| `Math.Max(300, members * 3)` | 29.2 节的公式：成员限制要求的 300 毫秒和企业限制要求的 `人数 × 3` 毫秒，取大的 |
| `* 2` | 只用一半额度，另一半留给同一企业的其他应用和程序 |
| `personTimes += members` | 每成功发一条，累计人次加上群人数。第 30 章发很多群时可以用它估算 |
| `if (i < total) await Task.Delay(waitMs)` | 每条发完等一会儿。最后一条后面不用等 |
| `Stopwatch` | 计时，方便看出等待确实生效了 |

查群人数要多调一次 `appchat/get`。如果你的数据库里存了群人数（第 12 章），也可以直接从库里读；第 30 章发多个群时，每个群查一次就够，不用每条都查。

## 29.6 第 2 步：遇到 45009 等 60 秒再发

加了等待，正常情况下不会超过限制。但 2 万人次是全企业共用的，别的应用同一分钟也在大量发送时，你的程序仍可能遇到 45009。被拦下的这一条**没有发出去**，可以放心重发。按官方说明，分钟级的拦截 60 秒后解除，所以等 60 秒再发一次。

`Program.cs` 整个替换成：

```csharp
// Ch29Demo\Program.cs（第 2 步：遇到 45009 等 60 秒，再发这一条一次）
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
var watch = Stopwatch.StartNew();

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 查群人数，算等待时间（同第 1 步）
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
int members = chat["chat_info"]!["userlist"]!.AsArray().Count;
int waitMs = Math.Max(300, members * 3) * 2;

int total = 5;
for (int i = 1; i <= total; i++)
{
    var body = new
    {
        chatid = chatId,
        msgtype = "text",
        text = new { content = $"第 {i}/{total} 条：设备巡检提醒，请在今天下班前填写巡检表" },
    };
    var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", body, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 45009：按分钟的频率拦截，60 秒后解除。被拦下的这一条没有发出去，等够了再发一次
    if ((int)result!["errcode"]! == 45009)
    {
        Console.WriteLine($"[{watch.Elapsed.TotalSeconds:F0} 秒] 第 {i} 条：发送太频繁（45009），等 60 秒后重发");
        await Task.Delay(TimeSpan.FromSeconds(60));
        resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", body, json);
        result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    }

    // 重发以后还不是 0，按第 6 章的写法结束
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 条发送失败：{result.ToJsonString()}"); return; }
    Console.WriteLine($"[{watch.Elapsed.TotalSeconds:F0} 秒] 第 {i} 条已发");
    if (i < total) await Task.Delay(waitMs);
}
```

### 运行结果

不打开任何开关时（模拟接口实测），5 条都正常发出，45009 那段代码不会执行：

```
[0 秒] 第 1 条已发
[1 秒] 第 2 条已发
[1 秒] 第 3 条已发
[2 秒] 第 4 条已发
[2 秒] 第 5 条已发
```

方括号里的秒数四舍五入到整数，所以有两条显示同一个秒数。

为了看到重发的效果，打开模拟接口的两个开关：`MOCK_RATE_LIMIT=3`（除 gettoken 外最多调用 3 次，超过返回 45009）和 `MOCK_RATE_WINDOW=60`（每 60 秒重新计数，模拟「拦截 60 秒后解除」）。程序先调了 1 次 `appchat/get`，所以发第 3 条时超限（模拟接口实测）：

```
[0 秒] 第 1 条已发
[1 秒] 第 2 条已发
[1 秒] 第 3 条：发送太频繁（45009），等 60 秒后重发
[61 秒] 第 3 条已发
[62 秒] 第 4 条已发
[62 秒] 第 5 条已发
```

等了 60 秒，第 3 条重发成功，后面两条接着发完，5 条一条没少。

⚠ 真实服务器的 45009 未实测：要一分钟内发出 2 万人次以上才能触发，沙箱里没有真实企业，也不应该故意去压企业微信的服务器。

### 拆解

| 代码 | 作用 |
|---|---|
| `var body = new { … }` | 请求体先放进变量，第一次发和重发用同一个，保证重发的内容一样 |
| `== 45009` | 只对频率限制重发。其他错误码（群不存在、内容为空）重发也没用 |
| `Task.Delay(TimeSpan.FromSeconds(60))` | 分钟级的拦截 60 秒后解除，所以等满 60 秒 |
| 重发后用标准判断 | 只重发一次。还是失败，说明可能是按小时的拦截（要等 60 分钟），程序停下，人来查 |

**45009 和丢弃的区别**：45009 是企业额度用完，消息没有被接收，接口告诉你了，重发即可；成员超过 200 条/分时消息被接收了但不推给这个人，接口不告诉你，重发也补不回来（还会让他收到更多）。所以第 2 步的重发只是兜底，第 1 步的等待才是主要手段。

## 29.7 改坏一处试试

### 改坏 1：不加等待连续发

把第 1 步里的 `if (i < total) await Task.Delay(waitMs);` 这一行删掉。

模拟接口的 `MOCK_RATE_LIMIT` 是按调用次数算的，不看时间。为了让「发得快才超限」这件事在本机上看得见，把限制缩小成「每 1 秒最多 3 次」：`MOCK_RATE_LIMIT=3`、`MOCK_RATE_WINDOW=1`。这是真实限制（每分钟 2 万人次）的缩小版，只用来对比有没有等待。

先用没改过的第 1 步运行（模拟接口实测），每条隔 0.6 秒，每秒最多 2 次调用，5 条全部发出：

```
proj2026 有 3 人，每条算 3 人次，每条之间等 600 毫秒
[0.1 秒] 第 1 条已发，累计 3 人次
[0.7 秒] 第 2 条已发，累计 6 人次
[1.3 秒] 第 3 条已发，累计 9 人次
[1.9 秒] 第 4 条已发，累计 12 人次
[2.5 秒] 第 5 条已发，累计 15 人次
```

删掉等待后运行（模拟接口实测）：

```
proj2026 有 3 人，每条算 3 人次，每条之间等 600 毫秒
[0.1 秒] 第 1 条已发，累计 3 人次
[0.1 秒] 第 2 条已发，累计 6 人次
第 3 条发送失败：{"errcode":45009,"errmsg":"api freq out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45009"}
```

同一秒内的第 4 次调用（get 1 次 + send 3 次）被拦下。真实服务器的阈值大得多，道理一样：发得越快，越容易在一个时间窗口里用完额度。

### 改坏 2：等的时间不够

把第 2 步的 `TimeSpan.FromSeconds(60)` 改成 `TimeSpan.FromSeconds(5)`（提示文字也改成「等 5 秒」），`MOCK_RATE_LIMIT=3`、`MOCK_RATE_WINDOW=60` 运行（模拟接口实测）：

```
[0 秒] 第 1 条已发
[1 秒] 第 2 条已发
[1 秒] 第 3 条：发送太频繁（45009），等 5 秒后重发
第 3 条发送失败：{"errcode":45009,"errmsg":"api freq out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45009"}
```

拦截还没解除，重发还是 45009，程序停下。分钟级的拦截要等满 60 秒。

### 改坏 3：同一个群连发 250 条，不等待

把第 1 步的 `int total = 5;` 改成 `int total = 250;`，并删掉等待那一行，不打开任何开关运行（模拟接口实测，中间省略）：

```
proj2026 有 3 人，每条算 3 人次，每条之间等 600 毫秒
[0.1 秒] 第 1 条已发，累计 3 人次
[0.1 秒] 第 2 条已发，累计 6 人次
[0.1 秒] 第 3 条已发，累计 9 人次
……
[0.2 秒] 第 249 条已发，累计 747 人次
[0.2 秒] 第 250 条已发，累计 750 人次
```

250 条在 0.2 秒内全部「已发」，每一条的 errcode 都是 0。750 人次离企业的 2 万人次还很远，不会触发 45009。

但换到真实企业，张三、李四、王五每人在这一分钟里收到 250 条，**超过 200 条的那 50 条会被丢弃**（按 90248 的说明推断，⚠ 未实机验证）。程序的输出和这里完全一样，看不出任何问题。这就是 29.3 节说的「被丢弃不报错」。加上等待（0.6 秒一条），250 条要 2.5 分钟发完，每分钟 100 条，不会被丢弃。

### 真实服务器（✅ 真实服务器）

用 curl 带假 access_token 连发 5 次 `appchat/send`，每次都是 40014（凭证先检查，碰不到频率限制）：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"chatid":"proj2026","msgtype":"text","text":{"content":"x"}}' "https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=abc123"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797456519194832796626193], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

本章 4 个程序直接连真实服务器运行，都在取 token 时得到 40013（示例企业 ID 是假的），✅ 真实服务器实测。

## 29.8 出错了怎么办

| errcode / 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 45009 接口调用超过限制 | 企业每分钟 2 万人次或每小时的额度用完（所有应用共用） | 等 60 秒重发一次（第 2 步）；加大等待；大群通知错开时间 | 模拟接口；⚠ 真实服务器未实测 |
| 重发后还是 45009 | 等得不够；或者是按小时的拦截 | 分钟级等满 60 秒；小时级要等 60 分钟，先停下查是哪个程序在大量发 | ✅ 模拟接口 |
| 程序一分钟只发了几条就 45009 | 地址里带了 `debug=1`，每分钟只有 5 次 | 去掉 `debug=1` | ⚠ 未实测（取自全局错误码文档） |
| 返回 0，成员说少收了消息 | 这个人一分钟内收到同一个应用超过 200 条（几个群加起来），超出的被丢弃 | 每条至少隔 0.3 秒；同一个群的多条通知合并成一条 | ⚠ 未实机验证（取自 90248） |
| 返回 0，成员当天后来的消息都没收到 | 这个人当天收到同一个应用超过 1 万条 | 查程序是不是在重复发送 | ⚠ 未实机验证（取自 90248） |
| 45033 接口并发调用超过限制 | 同时发了很多请求（多线程、`Task.WhenAll`） | 改成一条一条按顺序发 | ⚠ 未实测 |
| 40014 / 41001 | access_token 不对 / 没带 | 见第 4 章 | ✅ 真实服务器 |

---

## 🧱 类比

两种额度很像快递公司和小区快递柜：

| 快递 | 企业微信 |
|---|---|
| 快递公司每分钟最多收多少**件**，一个寄给 300 户的团购算 300 件 | 企业每分钟 2 万人次，300 人的群发一条算 300 人次 |
| 收件点满了，柜台直接说「今天不收了」，你知道被拒了 | 45009，接口告诉你 |
| 每户的快递格一分钟最多放 200 件，再多的直接扔掉，但寄件单上照样写「已投递」 | 成员每分钟 200 条，超出被丢弃，接口返回 0 |
| 发货员按间隔一件一件发，不一次倒一车 | `Task.Delay(waitMs)` |

用 SQL Server 对照：45009 像 `INSERT` 违反约束直接报错，事务回滚，你可以改了再插；被丢弃像有一个 `INSTEAD OF INSERT` 触发器，把超出的行悄悄扔掉，`@@ROWCOUNT` 还告诉你插入成功。后一种只能在插入前自己控制。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 发送记录全是成功，成员说没收到 | 超过 200 条/分被丢弃，接口不报错 | 发送时加等待，每条至少 0.3 秒 |
| 只算了一个群，没想到同一个人在几个群里 | 成员限额按人算，几个群的消息都算他的 | 程序按顺序发、每条隔 0.3 秒以上，就不用逐人去算 |
| 小群发得很快没事，换成 2000 人大群就 45009 | 人次按群人数算，大群一条就是 2000 人次 | 按 `群人数 × 3` 毫秒算等待（第 1 步） |
| 用 `Task.WhenAll` 并发发给 50 个群 | 并发会一瞬间用掉额度，还可能 45033 | 按顺序一条一条发 |
| 遇到 45009 用 `while` 循环马上重发，日志刷了几百行 | 拦截期间每次都失败 | 等满 60 秒，只重发一次 |
| 把通知表里 30 条通知分成 30 条消息发到同一个群 | 刷屏，也更容易碰到限制 | 合并成一条 markdown（第 21 章） |

## 🎯 动手练习

### 练习 1：算人次

写一个程序：

1. 先按题目的数字算：给 5 个 300 人的群各发 1 条，是多少人次；按每分钟 2 万人次，一分钟内最多能这样发几轮。
2. 再用模拟接口里的两个真实的群 proj2026 和 notice01 算：各发 1 条是多少人次；每个成员各收到几条。

**验收标准**：

- 输出 `5 × 300 = 1500 人次`，最多 13 轮；
- 两个群各发 1 条共 6 人次；
- 王五收到 2 条，其他人各 1 条。

### 练习 2：每发 10 条暂停一次

往 proj2026 发 25 条，每发 10 条暂停一次。暂停多久？先算一算：每发 10 条暂停 1 秒够不够？然后选一个能保证每个成员每分钟不超过 200 条的暂停时间。

**验收标准**：

- 程序输出两次「已发 N 条，暂停 X 秒」（第 10、20 条后），最后输出「共发 25 条」；
- 能说出暂停 1 秒时每分钟大约发多少条、为什么不够；
- 选的暂停时间能让每分钟不超过 200 条。

卡住了看文末参考答案。

## 📌 一句话总结

人次按群人数算，成员超 200 条/分会被静默丢弃，发送时必须自己加等待。

## 下一章

各种消息和发送限制都讲完了。第 30 章进入综合实战：从数据库的通知表里读出待发通知，找到对应的群发出去，并把结果写进发送记录表：[第 30 章 从数据库读通知发到对应的群](ch30-notice-to-chats.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：企业额度按「群人数 × 条数」累加；成员额度按人数，用 `Dictionary<string, int>` 给每个账号计数，同一个人在两个群里就加两次。

```csharp
// Ch29Demo\Program.cs（练习 1：算人次，以及每个成员收到几条）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

// 先用题目里的数字算一遍：5 个 300 人的群，各发 1 条
int groups = 5, size = 300;
int perRound = groups * size;
Console.WriteLine($"5 个 300 人的群各发 1 条：{groups} × {size} = {perRound} 人次");
Console.WriteLine($"每分钟 2 万人次以内，最多发 {20000 / perRound} 轮（{20000 / perRound * groups} 条）");
Console.WriteLine();

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 再用真实的群算：proj2026 和 notice01 各发 1 条
string[] chatIds = { "proj2026", "notice01" };
int personTimes = 0;
var received = new Dictionary<string, int>();   // 每个成员会收到几条

foreach (var chatId in chatIds)
{
    var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
    if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
    var userlist = chat["chat_info"]!["userlist"]!.AsArray();

    personTimes += userlist.Count;
    Console.WriteLine($"{chatId}：{userlist.Count} 人 → {userlist.Count} 人次");
    foreach (var u in userlist)
    {
        string userId = (string)u!;
        received[userId] = received.GetValueOrDefault(userId) + 1;
    }
}
Console.WriteLine($"两个群各发 1 条，共 {personTimes} 人次");

// ③ 「每人每分钟 200 条」是按人算的：在两个群里的人，两个群的消息都算他的
foreach (var (userId, count) in received.OrderByDescending(x => x.Value))
    Console.WriteLine($"  {userId} 收到 {count} 条");
```

模拟接口实测输出：

```
5 个 300 人的群各发 1 条：5 × 300 = 1500 人次
每分钟 2 万人次以内，最多发 13 轮（65 条）

proj2026：3 人 → 3 人次
notice01：3 人 → 3 人次
两个群各发 1 条，共 6 人次
  wangwu 收到 2 条
  zhangsan 收到 1 条
  lisi 收到 1 条
  zhaoliu 收到 1 条
  sunqi 收到 1 条
```

`20000 / 1500` 是整数除法，结果 13（13.3 去掉小数）。13 轮 × 1500 = 19500 人次，第 14 轮就超过 2 万了。`received.GetValueOrDefault(userId)` 在字典里还没有这个账号时返回 0，省掉一个 `ContainsKey` 判断。

### 练习 2 参考答案

思路：先算暂停 1 秒够不够。10 条本身几乎瞬间发完（模拟接口上 0.1 秒），暂停 1 秒等于每秒 10 条，一分钟 600 条，是 200 条的 3 倍。每个成员一分钟最多 200 条，10 条至少要占 10 × 60000 ÷ 200 = 3000 毫秒，所以暂停至少 3 秒，取 4 秒留余量（每分钟约 150 条）。

```csharp
// Ch29Demo\Program.cs（练习 2：每发 10 条暂停一次）
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

// 每个成员每分钟最多 200 条：10 条至少要占 10 × 60000 / 200 = 3000 毫秒。
// 10 条本身几乎瞬间发完，所以暂停至少 3 秒；取 4 秒留余量。只暂停 1 秒会到每分钟 600 条
int batch = 10;
int pauseMs = 4000;
int total = 25;

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
var watch = Stopwatch.StartNew();

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

for (int i = 1; i <= total; i++)
{
    var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = "proj2026",
        msgtype = "text",
        text = new { content = $"第 {i}/{total} 条：设备 {i:D3} 巡检提醒" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 条发送失败：{result.ToJsonString()}"); return; }

    // 每发完 10 条（而且后面还有）暂停一次
    if (i % batch == 0 && i < total)
    {
        Console.WriteLine($"[{watch.Elapsed.TotalSeconds:F1} 秒] 已发 {i} 条，暂停 {pauseMs / 1000} 秒");
        await Task.Delay(pauseMs);
    }
}
Console.WriteLine($"[{watch.Elapsed.TotalSeconds:F1} 秒] 共发 {total} 条");
```

模拟接口实测输出：

```
[0.1 秒] 已发 10 条，暂停 4 秒
[4.1 秒] 已发 20 条，暂停 4 秒
[8.1 秒] 共发 25 条
```

和第 1 步「每条都等」相比，「每 10 条暂停一次」会在一瞬间发出 10 条，群成员的手机会连响 10 下。只要平均速度不超，两种写法都不会被丢弃（⚠ 丢弃是否按滑动窗口计算未核实，突发 10 条在按 1 分钟计的规则下没有问题）。一般的通知程序用第 1 步的写法更简单，节奏也更均匀。
