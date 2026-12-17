# 第 28 章 撤回消息

> 返回 [目录](../README.md)

## 这一章解决什么问题

通知发出去才发现写错了：会议室写错、日期写错、发错了人。企业微信允许应用撤回自己 24 小时内发出的消息，接口是 `message/recall`，只要一个参数：发送时返回的 `msgid`。

难点不在撤回本身，而在 **msgid**：它只在发送那一次的返回里出现，过后没有接口能按内容查回来。所以这一章分两步：先在 SQL Server 里建 `dbo.MessageLog`，**发送成功立即把 msgid 写进去**；再按表里的记录撤回，并把 `Recalled` 改成 1。

## 开始之前

- 前面几章你已经会了：
  - 第 8、9 章：`message/send` 发给一个人、多个人；返回里有 `msgid`；
  - 第 14 章：用 `Microsoft.Data.SqlClient` 连 SQL Server、参数化 `SqlCommand`、两个 NuGet 包和连接串的写法。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，**SQL Server**（2019 以上任何版本，Express 也行）和 SSMS。库 `WeComDemo` 在第 14 章建好了；没建的话先在 SSMS 里新建一个空库 `WeComDemo`。
- 本章新建项目 `D:\wecom-msg\Ch28Demo`，装两个 NuGet 包（方法同第 14 章）：

```
PS D:\wecom-msg\Ch28Demo> dotnet add package Microsoft.Data.SqlClient --version 7.1.1
PS D:\wecom-msg\Ch28Demo> dotnet add package System.Security.Cryptography.Pkcs --version 10.0.16
```

- 本章预计用时：60 分钟。

本章的新概念有两个：**`message/recall`**（按 msgid 撤回应用消息）、**发送时保存 msgid**（发送记录表 `dbo.MessageLog`）。

> ⚠ 连真实企业测试时，消息会真的出现在张三、李四的手机上，再被撤回。先把 `touser` 改成你自己的账号。

---

## 28.1 撤回是什么、什么时候用

**白话定义**：撤回（recall）是让一条已经投递的应用消息从接收人的会话里消失。和你在手机上长按自己的消息选「撤回」类似，只是由程序按 msgid 来做。

![message/recall 能撤回什么](images/ch28-01-能撤回什么.png)

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 通知内容写错（时间、地点、金额） | 撤回后再发一条正确的 |
| 发错了人 | 例如把 A 部门的工资条提醒发给了 B 部门 |
| 程序 bug 连发了几十条 | 按发送记录批量撤回（练习就是这个思路） |
| 审批被撤销，之前的「待审批」提醒作废 | 撤回提醒，避免有人点进去处理 |

**什么时候不该用（或者用不了）**：

| 情况 | 原因 |
|---|---|
| 消息已经发出超过 24 小时 | 接口不允许，返回 42052（28.5 节） |
| 接收人用微信插件（在微信里关注企业）收消息 | 官方说只能撤回企业微信端的数据，微信插件端不支持 |
| 只想撤回其中一个人的那一份 | 一个 msgid 对应整次发送，撤回就是所有人一起撤回（练习 2） |
| 内容只是补充一句 | 撤回会让大家看到「撤回了一条消息」的提示（⚠ 提示文字未实机验证），不如直接补发一条 |
| 敏感内容已经泄露 | 撤回只是从会话里删掉，接收人可能已经看过、截过图 |

## 28.2 接口原始格式

| 项 | 内容 |
|---|---|
| 地址 | `https://qyapi.weixin.qq.com/cgi-bin/message/recall?access_token=ACCESS_TOKEN` |
| 方法 | POST，请求体是 JSON |
| 能撤回什么 | 24 小时内通过「发送应用消息」接口推送的消息；仅企业微信端，微信插件端不支持 |

来源：[撤回应用消息](https://developer.work.weixin.qq.com/document/path/94867)（内容已转述）。

| 参数 | 必须 | 说明 |
|---|---|---|
| `access_token` | 是 | 地址里。必须是发这条消息的那个应用的 token（⚠ 用别的应用的 token 撤回会怎样未实测） |
| `msgid` | 是 | 消息 ID，从发送应用消息接口的返回里得到 |

请求示例：

```json
{ "msgid": "MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9" }
```

返回示例：

```json
{ "errcode": 0, "errmsg": "ok" }
```

| 字段 | 说明 |
|---|---|
| `errcode` | 0 表示撤回成功 |
| `errmsg` | 错误说明 |

| 要点 | 说明 |
|---|---|
| 请求体里只有 msgid | 不写接收人、不写 agentid。撤回的是「那一次发送」 |
| msgid 从哪里来 | 只有 `message/send` 的返回里有。官方文档里没有「按内容、按时间查 msgid」的接口 |
| 24 小时从什么时候算 | 从发送时算（全局错误码 42052：仅可撤回 24 小时内的消息） |
| 撤回后接收人看到什么 | 文档没写（⚠ 未实机验证） |

## 28.3 第 1 步：发送时把 msgid 存下来

### 建表 dbo.MessageLog

| 列 | 类型 | 说明 |
|---|---|---|
| `LogId` | `int IDENTITY`，主键 | 自增编号。撤回时人说「撤回第 3 条」，程序按它找 |
| `MsgId` | `varchar(128)` | 发送返回的 msgid。官方示例的 msgid 是 63 个字符（字母、数字和 `-`、`_`），给 128 留余量（⚠ 最大长度文档没写） |
| `ToUser` | `varchar(max)` | 发给谁，`touser` 原样存，最多 1000 个账号用 `\|` 分隔 |
| `MsgType` | `varchar(32)` | `text`、`textcard` 等 |
| `Summary` | `nvarchar(200)` | 内容摘要。msgid 人看不懂，找「哪一条发错了」要靠它 |
| `SendTime` | `datetime2`，默认 `SYSDATETIME()` | 写库时间，紧跟在发送之后，当发送时间用（判断 24 小时） |
| `Recalled` | `bit`，默认 0 | 1 表示已撤回 |

全书用到这张表的章节都以这一节为准。第 30 章另建 `dbo.Notice`、`dbo.NoticeSendLog` 管通知和发送结果，这张表专门管「能不能撤回」。

```sql
-- code\ch28\sql\01-create-messagelog.sql（第 28 章：发送记录，存 msgid 用来撤回）
-- 在 WeComDemo 库里执行。全书用到这张表的章节都以这个脚本为准。
IF OBJECT_ID(N'dbo.MessageLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MessageLog
    (
        LogId    int           IDENTITY(1,1) NOT NULL,           -- 自增编号，撤回时按它找记录
        MsgId    varchar(128)  NOT NULL,                         -- 发送返回的 msgid，撤回只认它
        ToUser   varchar(max)  NOT NULL,                         -- 发给谁（touser 原样，| 分隔）
        MsgType  varchar(32)   NOT NULL,                         -- 消息类型：text、textcard……
        Summary  nvarchar(200) NOT NULL,                         -- 内容摘要，给人看的，方便找到要撤回的那条
        SendTime datetime2     NOT NULL DEFAULT SYSDATETIME(),   -- 写库的时间，约等于发送时间（判断 24 小时用）
        Recalled bit           NOT NULL DEFAULT 0,               -- 1 已撤回
        CONSTRAINT PK_MessageLog PRIMARY KEY (LogId)
    );
END
```

在 SSMS 里执行（⚠ SSMS 界面未实机验证）：连接到 `.`，工具栏的数据库下拉框选 `WeComDemo`，「新建查询」粘贴脚本，按 F5，消息窗口显示「命令已成功完成」。

沙箱 SQL Server 2022 执行脚本后查 `sys.columns`（实测）：

```
name|type|max_length|is_nullable|is_identity
----|----|----------|-----------|-----------
LogId|int|4|0|1
MsgId|varchar|128|0|0
ToUser|varchar|-1|0|0
MsgType|varchar|32|0|0
Summary|nvarchar|400|0|0
SendTime|datetime2|8|0|0
Recalled|bit|1|0|0
```

`max_length` 是 -1 表示 `max`；`Summary` 是 400，`nvarchar` 每个字 2 个字节，200 个字就是 400。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch28Demo\Program.cs（第 1 步：发送成功后，马上把 msgid 写进 dbo.MessageLog）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 发消息（第 8、9 章）
string toUser = "zhangsan|lisi";
string content = "3 月 5 日 9:00 销售例会改在 3 楼大会议室。";
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = toUser,
    msgtype = "text",
    agentid = agentId,
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：失败就不写库，表里只放真正发出去的消息
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
string msgId = (string)result["msgid"]!;
Console.WriteLine($"已发送，msgid：{msgId}");   // 先打印：万一写库失败，屏幕上还有 msgid
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");

// ④ 马上写库：msgid 只在这一次返回里出现，过后再也查不到
using var conn = new SqlConnection(connStr);
conn.Open();
using var cmd = new SqlCommand(
    "INSERT INTO dbo.MessageLog (MsgId, ToUser, MsgType, Summary) OUTPUT INSERTED.LogId " +
    "VALUES (@MsgId, @ToUser, @MsgType, @Summary)", conn);
cmd.Parameters.AddWithValue("@MsgId", msgId);
cmd.Parameters.AddWithValue("@ToUser", toUser);
cmd.Parameters.AddWithValue("@MsgType", "text");
cmd.Parameters.AddWithValue("@Summary", content.Length <= 200 ? content : content[..200]);   // 列宽 200 个字
int logId = (int)cmd.ExecuteScalar()!;
Console.WriteLine($"已写入 dbo.MessageLog，LogId：{logId}");
```

### 运行结果（模拟接口 + 沙箱 SQL Server 2022 实测）

```
PS D:\wecom-msg\Ch28Demo> dotnet run
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
已写入 dbo.MessageLog，LogId：1
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan|lisi","msgtype":"text","agentid":1000002,"text":{"content":"3 月 5 日 9:00 销售例会改在 3 楼大会议室。"}}
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会改在 3 楼大会议室。
[收到] lisi 李四  text  3 月 5 日 9:00 销售例会改在 3 楼大会议室。
```

在 SSMS 里执行 `SELECT * FROM dbo.MessageLog`（实测。测试脚本用 `|` 分隔列，`ToUser` 列本身的 `zhangsan|lisi` 里也有一个 `|`）：

```
LogId|MsgId|ToUser|MsgType|Summary|SendTime|Recalled
-----|-----|------|-------|-------|--------|--------
1|MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9|zhangsan|lisi|text|3 月 5 日 9:00 销售例会改在 3 楼大会议室。|2026-12-17 00:12:21.1291967|0
```

**看到什么算对**：屏幕上先有 msgid，再有 LogId；表里多了一行，`Recalled` 是 0。⚠ `MOCK_MSG_…` 是模拟接口生成的，真实 msgid 的样子以官方示例为准；真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| errcode 不是 0 就 `return` | 发送失败没有 msgid，不写库 |
| 先 `Console.WriteLine` msgid，再写库 | 写库万一失败（连不上库、表没建），屏幕上还有 msgid，可以手工补一条 INSERT |
| `OUTPUT INSERTED.LogId` + `ExecuteScalar()` | 插入的同时取回自增编号，一条语句搞定。和 WebForm 里常用的 `SELECT SCOPE_IDENTITY()` 效果一样 |
| `content.Length <= 200 ? content : content[..200]` | `Summary` 列只有 200 个字，长内容截一段，避免「将截断字符串」的错误 |
| `SendTime`、`Recalled` 不传 | 用表上的默认值 |

为什么是「先发送，后写库」：和第 14 章一样，企业微信那一步发出去就收不回来（撤回也不等于没发过，接收人可能已经看到），数据库那一步补得上。两步之间把 msgid 打印出来，是给「写库失败」留的后路。

![msgid 只出现一次，要马上存下来](images/ch28-02-msgid的去向.png)

## 28.4 第 2 步：按记录撤回

### 为什么演示程序在一次运行里先发后撤

![为什么演示程序在一次运行里先发后撤](images/ch28-03-两次运行.png)

| | 真实环境 | 本书的模拟接口 |
|---|---|---|
| 发送程序和撤回程序 | 两个程序（或者同一个程序的两种用法），隔几分钟、几小时运行 | 同上 |
| 两次运行之间，服务器记不记得这条消息 | 记得，24 小时内都能撤回 | **不记得**：每次 `dotnet run` 模拟接口都重新启动，发过的消息全部清空 |
| 第二次运行撤回第一次的 msgid | 成功 | 返回 40035（28.5 节实测） |

所以第 2 步的程序先做一遍第 1 步（发送、写库），紧接着按 LogId **从表里**取出 msgid 撤回。撤回那一段（⑤）不用上面的 `msgId` 变量，只认数据库里的记录。你在真实环境里用时，把 ②③④ 删掉，只留 ⑤，就是一个独立的撤回程序：

```
PS D:\wecom-msg\Ch28Demo> dotnet run -- 3 5
```

意思是撤回 LogId 为 3 和 5 的两条。

### 程序流程

```mermaid
graph TB
    A["按 LogId 查 dbo.MessageLog"] --> B{"查到了吗"}
    B -- 没有 --> C["提示：表里没有这条记录"]
    B -- 有 --> D{"Recalled 是 1 吗"}
    D -- 是 --> E["提示：已经撤回过<br/>不调接口"]
    D -- 否 --> F["调 message/recall"]
    F --> G{"errcode 是 0 吗"}
    G -- 是 --> H["UPDATE Recalled = 1"]
    G -- 否 --> I["打印错误<br/>Recalled 保持 0"]
```

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch28Demo\Program.cs（第 2 步：按 dbo.MessageLog 里的记录撤回）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先发一条并写库（和第 1 步一样）。
//    模拟接口每次运行都会忘掉发过的消息，所以演示时发送和撤回放在同一次运行里；
//    真实环境里②③④和⑤通常是两个程序，在不同的时间运行
string toUser = "zhangsan|lisi";
string content = "3 月 5 日 9:00 销售例会改在 3 楼大会议室。";
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = toUser,
    msgtype = "text",
    agentid = agentId,
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：失败就不写库，表里只放真正发出去的消息
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
string msgId = (string)result["msgid"]!;
Console.WriteLine($"已发送，msgid：{msgId}");   // 先打印：万一写库失败，屏幕上还有 msgid
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");

// ④ 马上写库：msgid 只在这一次返回里出现，过后再也查不到
using var conn = new SqlConnection(connStr);
conn.Open();
using var cmd = new SqlCommand(
    "INSERT INTO dbo.MessageLog (MsgId, ToUser, MsgType, Summary) OUTPUT INSERTED.LogId " +
    "VALUES (@MsgId, @ToUser, @MsgType, @Summary)", conn);
cmd.Parameters.AddWithValue("@MsgId", msgId);
cmd.Parameters.AddWithValue("@ToUser", toUser);
cmd.Parameters.AddWithValue("@MsgType", "text");
cmd.Parameters.AddWithValue("@Summary", content.Length <= 200 ? content : content[..200]);   // 列宽 200 个字
int logId = (int)cmd.ExecuteScalar()!;
Console.WriteLine($"已写入 dbo.MessageLog，LogId：{logId}");

// ⑤ 按 LogId 撤回：运行时可以给几个 LogId（dotnet run -- 1 2），不给就撤回刚发的这条
int[] recallIds = args.Length > 0 ? args.Select(int.Parse).ToArray() : [logId];
foreach (int id in recallIds)
{
    // 从表里取 msgid，不用上面的变量：撤回程序只认数据库里的记录
    using var find = new SqlCommand("SELECT MsgId, Recalled FROM dbo.MessageLog WHERE LogId = @LogId", conn);
    find.Parameters.AddWithValue("@LogId", id);
    using var reader = find.ExecuteReader();
    if (!reader.Read()) { Console.WriteLine($"LogId {id}：表里没有这条记录"); continue; }
    string recallMsgId = reader.GetString(0);
    bool recalled = reader.GetBoolean(1);
    reader.Close();
    if (recalled) { Console.WriteLine($"LogId {id}：已经撤回过，不再调用接口"); continue; }

    var recallResp = await http.PostAsJsonAsync($"message/recall?access_token={token}", new { msgid = recallMsgId }, json);
    var recallResult = await recallResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)recallResult!["errcode"]! != 0)
    {
        // 撤回失败：表里不改，Recalled 还是 0
        Console.WriteLine($"LogId {id}：撤回失败：{recallResult.ToJsonString(json)}");
        continue;
    }

    // 撤回成功才改 Recalled
    using var update = new SqlCommand("UPDATE dbo.MessageLog SET Recalled = 1 WHERE LogId = @LogId", conn);
    update.Parameters.AddWithValue("@LogId", id);
    update.ExecuteNonQuery();
    Console.WriteLine($"LogId {id}：已撤回，msgid：{recallMsgId}");
}
```

### 运行结果（模拟接口 + 沙箱 SQL Server 2022 实测）

不带参数运行，撤回刚发的那一条：

```
PS D:\wecom-msg\Ch28Demo> dotnet run
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
已写入 dbo.MessageLog，LogId：1
LogId 1：已撤回，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan|lisi","msgtype":"text","agentid":1000002,"text":{"content":"3 月 5 日 9:00 销售例会改在 3 楼大会议室。"}}
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会改在 3 楼大会议室。
[收到] lisi 李四  text  3 月 5 日 9:00 销售例会改在 3 楼大会议室。
POST /cgi-bin/message/recall?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
[撤回] MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9  从这些人的会话里撤回：zhangsan 张三、lisi 李四
```

`SELECT LogId, MsgId, Summary, Recalled FROM dbo.MessageLog`（实测）：

```
LogId|MsgId|Summary|Recalled
-----|-----|-------|--------
1|MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9|3 月 5 日 9:00 销售例会改在 3 楼大会议室。|1
```

**看到什么算对**：撤回请求体里只有 `msgid`；模拟接口日志显示从张三、李四两个人的会话里撤回；表里 `Recalled` 从 0 变成 1。张三、李四手机上消息消失、显示什么提示，⚠ 未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `args.Length > 0 ? args.Select(int.Parse).ToArray() : [logId]` | `dotnet run -- 3 5` 时撤回 3 和 5；不给参数就撤回刚发的。`[logId]` 是 C# 12 起的集合表达式，等于 `new[] { logId }` |
| `SELECT MsgId, Recalled … WHERE LogId = @LogId` | msgid 从表里取。撤回程序和发送程序不在同一次运行里时，只有表里有 |
| `reader.Close()` | 同一个连接上，`SqlDataReader` 没关时不能再执行别的命令。后面还要 `UPDATE`，先关掉 |
| `if (recalled) … continue;` | 已经撤回过的不再调接口（28.5 改坏 3 看去掉它会怎样） |
| `new { msgid = recallMsgId }` | 请求体只有这一个字段 |
| 失败时 `continue`，不 `UPDATE` | 撤回失败表里保持 0，下次查表还能看出它没撤回成功 |
| 成功才 `UPDATE Recalled = 1` | 顺序和发送时一样：企业微信那一步成功了，再改数据库 |

连真实服务器（✅ 真实服务器）：示例企业 ID 是假的，在取 token 时停下：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797466847181144024989469], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

用 curl 直接调 `message/recall`（✅ 真实服务器）：带假 token 是 40014，不带 token 是 41001：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}' "https://qyapi.weixin.qq.com/cgi-bin/message/recall?access_token=FAKE"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797466848596314061934588], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
$ curl -s -X POST -H "Content-Type: application/json" -d '{"msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}' "https://qyapi.weixin.qq.com/cgi-bin/message/recall"
{"errcode":41001,"errmsg":"access_token missing, hint: [1797466849396420313298839], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

## 28.5 改坏一处试试

都在第 2 步的程序上实测（模拟接口 + 沙箱 SQL Server 2022），每次都重建 `WeComDemo` 库。

### 改坏 1：超过 24 小时

沙箱里不能真的等 24 小时。模拟接口有一个开关 `MOCK_RECALL_EXPIRED=1`：所有撤回都按「超过 24 小时」处理。程序不改，运行结果（实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
已写入 dbo.MessageLog，LogId：1
LogId 1：撤回失败：{"errcode":42052,"errmsg":"msgid expired, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=42052"}
```

```
LogId|MsgId|Summary|Recalled
-----|-----|-------|--------
1|MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9|3 月 5 日 9:00 销售例会改在 3 楼大会议室。|0
```

42052 在全局错误码文档里是「msgid已过期」，说明是「仅可撤回24小时内的消息」。`Recalled` 保持 0。⚠ 真实服务器的 42052 未实测（要等 24 小时，用假 token 碰不到）；`msgid expired` 是模拟接口的写法。

超过 24 小时只能补发一条更正通知。程序也可以撤回前先看 `SendTime`，超过 24 小时直接提示，不去调接口（练习 1）。

### 改坏 2：msgid 写错

假设复制 msgid 时漏了最后一个字符：

```csharp
    var recallResp = await http.PostAsJsonAsync($"message/recall?access_token={token}", new { msgid = recallMsgId[..^1] }, json);
```

运行结果（实测）：

```
LogId 1：撤回失败：{"errcode":40035,"errmsg":"invalid msgid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

模拟接口日志里，撤回请求的 msgid 少了末尾的 `9`：

```
POST /cgi-bin/message/recall?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz"}
```

官方文档没写 msgid 不存在时返回什么。模拟接口返回 40035「不合法的参数」（⚠ 真实服务器未实测）。

**同样会得到 40035 的情况：两次运行。** 先用脚本 `02-earlier-run.sql` 往表里放一条「上一次运行」发的记录（LogId 1），再运行第 2 步，撤回 LogId 1 和本次新发的 LogId 2：

```sql
-- code\ch28\sql\02-earlier-run.sql（第 28 章 28.5：模拟「上一次运行」留在表里的记录）
-- 只用于在模拟接口上实测：这条 msgid 是上一次运行时模拟接口发的，模拟接口重启后已经不认识它
INSERT INTO dbo.MessageLog (MsgId, ToUser, MsgType, Summary)
VALUES ('MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9', 'zhangsan|lisi', 'text', N'3 月 5 日 9:00 销售例会，请准时参加。');
```

```
PS D:\wecom-msg\Ch28Demo> dotnet run -- 1 2
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
已写入 dbo.MessageLog，LogId：2
LogId 1：撤回失败：{"errcode":40035,"errmsg":"invalid msgid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
LogId 2：已撤回，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

```
LogId|MsgId|Summary|Recalled
-----|-----|-------|--------
1|MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9|3 月 5 日 9:00 销售例会，请准时参加。|0
2|MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9|3 月 5 日 9:00 销售例会改在 3 楼大会议室。|1
```

LogId 1 的 msgid 是「上一次运行」时模拟接口发的，模拟接口重启后已经不认识它。这就是 28.4 节说的，演示时要在同一次运行里先发后撤。真实服务器不会重启清空，24 小时内能撤回（⚠ 未实机验证）。

另外注意：模拟接口每次重启 msgid 都从 `MOCK_MSG_000001` 重新编号，表里可能出现两行 msgid 相同。真实 msgid 不会重复，这是模拟接口的简化。

### 改坏 3：同一条撤回两次

先不改代码，运行 `dotnet run -- 1 1`，让程序撤回 LogId 1 两次（实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
已写入 dbo.MessageLog，LogId：1
LogId 1：已撤回，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
LogId 1：已经撤回过，不再调用接口
```

第二次查表时 `Recalled` 已经是 1，程序没有调接口。模拟接口日志里也只有一次 `message/recall`。

再把 `if (recalled) { … continue; }` 这一行删掉，同样运行 `dotnet run -- 1 1`（实测）：

```
LogId 1：已撤回，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
LogId 1：撤回失败：{"errcode":40035,"errmsg":"msg already recalled, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

模拟接口对「已经撤回过」返回 40035。官方文档没写撤回两次的结果（⚠ 真实服务器未实测，可能是别的错误码，也可能直接返回 0）。不管服务器怎样处理，程序先查 `Recalled` 都不吃亏：少调一次接口，输出也说得清楚。

## 28.6 出错了怎么办

| errcode / 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 42052 msgid 已过期 | 发出超过 24 小时 | 补发更正通知；撤回前先看 `SendTime`（练习 1） | 模拟接口；⚠ 真实服务器未实测 |
| 40035 不合法的参数 | msgid 写错、不存在（模拟接口的规则） | 从 `dbo.MessageLog` 取，不要手工复制 | 模拟接口；⚠ 真实服务器未实测 |
| 撤回两次 | 已经撤回过 | 先查 `Recalled` | 模拟接口返回 40035；⚠ 真实服务器未实测 |
| 撤回成功，有人说还能看到 | 他在微信插件里收的消息，不支持撤回 | 补发一条「上一条作废」的说明 | ⚠ 未实机验证（取自官方说明） |
| 表里找不到那条消息的 msgid | 发送时没存，或写库失败 | 发送成功立即写库；写库前先打印 msgid | ✅ 沙箱实测写库流程 |
| `SqlException`：将截断字符串或二进制数据 | `Summary` 超过 200 个字 | 截断后再写（第 1 步的写法） | ⚠ 未实测（SQL Server 标准行为） |
| 40014 / 41001 | access_token 不对 / 没带 | 见第 5 章 | ✅ 真实服务器 |

---

## 🧱 类比

msgid 像快递单号。快递员把包裹送到了（消息投递了），你想追回，快递公司只问一句「单号多少？」。单号只印在寄件时给你的那张底单上（发送的返回），底单扔了就追不回来。所以寄件员（程序）每寄一件，就把底单号抄进登记簿（`dbo.MessageLog`）。超过 24 小时，快递公司不接受追回（42052）。

用 SQL Server 对照：`message/recall` 像一条只能按主键删除的 `DELETE … WHERE MsgId = @MsgId`，而且只对最近 24 小时的行有效；没有 `WHERE Summary LIKE …` 这种按内容找的写法。所以按内容找记录这件事，要在你自己的表里做。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 发现发错了，想撤回，却找不到 msgid | 发送程序只打印了 msgid，没有存 | 发送成功立即写库（第 1 步） |
| 在模拟接口上，第二次运行撤回第一次的消息，返回 40035 | 模拟接口每次运行都重启，消息不保留 | 演示时在同一次运行里先发后撤；真实环境不受影响 |
| 只想撤回发错的那一个人，结果所有人的都撤回了 | 一个 msgid 对应整次发送 | 给不同的人发不同内容时分开发，各存各的 msgid |
| 撤回成功，表里 `Recalled` 还是 0 | 只调了接口，忘了 `UPDATE` | 成功后马上更新 |
| 撤回失败也把 `Recalled` 改成了 1 | 没判断 errcode | errcode 是 0 才更新 |
| 程序和 SQL Server 不在同一时区，24 小时算错 | `SendTime` 是 SQL Server 的时间，`DateTime.Now` 是程序所在电脑的时间 | 两边用同一个时区；或者在 SQL 里用 `DATEDIFF(MINUTE, SendTime, SYSDATETIME())` 算 |

## 🎯 动手练习

### 练习 1：撤回前先看发送时间

改第 2 步：撤回前读出 `SendTime`，已经超过 24 小时的不调接口，直接提示「超过 24 小时，不能撤回」。为了能测，用下面的脚本放一条 25 小时以前的记录（LogId 1），再运行 `dotnet run -- 1 2`：

```sql
-- code\ch28\sql\03-old-row.sql（练习 1：放一条 25 小时以前的记录）
INSERT INTO dbo.MessageLog (MsgId, ToUser, MsgType, Summary, SendTime)
VALUES ('MOCK_MSG_000009_vcT8gGc7dFb4bxT35ONjBDz9', 'zhangsan', 'text', N'昨天的值班安排', DATEADD(HOUR, -25, SYSDATETIME()));
```

**验收标准**：

- LogId 1 输出「…已经超过 24 小时，不能撤回」，模拟接口日志里没有它的撤回请求；
- LogId 2（本次新发的）正常撤回，`Recalled` 变成 1；
- 能说出：为什么判断时留了 10 分钟余量。

### 练习 2：一次发给三个人，能不能只撤回一个

把第 2 步的接收人改成 `zhangsan|lisi|wangwu`，运行，看模拟接口日志里撤回了哪些人。

**验收标准**：

- 日志显示从张三、李四、王五三个人的会话里撤回；
- 表里只有一行记录，`Recalled` 是 1；
- 能说出：要做到「只撤回王五的」，发送时应该怎样发。

卡住了看文末参考答案。

## 📌 一句话总结

发送成功立刻存 msgid，24 小时内按记录调 message/recall 撤回。

## 下一章

下一章讲发送频率：每个应用每天能发多少人次，同一个人每分钟最多收几条，超出时为什么接口不报错：[第 29 章 发送频率限制](ch29-send-limits.md)。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

思路：`SELECT` 多取一列 `SendTime`，用 `reader.GetDateTime(2)` 读出来，和 `DateTime.Now` 比较。

```csharp
// Ch28Demo\Program.cs（练习 1：撤回前先看发送时间，超过 24 小时就不调接口）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先发一条并写库（和第 1 步一样）。
//    模拟接口每次运行都会忘掉发过的消息，所以演示时发送和撤回放在同一次运行里；
//    真实环境里②③④和⑤通常是两个程序，在不同的时间运行
string toUser = "zhangsan|lisi";
string content = "3 月 5 日 9:00 销售例会改在 3 楼大会议室。";
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = toUser,
    msgtype = "text",
    agentid = agentId,
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：失败就不写库，表里只放真正发出去的消息
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
string msgId = (string)result["msgid"]!;
Console.WriteLine($"已发送，msgid：{msgId}");   // 先打印：万一写库失败，屏幕上还有 msgid
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");

// ④ 马上写库：msgid 只在这一次返回里出现，过后再也查不到
using var conn = new SqlConnection(connStr);
conn.Open();
using var cmd = new SqlCommand(
    "INSERT INTO dbo.MessageLog (MsgId, ToUser, MsgType, Summary) OUTPUT INSERTED.LogId " +
    "VALUES (@MsgId, @ToUser, @MsgType, @Summary)", conn);
cmd.Parameters.AddWithValue("@MsgId", msgId);
cmd.Parameters.AddWithValue("@ToUser", toUser);
cmd.Parameters.AddWithValue("@MsgType", "text");
cmd.Parameters.AddWithValue("@Summary", content.Length <= 200 ? content : content[..200]);   // 列宽 200 个字
int logId = (int)cmd.ExecuteScalar()!;
Console.WriteLine($"已写入 dbo.MessageLog，LogId：{logId}");

// ⑤ 按 LogId 撤回：运行时可以给几个 LogId（dotnet run -- 1 2），不给就撤回刚发的这条
int[] recallIds = args.Length > 0 ? args.Select(int.Parse).ToArray() : [logId];
foreach (int id in recallIds)
{
    // 从表里取 msgid，不用上面的变量：撤回程序只认数据库里的记录
    using var find = new SqlCommand("SELECT MsgId, Recalled, SendTime FROM dbo.MessageLog WHERE LogId = @LogId", conn);
    find.Parameters.AddWithValue("@LogId", id);
    using var reader = find.ExecuteReader();
    if (!reader.Read()) { Console.WriteLine($"LogId {id}：表里没有这条记录"); continue; }
    string recallMsgId = reader.GetString(0);
    bool recalled = reader.GetBoolean(1);
    DateTime sendTime = reader.GetDateTime(2);
    reader.Close();
    if (recalled) { Console.WriteLine($"LogId {id}：已经撤回过，不再调用接口"); continue; }
    // SendTime 是写库时间，比服务器上的发送时间晚一点点；留 10 分钟余量，23 小时 50 分以后就不试了
    if (DateTime.Now - sendTime > TimeSpan.FromHours(24) - TimeSpan.FromMinutes(10))
    {
        Console.WriteLine($"LogId {id}：{sendTime:MM-dd HH:mm} 发的，已经超过 24 小时，不能撤回");
        continue;
    }

    var recallResp = await http.PostAsJsonAsync($"message/recall?access_token={token}", new { msgid = recallMsgId }, json);
    var recallResult = await recallResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)recallResult!["errcode"]! != 0)
    {
        // 撤回失败：表里不改，Recalled 还是 0
        Console.WriteLine($"LogId {id}：撤回失败：{recallResult.ToJsonString(json)}");
        continue;
    }

    // 撤回成功才改 Recalled
    using var update = new SqlCommand("UPDATE dbo.MessageLog SET Recalled = 1 WHERE LogId = @LogId", conn);
    update.Parameters.AddWithValue("@LogId", id);
    update.ExecuteNonQuery();
    Console.WriteLine($"LogId {id}：已撤回，msgid：{recallMsgId}");
}
```

模拟接口 + 沙箱 SQL Server 2022 实测（先执行 `01-create-messagelog.sql` 和 `03-old-row.sql`）：

```
PS D:\wecom-msg\Ch28Demo> dotnet run -- 1 2
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
已写入 dbo.MessageLog，LogId：2
LogId 1：12-15 23:20 发的，已经超过 24 小时，不能撤回
LogId 2：已撤回，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志里只有一次撤回请求（LogId 2 的）：

```
POST /cgi-bin/message/recall?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
[撤回] MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9  从这些人的会话里撤回：zhangsan 张三、lisi 李四
```

```
LogId|MsgId|Summary|SendTime|Recalled
-----|-----|-------|--------|--------
1|MOCK_MSG_000009_vcT8gGc7dFb4bxT35ONjBDz9|昨天的值班安排|2026-12-15 23:20:13.7159999|0
2|MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9|3 月 5 日 9:00 销售例会改在 3 楼大会议室。|2026-12-17 00:20:19.0577946|1
```

为什么留 10 分钟余量：`SendTime` 是写库的时间，比企业微信服务器记录的发送时间晚一点；两台电脑的时钟也可能差几分钟。卡着 24 小时整去撤回，可能刚好过期，得到 42052。留余量以后，最坏的情况是 23 小时 55 分的消息没去试，这时再手工处理也来得及。

### 练习 2 参考答案

只改一行接收人：

```csharp
// Ch28Demo\Program.cs（练习 2：一次发给三个人，撤回时三个人的都撤回）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先发一条并写库（和第 1 步一样）。
//    模拟接口每次运行都会忘掉发过的消息，所以演示时发送和撤回放在同一次运行里；
//    真实环境里②③④和⑤通常是两个程序，在不同的时间运行
string toUser = "zhangsan|lisi|wangwu";
string content = "3 月 5 日 9:00 销售例会改在 3 楼大会议室。";
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = toUser,
    msgtype = "text",
    agentid = agentId,
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：失败就不写库，表里只放真正发出去的消息
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
string msgId = (string)result["msgid"]!;
Console.WriteLine($"已发送，msgid：{msgId}");   // 先打印：万一写库失败，屏幕上还有 msgid
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");

// ④ 马上写库：msgid 只在这一次返回里出现，过后再也查不到
using var conn = new SqlConnection(connStr);
conn.Open();
using var cmd = new SqlCommand(
    "INSERT INTO dbo.MessageLog (MsgId, ToUser, MsgType, Summary) OUTPUT INSERTED.LogId " +
    "VALUES (@MsgId, @ToUser, @MsgType, @Summary)", conn);
cmd.Parameters.AddWithValue("@MsgId", msgId);
cmd.Parameters.AddWithValue("@ToUser", toUser);
cmd.Parameters.AddWithValue("@MsgType", "text");
cmd.Parameters.AddWithValue("@Summary", content.Length <= 200 ? content : content[..200]);   // 列宽 200 个字
int logId = (int)cmd.ExecuteScalar()!;
Console.WriteLine($"已写入 dbo.MessageLog，LogId：{logId}");

// ⑤ 按 LogId 撤回：运行时可以给几个 LogId（dotnet run -- 1 2），不给就撤回刚发的这条
int[] recallIds = args.Length > 0 ? args.Select(int.Parse).ToArray() : [logId];
foreach (int id in recallIds)
{
    // 从表里取 msgid，不用上面的变量：撤回程序只认数据库里的记录
    using var find = new SqlCommand("SELECT MsgId, Recalled FROM dbo.MessageLog WHERE LogId = @LogId", conn);
    find.Parameters.AddWithValue("@LogId", id);
    using var reader = find.ExecuteReader();
    if (!reader.Read()) { Console.WriteLine($"LogId {id}：表里没有这条记录"); continue; }
    string recallMsgId = reader.GetString(0);
    bool recalled = reader.GetBoolean(1);
    reader.Close();
    if (recalled) { Console.WriteLine($"LogId {id}：已经撤回过，不再调用接口"); continue; }

    var recallResp = await http.PostAsJsonAsync($"message/recall?access_token={token}", new { msgid = recallMsgId }, json);
    var recallResult = await recallResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)recallResult!["errcode"]! != 0)
    {
        // 撤回失败：表里不改，Recalled 还是 0
        Console.WriteLine($"LogId {id}：撤回失败：{recallResult.ToJsonString(json)}");
        continue;
    }

    // 撤回成功才改 Recalled
    using var update = new SqlCommand("UPDATE dbo.MessageLog SET Recalled = 1 WHERE LogId = @LogId", conn);
    update.Parameters.AddWithValue("@LogId", id);
    update.ExecuteNonQuery();
    Console.WriteLine($"LogId {id}：已撤回，msgid：{recallMsgId}");
}
```

模拟接口 + 沙箱 SQL Server 2022 实测（`SHOWMOCK=1`）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
已写入 dbo.MessageLog，LogId：1
LogId 1：已撤回，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
--- mock log
[收到] zhangsan 张三  text  3 月 5 日 9:00 销售例会改在 3 楼大会议室。
[收到] lisi 李四  text  3 月 5 日 9:00 销售例会改在 3 楼大会议室。
[收到] wangwu 王五  text  3 月 5 日 9:00 销售例会改在 3 楼大会议室。
POST /cgi-bin/message/recall?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
[撤回] MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9  从这些人的会话里撤回：zhangsan 张三、lisi 李四、wangwu 王五
```

```
LogId|MsgId|ToUser|Recalled
-----|-----|------|--------
1|MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9|zhangsan|lisi|wangwu|1
```

一次发送只有一个 msgid，撤回就是三个人一起撤回，请求体里没有地方写「只撤回谁」。要能单独撤回王五的，发送时就给每个人单独发一次（`touser` 只写一个人），每次各得一个 msgid、各写一行记录。代价是调用次数变多，第 29 章会讲每天的人次限制：一次发给 3 个人和分 3 次各发 1 个人，人次是一样的。
