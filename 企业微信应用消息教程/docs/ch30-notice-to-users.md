# 第 30 章 从数据库读通知，按人或部门发送

> 返回 [目录](../README.md)

## 这一章解决什么问题

前面 29 章，每个程序都是「接收人和内容写在代码里，运行一次发一条」。真实的业务不是这样：审批结果、到期提醒、销售数据，是业务系统在各种时候产生的，发给谁也各不相同。

这一章把前面学的东西串起来：

1. 业务系统（例如你的 WebForm 网站）只往通知表 `dbo.Notice` 里写一行：标题、内容、发给哪些人、哪些部门；
2. 一个发送程序把还没发的通知读出来，调 `message/send` 发出去；
3. 每发一次，在发送记录表 `dbo.NoticeSendLog` 里写一行：errcode、msgid、谁没收到；
4. 再把通知的状态改成「已发送」或「发送失败」。

这一章没有新的企业微信接口。要讲清楚的是表怎样设计、程序按什么顺序做，出错时才不会丢通知、也不会记错。失败的通知怎样重发、发错了怎样撤回，第 31 章讲；怎样让它每天自动运行，第 32 章讲。

## 开始之前

- 前面几章你已经会了：
  - 第 7 章：先看 errcode，再看 `invaliduser` 等四个字段；
  - 第 9、10 章：`touser` 用 `|` 分隔多个账号，`toparty` 写部门 ID；
  - 第 13 章：接收人全部无效时返回 81013，部分无效时照常发送；
  - 第 14 章：在 SQL Server 里建表，用 `SqlConnection` + 参数化 `SqlCommand` 读写；
  - 第 15 章：文本消息的换行和 2048 字节上限；
  - 第 29 章：同一个成员每分钟最多收 30 条，超出的被丢弃、接口不报错。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK + SQL Server（库 `WeComDemo`，第 14 章建的）+ SSMS。
- NuGet 包：`Microsoft.Data.SqlClient` 7.1.1 和 `System.Security.Cryptography.Pkcs` 10.0.16（第 14 章讲过为什么要第二个）。
- 后台：「通知助手」的可见范围是销售部（含华东区），孙七不在范围内（第 3 章）。
- 本章预计用时：1.5 小时。

本章的新概念有两个：**通知表**（业务系统和发送程序之间的一张「待办」表）、**发送记录表**（每调一次接口写一行，事后查证用）。`DataTable`、事务你在 WebForm 里都用过，不算新概念。

---

## 30.1 需求和表设计

**一句话**：业务系统写 `dbo.Notice`，发送程序读出 `Status = 0` 的通知，按 `ToUser`（成员账号）、`ToParty`（部门 ID）发出去，结果写进 `dbo.NoticeSendLog`，再改 `Status`。

为什么不让业务系统直接调 `message/send`？

| 业务系统直接调接口 | 业务系统写表，发送程序去发 |
|---|---|
| 网站要保存企业 ID 和 Secret，每个要发通知的页面都要写取 token、发送、判断 errcode | 只有发送程序知道 Secret，网站只会 `INSERT` |
| 企业微信慢了或网络断了，用户点「提交」要等着，甚至报错 | 写一行表只要几毫秒，用户感觉不到 |
| 发送失败了，通知就丢了 | 失败的通知还在表里，状态是 2，第 31 章挑出来重发 |
| 事后问「这条通知发了没有、谁没收到」，查不到 | 发送记录表里每次发送都有一行，`invaliduser` 也存着 |

你在 WebForm 项目里可能做过「下单后往邮件队列表写一行，由一个作业去发邮件」，这里是同一个思路。通知表在中间起缓冲作用，这种表一般叫队列表（queue table，按顺序排队等着处理的表）。

**用在什么场景**：

| 场景 | ToUser | ToParty |
|---|---|---|
| 审批通过，通知申请人 | 申请人账号 | 空 |
| 合同到期提醒，通知负责人和他的主管 | `zhangsan\|wangwu` | 空 |
| 月度销售数据出来了，通知整个销售部 | 空 | `2` |
| 华东区的客户回访，顺带通知行政的孙七 | `sunqi` | `3` |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 消息必须几秒内送到（例如设备报警） | 发送程序是定时运行的（第 32 章），会有几分钟延迟。由业务系统直接调接口，自己处理失败 |
| 每条通知的接收人都是全体成员 | 用 `@all`（第 12 章），表里不用存接收人 |
| 一个人一天要收几十条同类通知 | 先合并成一条汇总通知再写表（第 29 章），否则容易超过每分钟 30 条 |

### 两张表

![通知表和发送记录表：一条通知，可以有多条发送记录](images/ch30-01-两张表.png)

`dbo.Notice`（通知）：

| 列 | 类型 | 说明 |
|---|---|---|
| NoticeId | int 自增 | 主键 |
| Title | nvarchar(100) | 标题 |
| Content | nvarchar(1000) | 正文 |
| ToUser | varchar(max)，可为 NULL | 成员账号，多个用 `\|` 分隔。企业微信账号只能是字母、数字和少数符号，所以用 varchar |
| ToParty | varchar(500)，可为 NULL | 部门 ID，多个用 `\|` 分隔 |
| Status | tinyint，默认 0 | 0 待发送、1 已发送、2 发送失败、3 已撤回（第 31 章） |
| CreateTime | datetime2，默认当前时间 | 业务系统写入的时间 |

`dbo.NoticeSendLog`（发送记录）：

| 列 | 类型 | 说明 |
|---|---|---|
| LogId | int 自增 | 主键 |
| NoticeId | int | 哪条通知 |
| SendTime | datetime2，默认当前时间 | 什么时候发的 |
| ErrCode | int | 接口返回的 errcode。**-99**：网络错误或超时，没拿到返回（本书自定，不是企业微信的错误码）。本章的程序只接住网络错误（`HttpRequestException`），超时（`TaskCanceledException`）在第 31 章加上 |
| ErrMsg | nvarchar(500) | 接口返回的 errmsg，或网络错误的说明 |
| MsgId | varchar(128)，可为 NULL | 成功时返回的 msgid，撤回时要用（第 31 章） |
| InvalidUser、InvalidParty、InvalidTag、UnlicensedUser | 可为 NULL | 返回里这四个字段不为空时才写，空的写 NULL（第 7 章） |

几个设计上的考虑：

| 设计 | 为什么 |
|---|---|
| 发送记录单独一张表，不在通知表里加 ErrCode、MsgId 列 | 一条通知可能发好几次（第 31 章重发）。每次一行，什么时候失败、为什么失败都留着。通知表只记「现在是什么状态」 |
| 发送记录只 INSERT，从不 UPDATE | 记录就是历史，改了就查不清了。和会计的「不改账，只补记」一个道理 |
| ErrCode 为 0 但有人没收到，也算已发送（1） | 消息已经被企业微信接受，重发也只会让收到的人再收一遍。没收到的人记在 InvalidUser 里，要人去查可见范围（第 3 章），程序处理不了 |
| 接收人用 `\|` 分隔的字符串，不再拆一张「通知接收人」表 | 和接口的格式一样，读出来直接用。要按人统计「张三收过哪些通知」时，才值得拆表 |
| 第 28 章建过 `dbo.MessageLog` 存 msgid，这里另建一张 | 第 28 章记的是「程序发过的每条消息」，不知道是哪条业务通知；`NoticeSendLog` 带着 NoticeId，能从通知查到它的每一次发送 |

### 建表脚本

在 SSMS 里连上 SQL Server，工具栏的数据库下拉框选 `WeComDemo`，新建查询，粘贴下面的脚本，按 F5 执行（⚠ SSMS 界面未实机验证）：

```sql
-- code\ch30\sql\01-create-tables.sql（第 30 章：建通知表 dbo.Notice 和发送记录表 dbo.NoticeSendLog）
-- 在 WeComDemo 库里执行。两张表已经存在时先删掉再建，里面的数据会清空（练习时方便从头再来）
IF OBJECT_ID(N'dbo.NoticeSendLog') IS NOT NULL DROP TABLE dbo.NoticeSendLog;   -- 先删引用别人的表
IF OBJECT_ID(N'dbo.Notice') IS NOT NULL DROP TABLE dbo.Notice;
GO

-- 通知表：业务系统往这里 INSERT，发送程序读出 Status = 0 的去发
CREATE TABLE dbo.Notice
(
    NoticeId   int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Notice PRIMARY KEY,
    Title      nvarchar(100)  NOT NULL,
    Content    nvarchar(1000) NOT NULL,
    ToUser     varchar(max)   NULL,          -- 成员账号，多个用 | 分隔，例如 zhangsan|lisi
    ToParty    varchar(500)   NULL,          -- 部门 ID，多个用 | 分隔，例如 2|3
    Status     tinyint        NOT NULL CONSTRAINT DF_Notice_Status DEFAULT 0
                              CONSTRAINT CK_Notice_Status CHECK (Status IN (0, 1, 2, 3)),
                                             -- 0 待发送、1 已发送、2 发送失败、3 已撤回
    CreateTime datetime2      NOT NULL CONSTRAINT DF_Notice_CreateTime DEFAULT SYSDATETIME()
);

-- 发送记录表：每调一次 message/send 写一行，成功失败都写
CREATE TABLE dbo.NoticeSendLog
(
    LogId          int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_NoticeSendLog PRIMARY KEY,
    NoticeId       int           NOT NULL CONSTRAINT FK_NoticeSendLog_Notice REFERENCES dbo.Notice (NoticeId),
    SendTime       datetime2     NOT NULL CONSTRAINT DF_NoticeSendLog_SendTime DEFAULT SYSDATETIME(),
    ErrCode        int           NOT NULL,   -- 接口返回的 errcode；-99 是本程序约定的「没拿到返回」（网络错误、超时）
    ErrMsg         nvarchar(500) NOT NULL,
    MsgId          varchar(128)  NULL,       -- 成功时才有，撤回要用（第 31 章）
    InvalidUser    varchar(max)  NULL,       -- 下面四列：返回里不为空时才写，空的写 NULL
    InvalidParty   varchar(500)  NULL,
    InvalidTag     varchar(500)  NULL,
    UnlicensedUser varchar(max)  NULL
);
CREATE INDEX IX_NoticeSendLog_NoticeId ON dbo.NoticeSendLog (NoticeId);   -- 按通知查记录（第 31 章统计次数）
GO
```

| 脚本里的写法 | 作用 |
|---|---|
| `CONSTRAINT CK_Notice_Status CHECK (Status IN (0, 1, 2, 3))` | 状态只能是这四个值。业务系统写错了，SQL Server 直接报错，不会进表 |
| `REFERENCES dbo.Notice (NoticeId)` | 外键：发送记录一定对应一条存在的通知 |
| `CREATE INDEX IX_NoticeSendLog_NoticeId` | 第 31 章要按 NoticeId 数发送次数、找最后一次的结果，记录多了以后有索引才快 |

### 测试数据

```sql
-- code\ch30\sql\02-test-data.sql（第 30 章：测试数据，每条通知验证一种情况）
-- 先执行 01-create-tables.sql。通知 1 是上周已经发过的，带一条发送记录
SET NOCOUNT ON;

INSERT INTO dbo.Notice (Title, Content, ToUser, ToParty, Status, CreateTime) VALUES
(N'上周例会纪要', N'上周例会纪要已上传到共享盘，请查阅。', 'zhangsan', NULL, 1, DATEADD(DAY, -7, SYSDATETIME()));
INSERT INTO dbo.NoticeSendLog (NoticeId, SendTime, ErrCode, ErrMsg, MsgId) VALUES
(1, DATEADD(DAY, -7, SYSDATETIME()), 0, N'ok', 'LAST_WEEK_MSGID_0001');

INSERT INTO dbo.Notice (Title, Content, ToUser, ToParty) VALUES
(N'销售例会',     N'周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。',   'zhangsan|lisi', NULL),  -- 2 发给两个人
(N'十二月销售数据', N'十二月销售数据已出，请登录 CRM 查看本部门排名。',      NULL,            '2'),   -- 3 发给销售部
(N'工位调整',     N'下周一起行政部搬到 5 楼，请提前整理个人物品。',         'sunqi',         NULL),  -- 4 孙七不在可见范围
(N'客户回访',     N'本周请完成华东区重点客户回访，礼品找行政孙七领取。',     'sunqi',         '3'),   -- 5 华东区 + 孙七
(N'没填接收人',   N'这条通知录入时忘了填接收人。',                         NULL,            NULL);  -- 6 两个都为空
```

6 条通知各自验证一件事：

| 通知 | 接收人 | 预期 |
|---|---|---|
| 1 上周例会纪要 | zhangsan，已经是 1 | 不读出来，不发 |
| 2 销售例会 | 张三、李四 | 成功 |
| 3 十二月销售数据 | 部门 2 销售部 | 成功，销售部和华东区 4 个人都收到 |
| 4 工位调整 | 孙七 | 孙七不在可见范围，唯一的接收人无效，81013 |
| 5 客户回访 | 孙七 + 部门 3 华东区 | 成功，王五、赵六收到；invaliduser 是 sunqi |
| 6 没填接收人 | 两个都为 NULL | 接口报错 |

## 30.2 程序流程

![发送程序每次运行做什么](images/ch30-02-发送程序的流程.png)

```mermaid
graph TB
    A["取 access_token"] --> B["读出 Status = 0 的通知"]
    B --> C["拼请求体<br/>调 message/send"]
    C --> D{"拿到返回了吗"}
    D -- 没有 --> E["ErrCode 记 -99"]
    D -- 拿到 --> F{"errcode = 0 吗"}
    F -- 是 --> G["Status 改成 1"]
    F -- 不是 --> H["Status 改成 2"]
    E --> H
    G --> I["同一个事务里<br/>写发送记录、改状态"]
    H --> I
    I --> J["等 2 秒，下一条"]
```

四个设计要点：

| 要点 | 为什么 |
|---|---|
| **先发送，再写记录、改状态** | Status 改成 1 一定在发送成功之后。程序在发送后、写库前崩溃，通知还是 0，下次会再发一次，最坏是「多发一次」；反过来先改状态再发，崩溃时就是「记成已发、其实没发」，通知丢了 |
| 写记录和改状态放在一个事务里 | 不会出现「有记录、状态没改」或「状态改了、没记录」。两句一起提交，或者一起不算 |
| 一条通知出错，不影响下一条 | 81013、网络错误都只记下来，循环继续。一条坏数据不能挡住后面所有通知 |
| 每条之间等 2 秒 | 第 29 章：同一个成员每分钟最多收 30 条，超出的被丢弃、接口还返回成功。一次积压几十条发给张三的通知时，不等的话后面的张三收不到，发送记录却写着成功。2 秒一条，一分钟最多 30 条 |

**消息类型选 text，不选 textcard。** 文本卡片（第 17 章）好看，有标题、灰色说明、「详情」按钮，但官方文档写明它的 `url` 是必填的：点卡片要跳到一个网页。通知表里没有链接列，大多数通知（开会、调工位）也没有要打开的网页，硬填一个首页地址，读者点进去什么也看不到。text 只要一个 content，标题用【】括起来放第一行，所有通知都能发。你的通知都有对应的网页（例如审批单详情页）时，加一个 Url 列、改成 textcard 就行。

## 30.3 完整代码

### 用到的接口

只用到 `message/send` 一个接口，格式第 8 章讲过。这里用到的字段（[发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)，内容已转述）：

| 参数 | 必须 | 本章的值 |
|---|---|---|
| touser | 三选一 | `ToUser` 列，不为空时才写 |
| toparty | 三选一 | `ToParty` 列，不为空时才写 |
| totag | 三选一 | 本章不用 |
| msgtype | 是 | `text` |
| agentid | 是 | `1000002` |
| text.content | 是 | `【标题】\n正文`，最长 2048 字节，超出部分被截断 |

官方文档写明 touser、toparty、totag 不能同时为空。

返回字段（第 7 章）：`errcode`、`errmsg`、`invaliduser`、`invalidparty`、`invalidtag`、`unlicenseduser`、`msgid`。

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch30Demo
PS D:\wecom-msg> cd Ch30Demo
PS D:\wecom-msg\Ch30Demo> dotnet add package Microsoft.Data.SqlClient --version 7.1.1
PS D:\wecom-msg\Ch30Demo> dotnet add package System.Security.Cryptography.Pkcs --version 10.0.16
```

（在 VS 2026 里建项目、加 NuGet 包的步骤见第 5、14 章，⚠ VS 界面操作未实机验证。）加完包以后的 `Ch30Demo.csproj`：

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Data.SqlClient" Version="7.1.1" />
    <PackageReference Include="System.Security.Cryptography.Pkcs" Version="10.0.16" />
  </ItemGroup>

</Project>
```

### Program.cs

```csharp
// Ch30Demo\Program.cs（读出待发送的通知 → 按人或部门发送 → 写发送记录 → 更新状态）
using System.Data;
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

using var conn = new SqlConnection(connStr);
conn.Open();

// ② 读出待发送的通知。先整个读进 DataTable：循环里还要在同一个连接上写记录
var notices = new DataTable();
new SqlDataAdapter("SELECT NoticeId, Title, Content, ToUser, ToParty FROM dbo.Notice WHERE Status = 0 ORDER BY NoticeId", conn)
    .Fill(notices);
Console.WriteLine($"待发送的通知 {notices.Rows.Count} 条");

int okCount = 0, failCount = 0;
foreach (DataRow n in notices.Rows)
{
    int noticeId = (int)n["NoticeId"];
    // 列是 NULL 时 DataTable 里是 DBNull.Value，as string 得到 null，再变成空字符串
    string toUser = n["ToUser"] as string ?? "";
    string toParty = n["ToParty"] as string ?? "";

    // ③ 拼请求体：接收人按条件加，空的字段不写进 JSON（所以用 JsonObject，不用匿名对象）
    var body = new JsonObject
    {
        ["msgtype"] = "text",
        ["agentid"] = agentId,
        ["text"] = new JsonObject { ["content"] = $"【{n["Title"]}】\n{n["Content"]}" },
    };
    if (toUser != "") body["touser"] = toUser;
    if (toParty != "") body["toparty"] = toParty;

    // ④ 发送。网络出错时没有返回，记成 -99（本程序自己约定的，企业微信没有这个错误码）
    int errcode;
    string errmsg;
    JsonNode? result = null;
    try
    {
        var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
        result = await resp.Content.ReadFromJsonAsync<JsonNode>();
        errcode = (int)result!["errcode"]!;
        errmsg = (string)result["errmsg"]!;
    }
    catch (HttpRequestException ex)
    {
        errcode = -99;
        errmsg = "网络错误：" + ex.Message;
    }

    // ⑤ 写发送记录、更新状态：放在一个事务里，要么都写上，要么都不写
    var cmd = new SqlCommand("""
        SET XACT_ABORT ON;
        BEGIN TRAN;
        INSERT INTO dbo.NoticeSendLog (NoticeId, ErrCode, ErrMsg, MsgId, InvalidUser, InvalidParty, InvalidTag, UnlicensedUser)
        VALUES (@NoticeId, @ErrCode, LEFT(@ErrMsg, 500), @MsgId, @InvalidUser, @InvalidParty, @InvalidTag, @UnlicensedUser);
        UPDATE dbo.Notice SET Status = @Status WHERE NoticeId = @NoticeId;
        COMMIT;
        """, conn);
    cmd.Parameters.AddWithValue("@NoticeId", noticeId);
    cmd.Parameters.AddWithValue("@ErrCode", errcode);
    cmd.Parameters.AddWithValue("@ErrMsg", errmsg);
    cmd.Parameters.AddWithValue("@MsgId", Db(result, "msgid"));
    cmd.Parameters.AddWithValue("@InvalidUser", Db(result, "invaliduser"));
    cmd.Parameters.AddWithValue("@InvalidParty", Db(result, "invalidparty"));
    cmd.Parameters.AddWithValue("@InvalidTag", Db(result, "invalidtag"));
    cmd.Parameters.AddWithValue("@UnlicensedUser", Db(result, "unlicenseduser"));
    cmd.Parameters.AddWithValue("@Status", errcode == 0 ? 1 : 2);   // 成功 1，失败 2
    cmd.ExecuteNonQuery();

    // ⑥ 输出结果（第 7 章讲过：errcode 是 0 也可能有人没收到）
    if (errcode == 0)
    {
        okCount++;
        Console.WriteLine($"  通知 {noticeId}【{n["Title"]}】成功，msgid：{result!["msgid"]}");
        foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
            if ($"{result[key]}" != "") Console.WriteLine($"      {key}：{result[key]}");
    }
    else
    {
        failCount++;
        Console.WriteLine($"  通知 {noticeId}【{n["Title"]}】失败 {errcode}：{errmsg}");
    }

    await Task.Delay(2000);   // 每条之间等 2 秒：同一个人每分钟最多收 30 条，超出的被丢弃（第 29 章讲过）
}
Console.WriteLine($"本次成功 {okCount} 条，失败 {failCount} 条");

// 返回里的字段：不存在或是空字符串时写 NULL（ADO.NET 参数不认 C# 的 null，要写 DBNull.Value）
static object Db(JsonNode? result, string key)
{
    string s = $"{result?[key]}";
    return s == "" ? DBNull.Value : s;
}
```

## 30.4 运行和查询结果

先执行建表脚本和测试数据脚本，再运行（模拟接口 + SQL Server 2022 实测）：

```
PS D:\wecom-msg\Ch30Demo> dotnet run
待发送的通知 5 条
  通知 2【销售例会】成功，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  通知 3【十二月销售数据】成功，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
  通知 4【工位调整】失败 81013：user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013
  通知 5【客户回访】成功，msgid：MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9
      invaliduser：sunqi
  通知 6【没填接收人】失败 82001：All touser & toparty & totag invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=82001
本次成功 3 条，失败 2 条
```

⚠ 真实企业的成功输出未实机验证；errmsg 里的 `hint: [mock]` 是模拟接口的写法。

模拟接口收到的请求和投递日志（每个 POST 后面跟着这条消息投递给了谁）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"msgtype":"text","agentid":1000002,"text":{"content":"【销售例会】\n周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。"},"touser":"zhangsan|lisi"}
[收到] zhangsan 张三  text  【销售例会】\n周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。
[收到] lisi 李四  text  【销售例会】\n周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"msgtype":"text","agentid":1000002,"text":{"content":"【十二月销售数据】\n十二月销售数据已出，请登录 CRM 查看本部门排名。"},"toparty":"2"}
[收到] zhangsan 张三  text  【十二月销售数据】\n十二月销售数据已出，请登录 CRM 查看本部门排名。
[收到] lisi 李四  text  【十二月销售数据】\n十二月销售数据已出，请登录 CRM 查看本部门排名。
[收到] wangwu 王五  text  【十二月销售数据】\n十二月销售数据已出，请登录 CRM 查看本部门排名。
[收到] zhaoliu 赵六  text  【十二月销售数据】\n十二月销售数据已出，请登录 CRM 查看本部门排名。
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"msgtype":"text","agentid":1000002,"text":{"content":"【工位调整】\n下周一起行政部搬到 5 楼，请提前整理个人物品。"},"touser":"sunqi"}
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"msgtype":"text","agentid":1000002,"text":{"content":"【客户回访】\n本周请完成华东区重点客户回访，礼品找行政孙七领取。"},"touser":"sunqi","toparty":"3"}
[收到] wangwu 王五  text  【客户回访】\n本周请完成华东区重点客户回访，礼品找行政孙七领取。
[收到] zhaoliu 赵六  text  【客户回访】\n本周请完成华东区重点客户回访，礼品找行政孙七领取。
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"msgtype":"text","agentid":1000002,"text":{"content":"【没填接收人】\n这条通知录入时忘了填接收人。"}}
```

这是模拟接口的日志，真实企业里要在接收人的手机上看（⚠ 未实机验证）。两点值得注意：

- 通知 3 只写了部门 2，华东区（部门 3，销售部的下级部门）的王五、赵六也收到了。官方文档没写发给部门是否包含下级部门，模拟接口按包含处理，⚠ 真实服务器未实测（第 10 章讲过）。
- 通知 6 的请求体里没有 `touser` 和 `toparty`，因为两列都是 NULL，代码没往 JsonObject 里加。

运行后在 SSMS 里查两张表：

```sql
SELECT NoticeId, Title, Status FROM dbo.Notice;
SELECT LogId, NoticeId, ErrCode, LEFT(ErrMsg, 40) AS ErrMsg, MsgId, InvalidUser, InvalidParty FROM dbo.NoticeSendLog;
```

实测结果（列之间用 `|` 分隔）：

```
NoticeId|Title|Status
--------|-----|------
1|上周例会纪要|1
2|销售例会|1
3|十二月销售数据|1
4|工位调整|2
5|客户回访|1
6|没填接收人|2
LogId|NoticeId|ErrCode|ErrMsg|MsgId|InvalidUser|InvalidParty
-----|--------|-------|------|-----|-----------|------------
1|1|0|ok|LAST_WEEK_MSGID_0001|NULL|NULL
2|2|0|ok|MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9|NULL|NULL
3|3|0|ok|MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9|NULL|NULL
4|4|81013|user & party & tag all invalid, hint: [m|NULL|NULL|NULL
5|5|0|ok|MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9|sunqi|NULL
6|6|82001|All touser & toparty & totag invalid, hi|NULL|NULL|NULL
```

和 30.1 节测试数据的预期一致：通知 1 没有动；通知 5 状态是 1，InvalidUser 是 sunqi；通知 4、6 状态是 2，没有 msgid。

通知 6 的 82001：全局错误码里 82001 是「指定的成员/部门/标签全部为空」，模拟接口在三个都不写时返回它。官方文档只说三者不能同时为空，没写返回哪个错误码，⚠ 真实服务器未实测。不管返回什么，它都会记成失败，不会让程序停下来。

### 拆解

| 代码 | 作用 |
|---|---|
| `new SqlDataAdapter(...).Fill(notices)` | 把待发通知一次读进 `DataTable`。循环里还要在**同一个连接**上执行 INSERT、UPDATE，`SqlDataReader` 没关时同一个连接不能执行别的命令 |
| `WHERE Status = 0 ORDER BY NoticeId` | 只读待发送的；先写进表的先发 |
| `n["ToUser"] as string ?? ""` | 列是 NULL 时，DataTable 里是 `DBNull.Value`，`as string` 得到 null，再变成空字符串。直接 `(string)` 强转会抛异常（30.5 节改坏 1） |
| `new JsonObject { ... }` + `if (toUser != "") body["touser"] = toUser;` | 接收人按条件加字段，匿名对象做不到（第 6 章讲过）。空的字段不写进 JSON，比写 `"touser": ""` 或 `null` 稳妥：官方文档没说空字符串和 null 怎样处理 |
| `$"【{n["Title"]}】\n{n["Content"]}"` | 文本消息没有标题，用【】括起来放第一行，`\n` 换行（第 15 章） |
| `catch (HttpRequestException ex)` | 连不上、连接被断开时 HttpClient 抛这个异常。记成 -99，这条通知状态改成 2，循环继续。超时抛的是 `TaskCanceledException`，本章没有接住，第 31 章加上，同样记成 -99 |
| `SET XACT_ABORT ON; BEGIN TRAN; ... COMMIT;` | 两句 SQL 在一个事务里。`XACT_ABORT ON` 让任何一句出错时整个事务回滚，不用自己写 TRY…CATCH |
| `LEFT(@ErrMsg, 500)` | ErrMsg 列最长 500 个字。网络错误的说明可能很长，超长时 SQL Server 会报「将截断字符串」，在 SQL 里截一下最省事 |
| `Db(result, "msgid")` | 文件末尾的本地函数：返回里没有这个字段、或者是空字符串时，参数值给 `DBNull.Value`。ADO.NET 参数不认 C# 的 null |
| `errcode == 0 ? 1 : 2` | 第 7 章：errcode 是 0 就算发出去了，有人没收到另记 |
| `await Task.Delay(2000)` | 30.2 节：每条之间等 2 秒 |

**长度**：`Content` 是 `nvarchar(1000)`，1000 个汉字按 UTF-8 是 3000 字节，超过 text 的 2048 字节上限。官方文档写明超出部分会被截断，接口不报错，接收人看到的是半截通知（第 15 章）。业务系统写表时最好把正文限制在 600 个汉字以内（600 × 3 = 1800 字节，留出标题的位置）。

## 30.5 改坏一处试试

### 改坏 1：接收人为空，没判断 NULL

把读接收人的两行改成直接强转：

```csharp
    string toUser = (string)n["ToUser"];
    string toParty = (string)n["ToParty"];
```

运行（实测）：

```
待发送的通知 5 条
Unhandled exception. System.InvalidCastException: Unable to cast object of type 'System.DBNull' to type 'System.String'.
   at Program.<Main>$(String[] args) in /tmp/wecomrun.PS1K/Program.cs:line 38
   at Program.<Main>(String[] args)
```

运行后查两张表（实测）：

```
NoticeId|Title|Status
--------|-----|------
1|上周例会纪要|1
2|销售例会|0
3|十二月销售数据|0
4|工位调整|0
5|客户回访|0
6|没填接收人|0
LogId|NoticeId|ErrCode|ErrMsg
-----|--------|-------|------
1|1|0|ok
```

第 38 行是 `toParty` 那一行。第一条待发通知（通知 2）只写了 ToUser，ToParty 是 NULL，一读就崩溃，一条都没发。

| 现象 | 说明 |
|---|---|
| `DBNull` 不能转成 `String` | 数据库的 NULL 在 ADO.NET 里是 `DBNull.Value` 这个对象，不是 C# 的 null。你在 WebForm 里读 `DataRow` 时一定遇到过 |
| 所有通知都还是 0 | 程序在发送之前就崩溃了，下次修好再运行，照常发送，不会丢 |

`n["ToUser"] as string ?? ""` 这种写法，`DBNull` 和 null 都变成空字符串，后面只要判断 `!= ""`。

### 改坏 2：发到一半网络断了

不改代码。模拟接口的 `MOCK_NET_BREAK_AFTER=1` 让第 1 个 `message/send` 正常处理，从第 2 个起收到请求就断开连接，不回复，相当于「取到 token、发了一条以后网络断了」（core.py 的 `MOCK_DELAY` 会让取 token 也变慢，不适合演示「中途」断网）。运行（模拟接口实测）：

```
待发送的通知 5 条
  通知 2【销售例会】成功，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  通知 3【十二月销售数据】失败 -99：网络错误：An error occurred while sending the request.
  通知 4【工位调整】失败 -99：网络错误：An error occurred while sending the request.
  通知 5【客户回访】失败 -99：网络错误：An error occurred while sending the request.
  通知 6【没填接收人】失败 -99：网络错误：An error occurred while sending the request.
本次成功 1 条，失败 4 条
```

模拟接口的日志：

```
[收到] zhangsan 张三  text  【销售例会】\n周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。
[收到] lisi 李四  text  【销售例会】\n周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。
[断网] 第 2 个 message/send 请求：不处理、不回复，直接断开连接
[断网] 第 3 个 message/send 请求：不处理、不回复，直接断开连接
[断网] 第 4 个 message/send 请求：不处理、不回复，直接断开连接
[断网] 第 5 个 message/send 请求：不处理、不回复，直接断开连接
```

```
NoticeId|Title|Status
--------|-----|------
1|上周例会纪要|1
2|销售例会|1
3|十二月销售数据|2
4|工位调整|2
5|客户回访|2
6|没填接收人|2
LogId|NoticeId|ErrCode|ErrMsg
-----|--------|-------|------
1|1|0|ok
2|2|0|ok
3|3|-99|网络错误：An error occurred while sending the request.
4|4|-99|网络错误：An error occurred while sending the request.
5|5|-99|网络错误：An error occurred while sending the request.
6|6|-99|网络错误：An error occurred while sending the request.
```

| 现象 | 说明 |
|---|---|
| 程序没有崩溃 | `catch (HttpRequestException)` 接住了，每条通知记一次 -99 |
| 通知 3、5 状态是 2 | 网络恢复后重发一次就能成功，第 31 章按 ErrCode -99 把它们挑出来重发 |
| 通知 4、6 也记成了 -99 | 它们本来会得到 81013、82001，这次连请求都没送到。第 31 章会重发它们一次，那时才看到真正的错误 |
| 沙箱的异常信息是英文 | Windows 中文版上 `ex.Message` 一般是「发送请求时出错。」（⚠ 未实机验证） |

如果网络不是断开、而是很慢，`HttpClient` 默认要等 100 秒才放弃，5 条通知可能卡上好几分钟。第 31 章把超时改成 10 秒。

### 改坏 3：读通知时忘了 `WHERE Status = 0`

把查询里的 ` WHERE Status = 0` 删掉，运行（模拟接口实测）：

```
待发送的通知 6 条
  通知 1【上周例会纪要】成功，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  通知 2【销售例会】成功，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
  ……（通知 3–6 和 30.4 节相同）
本次成功 4 条，失败 2 条
```

模拟接口日志的第一行：

```
[收到] zhangsan 张三  text  【上周例会纪要】\n上周例会纪要已上传到共享盘，请查阅。
```

```
NoticeId|记录条数
--------|----
1|2
2|1
3|1
4|1
5|1
6|1
```

上周已经发过的通知 1，张三又收到一遍，发送记录变成 2 条。程序没有报任何错。定时运行时（第 32 章）每次都会把所有通知再发一遍，这是这类程序最怕的错误。上线前用测试数据跑两遍，第二遍应该是「待发送的通知 0 条」。

### 真实服务器（✅ 真实服务器）

程序连真实服务器时，示例企业 ID 是假的，在取 token 时就得到 40013，数据库一行都不动（实测）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797466219489060045447353], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

用 curl 带假 access_token 发本章的请求体，得到 40014（实测）：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"msgtype":"text","agentid":1000002,"text":{"content":"【销售例会】\n周五 15:00 开会"},"touser":"zhangsan|lisi"}' "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=FAKE"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797466206445410595796440], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

## 30.6 出错了怎么办

| 发送记录里的 ErrCode / 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 0，InvalidUser 不为空 | 部分接收人不在可见范围、账号不存在或已离职（第 13 章） | 状态已是 1，不重发。查可见范围（第 3 章）、核对账号 | 模拟接口；⚠ 真实服务器未实测 |
| 81013 | 接收人全部无效 | 改通知的接收人，再把状态改回 0 | 模拟接口；⚠ 真实服务器未实测 |
| 82001 | ToUser、ToParty 都为空 | 业务系统写表时就检查；改好后状态改回 0 | 模拟接口；⚠ 真实服务器返回哪个错误码未实测 |
| -99 | 网络错误或超时，没拿到返回（本书自定，不是企业微信的错误码）。本章只接住网络错误，超时在第 31 章加上 | 网络恢复后第 31 章自动重发 | 模拟接口；⚠ 真实服务器未实测 |
| 程序崩溃，表里什么都没变 | 取 token 时网络就断了、数据库连不上、读 NULL 时没判断 | 看异常信息。通知还是 0，修好后照常发送 | ✅ 实测 |
| 40013 / 40001 | 企业 ID / Secret 不对，取 token 就失败了 | 第 2、5 章核对 | ✅ 真实服务器（40013）；40001 模拟接口（第 5 章），⚠ 真实服务器未实测 |
| 40014 / 42001 | access_token 不对 / 过期 | 本程序每次运行都重新取 token，一般不会遇到；第 31 章处理 | ✅ 真实服务器（40014）；42001 模拟接口（第 31 章），⚠ 真实服务器未实测 |
| 60020 | 运行程序的电脑的公网 IP 不在企业可信IP里（第 4 章） | 后台配置可信 IP | 模拟接口（第 4 章）；⚠ 真实服务器未实测 |
| 已发过的通知又发了一遍 | 查询没写 `Status = 0`，或有人手工把状态改回了 0 | 改坏 3；改状态前先查发送记录 | 模拟接口；⚠ 真实服务器未实测 |
| 记录是成功，接收人说没收到 | 同一个人一分钟内收到超过 30 条，超出的被丢弃（第 29 章） | 每条之间等 2 秒；同一个人的多条通知合并 | 模拟接口（第 29 章）；⚠ 真实服务器未实测 |

要把一条失败的通知改好后重新发，改两处：修正数据，状态改回 0。发送记录不用删，它是历史：

```sql
UPDATE dbo.Notice SET ToUser = 'zhangsan', Status = 0 WHERE NoticeId = 6;
```

---

## 🧱 类比

这套表很像**公司前台的收发室**：

| 收发室 | 本章 |
|---|---|
| 各部门把要寄的文件放进「待寄」筐，写好收件人 | 业务系统往 `dbo.Notice` 写一行，Status = 0 |
| 收发员每次只从「待寄」筐里拿 | `WHERE Status = 0`。从「已寄」筐里拿就会重复寄（改坏 3） |
| 每寄一件，在登记本上记一行：几点寄的、快递单号、有没有退件 | `dbo.NoticeSendLog`：SendTime、MsgId、ErrCode |
| 寄出去了才把文件挪到「已寄」筐 | 发送成功后才改成 1 |
| 地址写错被退回，放进「退件」筐，等人改好地址 | Status = 2，人工改好后改回 0 |
| 登记本只往下写，不涂改 | 发送记录只 INSERT |

用 SQL Server 对照：`dbo.Notice` 加一个 Status 列就是最简单的队列表，发送程序是消费者。SQL Server 自带的 Service Broker 也能做队列，但对「每天发几十条通知」来说，一张表加一个状态列已经够了，出了问题直接 `SELECT` 就能看。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序在第一条通知就崩溃，`DBNull` 不能转成 `String` | ToUser 或 ToParty 是 NULL，直接 `(string)` 强转 | `as string ?? ""`（改坏 1） |
| 已经发过的通知又发了一遍 | 查询忘了 `WHERE Status = 0` | 改坏 3；上线前用测试数据连跑两遍 |
| 循环里执行 SQL 报「已有打开的与此 Command 相关联的 DataReader」（⚠ 中文原文未实机验证） | 在同一个连接上，reader 没关就执行 INSERT | 先 `Fill` 进 `DataTable` 再循环 |
| 发送记录是成功，有人说没收到 | 不在可见范围（看 InvalidUser），或超过每分钟 30 条被丢弃 | 先查 InvalidUser，再查第 29 章的频率限制 |
| 通知只收到前半截 | Content 超过 2048 字节，被截断，接口不报错 | 业务系统写表时限制在 600 个汉字以内 |
| 先改 Status 再发送，发送失败时通知「丢了」 | 顺序反了 | 先发送，再在一个事务里写记录、改状态（30.2 节） |
| 两个发送程序同时运行，每条通知发两遍 | 两个进程读到同样的 Status = 0 的通知 | 同一时间只运行一个，第 32 章在任务计划程序里设「请勿启动新实例」 |

## 🎯 动手练习

### 练习 1：运行结束时列出要处理的通知

在本章程序的最后，用一条 SQL 查出**这次运行**写的发送记录里，需要人去处理的：发送失败的，以及成功但四个 Invalid 列有不为空的。输出格式：

```
需要处理的通知：
  通知 4【工位调整】没有发出，errcode 81013
  通知 5【客户回访】有人没收到：InvalidUser sunqi
```

**验收标准**：

- 用测试数据运行，列出通知 4、5、6，不列出通知 1（上周的）、2、3；
- 「这次运行」不能用时间判断（程序和数据库的时钟不一定一致），想一个别的办法；
- 只用一条 SELECT 查出来，不在发送循环里边发边记。

### 练习 2：每条通知最后一次的结果

写一条 SQL，列出每条通知的编号、标题、状态，以及**最后一次**发送的 ErrCode 和时间（一条通知可能有多条发送记录，只要最后一条）。没有发送记录的通知也要列出来，ErrCode 显示 NULL。

**验收标准**：用测试数据运行本章程序以后执行，6 条通知各一行；通知 1 的 ErrCode 是 0、时间是 7 天前；通知 4 是 81013。

卡住了看文末参考答案。

## 📌 一句话总结

业务系统只写通知表，发送程序读待发通知，先发送再记录，成败都留痕。

## 下一章

现在失败的通知停在 Status = 2，没人管。第 31 章分清哪些失败该重发（系统繁忙、网络错误）、哪些不该（81013、参数错误），自动重发最多 3 次；再按通知编号找到 msgid，撤回发错的通知：[第 31 章 失败重发和撤回发错的通知](ch31-retry-and-recall.md)。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

思路：

- 发送之前先查一次 `MAX(LogId)`，这次运行写的记录 LogId 都比它大。LogId 是自增的，只会变大，不受时钟影响；
- 发送循环结束后，用 `LogId > @LastLogId` 加上「失败或有 Invalid」的条件查一次；
- 四个 Invalid 列哪个不为空就输出哪个。

Program.cs 和本章程序相同的部分没有改，只多了「记下 LogId」和最后的⑦：

```csharp
// Ch30Demo\Program.cs（练习 1：发完以后，列出这次运行里没发出去、或有人没收到的通知）
using System.Data;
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

using var conn = new SqlConnection(connStr);
conn.Open();

// 记下运行前最大的 LogId：这次运行写的记录都比它大。不用时间比较，因为程序和数据库可能不在一台电脑上，时钟不一定对得上
long lastLogId = Convert.ToInt64(new SqlCommand("SELECT ISNULL(MAX(LogId), 0) FROM dbo.NoticeSendLog", conn).ExecuteScalar());

// ② 读出待发送的通知。先整个读进 DataTable：循环里还要在同一个连接上写记录
var notices = new DataTable();
new SqlDataAdapter("SELECT NoticeId, Title, Content, ToUser, ToParty FROM dbo.Notice WHERE Status = 0 ORDER BY NoticeId", conn)
    .Fill(notices);
Console.WriteLine($"待发送的通知 {notices.Rows.Count} 条");

int okCount = 0, failCount = 0;
foreach (DataRow n in notices.Rows)
{
    int noticeId = (int)n["NoticeId"];
    // 列是 NULL 时 DataTable 里是 DBNull.Value，as string 得到 null，再变成空字符串
    string toUser = n["ToUser"] as string ?? "";
    string toParty = n["ToParty"] as string ?? "";

    // ③ 拼请求体：接收人按条件加，空的字段不写进 JSON（所以用 JsonObject，不用匿名对象）
    var body = new JsonObject
    {
        ["msgtype"] = "text",
        ["agentid"] = agentId,
        ["text"] = new JsonObject { ["content"] = $"【{n["Title"]}】\n{n["Content"]}" },
    };
    if (toUser != "") body["touser"] = toUser;
    if (toParty != "") body["toparty"] = toParty;

    // ④ 发送。网络出错时没有返回，记成 -99（本程序自己约定的，企业微信没有这个错误码）
    int errcode;
    string errmsg;
    JsonNode? result = null;
    try
    {
        var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
        result = await resp.Content.ReadFromJsonAsync<JsonNode>();
        errcode = (int)result!["errcode"]!;
        errmsg = (string)result["errmsg"]!;
    }
    catch (HttpRequestException ex)
    {
        errcode = -99;
        errmsg = "网络错误：" + ex.Message;
    }

    // ⑤ 写发送记录、更新状态：放在一个事务里，要么都写上，要么都不写
    var cmd = new SqlCommand("""
        SET XACT_ABORT ON;
        BEGIN TRAN;
        INSERT INTO dbo.NoticeSendLog (NoticeId, ErrCode, ErrMsg, MsgId, InvalidUser, InvalidParty, InvalidTag, UnlicensedUser)
        VALUES (@NoticeId, @ErrCode, LEFT(@ErrMsg, 500), @MsgId, @InvalidUser, @InvalidParty, @InvalidTag, @UnlicensedUser);
        UPDATE dbo.Notice SET Status = @Status WHERE NoticeId = @NoticeId;
        COMMIT;
        """, conn);
    cmd.Parameters.AddWithValue("@NoticeId", noticeId);
    cmd.Parameters.AddWithValue("@ErrCode", errcode);
    cmd.Parameters.AddWithValue("@ErrMsg", errmsg);
    cmd.Parameters.AddWithValue("@MsgId", Db(result, "msgid"));
    cmd.Parameters.AddWithValue("@InvalidUser", Db(result, "invaliduser"));
    cmd.Parameters.AddWithValue("@InvalidParty", Db(result, "invalidparty"));
    cmd.Parameters.AddWithValue("@InvalidTag", Db(result, "invalidtag"));
    cmd.Parameters.AddWithValue("@UnlicensedUser", Db(result, "unlicenseduser"));
    cmd.Parameters.AddWithValue("@Status", errcode == 0 ? 1 : 2);   // 成功 1，失败 2
    cmd.ExecuteNonQuery();

    // ⑥ 输出结果（第 7 章讲过：errcode 是 0 也可能有人没收到）
    if (errcode == 0)
    {
        okCount++;
        Console.WriteLine($"  通知 {noticeId}【{n["Title"]}】成功，msgid：{result!["msgid"]}");
        foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
            if ($"{result[key]}" != "") Console.WriteLine($"      {key}：{result[key]}");
    }
    else
    {
        failCount++;
        Console.WriteLine($"  通知 {noticeId}【{n["Title"]}】失败 {errcode}：{errmsg}");
    }

    await Task.Delay(2000);   // 每条之间等 2 秒：同一个人每分钟最多收 30 条，超出的被丢弃（第 29 章讲过）
}
Console.WriteLine($"本次成功 {okCount} 条，失败 {failCount} 条");

// ⑦ 这次运行的问题清单：失败的，以及成功但返回里有无效接收人的
var report = new SqlCommand("""
    SELECT l.NoticeId, n.Title, l.ErrCode, l.InvalidUser, l.InvalidParty, l.InvalidTag, l.UnlicensedUser
    FROM dbo.NoticeSendLog AS l
    JOIN dbo.Notice AS n ON n.NoticeId = l.NoticeId
    WHERE l.LogId > @LastLogId
      AND (l.ErrCode <> 0 OR l.InvalidUser IS NOT NULL OR l.InvalidParty IS NOT NULL
           OR l.InvalidTag IS NOT NULL OR l.UnlicensedUser IS NOT NULL)
    ORDER BY l.LogId
    """, conn);
report.Parameters.AddWithValue("@LastLogId", lastLogId);
Console.WriteLine("需要处理的通知：");
using (var r = report.ExecuteReader())
{
    while (r.Read())
    {
        var parts = new List<string>();
        foreach (var col in new[] { "InvalidUser", "InvalidParty", "InvalidTag", "UnlicensedUser" })
            if (r[col] != DBNull.Value) parts.Add($"{col} {r[col]}");
        string problem = (int)r["ErrCode"] != 0
            ? $"没有发出，errcode {r["ErrCode"]}"
            : "有人没收到：" + string.Join("，", parts);
        Console.WriteLine($"  通知 {r["NoticeId"]}【{r["Title"]}】{problem}");
    }
}

// 返回里的字段：不存在或是空字符串时写 NULL（ADO.NET 参数不认 C# 的 null，要写 DBNull.Value）
static object Db(JsonNode? result, string key)
{
    string s = $"{result?[key]}";
    return s == "" ? DBNull.Value : s;
}
```

运行结果（模拟接口 + SQL Server 实测）：

```
待发送的通知 5 条
  通知 2【销售例会】成功，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  通知 3【十二月销售数据】成功，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
  通知 4【工位调整】失败 81013：user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013
  通知 5【客户回访】成功，msgid：MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9
      invaliduser：sunqi
  通知 6【没填接收人】失败 82001：All touser & toparty & totag invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=82001
本次成功 3 条，失败 2 条
需要处理的通知：
  通知 4【工位调整】没有发出，errcode 81013
  通知 5【客户回访】有人没收到：InvalidUser sunqi
  通知 6【没填接收人】没有发出，errcode 82001
```

`ISNULL(MAX(LogId), 0)`：表是空的时候 `MAX` 返回 NULL，换成 0。`ExecuteScalar` 返回的是 `object`，用 `Convert.ToInt64` 转，int 和 bigint 都能接住。

### 练习 2 参考答案

```sql
-- code\ch30\sql\answer2-last-result.sql（练习 2：每条通知最后一次发送的结果）
SELECT n.NoticeId, n.Title, n.Status, x.ErrCode, x.SendTime
FROM dbo.Notice AS n
OUTER APPLY (SELECT TOP 1 l.ErrCode, l.SendTime
             FROM dbo.NoticeSendLog AS l
             WHERE l.NoticeId = n.NoticeId
             ORDER BY l.LogId DESC) AS x     -- LogId 最大的那条就是最后一次
ORDER BY n.NoticeId;
```

运行本章程序以后执行（实测）：

```
NoticeId|Title|Status|ErrCode|SendTime
--------|-----|------|-------|--------
1|上周例会纪要|1|0|2026-12-10 00:10:58.5482470
2|销售例会|1|0|2026-12-17 00:11:08.6086930
3|十二月销售数据|1|0|2026-12-17 00:11:10.6139857
4|工位调整|2|81013|2026-12-17 00:11:12.6199776
5|客户回访|1|0|2026-12-17 00:11:14.6319072
6|没填接收人|2|82001|2026-12-17 00:11:16.6378285
```

`OUTER APPLY` 对左边的每一行执行一次右边的子查询，子查询里可以用 `TOP 1 … ORDER BY`，适合「每组取最后一条」。写成 `CROSS APPLY` 的话，没有发送记录的通知会被去掉；`OUTER APPLY` 和 `LEFT JOIN` 一样会保留它们，右边的列是 NULL。每两条之间相差 2 秒，就是程序里的 `Task.Delay(2000)`。第 31 章挑选要重发的通知，用的就是这个写法。
