# 第 9 章 发给多个人

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 8 章给张三一个人发了一条消息。实际业务里，一条通知常常要发给好几个人：例会通知发给与会的人，考勤提醒发给全部门。一个人调一次接口当然也行，但 100 个人就要调 100 次，每天的人次额度一样消耗，还要处理 100 个返回。

`touser` 字段本身就能写多个账号。这一章讲三件事：多个账号怎样写（`|` 分隔）、最多写多少个（1000 个）、超过 1000 个时怎样分批。最后看几种名单写得不规范时服务器怎样处理：用了逗号、有重复账号、有空字符串、大小写不一致。

## 开始之前

- 前面几章你已经会了：
  - 第 3 章：可见范围是销售部（含华东区），张三、李四、王五、赵六在范围内，孙七不在；
  - 第 7 章：invaliduser 列出没收到的人；
  - 第 8 章：`message/send` 的请求体和返回字段。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。不需要 SQL Server。
- 本章预计用时：50 分钟。

本章的新概念有两个：**`|` 分隔的接收人列表**、**分批发送**。

---

## 9.1 一次发给多个人能做什么

**白话定义**：touser 里用竖线 `|` 把多个账号连起来，例如 `zhangsan|lisi|wangwu`，一次请求就发给这几个人。每个人收到的是自己和应用的单独会话里的一条消息，**互相看不到对方也收到了**。

**用在什么场景**：

| 场景 | 名单从哪来 |
|---|---|
| 会议通知发给参会人 | 会议系统里登记的参会人 |
| 某个项目的进度提醒 | 项目成员表 |
| 一批到期合同各自的负责人 | 按 SQL 查出来的负责人账号（第 14 章） |

名单由**业务数据**决定、和组织结构无关时，用 touser 写名单。

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 名单正好是一个部门的全部成员 | 用 toparty 写部门 ID（第 10 章），人员调动时不用改程序 |
| 名单是一组固定的跨部门人员（值班人员、管理层） | 在后台建标签，用 totag（第 11 章） |
| 每个人收到的内容不一样（比如各自的工资数） | 不能合并成一次发送，要一人一次。touser 写多个人时，**所有人收到的内容完全相同** |
| 大家需要一起讨论 | 用群聊（第 1 章 1.4） |

## 9.2 原理：touser 是一个用 `|` 隔开的字符串

![名单数组怎样变成 touser](images/ch09-01-数组拼成touser.png)

要点：

| 要点 | 说明 |
|---|---|
| 是字符串，不是数组 | 官方文档写的是「多个接收者用 `\|` 分隔」，请求体里 `"touser": "zhangsan\|lisi\|wangwu"`。C# 里名单通常放在数组或 List 里，用 `string.Join("\|", 名单)` 拼成一个字符串 |
| 分隔符只能是 `\|` | 逗号、分号、空格都不行（9.7 改坏 1） |
| 最多 1000 个 | 超过 1000 个返回 40032（9.5 节） |
| 一次请求，一个返回 | 这几个人共用一个 msgid；有人无效时，都列在同一个 invaliduser 里 |
| 人次照算 | 一次发给 3 个人，算 3 人次（第 8 章 8.3 的每日上限）。合并成一次请求不省额度，省的是请求次数 |

toparty、totag 也是同样的 `|` 分隔写法，第 10、11 章用到。

## 9.3 接口原始格式：本章用到的部分

请求地址和第 8 章相同：

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

```json
{
  "touser": "zhangsan|lisi|wangwu",
  "msgtype": "text",
  "agentid": 1000002,
  "text": { "content": "明天上午 9 点销售例会，请准时参加。" }
}
```

| 参数 | 说明 |
|---|---|
| touser | 成员账号列表，多个用 `\|` 分隔，**最多 1000 个**；写 `@all` 是全部成员（第 12 章） |
| 其他参数 | 和第 8 章 8.3 节相同 |

和多人有关的返回字段：

| 字段 | 说明 |
|---|---|
| invaliduser | 无效的账号，`\|` 分隔。官方文档写明：**返回包中的 userid 不区分大小写，统一转为小写** |
| msgid | 这一次请求的消息 ID，几个人共用一个 |

相关的错误码（全局错误码）：

| errcode | 含义 |
|---|---|
| 40032 | 不合法的 UserID 列表长度（超过 1000 个） |
| 40031 | 不合法的 UserID 列表（拼写不对、不在可见范围）。⚠ 什么情况下返回 40031 而不是 81013 或 invaliduser，官方文档没写，未实测 |
| 81013 | 名单里一个有效的人都没有 |
| 82001 | touser、toparty、totag 全部为空 |

格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)、[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述。

真实服务器同样先查凭证：把 9.5 节第 2 步那份 1001 人的请求体存成文件，用假 token 调用，返回的是 40014 而不是 40032（✅ 真实服务器，2026-12-16 实测）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797465075445413278028541], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

## 9.4 第 1 步：一次发给 3 个人

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch09Demo
PS D:\wecom-msg> cd Ch09Demo
```

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch09Demo\Program.cs（第 1 步：一次发给张三、李四、王五）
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

// ② 接收人放在数组里，用 | 连成一个字符串。touser 是字符串，不是 JSON 数组
string[] users = { "zhangsan", "lisi", "wangwu" };
string touser = string.Join("|", users);
Console.WriteLine($"touser：{touser}");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser,
    msgtype = "text",
    agentid = agentId,
    text = new { content = "明天上午 9 点销售例会，请准时参加。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行

```
PS D:\wecom-msg\Ch09Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
touser：zhangsan|lisi|wangwu
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求和投递日志（`SHOWMOCK=1`）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan|lisi|wangwu","msgtype":"text","agentid":1000002,"text":{"content":"明天上午 9 点销售例会，请准时参加。"}}
[收到] zhangsan 张三  text  明天上午 9 点销售例会，请准时参加。
[收到] lisi 李四  text  明天上午 9 点销售例会，请准时参加。
[收到] wangwu 王五  text  明天上午 9 点销售例会，请准时参加。
```

一次请求，三个人各收到一条。`[收到]` 是模拟接口的日志，真实企业里要在三个人的手机上看（⚠ 未实机验证）。

### 拆解

| 代码 | 作用 |
|---|---|
| `string[] users = { … }` | 名单放在数组里。真实程序里从数据库查出来（第 14 章） |
| `string.Join("\|", users)` | 用 `\|` 把数组元素连成一个字符串。和 SQL Server 2017 起的 `STRING_AGG(UserId, '\|')` 是一个意思 |
| `touser,` | 匿名对象的简写，等于 `touser = touser`。变量名正好是接口字段名才能这样写 |
| `Console.WriteLine($"touser：{touser}")` | 发之前把拼好的字符串打出来，名单出问题时一眼能看到 |

## 9.5 超过 1000 人：分批

### 第 2 步：1001 人一次发

示例企业只有 5 个人，凑不出 1000 人。下面的程序用 `test0001`…`test0998` 这些**假账号**凑数：它们不在通讯录里，会进 invaliduser，只是为了演示人数上限。

`Program.cs` 整个替换成：

```csharp
// Ch09Demo\Program.cs（第 2 步：1001 个账号一次发，看服务器怎样拒绝）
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

// ② 凑一份 1001 人的名单：3 个真实账号 + 998 个演示用的假账号
//    （示例企业只有 5 个人，假账号只为凑够人数，它们会进 invaliduser）
var users = new List<string> { "zhangsan", "lisi" };
users.AddRange(Enumerable.Range(1, 998).Select(i => $"test{i:D4}"));
users.Add("wangwu");
Console.WriteLine($"名单共 {users.Count} 人，一次发送");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", users),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "明天上午 9 点销售例会，请准时参加。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
```

运行结果（模拟接口实测）：

```
名单共 1001 人，一次发送
发送失败：{"errcode":40032,"errmsg":"invalid userid list size, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40032"}
```

40032 是「不合法的UserID列表长度」。注意：**超过 1000 人时一个人都没发**，不是发了前 1000 个、丢掉后面的。⚠ 真实服务器返回 40032 是按全局错误码推断的，未实测；模拟接口按官方文档的「最多支持 1000 个」判断，真实服务器统计账号个数时是否去掉重复和空项，⚠ 未核实。

### 第 3 步：每 1000 人一批

.NET 6 起，LINQ 有一个 `Chunk(n)` 方法，把一个序列切成若干个数组，每个最多 n 个元素。1001 人切成两批：1000 个和 1 个。

![2500 人：Chunk(1000) 切成 3 批，每批一个请求、一个返回](images/ch09-02-分批发送每批单独检查.png)

分批以后，每批是**独立的一次请求**，有自己的 errcode、自己的 invaliduser、自己的 msgid。所以要**每批单独检查**：一批失败了，记下来，接着发下一批。

```mermaid
graph TB
    A["名单 users<br/>可能超过 1000 人"] --> B["users.Chunk(1000)<br/>切成若干批"]
    B --> C["取下一批<br/>string.Join 拼成 touser"]
    C --> D{"这一批的 errcode<br/>是不是 0"}
    D -- 是 --> E["记下 msgid<br/>和这批的 invaliduser"]
    D -- 不是 --> F["记下失败的批次<br/>continue，不要 return"]
    E --> G["还有下一批吗<br/>有就回到取下一批"]
    F --> G
```

`Program.cs` 整个替换成：

```csharp
// Ch09Demo\Program.cs（第 3 步：每 1000 人一批，分批发送，每批单独检查）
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

// ① 取 access_token（第 5 章讲过）。一个 token 可以连续发好几批
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 和第 2 步同一份 1001 人的名单（998 个假账号只为凑人数，会进 invaliduser）
var users = new List<string> { "zhangsan", "lisi" };
users.AddRange(Enumerable.Range(1, 998).Select(i => $"test{i:D4}"));
users.Add("wangwu");
Console.WriteLine($"名单共 {users.Count} 人，每批最多 1000 人");

// Chunk(1000) 把名单切成若干个数组，每个最多 1000 个元素，最后一个可能不满
int batchNo = 0;
foreach (string[] batch in users.Chunk(1000))
{
    batchNo++;
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = string.Join("|", batch),
        msgtype = "text",
        agentid = agentId,
        text = new { content = "明天上午 9 点销售例会，请准时参加。" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 每批单独判断：一批失败不影响下一批，所以用 continue 而不是 return
    if ((int)result!["errcode"]! != 0)
    {
        Console.WriteLine($"第 {batchNo} 批 {batch.Length} 人：发送失败 {result["errcode"]}");
        continue;
    }
    // 无效名单可能很长，这里只数个数；需要名单时把 invalid 整个记下来
    string invalid = $"{result["invaliduser"]}";
    int invalidCount = invalid == "" ? 0 : invalid.Split('|').Length;
    Console.WriteLine($"第 {batchNo} 批 {batch.Length} 人：已发送，msgid：{result["msgid"]}，无效 {invalidCount} 人");
}
```

运行结果（模拟接口实测）：

```
名单共 1001 人，每批最多 1000 人
第 1 批 1000 人：已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9，无效 998 人
第 2 批 1 人：已发送，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9，无效 0 人
```

模拟接口的投递日志（`SHOWMOCK=1`，删掉了请求行）：

```
[收到] zhangsan 张三  text  明天上午 9 点销售例会，请准时参加。
[收到] lisi 李四  text  明天上午 9 点销售例会，请准时参加。
[收到] wangwu 王五  text  明天上午 9 点销售例会，请准时参加。
```

第 1 批里的 998 个假账号进了 invaliduser，张三、李四收到；第 2 批只有王五。

### 拆解

| 代码 | 作用 |
|---|---|
| `users.Chunk(1000)` | 按顺序每 1000 个切一段，返回 `IEnumerable<string[]>`。名单 1000 人以内时只有一批，代码不用改 |
| `foreach (string[] batch in …)` | 每一批是一个数组，`string.Join("\|", batch)` 拼成这一批的 touser |
| token 只取一次 | 一个 access_token 有效 2 小时（第 5 章 5.5），连续发几批都用它 |
| `continue` | 这一批失败，跳到下一批。写成 `return` 的话，后面的批次全都不发了 |
| `invalid.Split('\|').Length` | 数无效的人数。空字符串 `Split` 后得到一个空元素，所以先判断 `invalid == ""` |

分批时还要注意两点：

| 注意 | 说明 |
|---|---|
| 每批一个 msgid | 撤回时要把每一批都撤回（第 28 章）。第 28 章存 msgid 时，每批存一行 |
| 同一个人别出现在两批里 | 名单里有重复账号、切开后落在两批，这个人就会收到两条。分批前先 `Distinct()` |
| 频率限制 | 每天的人次上限按总人数算，分批不省额度（第 29 章） |

## 9.6 拆解：账号大小写

企业微信的账号（userid）**不区分大小写**：`ZhangSan` 和 `zhangsan` 是同一个人。官方文档写明，返回包里的 userid 统一转成小写。

把第 1 步的名单改成大小写混写，并加上孙七：

```csharp
string[] users = { "ZhangSan", "LISI", "SunQi" };
```

运行结果（模拟接口实测）：

```
touser：ZhangSan|LISI|SunQi
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invaliduser：sunqi
```

投递日志：

```
[收到] zhangsan 张三  text  明天上午 9 点销售例会，请准时参加。
[收到] lisi 李四  text  明天上午 9 点销售例会，请准时参加。
```

| 现象 | 说明 |
|---|---|
| `ZhangSan`、`LISI` 都收到了 | 按「不区分大小写」，和小写写法一样 |
| invaliduser 是 `sunqi`，不是 `SunQi` | 返回包统一转小写（官方文档写明） |

这对程序有影响：拿 invaliduser 回去和自己的名单比对时，**要忽略大小写比**。比如员工表里存的是 `SunQi`，返回的是 `sunqi`，用 `==` 比就对不上。C# 里写 `string.Equals(a, b, StringComparison.OrdinalIgnoreCase)`。SQL Server 默认排序规则（`Chinese_PRC_CI_AS`，CI 就是不区分大小写）下 `WHERE UserId = 'sunqi'` 本来就能查到 `SunQi`，第 14 章回写无效名单时用得上。

⚠ 发给 `ZhangSan` 时张三能收到，是按官方「不区分大小写」的说法推断的，真实服务器未实测。

## 9.7 改坏一处试试

下面每一处都在第 1 步的程序上改。

### 改坏 1：用逗号分隔

```csharp
string touser = string.Join(",", users);
```

运行结果（模拟接口实测）：

```
touser：zhangsan,lisi,wangwu
发送失败：{"errcode":81013,"errmsg":"user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
```

服务器只认 `|`。`zhangsan,lisi,wangwu` 整串被当成**一个**账号，这个账号不存在，所以全部无效，81013。如果名单里还有别的用 `|` 隔开的有效账号，这一串会作为一个整体出现在 invaliduser 里，比 81013 更难发现。

⚠ 逗号的处理是模拟接口的规则（按官方「用 `|` 分隔」实现），真实服务器未实测；全局错误码里还有一个 40031「不合法的UserID列表」，真实服务器在这种情况下返回 81013 还是 40031 未核实。

### 改坏 2：名单里有重复账号

```csharp
string[] users = { "zhangsan", "lisi", "zhangsan" };
```

运行结果（模拟接口实测）：

```
touser：zhangsan|lisi|zhangsan
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

投递日志：

```
[收到] zhangsan 张三  text  明天上午 9 点销售例会，请准时参加。
[收到] lisi 李四  text  明天上午 9 点销售例会，请准时参加。
```

张三只收到一条。⚠ 「同一个人只收一条」是模拟接口的规则，官方文档没写，真实服务器未实测；重复的账号算不算进 1000 个、算不算人次，也未核实。不管服务器怎样处理，**程序自己先去重**最稳妥：`users.Distinct(StringComparer.OrdinalIgnoreCase)`，连大小写不同的重复也一起去掉。

### 改坏 3：名单里有空字符串

数据库里某个员工的账号列是空的，查出来就会有空字符串：

```csharp
string[] users = { "zhangsan", "", "lisi" };
```

运行结果（模拟接口实测）：

```
touser：zhangsan||lisi
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

张三、李四收到，中间空的那一段被跳过。⚠ 「空的一段被跳过」是模拟接口的规则，真实服务器未实测。

更要紧的是名单**整个为空**的情况，比如查询条件写错、一个人都没查到：

```csharp
string[] users = { };
```

运行结果（模拟接口实测）：

```
touser：
发送失败：{"errcode":82001,"errmsg":"All touser & toparty & totag invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=82001"}
```

82001 是「指定的成员/部门/标签全部为空」。官方文档写明 touser、toparty、totag 不能同时为空，模拟接口按 82001 处理（⚠ 真实服务器未实测）。名单为空时，程序应当在发送前就停下并记一笔，而不是去调接口。

把这三处合在一起，拼 touser 前先清理一遍名单：

```csharp
var clean = users.Where(u => !string.IsNullOrWhiteSpace(u))
                 .Select(u => u.Trim())
                 .Distinct(StringComparer.OrdinalIgnoreCase)
                 .ToArray();
if (clean.Length == 0) { Console.WriteLine("名单为空，不发送"); return; }
```

拼 touser 时改用 `string.Join("|", clean)`。用一份很乱的名单 `{ "ZhangSan", "", "lisi", "zhangsan", " wangwu " }` 实测（模拟接口）：

```
touser：ZhangSan|lisi|wangwu
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

空项和两边的空格去掉了，`ZhangSan` 和 `zhangsan` 只留下先出现的那个。

## 9.8 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40032 | UserID 列表长度不合法 | touser 超过 1000 个账号 | `Chunk(1000)` 分批 | 模拟接口；⚠ 真实服务器未实测 |
| 81013 | 接收人全部非法或无权限 | 用了逗号分隔；名单里的人都不在可见范围；分批后某一批全是无效账号 | 用 `\|`；检查可见范围；这一批记下来，继续下一批 | 模拟接口；⚠ 真实服务器未实测 |
| 82001 | 成员/部门/标签全部为空 | 名单为空，touser 是空字符串 | 发送前检查名单 | 模拟接口；⚠ 真实服务器未实测 |
| 40031 | 不合法的 UserID 列表 | 全局错误码里有，⚠ 具体触发条件未核实 | 检查账号拼写和可见范围 | ⚠ 未实测 |
| 返回 0，invaliduser 里有一长串 | 无 | 名单来自旧数据，有人离职或改了账号 | 把无效名单记下来核对（第 13、14 章） | 模拟接口；⚠ 真实服务器未实测 |
| 40014 | 不合法的 access_token | token 不对；人数超限时也是先报这个 | 重新调 gettoken | ✅ 真实服务器 |

---

## 🧱 类比

touser 写多个人，很像公司前台**按名单代发一批同样的信**：

| 前台按名单发信 | touser 多个人 |
|---|---|
| 一张名单交给前台，前台每人装一个信封 | 一次请求，每人一条单独的消息 |
| 信的内容一模一样 | 所有接收人收到的内容相同 |
| 名单上的工号用顿号隔开，前台才看得懂 | 只认 `\|` |
| 一次最多交 1000 人的名单，多了分几次交 | 最多 1000 个，`Chunk(1000)` |
| 名单上写了两遍的人，前台不会给他装两封（⚠ 模拟接口的规则） | 重复账号只收一条 |
| 退回单上列出查无此人的工号，统一用小写 | invaliduser 统一转小写 |

用 ADO.NET 对照分批：这和用 `SqlBulkCopy` 设 `BatchSize`、或者把几万行的 `INSERT` 拆成每 1000 行一批一样。每批单独提交，一批失败不连累已经提交的批次。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 名单一长就报 40032，一个人都没收到 | 超过 1000 个账号，整个请求被拒绝 | 一律 `Chunk(1000)`，人少时也只是一批 |
| 分批发送，后面几批都没发 | 某一批失败时写了 `return` | 用 `continue`，失败的批次记下来 |
| 逗号分隔的名单返回 81013 | 只认 `\|` | `string.Join("\|", …)` |
| 有人收到两条一样的通知 | 名单里有重复账号，分批后落在两批里 | 拼 touser 前 `Distinct(StringComparer.OrdinalIgnoreCase)` |
| 拿 invaliduser 和员工表比对，对不上 | 返回统一转小写，表里存的是大写 | 忽略大小写比较 |
| 82001 | 查询结果为空，名单是空的，程序照样去发 | 发送前检查名单个数 |

## 🎯 动手练习

### 练习 1：发给 3 人，逐个输出没收到的人

从数组 `{ "zhangsan", "lisi", "sunqi" }` 发一条通知，发完输出有效几人、无效几人，再把没收到的人一行一个列出来。

**验收标准**：

- 输出 `有效 2 人，无效 1 人` 和 `  没收到：sunqi`；
- 把孙七去掉再运行，只输出 `有效 2 人，无效 0 人`，没有多余的空行。

### 练习 2：2500 人分 3 批发送

生成 2500 个账号（`test0001`…`test2500`，把第 1、2 个换成 `zhangsan`、`lisi`，最后一个换成 `wangwu`），用模拟接口分批发送，最后汇总。假账号只为凑够人数，会进 invaliduser。

**验收标准**：

- 每批输出一行：第几批、几人、成功还是失败；
- 有一批全是假账号，它失败了也不影响后面的批次；
- 最后一行汇总：共几人、分几批、成功几批、失败几批。

卡住了看文末参考答案。

## 📌 一句话总结

touser 用 | 连账号，最多 1000 个；超了就分批，每批单独检查。

## 下一章

名单正好是一整个部门时，不用自己列账号。[第 10 章](ch10-send-to-party.md)讲用 toparty 发给部门，以及下级部门的人会不会收到。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：invaliduser 是 `|` 分隔的字符串，用 `Split('|', StringSplitOptions.RemoveEmptyEntries)` 拆成数组。`RemoveEmptyEntries` 让空字符串拆出来是空数组，不会多出一个空元素，后面的 `foreach` 就什么都不输出。

```csharp
// Ch09Demo\Program.cs（练习 1：从数组发给 3 人，逐个输出没收到的人）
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

// ② 接收人放在数组里，用 | 连成一个字符串。touser 是字符串，不是 JSON 数组
string[] users = { "zhangsan", "lisi", "sunqi" };
string touser = string.Join("|", users);
Console.WriteLine($"touser：{touser}");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser,
    msgtype = "text",
    agentid = agentId,
    text = new { content = "明天上午 9 点销售例会，请准时参加。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");

// invaliduser 是 | 分隔的字符串，拆开后逐个输出；为空时 Split 得到空数组，不输出
string[] invalid = $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries);
Console.WriteLine($"有效 {users.Length - invalid.Length} 人，无效 {invalid.Length} 人");
foreach (string u in invalid)
    Console.WriteLine($"  没收到：{u}");
```

模拟接口实测输出：

```
touser：zhangsan|lisi|sunqi
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
有效 2 人，无效 1 人
  没收到：sunqi
```

「有效人数 = 名单人数 − 无效人数」只在名单没有重复、没有空项时成立，名单不干净时先按 9.7 节清理。这里只看了 invaliduser；没有接口许可的人在 unlicenseduser 里，第 13 章一起处理。

### 练习 2 参考答案

思路：在第 3 步的基础上加三个计数变量。失败的批次输出这一批的第一个账号，方便定位是哪一段名单出了问题。

```csharp
// Ch09Demo\Program.cs（练习 2：2500 个账号分 3 批发送，最后汇总）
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

// ② 演示用的 2500 人名单：先生成 2500 个假账号，再把其中三个位置换成真实账号。
//    第 1 批有 zhangsan、lisi，第 2 批全是假账号，第 3 批有 wangwu
var users = Enumerable.Range(1, 2500).Select(i => $"test{i:D4}").ToList();
users[0] = "zhangsan";
users[1] = "lisi";
users[2499] = "wangwu";

int batchNo = 0, okBatches = 0, failBatches = 0, invalidTotal = 0;
foreach (string[] batch in users.Chunk(1000))
{
    batchNo++;
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = string.Join("|", batch),
        msgtype = "text",
        agentid = agentId,
        text = new { content = "本月考勤表已出，请登录系统核对。" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 每批单独判断，失败的批次记下来，接着发下一批
    if ((int)result!["errcode"]! != 0)
    {
        failBatches++;
        Console.WriteLine($"第 {batchNo} 批 {batch.Length} 人：发送失败 {result["errcode"]}，第一个账号 {batch[0]}");
        continue;
    }
    okBatches++;
    int invalidCount = $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries).Length;
    invalidTotal += invalidCount;
    Console.WriteLine($"第 {batchNo} 批 {batch.Length} 人：已发送，msgid：{result["msgid"]}，无效 {invalidCount} 人");
}
Console.WriteLine($"共 {users.Count} 人，分 {batchNo} 批：成功 {okBatches} 批，失败 {failBatches} 批，成功批次里无效 {invalidTotal} 人");
```

模拟接口实测输出：

```
第 1 批 1000 人：已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9，无效 998 人
第 2 批 1000 人：发送失败 81013，第一个账号 test1001
第 3 批 500 人：已发送，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9，无效 499 人
共 2500 人，分 3 批：成功 2 批，失败 1 批，成功批次里无效 1497 人
```

投递日志（`SHOWMOCK=1`）里只有张三、李四、王五三行 `[收到]`。第 2 批的 1000 个账号全是假的，81013 时返回里**没有** invaliduser，所以「无效人数」只能统计成功的批次。真实系统里，失败批次的整份名单要原样记进日志（第 30 章的发送记录表）。
