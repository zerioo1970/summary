# 第 30 章 从数据库读通知发到对应的群

## 这一章解决什么问题

前面 29 章，每个程序都是「写死一个 chatid，发一条消息」。真实的业务不是这样：价格调整、审批结果、到货提醒，是业务系统在各种时候产生的，要发到哪个群也各不相同。

这一章把前面学的东西串起来：业务系统只往一张通知表里写一行，由一个发送程序把通知读出来，找到对应的群发出去，并把每次发送的结果记下来。发送失败的，下次运行时重发；重发 3 次还不行，就不再重发，等人来查。

这一章没有新的企业微信接口，也没有新概念。要讲清楚的是怎样把几件已经会做的事组合成一个可靠的程序：表怎样设计、状态怎样变化、出错时怎样做才不丢通知也不重复发。

## 开始之前

- 前面几章你已经会了：
  - 第 9 章：`dbo.WeComAppChat` 群表，ADO.NET 写库；
  - 第 18 章：停用的群 `IsActive = 0`，不再往里发消息；
  - 第 19 章：`appchat/send` 发文本消息；
  - 第 21 章：发 markdown 消息；
  - 第 29 章：批量发送时每条之间等一会儿，45009 是什么。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK + SQL Server（库 `WeComDemo`，第 9 章建的）。
- NuGet 包：`Microsoft.Data.SqlClient` 7.1.1 和 `System.Security.Cryptography.Pkcs` 10.0.16（第 9 章讲过为什么要第二个）。
- 本章预计用时：1.5 小时。

本章的新概念：无（组合第 9、18、19、21、29 章）。

---

## 30.1 要做什么

**一句话**：业务系统往 `dbo.Notice` 写通知，通知里写「目标群用途」，例如「销售部通知」；发送程序按用途在 `dbo.WeComAppChat` 里找到启用的群，把通知发进去，把结果写进 `dbo.NoticeSendLog`，再改通知的状态。

![一条通知从业务系统到群里的完整路线](images/ch30-01-通知从业务系统到群.png)

为什么不让业务系统（例如你的 WebForm 网站）直接调 `appchat/send`？

| 业务系统直接调接口 | 业务系统写表，发送程序去发 |
|---|---|
| 网站要保存企业 ID 和 Secret，每个调用的页面都要写取 token、发消息、判断 errcode | 只有发送程序知道 Secret，网站只会 `INSERT` |
| 企业微信慢了或网络断了，用户点「保存」要等着，甚至报错 | 写一行表只要几毫秒，用户感觉不到 |
| 发送失败了，通知就丢了，除非每个页面都自己写重试 | 失败的通知还在表里，下次自动重发 |
| 一次审批通过 50 单，网站同时发 50 条，容易碰到第 29 章的限制 | 发送程序按顺序发，每条之间等一会儿 |
| 事后问「这条通知发了没有」，查不到 | 发送记录表里每次发送都有一行 |

用你熟悉的做法对照：这和「网站下单后往邮件队列表写一行，由 Windows 服务或作业去发邮件」是同一个思路。表在中间起缓冲作用（queue table，队列表）。

**用在什么场景**：

| 场景 | 通知的「目标群用途」 |
|---|---|
| ERP 里调价后通知销售 | 销售部通知 |
| 项目管理系统里样机到货、节点延期 | 超声项目（每个项目一个群） |
| 每天的日报、库存预警 | 按部门或业务线 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 消息必须几秒内送到（例如报警） | 定时程序每 5 分钟才运行一次（第 31 章）。要么缩短间隔，要么由业务系统直接调接口，并自己处理失败 |
| 通知只发给某个人 | 用应用消息发给个人（第 1 章 1.4 节），表结构可以照搬，把「目标群用途」换成 userid |
| 一个用途对应的群经常变、一条通知要发到很多群 | 本章的主程序是「一种用途一个群」。一条发到多个群见练习 1 |

## 30.2 表结构

三张表：

![三张表的关系](images/ch30-02-三张表的关系.png)

| 表 | 谁写 | 写什么 |
|---|---|---|
| `dbo.WeComAppChat` | 建群程序（第 9 章），停用时改 IsActive（第 18 章） | 群的 chatid、群名、用途 |
| `dbo.Notice` | 业务系统 `INSERT`，发送程序改状态 | 要发的通知：用途、消息类型、标题、内容、状态 |
| `dbo.NoticeSendLog` | 发送程序 | 每发一次一行：发到哪个群、errcode、errmsg、时间 |

**通知用「用途」找群，不直接写 chatid。** 业务系统的开发人员不需要知道 chatid，也不需要在两个系统之间同步 chatid。销售部的群换了（旧群停用，新群建好，用途还是「销售部通知」），只改群表，业务系统一行代码都不用动。代价是：同一个用途只能有一个启用的群，否则找到哪个算哪个（练习 1 讲发到多个群）。

`dbo.Notice` 的几个字段：

| 字段 | 类型 | 说明 |
|---|---|---|
| NoticeId | int 自增 | 主键 |
| Purpose | nvarchar(100) | 目标群用途，和 `WeComAppChat.Purpose` 按值匹配 |
| MsgType | varchar(10) | `text` 或 `markdown`，默认 `text` |
| Title、Content | nvarchar | 标题、正文。程序把它们拼成一条消息 |
| Status | varchar(10) | `pending` 待发送、`sent` 已发送、`failed` 放弃，默认 `pending` |
| RetryCount | int | 已经失败了几次，默认 0 |
| CreateTime、SendTime | datetime2 | 写入时间、发送成功的时间 |

`dbo.NoticeSendLog` 的 `ErrCode` 存企业微信返回的 errcode，0 是成功。没调到接口的情况（找不到群、网络中断）存 `-1`。-1 是本程序自己约定的。注意官方全局错误码里也有一个 -1，意思是「系统繁忙」。两种 -1 都表示「这次没发成，下次可以重发」，程序按同样的方式处理；要分清是哪一种，看 `ErrMsg` 列：本程序写的是中文说明（「没有可用的群…」「网络错误…」），企业微信返回的是英文。

### 建表脚本

在 SSMS 里打开 `WeComDemo` 库的查询窗口（工具栏的数据库下拉框选 `WeComDemo`），粘贴下面的脚本，按 F5 执行（⚠ SSMS 界面未实机验证）：

```sql
-- code/ch30/sql/01-create-tables.sql（第 30 章：三张表）
-- 在 SSMS 里先选中 WeComDemo 库再执行。
-- 通知表和发送记录表会先删掉再建，想从头再来时重新执行本脚本和 02-test-data.sql。
SET NOCOUNT ON;

DROP TABLE IF EXISTS dbo.NoticeSendLog;   -- 先删引用别人的表
DROP TABLE IF EXISTS dbo.Notice;

-- ① 群表：第 9 章已经建过。这里只在不存在时再建一次，方便本章单独运行
IF OBJECT_ID(N'dbo.WeComAppChat') IS NULL
CREATE TABLE dbo.WeComAppChat (
    ChatId     varchar(32)   NOT NULL,                -- appchat/create 返回的 chatid
    ChatName   nvarchar(50)  NOT NULL,
    OwnerId    varchar(64)   NOT NULL,
    Purpose    nvarchar(100) NULL,                    -- 群用途，通知按它找群（结构和第 9 章相同）
    CreateTime datetime2     NOT NULL DEFAULT SYSDATETIME(),
    IsActive   bit           NOT NULL DEFAULT 1,      -- 0 表示已停用（第 18 章），不再发消息
    CONSTRAINT PK_WeComAppChat PRIMARY KEY (ChatId)
);

-- ② 通知表：业务系统只往这里 INSERT，不调企业微信接口
CREATE TABLE dbo.Notice (
    NoticeId   int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Purpose    nvarchar(100) NOT NULL,                -- 目标群用途，对应 WeComAppChat.Purpose
    MsgType    varchar(10)   NOT NULL DEFAULT 'text', -- text 或 markdown
    Title      nvarchar(100) NOT NULL,
    Content    nvarchar(1000) NOT NULL,
    Status     varchar(10)   NOT NULL DEFAULT 'pending', -- pending 待发送 / sent 已发送 / failed 放弃
    RetryCount int           NOT NULL DEFAULT 0,      -- 已经失败了几次
    CreateTime datetime2     NOT NULL DEFAULT SYSDATETIME(),
    SendTime   datetime2     NULL                     -- 发送成功的时间
);

-- ③ 发送记录表：每发一次写一行，成功失败都写
CREATE TABLE dbo.NoticeSendLog (
    LogId    int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    NoticeId int           NOT NULL REFERENCES dbo.Notice(NoticeId),
    ChatId   varchar(32)   NULL,                      -- 没找到群时为 NULL
    ErrCode  int           NOT NULL,                  -- 0 成功；-1 是本程序约定的「没调到接口」
    ErrMsg   nvarchar(500) NULL,
    SendTime datetime2     NOT NULL DEFAULT SYSDATETIME()
);
```

执行成功时，SSMS 下方的「消息」页显示「命令已成功完成」（⚠ 原文未实机验证）。

`dbo.WeComAppChat` 用 `IF OBJECT_ID(...) IS NULL` 包住：做过第 9 章的人库里已经有这张表，不会重建，里面的数据也不会动。另外两张表每次执行都删掉重建，方便从头再来。

### 测试数据

在同一个查询窗口里，把内容换成下面的脚本，再按一次 F5：

```sql
-- code/ch30/sql/02-test-data.sql（第 30 章：测试数据）
-- 先执行 01-create-tables.sql，再执行本脚本。
SET NOCOUNT ON;
-- 群表里可能已经有你前面几章存的群，这里只删除、重建下面 4 个测试用的 chatid，不动别的行。

DELETE FROM dbo.WeComAppChat WHERE ChatId IN ('notice01', 'proj2026', 'proj2025', 'other001');

-- 群：前两个正常；proj2025 已停用；other001 是别的应用建的群，被人误登记进来（发送时 86008）
INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose, IsActive) VALUES
('notice01', N'销售部通知群',     'wangwu',   N'销售部通知', 1),
('proj2026', N'2026年超声项目群', 'zhangsan', N'超声项目',   1),
('proj2025', N'已停用-2025年项目群', 'zhangsan', N'2025项目', 0),
('other001', N'别的应用建的群',   'sunqi',    N'行政通知',   1);

-- 通知：覆盖 7 种情况
INSERT INTO dbo.Notice (Purpose, MsgType, Title, Content, Status, RetryCount) VALUES
(N'销售部通知', 'text',     N'例会通知',     N'周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。', 'pending', 0), -- 1 正常发送
(N'超声项目',   'markdown', N'样机到货',     N'L12-5 探头样机已到货，**请周四前**到库房领取。',       'pending', 0), -- 2 正常发送（markdown）
(N'2025项目',   'text',     N'结项提醒',     N'2025 年项目请在月底前提交结项报告。',                   'pending', 0), -- 3 对应的群已停用
(N'财务部通知', 'text',     N'报销截止',     N'本月报销单 25 日截止。',                               'pending', 0), -- 4 没有这个用途的群
(N'行政通知',   'text',     N'停车位调整',   N'下周一起地下车库 B 区暂停使用。',                       'pending', 0), -- 5 发送失败（86008）
(N'行政通知',   'text',     N'消防演练',     N'周三 10:00 消防演练，听到警报请走楼梯。',               'pending', 2); -- 6 已失败 2 次，再失败就放弃

-- 7 三天前已经发过，不应该再读出来
INSERT INTO dbo.Notice (Purpose, MsgType, Title, Content, Status, RetryCount, SendTime) VALUES
(N'销售部通知', 'text', N'上周的通知', N'这一条已经发过了，不应该再发。', 'sent', 0, DATEADD(day, -3, SYSDATETIME()));
```

这 7 条通知各自要验证一件事：

| 通知 | 情况 | 预期 |
|---|---|---|
| 1、2 | 正常（文本、markdown） | 发送成功 |
| 3 | 用途「2025项目」的群 proj2025 已停用 | 不发，记失败 |
| 4 | 群表里没有「财务部通知」这个用途 | 不发，记失败 |
| 5 | 用途「行政通知」对应 other001，那是别的应用建的群 | 调接口，返回 86008 |
| 6 | 和 5 一样，但之前已经失败过 2 次 | 第 3 次失败，不再重发 |
| 7 | 已经是 `sent` | 不读出来 |

other001 在模拟接口里是「别的应用建的群」，本应用往里发消息返回 86008（第 1 章说过：只能管自己建的群）。真实企业里出现这种情况，一般是有人把手工查到的 chatid 登记进了群表。

## 30.3 思路

```mermaid
graph TB
    A["读出 Status = pending 的通知"] --> B{"按 Purpose 找到<br/>IsActive = 1 的群了吗"}
    B -- 没找到 --> E["记失败<br/>没找到群时 ErrCode 记 -1"]
    B -- 找到 --> C["appchat/send"]
    C --> D{"errcode = 0 吗"}
    D -- 是 --> F["写发送记录<br/>Status 改成 sent"]
    D -- 不是 --> E
    E --> G["写发送记录<br/>RetryCount 加 1"]
    G --> H{"RetryCount 到 3 了吗"}
    H -- 到了 --> I["Status 改成 failed<br/>不再重发"]
    H -- 没到 --> J["Status 仍是 pending<br/>下次运行再发"]
```

三个设计要点：

| 要点 | 为什么 |
|---|---|
| 先发送，再写记录，再改状态 | 状态改成 `sent` 一定在发送成功之后。程序在中间任何一步崩溃，通知最多是「发了但没记上」，下次会再发一次；不会出现「记成已发、其实没发」 |
| 成功和失败都写发送记录 | 事后能回答「这条通知什么时候发的、发到哪个群、失败了几次、为什么」 |
| 失败次数有上限 | 86008 这种错误重发多少次都一样。不设上限的话，每次运行都会再试一次，日志和发送记录越积越多 |

通知的状态只有三个，变化路线是：

![通知的状态怎样变化（重试上限 3 次）](images/ch30-03-通知状态变化.png)

下面分三步写：第 1 步只读不发，确认每条通知找到的群对不对；第 2 步发送并记录；第 3 步加上失败重发。

## 30.4 第 1 步：读出待发通知

### 建项目

```
PS D:\wecom-chat> dotnet new console -n Ch30Demo
PS D:\wecom-chat> cd Ch30Demo
PS D:\wecom-chat\Ch30Demo> dotnet add package Microsoft.Data.SqlClient --version 7.1.1
PS D:\wecom-chat\Ch30Demo> dotnet add package System.Security.Cryptography.Pkcs --version 10.0.16
```

（在 VS 2026 里建项目、加 NuGet 包的步骤见第 4、9 章，⚠ VS 界面操作未实机验证。）

### 代码

这一步只读数据库，不调企业微信接口，所以没有取 access_token 的那几行。

```csharp
// Ch30Demo\Program.cs（第 1 步：读出待发通知，找到每条通知要发的群，先不发）
using System.Data;
using Microsoft.Data.SqlClient;

string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

using var conn = new SqlConnection(connStr);
conn.Open();

// ① 读出全部待发通知，放进 DataTable。
//    用 DataTable 而不是一边读 SqlDataReader 一边查别的表：
//    同一个连接上 reader 没关之前不能再执行别的命令
var notices = new DataTable();
new SqlDataAdapter(
    "SELECT NoticeId, Purpose, MsgType, Title FROM dbo.Notice WHERE Status = 'pending' ORDER BY NoticeId",
    conn).Fill(notices);
Console.WriteLine($"待发通知 {notices.Rows.Count} 条");

foreach (DataRow n in notices.Rows)
{
    // ② 按「目标群用途」找群：只找 IsActive = 1 的（第 18 章：停用的群不再发消息）
    var cmd = new SqlCommand(
        "SELECT TOP 1 ChatId FROM dbo.WeComAppChat WHERE Purpose = @Purpose AND IsActive = 1",
        conn);
    cmd.Parameters.Add("@Purpose", SqlDbType.NVarChar, 100).Value = n["Purpose"];
    var chatId = cmd.ExecuteScalar() as string;   // 查不到时 ExecuteScalar 返回 null

    Console.WriteLine($"  通知 {n["NoticeId"]}【{n["Title"]}】{n["MsgType"]}，用途「{n["Purpose"]}」 → {chatId ?? "没有可用的群"}");
}
```

### 运行结果（实测）

```
PS D:\wecom-chat\Ch30Demo> dotnet run
待发通知 6 条
  通知 1【例会通知】text，用途「销售部通知」 → notice01
  通知 2【样机到货】markdown，用途「超声项目」 → proj2026
  通知 3【结项提醒】text，用途「2025项目」 → 没有可用的群
  通知 4【报销截止】text，用途「财务部通知」 → 没有可用的群
  通知 5【停车位调整】text，用途「行政通知」 → other001
  通知 6【消防演练】text，用途「行政通知」 → other001
```

这是在沙箱的 SQL Server 2022 上实测的输出。通知 7 已经是 `sent`，没有读出来；通知 3 的群 proj2025 已停用，被 `IsActive = 1` 挡掉了。这一步不改任何数据，运行后在 SSMS 里执行下面的查询，状态都没变：

```sql
SELECT NoticeId, Purpose, Status, RetryCount, SendTime FROM dbo.Notice;
```

本章的查询结果是沙箱里用命令行工具 sqlcmd 输出的，列之间用 `|` 分隔；在 SSMS 里看到的是表格，内容一样。

```
NoticeId|Purpose|Status|RetryCount|SendTime
--------|-------|------|----------|--------
1|销售部通知|pending|0|NULL
2|超声项目|pending|0|NULL
3|2025项目|pending|0|NULL
4|财务部通知|pending|0|NULL
5|行政通知|pending|0|NULL
6|行政通知|pending|2|NULL
7|销售部通知|sent|0|2026-12-13 22:05:17.3139140
```

### 拆解

| 代码 | 作用 |
|---|---|
| `new SqlDataAdapter(sql, conn).Fill(notices)` | 把查询结果一次读进 `DataTable`，和 WebForm 里绑定 GridView 前的写法一样 |
| `ORDER BY NoticeId` | 先写的通知先发 |
| `SELECT TOP 1 ChatId ... AND IsActive = 1` | 按用途找启用的群。停用的群（第 18 章）在这里就被排除了 |
| `Parameters.Add("@Purpose", SqlDbType.NVarChar, 100)` | 参数化查询。类型和长度写成和列一样，中文用 NVarChar |
| `ExecuteScalar() as string` | 取第一行第一列。查不到时返回 `null`，`as string` 不会抛异常 |

为什么先把通知全部读进 `DataTable`，而不是用 `SqlDataReader` 边读边处理？因为循环里还要在**同一个连接**上查群表、写记录。`SqlDataReader` 没关闭之前，这个连接不能执行别的命令，会报「已有打开的与此 Command 相关联的 DataReader，必须首先将它关闭」（⚠ 中文原文未实机验证）。待发通知一般只有几条到几十条，全部读进内存没有问题。

## 30.5 第 2 步：发送并记录结果

在第 1 步的基础上加三件事：调 `appchat/send`，写发送记录，改状态。`Program.cs` 整个替换成：

```csharp
// Ch30Demo\Program.cs（第 2 步：发送待发通知，成功失败都写发送记录）
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// ② 读出待发通知（第 1 步）
var notices = new DataTable();
new SqlDataAdapter(
    "SELECT NoticeId, Purpose, MsgType, Title, Content FROM dbo.Notice WHERE Status = 'pending' ORDER BY NoticeId",
    conn).Fill(notices);
Console.WriteLine($"待发通知 {notices.Rows.Count} 条");

int ok = 0, fail = 0;
foreach (DataRow n in notices.Rows)
{
    int noticeId = (int)n["NoticeId"];
    string msgType = (string)n["MsgType"];

    // ③ 找群（第 1 步）
    var find = new SqlCommand(
        "SELECT TOP 1 ChatId FROM dbo.WeComAppChat WHERE Purpose = @Purpose AND IsActive = 1", conn);
    find.Parameters.Add("@Purpose", SqlDbType.NVarChar, 100).Value = n["Purpose"];
    var chatId = find.ExecuteScalar() as string;

    int errcode;
    string errmsg;
    if (chatId == null)
    {
        // 没调接口。-1 是本程序自己约定的，企业微信的错误码里没有负数
        errcode = -1;
        errmsg = $"没有可用的群（用途：{n["Purpose"]}）";
    }
    else
    {
        // ④ 拼消息。text 和 markdown 的请求体只差字段名（第 19、21 章），
        //    字段名要按 MsgType 变，所以用 JsonObject，不用匿名对象
        string content = msgType == "markdown"
            ? $"## {n["Title"]}\n{n["Content"]}"
            : $"【{n["Title"]}】\n{n["Content"]}";
        var body = new JsonObject
        {
            ["chatid"] = chatId,
            ["msgtype"] = msgType,
            [msgType] = new JsonObject { ["content"] = content },
        };
        var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", body, json);
        var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
        errcode = (int)result!["errcode"]!;
        errmsg = (string)result["errmsg"]!;
    }

    // ⑤ 写发送记录：成功失败都写一行
    var log = new SqlCommand(
        "INSERT INTO dbo.NoticeSendLog (NoticeId, ChatId, ErrCode, ErrMsg) VALUES (@NoticeId, @ChatId, @ErrCode, @ErrMsg)", conn);
    log.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
    log.Parameters.Add("@ChatId", SqlDbType.VarChar, 32).Value = (object?)chatId ?? DBNull.Value;
    log.Parameters.Add("@ErrCode", SqlDbType.Int).Value = errcode;
    log.Parameters.Add("@ErrMsg", SqlDbType.NVarChar, 500).Value = errmsg;
    log.ExecuteNonQuery();

    // ⑥ 改通知状态：成功 sent，失败 failed（第 3 步改成「失败的下次重发」）
    var update = new SqlCommand(
        "UPDATE dbo.Notice SET Status = @Status, SendTime = CASE WHEN @Status = 'sent' THEN SYSDATETIME() END WHERE NoticeId = @NoticeId", conn);
    update.Parameters.Add("@Status", SqlDbType.VarChar, 10).Value = errcode == 0 ? "sent" : "failed";
    update.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
    update.ExecuteNonQuery();

    if (errcode == 0) ok++; else fail++;
    Console.WriteLine($"  通知 {noticeId} → {chatId ?? "(无)"}：{(errcode == 0 ? "成功" : $"失败 {errcode}")}");

    // ⑦ 每发一条等 0.6 秒（第 29 章：3 人的小群按成员限制算，乘 2 留余量）
    if (chatId != null) await Task.Delay(600);
}
Console.WriteLine($"本次成功 {ok} 条，失败 {fail} 条");
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-chat\Ch30Demo> dotnet run
待发通知 6 条
  通知 1 → notice01：成功
  通知 2 → proj2026：成功
  通知 3 → (无)：失败 -1
  通知 4 → (无)：失败 -1
  通知 5 → other001：失败 86008
  通知 6 → other001：失败 86008
本次成功 2 条，失败 4 条
```

模拟接口收到的 4 个 `appchat/send` 请求（通知 3、4 没找到群，没有调接口）：

```
POST /cgi-bin/appchat/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"chatid":"notice01","msgtype":"text","text":{"content":"【例会通知】\n周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。"}}
POST /cgi-bin/appchat/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"chatid":"proj2026","msgtype":"markdown","markdown":{"content":"## 样机到货\nL12-5 探头样机已到货，**请周四前**到库房领取。"}}
POST /cgi-bin/appchat/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"chatid":"other001","msgtype":"text","text":{"content":"【停车位调整】\n下周一起地下车库 B 区暂停使用。"}}
POST /cgi-bin/appchat/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"chatid":"other001","msgtype":"text","text":{"content":"【消防演练】\n周三 10:00 消防演练，听到警报请走楼梯。"}}
```

运行后查两张表（实测）：

```sql
SELECT NoticeId, Status, RetryCount, SendTime FROM dbo.Notice;
SELECT LogId, NoticeId, ChatId, ErrCode, LEFT(ErrMsg, 50) AS ErrMsg FROM dbo.NoticeSendLog;
```

```
NoticeId|Status|RetryCount|SendTime
--------|------|----------|--------
1|sent|0|2026-12-16 22:07:14.7364183
2|sent|0|2026-12-16 22:07:15.3462651
3|failed|0|NULL
4|failed|0|NULL
5|failed|0|NULL
6|failed|2|NULL
7|sent|0|2026-12-13 22:07:10.7383259
LogId|NoticeId|ChatId|ErrCode|ErrMsg
-----|--------|------|-------|------
1|1|notice01|0|ok
2|2|proj2026|0|ok
3|3|NULL|-1|没有可用的群（用途：2025项目）
4|4|NULL|-1|没有可用的群（用途：财务部通知）
5|5|other001|86008|not allowed to operate chat created by other app, 
6|6|other001|86008|not allowed to operate chat created by other app, 
```

通知 1、2 的 SendTime 相差 0.6 秒，是每条之间的等待。⚠ 真实企业的成功输出未实机验证；86008 的 errmsg 原文是模拟接口的写法，真实服务器的原文未实测。

### 拆解

| 代码 | 作用 |
|---|---|
| `new JsonObject { ["chatid"] = ..., [msgType] = ... }` | 文本是 `"text": {"content": ...}`，markdown 是 `"markdown": {"content": ...}`，字段名跟着 MsgType 变。匿名对象的字段名写死在代码里，做不到，所以用 `JsonObject`（第 5 章） |
| `PostAsJsonAsync(地址, body, json)` | 和匿名对象一样，用 `json` 设置发送，中文不转义 |
| `$"【{n["Title"]}】\n{n["Content"]}"` | 文本消息没有标题格式，用【】括起来放第一行；markdown 用 `## 标题`（第 21 章） |
| `(object?)chatId ?? DBNull.Value` | 没找到群时 ChatId 列写 NULL。ADO.NET 参数不认 C# 的 `null`，要写 `DBNull.Value` |
| 先 `INSERT` 记录，再 `UPDATE` 状态 | 30.3 节的顺序 |
| `if (chatId != null) await Task.Delay(600)` | 第 29 章：3 人的小群按成员限制每条至少 0.3 秒，乘 2 留余量。没调接口就不用等 |

消息长度：text 和 markdown 的 content 最多 2048 字节（第 19 章）。`Content` 列是 `nvarchar(1000)`，1000 个汉字是 3000 字节，可能超长；超长时接口返回错误（模拟接口返回 45002），这条通知按失败记下，不会影响别的通知。业务系统写表时最好就把长度限制住。

第 2 步有个问题：**失败一次就是 `failed`，再也不发了**。86008 这种错误重发没用，但如果失败的原因是网络抖了一下、45009 额度暂时用完，下次运行本来是能发出去的。第 3 步解决这个问题。

## 30.6 第 3 步：失败的下次重发

改三处：

1. 失败时不直接改成 `failed`，而是 `RetryCount` 加 1，到 3 次才改成 `failed`，没到就保持 `pending`，下次运行还会读出来；
2. 调接口时网络出错（`HttpRequestException`），也按失败记下，不让程序崩溃；
3. 网络中断或 45009 时，剩下的通知这次不发了：它们也会失败，白白用掉重试次数。

```csharp
// Ch30Demo\Program.cs（第 3 步：失败的下次重发，最多 3 次；网络中断和 45009 时停下，剩下的下次再发）
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
int maxRetry = 3;                         // 一条通知最多失败 3 次，第 3 次失败后不再重发

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// ② 读出待发通知。失败了但还没到上限的通知，状态仍是 pending，所以这里会再次读出来
var notices = new DataTable();
new SqlDataAdapter(
    "SELECT NoticeId, Purpose, MsgType, Title, Content, RetryCount FROM dbo.Notice WHERE Status = 'pending' ORDER BY NoticeId",
    conn).Fill(notices);
Console.WriteLine($"待发通知 {notices.Rows.Count} 条");

int ok = 0, fail = 0;
foreach (DataRow n in notices.Rows)
{
    int noticeId = (int)n["NoticeId"];
    string msgType = (string)n["MsgType"];

    // ③ 找群：只找 IsActive = 1 的，停用的群不发（第 18 章）
    var find = new SqlCommand(
        "SELECT TOP 1 ChatId FROM dbo.WeComAppChat WHERE Purpose = @Purpose AND IsActive = 1", conn);
    find.Parameters.Add("@Purpose", SqlDbType.NVarChar, 100).Value = n["Purpose"];
    var chatId = find.ExecuteScalar() as string;

    int errcode;
    string errmsg;
    bool stop = false;                    // true：后面的通知这次都不发了
    if (chatId == null)
    {
        errcode = -1;
        errmsg = $"没有可用的群（用途：{n["Purpose"]}）";
    }
    else
    {
        string content = msgType == "markdown"
            ? $"## {n["Title"]}\n{n["Content"]}"
            : $"【{n["Title"]}】\n{n["Content"]}";
        var body = new JsonObject
        {
            ["chatid"] = chatId,
            ["msgtype"] = msgType,
            [msgType] = new JsonObject { ["content"] = content },
        };
        try
        {
            var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", body, json);
            var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
            errcode = (int)result!["errcode"]!;
            errmsg = (string)result["errmsg"]!;
        }
        catch (HttpRequestException ex)
        {
            // 网络中断、连不上服务器：没拿到返回，记成失败，下次重发。
            // 网络断了，后面的通知也发不出去，不要让它们白白用掉重试次数
            errcode = -1;
            errmsg = "网络错误：" + ex.Message;
            stop = true;
        }
        if (errcode == 45009) stop = true;   // 这一分钟的额度用完了，后面的也会失败（第 29 章）
    }

    // ④ 写发送记录（第 2 步）
    var log = new SqlCommand(
        "INSERT INTO dbo.NoticeSendLog (NoticeId, ChatId, ErrCode, ErrMsg) VALUES (@NoticeId, @ChatId, @ErrCode, @ErrMsg)", conn);
    log.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
    log.Parameters.Add("@ChatId", SqlDbType.VarChar, 32).Value = (object?)chatId ?? DBNull.Value;
    log.Parameters.Add("@ErrCode", SqlDbType.Int).Value = errcode;
    log.Parameters.Add("@ErrMsg", SqlDbType.NVarChar, 500).Value = errmsg;
    log.ExecuteNonQuery();

    // ⑤ 改状态：成功 → sent；失败 → 失败次数加 1，到上限才改成 failed，否则保持 pending 等下次
    var update = new SqlCommand(errcode == 0
        ? "UPDATE dbo.Notice SET Status = 'sent', SendTime = SYSDATETIME() WHERE NoticeId = @NoticeId"
        : """
          UPDATE dbo.Notice
          SET RetryCount = RetryCount + 1,
              Status = CASE WHEN RetryCount + 1 >= @MaxRetry THEN 'failed' ELSE 'pending' END
          WHERE NoticeId = @NoticeId
          """, conn);
    update.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
    update.Parameters.Add("@MaxRetry", SqlDbType.Int).Value = maxRetry;
    update.ExecuteNonQuery();

    if (errcode == 0)
    {
        ok++;
        Console.WriteLine($"  通知 {noticeId} → {chatId}：成功");
    }
    else
    {
        fail++;
        int times = (int)n["RetryCount"] + 1;
        Console.WriteLine($"  通知 {noticeId} → {chatId ?? "(无)"}：失败 {errcode}，第 {times} 次{(times >= maxRetry ? "，不再重发" : "，下次重发")}");
    }

    // ⑥ 网络中断或 45009：剩下的通知不动，状态还是 pending，留给下次运行
    if (stop) { Console.WriteLine("  剩下的通知下次再发"); break; }

    if (chatId != null) await Task.Delay(600);   // 第 29 章：每条之间等一会儿
}
Console.WriteLine($"本次成功 {ok} 条，失败 {fail} 条");
```

### 运行结果：连续运行 3 次（模拟接口实测）

运行之前，先在 SSMS 里重新执行 `01-create-tables.sql` 和 `02-test-data.sql`，把数据恢复成初始状态。第 2 步已经把通知 3–6 改成了 `failed`，不恢复的话第 3 步读不出这几条。后面的「遇到 45009」和 30.7 的改坏 2、3 也都从初始数据开始。

然后在 `D:\wecom-chat\Ch30Demo` 里执行 3 次 `dotnet run`，每次运行之间什么都不改，就是第 31 章定时运行时的样子：

```
=== 第 1 次运行
待发通知 6 条
  通知 1 → notice01：成功
  通知 2 → proj2026：成功
  通知 3 → (无)：失败 -1，第 1 次，下次重发
  通知 4 → (无)：失败 -1，第 1 次，下次重发
  通知 5 → other001：失败 86008，第 1 次，下次重发
  通知 6 → other001：失败 86008，第 3 次，不再重发
本次成功 2 条，失败 4 条
=== 第 2 次运行
待发通知 3 条
  通知 3 → (无)：失败 -1，第 2 次，下次重发
  通知 4 → (无)：失败 -1，第 2 次，下次重发
  通知 5 → other001：失败 86008，第 2 次，下次重发
本次成功 0 条，失败 3 条
=== 第 3 次运行
待发通知 3 条
  通知 3 → (无)：失败 -1，第 3 次，不再重发
  通知 4 → (无)：失败 -1，第 3 次，不再重发
  通知 5 → other001：失败 86008，第 3 次，不再重发
本次成功 0 条，失败 3 条
```

3 次运行后查两张表（实测）：

```sql
SELECT NoticeId, Title, Status, RetryCount FROM dbo.Notice;
SELECT NoticeId, COUNT(*) AS 次数, MAX(ErrCode) AS 最后ErrCode FROM dbo.NoticeSendLog GROUP BY NoticeId;
```

```
NoticeId|Title|Status|RetryCount
--------|-----|------|----------
1|例会通知|sent|0
2|样机到货|sent|0
3|结项提醒|failed|3
4|报销截止|failed|3
5|停车位调整|failed|3
6|消防演练|failed|3
7|上周的通知|sent|0
NoticeId|次数|最后ErrCode
--------|--|---------
1|1|0
2|1|0
3|3|-1
4|3|-1
5|3|86008
6|1|86008
```

和 30.3 节的图一致：成功的只发一次；失败的每次运行重发一次，第 3 次失败后变成 `failed`；通知 6 之前已经失败过 2 次，这次再失败就到了上限。再运行第 4 次，已经没有 pending 的通知，程序读出 0 条，什么都不发。

### 运行结果：遇到 45009（模拟接口实测）

打开模拟接口的 `MOCK_RATE_LIMIT=1`（除 gettoken 外只允许调用 1 次，之后返回 45009）：

```
待发通知 6 条
  通知 1 → notice01：成功
  通知 2 → proj2026：失败 45009，第 1 次，下次重发
  剩下的通知下次再发
本次成功 1 条，失败 1 条
```

```
NoticeId|Status|RetryCount
--------|------|----------
1|sent|0
2|pending|1
3|pending|0
4|pending|0
5|pending|0
6|pending|2
7|sent|0
```

通知 2 记了一次失败，通知 3–6 这次没有处理，RetryCount 不变。第 29 章的做法是原地等 60 秒再发；这里不用等，因为第 31 章每 5 分钟运行一次，下次运行就是重发。

### 拆解

| 代码 | 作用 |
|---|---|
| `int maxRetry = 3;` | 重试上限。定时程序每 5 分钟一次，第 1 次失败后再过两次运行（约 10 分钟）就到 3 次 |
| `RetryCount = RetryCount + 1, Status = CASE WHEN RetryCount + 1 >= @MaxRetry ...` | 一条 `UPDATE` 同时加次数、判断上限。`SET` 里右边的 `RetryCount` 都是更新前的值，所以 `CASE` 里也要写 `+ 1` |
| `catch (HttpRequestException ex)` | 连不上服务器、连接被重置时 `HttpClient` 抛这个异常。记成 -1，ErrMsg 写异常信息 |
| `bool stop` + `break` | 网络断了、额度用完了，后面的通知一定也失败，不处理它们，状态保持不变 |
| `WHERE Status = 'pending'` 没改 | 第 1 步的查询原样能用：失败但没到上限的通知仍是 pending |

**为什么重发是安全的？** 只有确定没发出去的才重发：errcode 不是 0，消息没有被企业微信接收；网络异常时多数情况也没发出去。有一种例外：请求已经送到、服务器已经发出消息，返回的路上网络断了。这时程序记成失败，下次会再发一次，群里会看到两条一样的消息。这种情况很少，而且「多发一条」比「漏发一条」好处理，本章不专门处理（⚠ 企业微信的 `appchat/send` 有没有防重复的参数，官方文档 90248 没有提到，未核实）。

**`failed` 的通知怎么办？** 程序不再管它，要人来查。查出原因、修好数据以后，把状态改回去，下次运行就会重发：

```sql
-- 例如财务部的群建好了、登记进群表以后
UPDATE dbo.Notice SET Status = 'pending', RetryCount = 0 WHERE NoticeId = 4;
```

## 30.7 改坏一处试试

### 改坏 1：通知对应的群已停用

销售部通知群 notice01 被停用了（第 18 章）。在测试数据之后执行：

```sql
-- code/ch30/sql/bad-1-retire-notice01.sql（改坏 1：把销售部通知群停用）
SET NOCOUNT ON;
UPDATE dbo.WeComAppChat SET IsActive = 0 WHERE ChatId = 'notice01';
```

再运行第 3 步（模拟接口实测）：

```
待发通知 6 条
  通知 1 → (无)：失败 -1，第 1 次，下次重发
  通知 2 → proj2026：成功
  通知 3 → (无)：失败 -1，第 1 次，下次重发
  通知 4 → (无)：失败 -1，第 1 次，下次重发
  通知 5 → other001：失败 86008，第 1 次，下次重发
  通知 6 → other001：失败 86008，第 3 次，不再重发
本次成功 1 条，失败 5 条
```

```
NoticeId|Status|RetryCount
--------|------|----------
1|pending|1
LogId|NoticeId|ChatId|ErrCode|ErrMsg
-----|--------|------|-------|------
1|1|NULL|-1|没有可用的群（用途：销售部通知）
```

通知 1 没有发到已停用的群，记了一次失败。这是预期的行为：群停用了，「销售部通知」这个用途暂时没有群可发。正确的处理是建好新群，在群表里登记用途「销售部通知」；在后面两次运行之前（每 5 分钟一次，约 10 分钟内）登记好，通知 1 会自动发出；第 3 次也失败就变成 failed，要按 30.6 节把状态改回 pending。

### 改坏 2：找群时忘了 `IsActive = 1`

把第 3 步里找群的 SQL 去掉 ` AND IsActive = 1`，用原始测试数据运行（模拟接口实测）：

```
待发通知 6 条
  通知 1 → notice01：成功
  通知 2 → proj2026：成功
  通知 3 → proj2025：失败 86003，第 1 次，下次重发
  通知 4 → (无)：失败 -1，第 1 次，下次重发
  通知 5 → other001：失败 86008，第 1 次，下次重发
  通知 6 → other001：失败 86008，第 3 次，不再重发
本次成功 2 条，失败 4 条
```

通知 3 被发到了已停用的 proj2025。模拟接口里没有这个群，返回 86003（群不存在）。**真实企业里更糟**：第 18 章停用的群并没有解散（接口不能解散群），它还在，只是改了名、移出了成员。消息会**发送成功**，发到一个没人看的群里，发送记录还写着成功。⚠ 这一点按第 18 章的做法推断，未实机验证。

### 改坏 3：网络中断

把地址改成一个连不上的地方，例如 `https://127.0.0.1:1/cgi-bin/`（本机的 1 号端口没有程序在听，马上就会被拒绝）。

先改 `HttpClient` 的 `BaseAddress`，取 token 时就连不上（实测）：

```
Unhandled exception. System.Net.Http.HttpRequestException: Connection refused (127.0.0.1:1)
 ---> System.Net.Sockets.SocketException (111): Connection refused
   at System.Net.Sockets.Socket.AwaitableSocketAsyncEventArgs.ThrowException(SocketError error, CancellationToken cancellationToken)
   ……（中间省略）
   at Program.<Main>$(String[] args) in /tmp/wecomrun.QSWO/Program.cs:line 19
```

```
NoticeId|Status|RetryCount
--------|------|----------
1|pending|0
2|pending|0
3|pending|0
4|pending|0
5|pending|0
6|pending|2
7|sent|0
发送记录行数
------
0
```

第 19 行是取 token 的那一行。程序在动数据库之前就崩溃了，通知和发送记录**一行都没变**，下次网络恢复后照常发送。沙箱是 Linux，异常信息是英文；Windows 中文版上一般是「由于目标计算机积极拒绝，无法连接。」（⚠ 未实机验证）。程序崩溃时的退出码，第 31 章讲。

再只改 `appchat/send` 那一行的地址，模拟「取到 token 以后网络断了」（实测）：

```
待发通知 6 条
  通知 1 → notice01：失败 -1，第 1 次，下次重发
  剩下的通知下次再发
本次成功 0 条，失败 1 条
```

```
NoticeId|Status|RetryCount
--------|------|----------
1|pending|1
2|pending|0
3|pending|0
4|pending|0
5|pending|0
6|pending|2
7|sent|0
LogId|NoticeId|ChatId|ErrCode|ErrMsg
-----|--------|------|-------|------
1|1|notice01|-1|网络错误：Connection refused (127.0.0.1:1)
```

`catch` 接住了异常，通知 1 记一次失败，后面的不再尝试。如果没有 `stop` 那几行，6 条通知会一条接一条失败，通知 6 会因为网络问题就用完了重试次数（实测过：去掉 `stop` 后通知 6 变成 `failed`）。

### 真实服务器（✅ 真实服务器）

本章第 2、3 步和练习 1 直接连真实服务器运行，都在取 token 时得到 40013（示例企业 ID 是假的），数据库里一行都没变：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797458586489063517710538], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

用 curl 带假 access_token 发本章的文本消息，得到 40014：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"chatid":"notice01","msgtype":"text","text":{"content":"【例会通知】\n周五"}}' "https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=abc123"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797458587038291041205254], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

## 30.8 出错了怎么办

| 发送记录里的 ErrCode / 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| -1，没有可用的群 | 群表里没有这个用途，或者这个用途的群都停用了 | 建群并登记用途（第 9 章），再把通知改回 pending | 模拟接口实测 |
| -1，网络错误 | 连不上 `qyapi.weixin.qq.com` | 查网络、代理、防火墙；恢复后自动重发 | 模拟接口实测（改错地址） |
| 程序崩溃，表里什么都没变 | 取 token 时网络就断了，或数据库连不上 | 查网络和连接串。通知还在，下次照发 | 实测 |
| 86008 | 群是别的应用建的，本应用不能往里发 | 群表里登记的 chatid 不对，换成本应用建的群 | 模拟接口实测；⚠ 真实服务器未实测 |
| 86003 | chatid 不存在 | 群表里的 chatid 写错了 | 模拟接口实测；⚠ 真实服务器未实测 |
| 45009 | 企业的发送额度暂时用完（第 29 章） | 不用处理，下次运行会重发 | 模拟接口实测 |
| 45002 或其他长度错误 | 内容超过 2048 字节（第 19 章） | 业务系统写表时限制长度 | 模拟接口实测（返回 45002）；⚠ 真实服务器未实测 |
| 40014 / 42001 | access_token 不对 / 过期 | 程序每次运行都重新取 token，一般不会遇到（第 4 章） | ✅ 真实服务器（40014） |
| 同一条通知在群里出现两次 | 消息发出去了，返回时网络断了，程序记成失败后重发 | 很少见，30.6 节说明 | ⚠ 未实测 |
| 已经是 sent 的通知又发了一次 | 有人手工把状态改回了 pending | 改状态前先查发送记录 | 按逻辑推断 |

---

## 🧱 类比

这套表很像**公司前台的收发室**：

| 收发室 | 本章 |
|---|---|
| 各部门把要寄的文件放进「待寄」筐，写上收件部门 | 业务系统往 `dbo.Notice` 写一行，写上目标群用途 |
| 收发员按部门通讯录找到地址 | 按 Purpose 在 `dbo.WeComAppChat` 找 chatid |
| 已经搬走的部门在通讯录里划掉了，不再往老地址寄 | `IsActive = 0` 的群不发 |
| 每寄一件登记一行：寄给谁、什么时候、寄到没有 | `dbo.NoticeSendLog` |
| 退回来的件放回「待寄」筐，第二天再寄；退了 3 次就交给部门自己处理 | RetryCount 加 1，到 3 次改成 failed |
| 快递公司今天不收件了，剩下的明天再寄 | 网络中断、45009 时 `break` |

用 SQL Server 对照：`dbo.Notice` 加 `Status` 列，就是一个最简单的队列表；发送程序是消费者。SQL Server 自带的 Service Broker 也能做队列，但对「每 5 分钟发几条通知」来说，一张表加一个状态列已经够了，出了问题直接 `SELECT` 就能看。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 消息发到了已经停用的群 | 找群的 SQL 没写 `IsActive = 1` | 所有找群的查询都带上这个条件（改坏 2） |
| 网络断了 15 分钟，通知全部变成 failed | 每条通知都去试一次，每次都用掉一次重试 | 网络出错时 `break`，剩下的不碰（第 3 步） |
| 同一个用途登记了两个启用的群，消息只发到其中一个 | `TOP 1` 只取一个，取哪个不确定 | 一个用途只留一个启用的群；要发到多个群见练习 1 |
| 循环里执行 SQL 报「已有打开的 DataReader」 | 在同一个连接上，reader 没关就执行别的命令 | 先 `Fill` 进 `DataTable`，再循环（第 1 步） |
| 发送记录的 ChatId 写成了字符串 `"null"` 或报错 | ADO.NET 参数要用 `DBNull.Value`，不认 C# 的 `null` | `(object?)chatId ?? DBNull.Value` |
| 积压了 300 条通知，一次运行把一个群刷屏 | 同一个群一次收到几百条 | 第 29 章：每条之间等待；同一个群的多条通知合并成一条 markdown |
| 先改状态为 sent 再发送，发送失败时通知丢了 | 顺序反了 | 发送成功后才改 sent（30.3 节） |

## 🎯 动手练习

### 练习 1：同一条通知发到多个群

把「一种用途一个群」改成「一种用途可以有多个群」：通知发到这个用途下**所有启用的群**。要求：

- 每个群写一行发送记录；
- 所有群都成功，通知才算 `sent`；有一个群失败，通知算失败一次（RetryCount 加 1）；
- 重发时**只发上次失败的群**，已经成功的群不再收到第二条。

测试数据用下面的脚本（先执行 `01-create-tables.sql`）：4 个群的用途都是「全员通知」，其中 proj2025 已停用，other001 会返回 86008。

```sql
-- code/ch30/sql/answer1-multi-chats.sql（练习 1：三个群的用途都是「全员通知」）
-- 先执行 01-create-tables.sql，再执行本脚本。
SET NOCOUNT ON;
DELETE FROM dbo.WeComAppChat WHERE ChatId IN ('notice01', 'proj2026', 'proj2025', 'other001');

INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose, IsActive) VALUES
('notice01', N'销售部通知群',     'wangwu',   N'全员通知', 1),
('proj2026', N'2026年超声项目群', 'zhangsan', N'全员通知', 1),
('proj2025', N'已停用-2025年项目群', 'zhangsan', N'全员通知', 0),   -- 停用的不发
('other001', N'别的应用建的群',   'sunqi',    N'全员通知', 1);   -- 发送时 86008

INSERT INTO dbo.Notice (Purpose, MsgType, Title, Content) VALUES
(N'全员通知', 'text', N'放假通知', N'元旦放假 1 月 1 日至 3 日，4 日正常上班。');
```

**验收标准**：

- 第 1 次运行：notice01、proj2026 成功，other001 失败 86008，proj2025 不发；通知仍是 pending，RetryCount 为 1；
- 第 2 次运行：只发 other001，notice01、proj2026 不再发；
- 发送记录里 notice01、proj2026 各只有 1 行。

### 练习 2：输出今天的发送统计

写一个程序，统计 `dbo.NoticeSendLog` 里**今天**的发送情况：

1. 按群：每个群成功几次、失败几次（没找到群的那些单独一行）；
2. 按错误码：每种 errcode 出现几次、涉及几条通知。

测试数据：先执行 `01-create-tables.sql`、`02-test-data.sql`，再执行下面的脚本，它写入 1 条昨天的记录和 6 条今天的记录：

```sql
-- code/ch30/sql/answer2-send-log.sql（练习 2：昨天和今天的发送记录）
-- 先执行 01-create-tables.sql、02-test-data.sql，再执行本脚本。
SET NOCOUNT ON;
DECLARE @today datetime2 = CAST(CAST(SYSDATETIME() AS date) AS datetime2);   -- 今天 0 点

INSERT INTO dbo.NoticeSendLog (NoticeId, ChatId, ErrCode, ErrMsg, SendTime) VALUES
(7, 'notice01', 0,     N'ok',                              DATEADD(hour, -15, @today)),  -- 昨天 9 点，不算
(1, 'notice01', 0,     N'ok',                              DATEADD(minute, 545, @today)), -- 今天 9:05
(2, 'proj2026', 0,     N'ok',                              DATEADD(minute, 545, @today)),
(3, NULL,       -1,    N'没有可用的群（用途：2025项目）',  DATEADD(minute, 545, @today)),
(5, 'other001', 86008, N'not allowed to operate chat ...', DATEADD(minute, 545, @today)),
(3, NULL,       -1,    N'没有可用的群（用途：2025项目）',  DATEADD(minute, 550, @today)), -- 9:10 重发
(5, 'other001', 86008, N'not allowed to operate chat ...', DATEADD(minute, 550, @today));
```

**验收标准**：

- 昨天那条（通知 7）不计入；
- 按群：notice01 成功 1 次，proj2026 成功 1 次，other001 失败 2 次，没找到群失败 2 次；
- 按错误码：0 出现 2 次、涉及 2 条通知；-1 出现 2 次、涉及 1 条通知；86008 出现 2 次、涉及 1 条通知；
- 用 `GROUP BY` 在 SQL 里统计，不在 C# 里逐行累加。

卡住了看文末参考答案。

## 📌 一句话总结

业务系统只写通知表，发送程序按用途找启用的群发送，成败都记录，失败限次重发。

## 下一章

现在的发送程序要人手工运行。第 31 章把它发布成 exe，配置从代码里挪到配置文件，用 Windows 任务计划程序每 5 分钟自动运行一次，并通过日志文件和退出码查看运行结果：[第 31 章 用任务计划程序定时发送](ch31-scheduled-task.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：

- 找群时不用 `TOP 1`，把这个用途下所有启用的群读进 `DataTable`；
- 用 `NOT EXISTS` 排除「这条通知已经成功发过」的群，重发时就只剩上次失败的群；
- 一条通知可能要写多行发送记录，写记录的代码出现两次，放进一个本地函数 `Log`。

```csharp
// Ch30Demo\Program.cs（练习 1：同一条通知发到用途相同的多个群，重发时跳过已经成功的群）
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
int maxRetry = 3;

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

var notices = new DataTable();
new SqlDataAdapter(
    "SELECT NoticeId, Purpose, MsgType, Title, Content, RetryCount FROM dbo.Notice WHERE Status = 'pending' ORDER BY NoticeId",
    conn).Fill(notices);
Console.WriteLine($"待发通知 {notices.Rows.Count} 条");

foreach (DataRow n in notices.Rows)
{
    int noticeId = (int)n["NoticeId"];
    string msgType = (string)n["MsgType"];

    // ② 找出这个用途的全部启用的群，去掉这条通知已经发成功过的群（重发时不重复发）
    var chats = new DataTable();
    var find = new SqlDataAdapter("""
        SELECT c.ChatId FROM dbo.WeComAppChat c
        WHERE c.Purpose = @Purpose AND c.IsActive = 1
          AND NOT EXISTS (SELECT 1 FROM dbo.NoticeSendLog l
                          WHERE l.NoticeId = @NoticeId AND l.ChatId = c.ChatId AND l.ErrCode = 0)
        ORDER BY c.ChatId
        """, conn);
    find.SelectCommand.Parameters.Add("@Purpose", SqlDbType.NVarChar, 100).Value = n["Purpose"];
    find.SelectCommand.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
    find.Fill(chats);

    string content = msgType == "markdown"
        ? $"## {n["Title"]}\n{n["Content"]}"
        : $"【{n["Title"]}】\n{n["Content"]}";

    int failed = 0;
    if (chats.Rows.Count == 0)
    {
        failed = 1;   // 一个可用的群都没有，也算失败，记一行
        Log(noticeId, null, -1, $"没有可用的群（用途：{n["Purpose"]}）");
    }
    foreach (DataRow c in chats.Rows)
    {
        string chatId = (string)c["ChatId"];
        var body = new JsonObject
        {
            ["chatid"] = chatId,
            ["msgtype"] = msgType,
            [msgType] = new JsonObject { ["content"] = content },
        };
        int errcode;
        string errmsg;
        try
        {
            var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", body, json);
            var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
            errcode = (int)result!["errcode"]!;
            errmsg = (string)result["errmsg"]!;
        }
        catch (HttpRequestException ex)
        {
            errcode = -1;
            errmsg = "网络错误：" + ex.Message;
        }
        Log(noticeId, chatId, errcode, errmsg);   // 每个群一行发送记录
        if (errcode != 0) failed++;
        Console.WriteLine($"  通知 {noticeId} → {chatId}：{(errcode == 0 ? "成功" : $"失败 {errcode}")}");
        await Task.Delay(600);
    }

    // ③ 所有群都成功才算 sent；有一个失败就整条通知算失败一次，下次只重发失败的群
    var update = new SqlCommand(failed == 0
        ? "UPDATE dbo.Notice SET Status = 'sent', SendTime = SYSDATETIME() WHERE NoticeId = @NoticeId"
        : """
          UPDATE dbo.Notice
          SET RetryCount = RetryCount + 1,
              Status = CASE WHEN RetryCount + 1 >= @MaxRetry THEN 'failed' ELSE 'pending' END
          WHERE NoticeId = @NoticeId
          """, conn);
    update.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
    update.Parameters.Add("@MaxRetry", SqlDbType.Int).Value = maxRetry;
    update.ExecuteNonQuery();
    Console.WriteLine($"  通知 {noticeId}：{(failed == 0 ? "全部发完" : $"{failed} 个群失败，下次重发失败的群")}");
}

// 写一行发送记录。和第 2 步的写法一样，放进本地函数是因为这里有两处要写
void Log(int noticeId, string? chatId, int errcode, string errmsg)
{
    var log = new SqlCommand(
        "INSERT INTO dbo.NoticeSendLog (NoticeId, ChatId, ErrCode, ErrMsg) VALUES (@NoticeId, @ChatId, @ErrCode, @ErrMsg)", conn);
    log.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
    log.Parameters.Add("@ChatId", SqlDbType.VarChar, 32).Value = (object?)chatId ?? DBNull.Value;
    log.Parameters.Add("@ErrCode", SqlDbType.Int).Value = errcode;
    log.Parameters.Add("@ErrMsg", SqlDbType.NVarChar, 500).Value = errmsg;
    log.ExecuteNonQuery();
}
```

连续运行 2 次（模拟接口实测）：

```
=== 第 1 次运行
待发通知 1 条
  通知 1 → notice01：成功
  通知 1 → other001：失败 86008
  通知 1 → proj2026：成功
  通知 1：1 个群失败，下次重发失败的群
=== 第 2 次运行
待发通知 1 条
  通知 1 → other001：失败 86008
  通知 1：1 个群失败，下次重发失败的群
```

```
NoticeId|Status|RetryCount
--------|------|----------
1|pending|2
LogId|NoticeId|ChatId|ErrCode|ErrMsg
-----|--------|------|-------|------
1|1|notice01|0|ok
2|1|other001|86008|not allowed to operate chat cr
3|1|proj2026|0|ok
4|1|other001|86008|not allowed to operate chat cr
```

第 2 次只发了 other001。再运行一次，RetryCount 到 3，通知变成 `failed`；这时 notice01、proj2026 已经收到了，只是 other001 没收到。所以 `failed` 在这里的意思是「没有全部发完」，查发送记录能看出是哪个群没收到。

`NOT EXISTS` 的条件是「这条通知、这个群、ErrCode = 0 的记录不存在」。和 `LEFT JOIN ... WHERE l.LogId IS NULL` 效果一样；一个群失败过多次时，`LEFT JOIN` 不加 `ErrCode = 0` 的条件会出重复行，`NOT EXISTS` 不会。

### 练习 2 参考答案

思路：

- 「今天」写成区间：`今天 0 点 <= SendTime < 明天 0 点`，昨天的记录自然被排除；
- 按群统计用 `SUM(CASE WHEN ErrCode = 0 THEN 1 ELSE 0 END)` 分别数成功和失败，一条 SQL 出两列；
- 按错误码统计用 `COUNT(*)` 数次数、`COUNT(DISTINCT NoticeId)` 数通知条数（同一条通知重发了两次只算一条）。

```csharp
// Ch30Demo\Program.cs（练习 2：输出今天的发送统计）
using System.Data;
using Microsoft.Data.SqlClient;

string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

using var conn = new SqlConnection(connStr);
conn.Open();

// 「今天」= 今天 0 点 <= SendTime < 明天 0 点。这段条件是写死的文字，不含任何输入，所以可以直接拼进 SQL。
// 不写 CAST(SendTime AS date) = ...：对列做运算，SendTime 上有索引也用不上
string today = """
    SendTime >= CAST(CAST(SYSDATETIME() AS date) AS datetime2)
    AND SendTime < DATEADD(day, 1, CAST(CAST(SYSDATETIME() AS date) AS datetime2))
    """;

// ① 按群统计：每个群成功几次、失败几次
var byChat = new DataTable();
new SqlDataAdapter($"""
    SELECT ChatId,
           SUM(CASE WHEN ErrCode = 0 THEN 1 ELSE 0 END)  AS OkCount,
           SUM(CASE WHEN ErrCode <> 0 THEN 1 ELSE 0 END) AS FailCount
    FROM dbo.NoticeSendLog
    WHERE {today}
    GROUP BY ChatId
    ORDER BY ChatId
    """, conn).Fill(byChat);

Console.WriteLine($"今天（{DateTime.Today:yyyy-MM-dd}）的发送统计");
Console.WriteLine("按群：");
foreach (DataRow r in byChat.Rows)
    Console.WriteLine($"  {(r["ChatId"] is DBNull ? "(无)" : r["ChatId"]),-10} 成功 {r["OkCount"]} 次，失败 {r["FailCount"]} 次");

// ② 按错误码统计：失败主要是什么原因
var byCode = new DataTable();
new SqlDataAdapter($"""
    SELECT ErrCode, COUNT(*) AS Times, COUNT(DISTINCT NoticeId) AS Notices
    FROM dbo.NoticeSendLog
    WHERE {today}
    GROUP BY ErrCode
    ORDER BY ErrCode
    """, conn).Fill(byCode);

Console.WriteLine("按错误码：");
foreach (DataRow r in byCode.Rows)
    Console.WriteLine($"  {r["ErrCode"],6}：{r["Times"]} 次，涉及 {r["Notices"]} 条通知");
```

运行结果（实测）：

```
今天（2026-12-16）的发送统计
按群：
  (无)        成功 0 次，失败 2 次
  notice01   成功 1 次，失败 0 次
  other001   成功 0 次，失败 2 次
  proj2026   成功 1 次，失败 0 次
按错误码：
      -1：2 次，涉及 1 条通知
       0：2 次，涉及 2 条通知
   86008：2 次，涉及 1 条通知
```

`GROUP BY ChatId` 时，ChatId 为 NULL 的行会归成一组，在 C# 里显示成「(无)」。本来想在 SQL 里写 `ISNULL(ChatId, '(无)')`，实测显示成了 `(?)`：ChatId 是 varchar，`ISNULL` 的结果类型跟第一个参数走，中文放不进 varchar（⚠ 和数据库排序规则有关，沙箱的 SQL Server 是默认排序规则）。在 C# 里判断 `DBNull` 最省事。中文对齐不齐是因为一个汉字在控制台占两格，`{…,-10}` 按字符数补空格。
