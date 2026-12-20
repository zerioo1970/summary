# 第 12 章 调用频率限制

## 这一章解决什么问题

批量处理时，程序会在很短的时间里连续调同一个接口，比如逐个读 2000 人的详情，就要调 2000 次 `user/get`。企业微信对每个接口每分钟、每小时能调多少次有上限，超过了返回 45009「接口调用超过限制」，而且要等一段时间才解除。这一章讲清官方的限制是多少、你的批量程序会发多少次请求、要跑多久，以及遇到 45009 时最简单的处理：**等一会儿，再试一次**。

## 开始之前

- 前面几章你已经会了：
  - 第 9 章：判断 `errcode`；
  - 第 10 章：遇到 42001 时重新取 token、再试一次（本章的写法和它一样）；
  - 第 10、11 章：`Task.Delay` 让程序等待。
- 本章会用到第 13 章的 `user/list_id` 和第 14 章的 `user/get`，代码里各一两行，照抄即可。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：45 分钟。
- 关于 Secret：本章示例为了简单只用一个 Secret；在真实企业里读成员详情（`user/get`）要用[第 4A 章](ch04A-app-secret.md)的自建应用 Secret。

本章的新概念有两个：**频率限制**（rate limit，一段时间内最多允许调用多少次）和**估算**（按请求次数和每次用时算出总用时）。

---

## 12.1 频率限制是什么

**白话定义**：企业微信为了防止程序出错把服务器压垮，给每个接口设了调用次数的上限。超过上限时，接口返回 45009，并在一段时间内拒绝调用。

**官方的数字**（来源：[访问频率限制](https://developer.work.weixin.qq.com/document/path/90312)，文档最后更新 2023/08/28，内容已转述）：

| 限制对象 | 每分钟 | 每小时 | 说明 |
|---|---|---|---|
| 每个**企业**调用**单个接口** | 1 万次 | 15 万次 | 例如全企业所有程序加起来，每分钟调 `user/get` 不超过 1 万次 |
| 每个 **IP** 调用**单个接口** | 2 万次 | 60 万次 | 同一台服务器上所有企业、所有程序加起来 |
| 第三方应用服务商每个 IP 调用单个接口 | 4 万次 | 120 万次 | 本教程用不到 |

文档还写了几点：

- 这些是默认值，企业微信后台可能根据运营情况调整；
- 按分钟拦截的，**屏蔽 60 秒**；按小时拦截的，屏蔽 60 分钟；按天拦截的屏蔽一天（自然天）；按月拦截的屏蔽一个月（30 天，不是自然月）；
- 发应用消息、创建账号、获取打卡数据等有各自单独的限制，和本教程的通讯录接口无关。其中「创建账号」限制为每企业每月不超过账号上限数 × 3，第 17 章新增成员时再提。

**关于「每个应用」**：基础频率是按**企业**和按 **IP** 算的，文档里没有按应用单独规定通讯录接口的次数。按应用算的只有发应用消息（每应用每天、对同一成员每分钟）和获取 jsapi_ticket，本教程都不涉及。

**45009 的说明**（来源：[全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 里 45009 的帮助，内容已转述）：

| 要点 | 内容 |
|---|---|
| 解除时间 | 拦截时长一般和限制的时长相同。分钟级的限制，触发 1 分钟后自动解除 |
| 什么时候重试 | 官方建议只在系统失败时重试，其他错误码要先排查原因 |
| access_token | 要缓存，取到后能用 2 小时（第 10 章） |
| Secret 错误 | 取 token 时 Secret 错误多次，同一个 IP 会被禁用一小时 |
| 手机号换 userid | 第 15 章的接口：手机号出错的次数超过企业人数的 20%，1 天不能调用 |
| debug 模式 | 网址里加了 `debug=1` 时频率限制很小，每分钟只有 5 次，上线前要去掉 |
| 解封 | 部分频率拦截可以用官方的「频率自助解封工具」自助解封 |

另外还有一个相近的错误码 45033「接口并发调用超过限制」：同一个企业同时调同一个接口的请求太多。本教程的程序都是一个接一个按顺序调用，不会同时发多个请求，碰不到它。

**用在什么场景**：

| 场景 | 要不要关心频率限制 |
|---|---|
| 读一个人、改一个部门 | 不用 |
| 一个程序按顺序逐个读 2000 人 | 按 12.2 的估算，每分钟几百次，离上限很远。加 `Task.Delay` 和 45009 重试，防万一 |
| 几个同事同时跑批量程序，或者你写了多线程并发 | 要。几个程序加起来算在同一个企业头上 |
| 定时任务每 5 分钟把全公司同步一遍 | 要算每小时的总数：2000 人 × 12 次 = 每小时 2.4 万次 `user/get`，还在 15 万以内，但已经不少了 |

**什么时候不该用「等一会儿再试」**：

| 情况 | 为什么 |
|---|---|
| 遇到 45009 后不等，马上重试 | 拦截期间（60 秒）每次都是 45009，越试越久（12.7 改坏 1） |
| 按小时、按天被拦截 | 要等 1 小时甚至 1 天，程序里干等没有意义。先停下，查清是谁在大量调用 |
| 读几千人的详情只是为了导出 | 用第 46 章的异步导出接口，一次任务就能拿到全部成员 |

## 12.2 原理：先算请求次数，再算用时

批量程序动手之前，先算清楚要发多少次请求。以「读出全部 2000 人的详情」为例：

| 步骤 | 接口 | 请求次数 |
|---|---|---|
| 取 token | `gettoken` | 1 |
| 取全部账号 | `user/list_id` | 1（第 13 章，一次取完） |
| 逐个读详情 | `user/get` | 2000 |
| 合计 | | 2002，其中 `user/get` 2000 次 |

频率限制是按**单个接口**算的，所以要看的是 `user/get` 的 2000 次。

再算用时。程序是一个接一个调用的，每次要等回答回来才发下一次，所以：

```
总用时 ≈ 次数 × (每次请求的往返时间 + 每次等待的时间)
```

| 每次往返 | 每次等待 | 2000 人总用时 | 每分钟调用次数 | 依据 |
|---|---|---|---|---|
| 约 0.001 秒 | 0.1 秒 | 约 3.4 分钟 | 约 587 次 | 模拟接口实测（练习 1） |
| 约 0.24 秒 | 0.1 秒 | 约 11 分钟 | 约 176 次 | 沙箱（美国）连真实服务器，curl 实测每次约 0.24 秒，再按公式推算 |
| 约 0.05 秒 | 0.1 秒 | 约 5 分钟 | 约 400 次 | ⚠️ 按国内网络往返 0.05 秒假设推算，未实测 |

![每个企业调用单个接口：每分钟 1 万次以内](images/ch12-01-频率限制.png)

结论：**一个程序按顺序调用，每分钟几百次，离 1 万次的上限差一个数量级以上**。一个程序单独跑，基本不会遇到 45009。会遇到的是这些情况：几个程序同时跑、多线程并发、网址里带了 `debug=1`、后台把限制调低了。

那为什么还要加 `Task.Delay`？两个原因：

- 给你的程序设一个上限。等 100 毫秒，每分钟最多 600 次，不管网络多快都不会超过；
- 留余量给同一企业的其他程序，它们和你共用每分钟 1 万次的额度。

遇到 45009 时的处理流程：

```mermaid
graph TB
    A["调 user/get"] --> B{"errcode 是 45009 吗"}
    B -- 不是 --> E{"errcode 是 0 吗"}
    B -- 是 --> C["等 60 秒<br/>分钟级拦截在这期间解除"]
    C --> D["把这个人再读一次"]
    D --> E
    E -- 是 --> F["等 100 毫秒<br/>读下一个人"]
    E -- 不是 --> G["打印返回，结束程序"]
```

和第 10 章一样，只重试一次。等了 60 秒还是 45009，说明是按小时或按天的拦截，或者别的程序还在大量调用，程序停下来等你排查。

## 12.3 接口的原始格式

本章不涉及新接口。超限时，任何接口返回的都是第 9 章的错误格式：

```json
{
  "errcode": 45009,
  "errmsg": "api freq out of limit, hint: [...], from ip: ..., more info at https://open.work.weixin.qq.com/devtool/query?e=45009"
}
```

| 字段 | 说明 |
|---|---|
| errcode | 45009。全局错误码文档里的说明是「接口调用超过限制」 |
| errmsg | ⚠️ `api freq out of limit` 是模拟接口的写法，真实服务器的原文未核实（需要真的触发限制才能看到） |

## 12.4 第 1 步：数请求次数、量用时、控制节奏

先写一个批量读详情的程序：取 token、取全部账号、逐个读详情，每读一个人等 100 毫秒，最后打印请求次数和用时。

### 建项目

在 VS 2026 里新建控制台应用，项目名称 `Ch12Demo`，位置 `D:\wecom-study`，框架选「.NET 10.0」（步骤同第 5 章）。⚠️ VS 界面操作未实机验证（沙箱里没有 VS）。命令行建项目：

```
PS D:\wecom-study> dotnet new console -n Ch12Demo
```

### 代码

```csharp
// Ch12Demo\Program.cs（第 1 步：逐个读成员详情，数请求次数、量用时、控制节奏）
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // user/get 以外的接口用它；真实企业里 user/get 要用自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var watch = Stopwatch.StartNew();   // 计时：从程序开始到读完所有人
int requests = 0;                   // 一共发了几次请求

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
requests++;
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 取全部账号（第 13 章）
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
requests++;
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// ③ 逐个读详情。每读一个人停 100 毫秒，一分钟最多 600 次，远低于官方限制
foreach (var id in userIds)
{
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={id}");
    requests++;
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}");
    await Task.Delay(100);
}

Console.WriteLine($"共 {userIds.Count} 人，请求 {requests} 次，用时 {watch.Elapsed.TotalSeconds:F1} 秒");
```

### 运行结果

```
PS D:\wecom-study\Ch12Demo> dotnet run
```

模拟接口实测（用时每次略有不同）：

```
zhangsan  张三
lisi  李四
wangwu  王五
zhaoliu  赵六
sunqi  孙七
共 5 人，请求 7 次，用时 0.6 秒
```

⚠️ 真实企业的输出未实机验证。真实网络每次请求要几十到几百毫秒，用时会更长。

### 拆解

| 代码 | 作用 |
|---|---|
| `Stopwatch.StartNew()` | 开始计时，`watch.Elapsed` 是到现在为止经过的时间。比两次 `DateTime.Now` 相减更准 |
| `requests++` | 每发一次请求加 1。7 次 = gettoken 1 + list_id 1 + user/get 5，和 12.2 的算法一致 |
| `.Select(x => (string)x!["userid"]!).Distinct().ToList()` | 第 13 章的取账号、去重，用 LINQ 写成一行 |
| `await Task.Delay(100)` | 每读一个人等 100 毫秒。`Task.Delay` 的参数是毫秒数；也可以写 `TimeSpan.FromMilliseconds(100)` |
| 5 人用时 0.6 秒 | 主要是 5 次 × 100 毫秒的等待，模拟接口本身几乎不耗时 |

### 模拟超限

模拟接口有一个开关 `MOCK_RATE_LIMIT`：除 `gettoken` 以外，最多允许调用几次，超过就返回 45009。设成 3（`user/list_id` 1 次 + `user/get` 2 次），运行第 1 步（模拟接口实测）：

```
zhangsan  张三
lisi  李四
{"errcode":45009,"errmsg":"api freq out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45009"}
```

读到第 3 个人时超限，程序按第 9 章的写法停下了。后面的人都没读。

## 12.5 第 2 步：遇到 45009 等 60 秒再试一次

在第 1 步的循环里加一段：`errcode` 是 45009 时，等 60 秒，再读这个人一次。每行后面打印程序已经运行了几秒，方便看出等待。

`Program.cs` 整个替换成：

```csharp
// Ch12Demo\Program.cs（第 2 步：遇到 45009 等 60 秒再试一次）
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // user/get 以外的接口用它；真实企业里 user/get 要用自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var watch = Stopwatch.StartNew();

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

foreach (var id in userIds)
{
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={id}");

    // 45009：调用太频繁。按分钟的限制被拦截后 60 秒解除，所以等 60 秒再读这个人一次
    if ((int)user!["errcode"]! == 45009)
    {
        Console.WriteLine($"{id}：调用太频繁（45009），等 60 秒后重试  [{watch.Elapsed.TotalSeconds:F0} 秒]");
        await Task.Delay(TimeSpan.FromSeconds(60));
        user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={id}");
    }

    // 重试以后还不是 0，按第 9 章的写法结束
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}  [{watch.Elapsed.TotalSeconds:F0} 秒]");
    await Task.Delay(100);
}
```

### 运行结果

为了让模拟接口像真实服务器那样「拦截 60 秒后解除」，本章新增了模拟接口开关 `MOCK_RATE_WINDOW`（`tools/mock/h_12_rate_window.py`）：每 60 秒重新计数。打开 `MOCK_RATE_LIMIT=3`、`MOCK_RATE_WINDOW=60` 运行（模拟接口实测）：

```
zhangsan  张三  [0 秒]
lisi  李四  [0 秒]
wangwu：调用太频繁（45009），等 60 秒后重试  [0 秒]
wangwu  王五  [60 秒]
zhaoliu  赵六  [60 秒]
sunqi  孙七  [60 秒]
```

读王五时超限，程序等了 60 秒，重试成功，后面的人继续读完。5 个人一个没少。方括号里的秒数是四舍五入的，每次运行可能差 1 秒（实测有时最后一行是 `[61 秒]`）。

不打开开关时（模拟接口实测），5 个人都在 0 秒内读完，和第 1 步一样，45009 那段代码不会执行。

⚠️ 真实服务器的 45009 未实测：要在一分钟内对同一个接口调 1 万次以上才能触发，沙箱里没有真实企业，也不应该故意去压企业微信的服务器。

### 拆解

| 代码 | 作用 |
|---|---|
| `== 45009` | 只处理频率限制。其他错误码不在这里重试 |
| `Task.Delay(TimeSpan.FromSeconds(60))` | 官方说明分钟级的拦截 1 分钟后解除，所以等满 60 秒 |
| 重试后用第 9 章的标准判断 | 重试只做一次。还是 45009，就打印并结束 |
| 循环末尾的 `Task.Delay(100)` | 保留第 1 步的节奏控制。45009 处理是兜底，节奏控制是预防 |

如果你的程序里同时有第 10 章的 token 过期重试，把两个判断都写在 `user/get` 后面即可：先判断 42001 / 40014，再判断 45009。本教程不把它们合并成通用方法。

## 12.6 估算你的批量程序要跑多久

把 12.2 的公式用在你自己的场景上。例如第 27 章「取出全部员工的账号、姓名、部门名称、手机号」：

| 接口 | 次数（2000 人、50 个部门） |
|---|---|
| gettoken | 1 |
| user/list_id | 1 |
| department/simplelist | 1 |
| department/get | 50 |
| user/get | 2000 |

单个接口最多的是 `user/get` 2000 次，每分钟几百次，不会超限。总用时按每次 0.15 ~ 0.35 秒算，约 5 ~ 12 分钟（⚠️ 推算，真实环境未实测）。

如果算出来某个接口每分钟要调几千次以上，比如几个程序同时跑，就加大 `Task.Delay` 的等待，或者错开运行时间。

## 12.7 改坏一处试试

### 改坏 1：等的时间不够

把第 2 步的 `TimeSpan.FromSeconds(60)` 改成 `TimeSpan.FromSeconds(5)`（提示文字也改成「等 5 秒」），`MOCK_RATE_LIMIT=3`、`MOCK_RATE_WINDOW=60` 运行（模拟接口实测）：

```
zhangsan  张三  [0 秒]
lisi  李四  [0 秒]
wangwu：调用太频繁（45009），等 5 秒后重试  [0 秒]
{"errcode":45009,"errmsg":"api freq out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45009"}
```

拦截还没解除，重试还是 45009，程序停下。真实服务器也一样：分钟级的拦截要等满 60 秒。

### 改坏 2：没有 45009 的处理

就是 12.4「模拟超限」的结果：程序读了 2 个人就停在 45009。一个跑了几分钟的批量程序，因为某一分钟别的程序也在调，就整个中断了。

### 改坏 3：去掉 Task.Delay

把第 1 步循环里的 `await Task.Delay(100);` 删掉，运行（模拟接口实测）：

```
zhangsan  张三
lisi  李四
wangwu  王五
zhaoliu  赵六
sunqi  孙七
共 5 人，请求 7 次，用时 0.1 秒
```

快了很多，结果一样。去掉等待以后，每分钟的调用次数只取决于网络有多快：网络越快，越接近上限。5 个人看不出区别，几千人、几个程序同时跑时就有区别了。

## 12.8 出错了怎么办

| errcode / 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 45009 接口调用超过限制 | 一分钟或一小时内调同一个接口太多 | 等 60 秒重试一次；还不行就停下，查是谁在大量调用 | ⚠️ 真实服务器未实测；模拟接口实测 |
| 重试后还是 45009 | 等得不够；或者是按小时、按天的拦截 | 分钟级等满 60 秒；小时级要等 1 小时，先停下排查 | ✅ 模拟接口 |
| 45009，而且程序一分钟只调了几次 | 网址里带了 `debug=1`，限制只有每分钟 5 次 | 去掉 `debug=1` | ⚠️ 未实测（按全局错误码文档） |
| 45033 接口并发调用超过限制 | 同时发了太多请求 | 改成按顺序调用 | ⚠️ 未实测 |
| 取 token 时 IP 被禁用一小时 | Secret 错误多次还在不断重试 | 先改对 Secret，不要循环重试 `gettoken` | ⚠️ 未实测（按全局错误码文档） |

---

## 🧱 类比

频率限制很像银行柜台的**每日转账限额**，或者 SQL Server 上 DBA 给某个账号设的资源限制（Resource Governor）。超了以后，不是你的操作写错了，而是「今天（这一分钟）额度用完了」，等额度恢复再办。

| 企业微信 | 日常 / SQL Server |
|---|---|
| 每企业每接口 1 万次/分 | 每个账户每天转账不超过多少钱 |
| 每 IP 每接口 2 万次/分 | 同一台 ATM 每天的总出钞量 |
| 45009 | 「已超过当日限额」 |
| 屏蔽 60 秒 | 第二天额度恢复 |
| `Task.Delay(100)` | 大额分几天转，不一次压在限额线上 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 批量程序跑到一半停在 45009 | 别的程序同时在调同一个接口，或者你开了并发 | 加 45009 等待重试（12.5）；错开运行时间 |
| 遇到 45009 后 `while` 循环马上重试，日志刷了几百行 45009 | 拦截期间每次调用都失败 | 等满 60 秒再试，只试一次 |
| 测试时一切正常，上线后频繁 45009 | 网址里留着 `debug=1`，每分钟只有 5 次 | 上线前去掉 `debug=1` |
| 用手机号批量查账号（第 15 章），一天都调不了 | 手机号出错次数超过企业人数的 20% | 查之前先核对手机号 |
| 每读一个人都调一次 `gettoken` | `gettoken` 也算调用次数，官方明确说不能频繁调用 | 开头取一次，过期再取（第 10 章） |

## 🎯 动手练习

### 练习 1：估算 2000 人要读多久

改第 1 步的程序：只给「逐个读详情」这一段计时，读完以后打印平均每人用了几秒，并按这个平均值估算 2000 人要多少分钟、每分钟大约调多少次 `user/get`。

**验收标准**（连模拟接口）：

- 输出两行，例如 `读了 5 人，平均每人 0.102 秒` 和 `2000 人约需 3.4 分钟，每分钟约 587 次 user/get`（数字每次略有不同）；
- 平均每人的秒数不小于 0.1（因为每人至少等 100 毫秒）；
- 每分钟次数小于 600。

卡住了看文末参考答案。

## 📌 一句话总结

先算请求次数和用时，按顺序调用并加等待，遇到 45009 等 60 秒再试一次。

## 下一章

第 1–12 章的原理和基础到这里讲完了。从第 13 章开始正式管理通讯录，第一步是取回企业里全部成员的账号：[第 13 章 读取全部成员的账号](ch13-list-member-ids.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：把 `Stopwatch.StartNew()` 挪到循环前面，循环结束后用总秒数除以人数得到每人平均秒数，再乘以 2000；每分钟次数是 60 除以每人秒数。

```csharp
// Ch12Demo\Program.cs（练习 1 参考答案：按实测的平均用时估算 2000 人要多久）
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // user/get 以外的接口用它；真实企业里 user/get 要用自建应用的 Secret（第 14 章）
int planned = 2000;                      // 要估算的人数

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// 只给逐个读详情这一段计时：估算时它占了几乎全部时间
var watch = Stopwatch.StartNew();
foreach (var id in userIds)
{
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={id}");
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    await Task.Delay(100);
}

double perUser = watch.Elapsed.TotalSeconds / userIds.Count;   // 每人平均几秒（含 100 毫秒等待）
Console.WriteLine($"读了 {userIds.Count} 人，平均每人 {perUser:F3} 秒");
Console.WriteLine($"{planned} 人约需 {planned * perUser / 60:F1} 分钟，每分钟约 {60 / perUser:F0} 次 user/get");
```

模拟接口实测输出：

```
读了 5 人，平均每人 0.102 秒
2000 人约需 3.4 分钟，每分钟约 587 次 user/get
```

模拟接口几乎不耗时，平均每人 0.102 秒基本就是 100 毫秒的等待。连真实企业时往返时间会加进来，估算出的用时更长、每分钟次数更少（⚠️ 真实企业未实机验证）。估算用的人数少，误差大；先读 50 ~ 100 人再估算会更准。
