# 第 29 章 发送频率限制

> 返回 [目录](../README.md)

## 这一章解决什么问题

到第 28 章为止，每个程序一次只发一两条。第 30 章开始，程序要从通知表里读出一批通知连续发送。这时有两条限制要先弄清楚：

1. 每个应用每天能发的**人次**有上限；
2. 同一个应用给**同一个成员**每分钟最多 30 次、每小时最多 1000 次，**超出的消息被丢弃，接口却不报错**。

第 2 条是这一章的重点。它不报错，所以判断 errcode、看发送记录都发现不了。这一章用模拟接口演示「35 条全部返回成功、张三只收到 30 条」，再讲三种避免办法（合并、间隔发送、避开整点和半点）和事后怎样从发送记录里查出问题。最后把它和接口本身的调用频率限制（45009）分开。

## 开始之前

- 前面几章你已经会了：
  - 第 8 章：`message/send` 给张三发文本消息；
  - 第 15 章：文本消息最长 2048 字节；
  - 第 28 章：`dbo.MessageLog` 发送记录表（29.5 节用它查问题）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK；29.5 节和练习 2 用到 SQL Server。
- 本章新建项目 `D:\wecom-msg\Ch29Demo`（步骤见第 5 章，⚠ VS 界面操作未实机验证）。
- 本章预计用时：50 分钟，其中第 3 步的程序要运行 70 多秒。

本章的新概念有两个：**人次**（一条消息发给几个人就算几人次）、**被丢弃不报错**（超出成员限额的消息不下发，接口照样返回 0）。

> ⚠ 不要在真实企业里故意试第 1 步：张三的手机会在一瞬间收到 30 条。

---

## 29.1 两种限制

**白话定义**：频率限制（rate limit）是企业微信给发消息设的上限，防止程序出错时把大量消息推到员工手机上。发应用消息有两种：

![发应用消息的两种限制，和接口调用频率是两回事](images/ch29-01-两种限制.png)

| 限制 | 数字 | 超过以后 | 来源 |
|---|---|---|---|
| ① 每个应用每天 | 不超过「企业账号上限数 × 200」人次 | 文档没写返回什么（⚠ 未核实） | 90236、90312 |
| ② 每个应用对同一个成员 | 每分钟不超过 30 次，每小时不超过 1000 次 | **超过部分被丢弃，不下发**，接口不报错 | 90236、90312 |

来源：[发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)、[访问频率限制](https://developer.work.weixin.qq.com/document/path/90312)（内容已转述）。

### 每天的人次怎样算

**白话定义**：人次（person-time）是收到消息的人数的累计。给 1 个人发 1 条算 1 人次；一次发给 1000 人算 1000 人次；给同一个人发 3 条算 3 人次。

| 例子 | 人次 |
|---|---|
| 给张三发 1 条 | 1 |
| `touser = "zhangsan\|lisi\|wangwu"` 发 1 条 | 3 |
| 发给销售部（含华东区，可见范围内 4 人）1 条 | 4（⚠ 按部门发时按实际收到的人数算，按官方「一次发给 1000 人算 1000 人次」推断） |
| 给 3 个人分 3 次各发 1 条 | 3，和一次发给 3 个人一样 |

上限按「企业账号上限数」算，不是现在的实际人数。官方的例子：账号上限 500 人的企业，每个应用每天可以发 500 × 200 = 10 万人次（内容已转述）。

| 企业账号上限 | 每个应用每天 | 相当于 |
|---|---|---|
| 200 | 4 万人次 | 每人每天 200 条 |
| 500 | 10 万人次 | 每人每天 200 条 |
| 2000 | 40 万人次 | 每人每天 200 条 |

所以这条限制可以简单记成：**平均每人每天 200 条**。正常的通知程序到不了；只有程序出 bug（每 5 分钟把全部通知重发一遍，或者给 `@all` 循环发）才会碰到。账号上限在管理后台「我的企业」里看（⚠ 界面未实机验证）。

### 同一个成员每分钟 30 次

这条更容易碰到：35 个订单同时发货，每个订单给负责人发一条，同一个人一分钟就收到 35 条。官方的说法是超过部分**会被丢弃不下发**。

| 要点 | 说明 |
|---|---|
| 按什么计 | 每个应用分开算。「通知助手」给张三发了 30 条，别的应用给张三发不受影响（按「每应用对同一个成员」的字面意思） |
| 「一分钟」怎样算 | 自然分钟（9:00:00–9:00:59）还是滑动的 60 秒，文档没写（⚠ 未核实）。模拟接口按滑动 60 秒算 |
| 从第几条开始丢 | 按文档是第 31 条起（⚠ 未实机验证） |
| 丢掉的消息 | 不下发。不会排队晚一点再发（按「丢弃」的字面意思，⚠ 未实机验证） |

**用在什么场景**（什么时候要关心这一章）：

| 场景 | 要不要关心 |
|---|---|
| 每天早上给每人发一条日报 | 基本碰不到，每人每天 1 条 |
| 一批订单、一批审批同时产生，逐条通知同一个负责人 | 要。最容易超过每分钟 30 条 |
| 监控告警，每发现一个问题发一条给值班人员 | 要。故障时一分钟可能有几十个告警 |
| 程序 bug 在循环里反复发 | 限制会挡掉一部分，但前 30 条已经到了张三手机上。程序要自己防住（第 26 章） |

**什么时候不该用「加等待」解决**：

| 情况 | 更合适的做法 |
|---|---|
| 一分钟内要给同一个人发几十条 | 合并成一条（29.4 节第 2 步），他也不会被刷屏 |
| 每天要给同一个人发几百条 | 这是设计问题。应用消息是通知，不是日志；明细放在系统里，消息只发汇总 |

## 29.2 超出的消息被丢弃却不报错

![一分钟内给张三发 35 条：后 5 条被丢弃，接口照样返回 0](images/ch29-02-丢弃不报错.png)

| 你平时靠的办法 | 对这条限制有没有用 |
|---|---|
| 判断 errcode（第 7 章） | 没用，errcode 是 0 |
| 看 invaliduser、unlicenseduser（第 13 章） | 没用，都是空的 |
| 发送记录表里记「成功」（第 28、30 章） | 记下的是「成功」，其实他没收到 |
| 失败重发（第 31 章） | 没有失败，不会触发重发 |
| **发送时控制条数，从源头上不超** | 有用，这是能做的事 |

为什么这样设计？官方没有解释。按限制写在「频率限制」里、超出的「不下发」来看，它保护的是员工的手机不被刷屏，而这次调用本身是合法的（⚠ 推测）。

### 第 1 步：一口气给张三发 35 条

新建项目 `Ch29Demo`，`Program.cs` 整个替换成：

```csharp
// Ch29Demo\Program.cs（第 1 步：一口气给张三发 35 条发货通知）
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

// ② 35 个订单同时发货，每个订单给负责人张三发一条，不等待
int ok = 0;
for (int i = 1; i <= 35; i++)
{
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = "zhangsan",
        msgtype = "text",
        agentid = agentId,
        text = new { content = $"订单 DD20260305{i:000} 已发货。" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 条发送失败：{result.ToJsonString(json)}"); return; }
    ok++;
}
Console.WriteLine($"35 条都发完了，errcode 是 0 的有 {ok} 条");
```

运行结果（模拟接口实测）：

```
PS D:\wecom-msg\Ch29Demo> dotnet run
35 条都发完了，errcode 是 0 的有 35 条
```

模拟接口的投递日志（`SHOWMOCK=1` 实测，中间省略第 4–27 条）：

```
[收到] zhangsan 张三  text  订单 DD20260305001 已发货。
[收到] zhangsan 张三  text  订单 DD20260305002 已发货。
[收到] zhangsan 张三  text  订单 DD20260305003 已发货。
……
[收到] zhangsan 张三  text  订单 DD20260305028 已发货。
[收到] zhangsan 张三  text  订单 DD20260305029 已发货。
[收到] zhangsan 张三  text  订单 DD20260305030 已发货。
[丢弃] zhangsan 张三  超过每分钟 30 条（接口照常返回成功）
[丢弃] zhangsan 张三  超过每分钟 30 条（接口照常返回成功）
[丢弃] zhangsan 张三  超过每分钟 30 条（接口照常返回成功）
[丢弃] zhangsan 张三  超过每分钟 30 条（接口照常返回成功）
[丢弃] zhangsan 张三  超过每分钟 30 条（接口照常返回成功）
```

**看到什么算对**：程序说 35 条都成功，模拟接口日志里只有 30 行 `[收到]`，后 5 条是 `[丢弃]`。订单 031–035 的发货通知，张三没有收到，程序完全不知道。

模拟接口按官方文档的数字（30 条/分）丢弃；真实企业里是不是正好从第 31 条开始丢、手机上看到几条，⚠ 未实机验证。

**想快一点看到丢弃**：模拟接口的开关 `MOCK_PER_MINUTE` 可以把每分钟的上限调小。`MOCK_PER_MINUTE=5` 时同一个程序的日志是（模拟接口实测，只列前 9 行）：

```
[收到] zhangsan 张三  text  订单 DD20260305001 已发货。
[收到] zhangsan 张三  text  订单 DD20260305002 已发货。
[收到] zhangsan 张三  text  订单 DD20260305003 已发货。
[收到] zhangsan 张三  text  订单 DD20260305004 已发货。
[收到] zhangsan 张三  text  订单 DD20260305005 已发货。
[丢弃] zhangsan 张三  超过每分钟 5 条（接口照常返回成功）
[丢弃] zhangsan 张三  超过每分钟 5 条（接口照常返回成功）
[丢弃] zhangsan 张三  超过每分钟 5 条（接口照常返回成功）
[丢弃] zhangsan 张三  超过每分钟 5 条（接口照常返回成功）
```

这只是为了演示把数字调小，真实上限是 30。

连真实服务器（✅ 真实服务器）：示例企业 ID 是假的，在取 token 时得到 40013，一条也不会发出去。用 curl 带假 token 调 `message/send` 是 40014（第 26 章已贴过同样的结果）。真实的丢弃要真实企业才能看到，也不该故意去试。

## 29.3 和接口调用频率（45009）分清

全局错误码 45009「接口调用超过限制」是另一套限制：[访问频率限制](https://developer.work.weixin.qq.com/document/path/90312) 里的「基础频率」，每个企业调用单个接口每分钟不超过 1 万次、每小时 15 万次，每个 IP 每分钟 2 万次（内容已转述）。

| | 收消息上限（本章 29.1） | 接口调用频率（基础频率） |
|---|---|---|
| 管的是 | 一个人收到多少条 | 你的程序调了多少次接口 |
| 数字 | 每人每分钟 30 次、每小时 1000 次；每应用每天账号上限 × 200 人次 | 每企业每个接口每分钟 1 万次、每小时 15 万次 |
| 超过以后 | 消息被丢弃，**接口返回 0** | 接口返回错误码（45009，⚠ 真实服务器未实测），**消息没有被接收** |
| 程序能不能发现 | 不能 | 能，判断 errcode |
| 补救 | 补不回来 | 等拦截解除后重发（按分钟拦截的屏蔽 60 秒，官方说明） |

90312 里还有一句：**发消息频率不计入基础频率**。也就是说 `message/send` 的调用次数不按「每分钟 1 万次」算，它只受 29.1 节的两种限制。`gettoken`、`media/upload` 这些接口仍按基础频率算。

用模拟接口看一下 45009 长什么样。开关 `MOCK_RATE_LIMIT=10`：除 gettoken 外，第 11 次调用起返回 45009。这个开关只是演示「接口告诉你超限了」是什么效果，不代表 `message/send` 真的会在第 11 次报错。第 1 步的程序不改，运行结果（模拟接口实测）：

```
第 11 条发送失败：{"errcode":45009,"errmsg":"api freq out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45009"}
```

对比第 1 步：45009 时程序立刻知道、停了下来，第 11 条没有发出去，可以以后重发；被丢弃时程序以为全成功了，那 5 条再也补不回来。

每天的人次用完时返回什么，官方文档没写（⚠ 未核实，可能也是 45009），模拟接口没有模拟这一条。

## 29.4 怎样避免

![三种避免办法](images/ch29-03-三种避免办法.png)

| 办法 | 适合 | 本节 |
|---|---|---|
| 合并成一条汇总通知 | 同一时间产生的多条同类通知 | 第 2 步 |
| 同一个人的多条提醒排队，间隔发送 | 每条都要单独提醒（每条有自己的链接、要单独处理） | 第 3 步 |
| 定时任务避开整点和半点 | 每天、每小时固定时间发的通知 | 本节末尾 |

### 第 2 步：合并成一条汇总

35 个订单的发货通知，对张三来说合成一条「你负责的 35 个订单已发货」更好读。`Program.cs` 整个替换成：

```csharp
// Ch29Demo\Program.cs（第 2 步：同一个人的多条通知合并成一条汇总）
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

// ② 待发的通知：（接收人, 订单号）。张三 35 个订单，李四 3 个
var items = new List<(string User, string OrderNo)>();
for (int i = 1; i <= 35; i++) items.Add(("zhangsan", $"DD20260305{i:000}"));
for (int i = 36; i <= 38; i++) items.Add(("lisi", $"DD20260305{i:000}"));

// 按接收人分组，每人只发一条。订单号最多列 20 个，免得超过 2048 字节（第 15 章）
foreach (var g in items.GroupBy(x => x.User))
{
    var orders = g.Select(x => x.OrderNo).ToList();
    string list = string.Join("\n", orders.Take(20));
    if (orders.Count > 20) list += $"\n……共 {orders.Count} 个，其余请在系统里查看";
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = g.Key,
        msgtype = "text",
        agentid = agentId,
        text = new { content = $"你负责的 {orders.Count} 个订单已发货：\n{list}" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发给 {g.Key} 失败：{result.ToJsonString(json)}"); continue; }
    Console.WriteLine($"已发给 {g.Key}：{orders.Count} 个订单合成 1 条，msgid：{result["msgid"]}");
}
```

运行结果（模拟接口实测）：

```
PS D:\wecom-msg\Ch29Demo> dotnet run
已发给 zhangsan：35 个订单合成 1 条，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
已发给 lisi：3 个订单合成 1 条，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"你负责的 35 个订单已发货：\nDD20260305001\nDD20260305002\nDD20260305003\nDD20260305004\nDD20260305005\nDD20260305006\nDD20260305007\nDD20260305008\nDD20260305009\nDD20260305010\nDD20260305011\nDD20260305012\nDD20260305013\nDD20260305014\nDD20260305015\nDD20260305016\nDD20260305017\nDD20260305018\nDD20260305019\nDD20260305020\n……共 35 个，其余请在系统里查看"}}
[收到] zhangsan 张三  text  你负责的 35 个订单已发货：\nDD20260305001\nDD20260305002\nDD20260305003…
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"lisi","msgtype":"text","agentid":1000002,"text":{"content":"你负责的 3 个订单已发货：\nDD20260305036\nDD20260305037\nDD20260305038"}}
[收到] lisi 李四  text  你负责的 3 个订单已发货：\nDD20260305036\nDD20260305037\nDD20260305038
```

38 条通知变成 2 条，2 人次。张三一个订单都没有漏，消息也只响一次。

| 代码 | 作用 |
|---|---|
| `items.GroupBy(x => x.User)` | 按接收人分组，和 SQL 的 `GROUP BY ToUser` 一样 |
| `orders.Take(20)` | 最多列 20 个订单号。35 个订单号全列也只有 500 多字节，但订单一多就会超过文本消息的 2048 字节，超出部分被截断（第 15 章） |
| `……共 {orders.Count} 个，其余请在系统里查看` | 列不下的告诉他去哪里看。要能点进去，可以改用文本卡片（第 17 章） |
| 发给某人失败时 `continue` | 一个人失败不影响其他人 |

### 第 3 步：同一个人的多条提醒，间隔发送

有时每条通知必须单独发（每张单子有自己的处理链接）。那就排队：同一个人每分钟最多 30 条，每条之间至少隔 60 ÷ 30 = 2 秒。`Program.cs` 整个替换成：

```csharp
// Ch29Demo\Program.cs（第 3 步：同一个人的多条提醒，按间隔排队发送）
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

// ② 同一个人每分钟最多收 30 条（官方限制），所以每条之间至少隔 60 ÷ 30 = 2 秒，
//    再加 0.1 秒余量
int perMinute = 30;
int waitMs = 60_000 / perMinute + 100;
var watch = System.Diagnostics.Stopwatch.StartNew();
for (int i = 1; i <= 35; i++)
{
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = "zhangsan",
        msgtype = "text",
        agentid = agentId,
        text = new { content = $"订单 DD20260305{i:000} 已发货。" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 条发送失败：{result.ToJsonString(json)}"); return; }
    if (i % 5 == 0) Console.WriteLine($"[{watch.Elapsed.TotalSeconds:0.0} 秒] 已发 {i} 条");
    if (i < 35) await Task.Delay(waitMs);   // 最后一条后面不用等
}
Console.WriteLine($"35 条发完，用时 {watch.Elapsed.TotalSeconds:0} 秒");
```

运行结果（模拟接口实测，用时 71 秒）：

```
PS D:\wecom-msg\Ch29Demo> dotnet run
[8.4 秒] 已发 5 条
[18.9 秒] 已发 10 条
[29.4 秒] 已发 15 条
[39.9 秒] 已发 20 条
[50.5 秒] 已发 25 条
[61.0 秒] 已发 30 条
[71.5 秒] 已发 35 条
35 条发完，用时 71 秒
```

模拟接口日志里 35 行都是 `[收到]`，没有 `[丢弃]`（`SHOWMOCK=1` 实测）。每 2.1 秒一条，任何 60 秒里最多 28 条，不会超过 30。

| 代码 | 作用 |
|---|---|
| `60_000 / perMinute + 100` | 2000 毫秒再加 100 毫秒余量。正好卡在 2 秒，网络快慢不一时可能有一个 60 秒窗口里挤进 31 条 |
| `if (i < 35) await Task.Delay(waitMs)` | 最后一条后面不用等 |
| `i % 5 == 0` 才打印 | 35 行输出太长，每 5 条打一行 |

代价是慢：35 条要 71 秒。这个程序是给**同一个人**发；如果 35 条分给 35 个不同的人，每人 1 条，根本不用等。按人计数、只在某个人满 30 条时才等，见练习 1。

### 避开整点和半点

官方文档的「调用建议」：大部分企业应用在每小时的 0 分或 30 分推送消息，容易造成资源挤占，投递不够及时；建议尽量避开这两个时间点（[发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)，内容已转述）。

| 你本来想设的时间 | 改成 |
|---|---|
| 每天 9:00 发日报 | 9:07 |
| 每天 8:30 发值班提醒 | 8:23 或 8:37 |
| 每小时整点检查一次待审批 | 每小时第 13 分钟 |

这条和上面两种限制无关：它不会让消息被丢弃，只影响投递是否及时（按官方原文理解）。第 32 章在任务计划程序里设触发时间时照这个办。

## 29.5 怎样发现问题

用户说「我没收到」时，按这个顺序查：

| 顺序 | 查什么 | 怎样查 |
|---|---|---|
| 1 | 他在不在可见范围内 | 返回的 `invaliduser`；管理后台的应用可见范围（第 3、13 章） |
| 2 | 他是不是在那一分钟里收了超过 30 条 | 查发送记录，见下面的 SQL |
| 3 | 他是不是在微信里（微信插件）看消息 | 问他本人。官方说明：应用设置了「在微工作台中始终进入主页」时，微信端只收到文本消息，长度限 20 字节，其他类型转成提示 |
| 4 | 那一小时里是不是超过 1000 条 | 同第 2 条，把分钟换成小时 |

第 2 步要靠发送记录。第 28 章的 `dbo.MessageLog` 每发一条存一行，`ToUser` 里是 `|` 分隔的账号。下面的查询把 `ToUser` 拆成一人一行，按「人 + 分钟」数条数，列出超过 30 条的：

```sql
-- code\ch29\sql\02-per-minute.sql（第 29 章：查哪个人在哪一分钟收到的消息超过 30 条）
-- ToUser 里是 | 分隔的账号，用 STRING_SPLIT 拆成一人一行（SQL Server 2016 起支持）
-- 注意：按「自然分钟」统计（9:00:00–9:00:59），企业微信是怎样算 1 分钟的未核实
SELECT u.value                              AS UserId,
       CONVERT(varchar(16), l.SendTime, 120) AS SendMinute,   -- 精确到分钟：2026-03-05 09:00
       COUNT(*)                              AS Messages
FROM dbo.MessageLog AS l
CROSS APPLY STRING_SPLIT(l.ToUser, '|') AS u
GROUP BY u.value, CONVERT(varchar(16), l.SendTime, 120)
HAVING COUNT(*) > 30
ORDER BY SendMinute, UserId;
```

用示例数据实测（沙箱 SQL Server 2022）。示例数据脚本往表里放了 9:00 这一分钟给张三的 35 条，和 9:10 给张三、李四的 1 条汇总：

```sql
-- code\ch29\sql\01-sample-log.sql（第 29 章：往 dbo.MessageLog 放一批示例记录）
-- 先执行第 28 章的 01-create-messagelog.sql 建表。
-- 3 月 5 日 9:00 这一分钟给张三发了 35 条（第 1 步那样一口气发），9:10 给张三、李四各发 1 条汇总
SET NOCOUNT ON;
DECLARE @i int = 1;
WHILE @i <= 35
BEGIN
    INSERT INTO dbo.MessageLog (MsgId, ToUser, MsgType, Summary, SendTime)
    VALUES (CONCAT('SAMPLE_', @i), 'zhangsan', 'text', CONCAT(N'订单 DD20260305', FORMAT(@i, '000'), N' 已发货。'),
            DATEADD(MILLISECOND, @i * 30, '2026-03-05 09:00:10'));
    SET @i += 1;
END
INSERT INTO dbo.MessageLog (MsgId, ToUser, MsgType, Summary, SendTime)
VALUES ('SAMPLE_36', 'zhangsan|lisi', 'text', N'今天的发货汇总', '2026-03-05 09:10:00');
```

查询结果（实测）：

```
UserId|SendMinute|Messages
------|----------|--------
zhangsan|2026-03-05 09:00|35
```

张三在 9:00 这一分钟有 35 条，超过 30 条，他说「没收到 DD20260305031」就对上了。

| 写法 | 说明 |
|---|---|
| `CROSS APPLY STRING_SPLIT(l.ToUser, '\|')` | 把 `zhangsan\|lisi` 拆成两行。SQL Server 2016 起支持，库的兼容级别要 130 以上（⚠ 你的库的兼容级别未实测） |
| `CONVERT(varchar(16), l.SendTime, 120)` | 时间格式化成 `2026-03-05 09:00`，精确到分钟，用来分组 |
| `HAVING COUNT(*) > 30` | 只列超过上限的 |
| 按自然分钟统计 | 9:00:50 发 20 条、9:01:10 发 20 条，按自然分钟每分钟都是 20 条，按滑动 60 秒却是 40 条。所以 25 条以上就值得留意 |

这个查询有一个盲区：按部门（`toparty`）、标签（`totag`）、`@all` 发的消息，`ToUser` 里没有具体的人。用部门发送时，要另外记下发给了哪些部门，按部门成员估算。

## 29.6 改坏一处试试

### 改坏 1：间隔算错，以为每秒 1 条就够慢了

把第 3 步的 `int waitMs = 60_000 / perMinute + 100;` 改成：

```csharp
int waitMs = 1000;   // 改坏：以为每秒 1 条就够慢了
```

运行结果（模拟接口实测）：

```
[4.0 秒] 已发 5 条
[9.0 秒] 已发 10 条
[14.0 秒] 已发 15 条
[19.1 秒] 已发 20 条
[24.1 秒] 已发 25 条
[29.1 秒] 已发 30 条
[34.1 秒] 已发 35 条
35 条发完，用时 34 秒
```

模拟接口日志的最后 5 行（`SHOWMOCK=1` 实测）：

```
[丢弃] zhangsan 张三  超过每分钟 30 条（接口照常返回成功）
[丢弃] zhangsan 张三  超过每分钟 30 条（接口照常返回成功）
[丢弃] zhangsan 张三  超过每分钟 30 条（接口照常返回成功）
[丢弃] zhangsan 张三  超过每分钟 30 条（接口照常返回成功）
[丢弃] zhangsan 张三  超过每分钟 30 条（接口照常返回成功）
```

每秒 1 条就是每分钟 60 条，34 秒内发了 35 条，还是超了。看起来「已经很慢」不等于不超，要按 60 ÷ 30 算。

### 改坏 2：用 MOCK_RATE_LIMIT 当成收消息上限

29.3 节已经实测：`MOCK_RATE_LIMIT=10` 时第 11 条返回 45009，程序停下。有人会以为「既然 45009 会报错，那我判断了 errcode 就安全了」。把 29.2 节第 1 步的结果放在一起看：

| 开关 | 程序输出 | 张三收到 |
|---|---|---|
| 不开（默认 30 条/分） | 35 条都是 errcode 0 | 30 条 |
| `MOCK_RATE_LIMIT=10` | 第 11 条 45009，停下 | 10 条 |

判断 errcode 只能挡住第二种，挡不住第一种。

## 29.7 出错了怎么办

| errcode / 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 返回 0，某人说少收了几条 | 他在一分钟内收到同一个应用超过 30 条 | 合并成汇总；同一个人间隔 2 秒以上 | 模拟接口；⚠ 真实企业未实机验证 |
| 返回 0，某人后来的消息都没收到 | 一小时内超过 1000 条 | 查程序是不是在循环里重复发送 | ⚠ 未实机验证（取自官方文档） |
| 45009 接口调用超过限制 | 基础频率超限（不含发消息），或者其他限制 | 等 60 秒后重发；查哪个程序在大量调用 | 模拟接口；⚠ 真实服务器未实测 |
| 每天的人次用完 | 超过账号上限数 × 200 | 第二天恢复（按天拦截的屏蔽一天，官方说明）；查程序 bug | ⚠ 返回的错误码未核实 |
| 每天 9:00 的通知偶尔晚几分钟才到 | 整点推送的应用多，资源挤占 | 改成 9:07 | ⚠ 未实机验证（官方调用建议） |
| 40014 / 41001 | access_token 不对 / 没带 | 见第 5 章 | ✅ 真实服务器 |

---

## 🧱 类比

同一个成员每分钟 30 条，像小区快递柜给每户的格子：一分钟最多放 30 件，再多的快递员直接扔掉，但寄件单上照样写「已投递」。你作为寄件人，只能自己少寄、分批寄，或者把 35 件装进一个大箱子（汇总通知）。

45009 像快递公司的收件柜台说「今天不收了」：你知道被拒了，包裹还在你手里，明天再寄。

用 SQL Server 对照：45009 像 `INSERT` 违反约束直接报错，事务回滚，你可以改了再插；被丢弃像表上有一个 `INSTEAD OF INSERT` 触发器，把超出的行悄悄扔掉，`@@ROWCOUNT` 还告诉你插入成功。后一种只能在插入之前自己控制。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 发送记录全是成功，负责人说漏了通知 | 一分钟内超过 30 条被丢弃，接口不报错 | 合并成汇总，或同一个人间隔 2 秒以上 |
| 每秒发 1 条，还是被丢弃 | 每分钟 60 条，超过 30 | 按 60 ÷ 30 = 2 秒算，再加余量 |
| 以为判断了 errcode 就安全 | errcode 只能发现 45009，发现不了丢弃 | 发送前自己控制条数 |
| 给 35 个不同的人各发 1 条，也每条等 2 秒 | 限制是按人算的，不同的人互不影响 | 按人计数（练习 1），只在同一个人满了才等 |
| 告警程序故障时一分钟发了几十条，值班员只看到前 30 条，最关键的那条没到 | 丢的是后面的 | 告警先汇总再发，或者同一类告警只发第一条 |
| 每天 9:00 整点发日报，偶尔晚到 | 整点推送的应用多 | 避开 0 分和 30 分 |

## 🎯 动手练习

### 练习 1：按人计数，只在某个人满了才等

第 3 步不管给谁都每条等 2.1 秒。改成按人计数：记下每个人最近 60 秒收到的条数，满 30 条才等到最早那一条满 60 秒。待发的提醒是张三 35 条、李四 3 条，交错排列。

**验收标准**：

- 前 30 条张三的提醒和李四的提醒不等待，几乎瞬间发完；
- 张三第 31 条之前等约 60 秒，输出一行「zhangsan 最近 60 秒已收 30 条，等 … 秒」；
- 模拟接口日志里 38 行 `[收到]`，没有 `[丢弃]`。

### 练习 2：每天用了多少人次

写一条 SQL，从 `dbo.MessageLog` 按天统计：发送了几次、一共多少人次。用 29.5 节的示例数据验证。

**验收标准**：

- 2026-03-05 这一天：发送 36 次，人次 37（35 条给张三，1 条给张三和李四）；
- 能说出：账号上限 500 人的企业，人次到多少时该警惕。

卡住了看文末参考答案。

## 📌 一句话总结

同一成员每分钟 30 条，超出被静默丢弃；合并、间隔发送，自己控制。

## 下一章

发送控制讲完了。第 30 章进入综合实战：从数据库的通知表读出待发通知，按人或部门发送，把结果写进发送记录表：[第 30 章 从数据库读通知，按人或部门发送](ch30-notice-to-users.md)。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

思路：`Dictionary<string, Queue<DateTime>>` 给每个账号一个队列，存他最近收到消息的时间。发之前先把 60 秒以前的时间出队；队列里还有 30 个，就等到最早那个满 60 秒。

```csharp
// Ch29Demo\Program.cs（练习 1：按人计数，某个人最近 60 秒满 30 条才等）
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

// ② 记下每个人最近收到消息的时间；某人最近 60 秒内已经有 perMinute 条，就等到最早那条满 60 秒
int perMinute = 30;
var sent = new Dictionary<string, Queue<DateTime>>();
var watch = System.Diagnostics.Stopwatch.StartNew();

// 待发的提醒：张三 35 条，李四 3 条，交错排列
var items = new List<(string User, string Text)>();
for (int i = 1; i <= 35; i++)
{
    items.Add(("zhangsan", $"订单 DD20260305{i:000} 已发货。"));
    if (i % 10 == 0) items.Add(("lisi", $"第 {i / 10} 批样品已寄出。"));
}

foreach (var (user, text) in items)
{
    if (!sent.TryGetValue(user, out var times)) sent[user] = times = new Queue<DateTime>();
    while (times.Count > 0 && DateTime.Now - times.Peek() >= TimeSpan.FromSeconds(60)) times.Dequeue();   // 去掉 60 秒以前的
    if (times.Count >= perMinute)
    {
        var wait = times.Peek().AddSeconds(60.5) - DateTime.Now;   // 多等 0.5 秒余量
        Console.WriteLine($"[{watch.Elapsed.TotalSeconds:0.0} 秒] {user} 最近 60 秒已收 {times.Count} 条，等 {wait.TotalSeconds:0.0} 秒");
        await Task.Delay(wait);
        times.Dequeue();
    }

    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = user,
        msgtype = "text",
        agentid = agentId,
        text = new { content = text },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发给 {user} 失败：{result.ToJsonString(json)}"); return; }
    times.Enqueue(DateTime.Now);
}
Console.WriteLine($"[{watch.Elapsed.TotalSeconds:0.0} 秒] 全部发完：{string.Join("，", sent.Select(x => $"{x.Key} {items.Count(i => i.User == x.Key)} 条"))}");
```

模拟接口实测（`TIMEOUT=120`，要运行一分多钟）：

```
[0.1 秒] zhangsan 最近 60 秒已收 30 条，等 60.5 秒
[60.6 秒] 全部发完：zhangsan 35 条，lisi 3 条
```

模拟接口日志里 38 行 `[收到]`，没有 `[丢弃]`（`SHOWMOCK=1` 实测）。李四的 3 条提醒插在张三的提醒中间，都没有等。

和第 3 步比：第 3 步 35 条用 71 秒，每条都等；这里前 30 条 0.1 秒发完，只在张三满 30 条时等一次。缺点是张三手机会在一瞬间响 30 下。两种写法都不会被丢弃，按场景选：

| 写法 | 适合 |
|---|---|
| 每条固定间隔（第 3 步） | 只给一两个人发很多条，节奏均匀 |
| 按人计数（本练习） | 给很多人发，每人条数不多 |

这个计数只在程序运行期间有效。程序每 5 分钟由任务计划程序启动一次时，上一次的计数就没了；要跨运行计数，从 `dbo.MessageLog` 里查最近 60 秒的条数（29.5 节的思路）。

### 练习 2 参考答案

```sql
-- code\ch29\sql\03-daily-person-times.sql（练习 2：每天用了多少人次）
-- 一条消息发给几个人就算几人次：把 ToUser 拆开数行数
-- 只统计 touser 里写明的账号；按部门、标签、@all 发的，表里没有人数，要另外估算
SELECT CONVERT(date, l.SendTime) AS SendDate,
       COUNT(DISTINCT l.LogId)   AS Sends,
       COUNT(*)                  AS PersonTimes
FROM dbo.MessageLog AS l
CROSS APPLY STRING_SPLIT(l.ToUser, '|') AS u
GROUP BY CONVERT(date, l.SendTime)
ORDER BY SendDate;
```

用 29.5 节的示例数据实测（沙箱 SQL Server 2022）：

```
SendDate|Sends|PersonTimes
--------|-----|-----------
2026-03-05|36|37
```

`CROSS APPLY` 以后每个接收人一行，`COUNT(*)` 就是人次；同一次发送拆成了几行，所以发送次数要用 `COUNT(DISTINCT l.LogId)`。

账号上限 500 人的企业，每个应用每天 10 万人次。正常的通知程序一天几百、几千人次；如果统计出来接近 1 万（上限的十分之一），多半是程序在重复发送，就该查了。⚠ 按部门、标签、`@all` 发送的人次这条查询统计不到。
