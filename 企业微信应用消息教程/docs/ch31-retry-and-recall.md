# 第 31 章 失败重发和撤回发错的通知

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 30 章的发送程序把每条通知发一次，失败的停在 `Status = 2`，没人管。失败的原因各不相同：

- 企业微信那边系统繁忙、网络断了一下，过几分钟再发一次就好了；
- 孙七不在可见范围（81013）、接收人没填（82001），重发一百次结果也一样。

另一种情况是**发出去了，但发错了**：年会日期写错、发给了不该发的部门。这时要把消息撤回来。

这一章做两件事：

1. 改造第 30 章的发送程序：发完新通知以后，从发送记录里挑出「失败了、原因可以重发、还没重发满 3 次」的通知，等一会儿再发；
2. 写一个撤回程序：输入通知编号，找到当初发送时的 msgid，调 `message/recall`，把通知状态改成 3（已撤回）。

## 开始之前

- 前面几章你已经会了：
  - 第 26 章：`enable_duplicate_check = 1` 时，间隔时间内请求 JSON 完全相同的消息不会重复投递；
  - 第 28 章：`message/recall` 用发送时返回的 msgid 撤回消息，只能撤回 24 小时内的；
  - 第 30 章：`dbo.Notice`、`dbo.NoticeSendLog` 两张表，发送程序的写法，-99 是本程序约定的「没拿到返回」。
- 需要的环境：和第 30 章一样（SQL Server、库 `WeComDemo`、两张表）。
- 本章预计用时：1.5 小时。

本章的新概念有三个：**可以重发的错误**（哪些 errcode 值得再试）、**重发次数**（从发送记录里数，不另外记）、**撤回记录**（撤回的结果也写进发送记录）。

---

## 31.1 哪些失败该重发

![发送失败以后：等一会儿重发、换 token 再发、不要重发](images/ch31-01-哪些失败该重发.png)

判断标准只有一条：**问题出在请求本身，还是出在请求以外**。请求本身没错（服务器忙、网络断），原样再发一次就可能成功；请求本身有错（接收人、参数），原样再发一定还是错。

| errcode | 含义（全局错误码文档，内容已转述） | 该不该重发 | 怎样处理 | 实测 |
|---|---|---|---|---|
| -1 | 系统繁忙。文档建议稍候重试，重试次数不超过 3 次 | **重发** | 等一会儿原样再发 | ⚠ 未实测（真实服务器什么时候返回 -1 无法复现；本章用测试数据模拟） |
| -99 | 网络错误或超时，没拿到返回（本书自定，不是企业微信的错误码） | **重发** | 等一会儿原样再发。**必须开重复消息检查**，31.2 节讲为什么 | 模拟接口；⚠ 真实服务器未实测 |
| 45009 | 接口调用超过限制 | **重发** | 等久一点再发。按分钟拦截的要屏蔽 60 秒（[访问频率限制](https://developer.work.weixin.qq.com/document/path/90312)，内容已转述） | 模拟接口（第 29 章 29.3 节）；⚠ 真实服务器未实测 |
| 42001 | access_token 已过期 | **先换 token 再发** | 原样重发还是 42001。先调 gettoken 取新 token | 模拟接口；⚠ 真实服务器未实测 |
| 40014 | 不合法的 access_token | **先换 token 再发** | 同上 | ✅ 真实服务器（curl 假 token） |
| 81013 | UserID、部门 ID、标签 ID 全部非法或无权限 | 不重发 | 改接收人或可见范围（第 3、13 章） | 模拟接口；⚠ 真实服务器未实测 |
| 82001 | 指定的成员/部门/标签全部为空 | 不重发 | 补上接收人 | 模拟接口；⚠ 真实服务器未实测 |
| 40035、44004、45002 等 | 参数不合法、内容为空、内容超长 | 不重发 | 改数据 | 模拟接口（第 8、16、23 章）；⚠ 真实服务器未实测 |
| 40056、60020、48002 | agentid 不对、IP 不在可信IP里、没有接口权限 | 不重发 | 改配置或后台设置（第 2、4 章） | 40056、60020 模拟接口（第 2、4 章）；⚠ 真实服务器未实测；48002 ⚠ 未实测 |

45009 要多说一句。第 29 章 29.3 节引过 [访问频率限制](https://developer.work.weixin.qq.com/document/path/90312)：发消息不计入基础频率限制（每分钟 1 万次那一套）。所以 `message/send` 返回 45009 时，原因可能是每天发送人次上限等别的限制（⚠ 未实测，官方没写人次用完时返回什么）。原因不确定，本章仍按可以重发处理，但要隔一段时间再发，不要马上连着重发（按分钟拦截的要屏蔽 60 秒，见上表）。

40014 和 42001 为什么单独一类？errcode 说的是「地址里的 access_token 不对」，和这条通知的内容无关。本书的程序每次运行都重新取 token，一般遇不到；程序运行时间长（积压了几百条、重发要等好几轮），中途 token 过期就会遇到。原样重发等于用同一个过期的 token 再试一次，所以要**先取新 token，再发**。

**为什么限定最多重发 3 次？** 一是官方文档对 -1 的建议；二是重发不成功的通知，原因多半不在网络上，再发下去只会让发送记录越积越多。重发满 3 次还不成功的，交给人来查（练习 1）。

## 31.2 重发的实现

### 怎样选出要重发的通知

第 30 章的表结构不改。「发过几次」「最后一次是什么错误」都从 `dbo.NoticeSendLog` 里数出来：

| 要知道的 | 怎样查 |
|---|---|
| 这条通知发过几次 | `COUNT(*)`，这条通知的发送记录有几行 |
| 已经重发过几次 | 发过的次数 − 1（第一次不算重发） |
| 最后一次是什么错误 | `TOP 1 ErrCode ... ORDER BY LogId DESC` |

为什么不在 `dbo.Notice` 加一列 RetryCount？发送记录本来就一次一行，次数是现成的。再加一列，两边的数可能对不上（例如有人手工删了几行记录），以哪个为准又成了问题。一个事实只存一个地方。

要发的通知 = 没发过的（Status = 0）+ 满足下面三条的：

1. Status = 2（上次失败）；
2. 发过的次数 ≤ 3，也就是重发过的次数 < 3；
3. 最后一次的 ErrCode 是 -1、-99、40014、42001、45009 之一。

### 一次运行里分几轮

```mermaid
graph TB
    A["取 access_token"] --> B["选出要发的通知<br/>新的 + 可以重发的"]
    B --> C{"有吗"}
    C -- 没有 --> Z["结束"]
    C -- 有 --> D{"是第 1 轮吗"}
    D -- 不是 --> E["等 10 秒"]
    D -- 是 --> F["逐条发送<br/>写记录、改状态"]
    E --> F
    F --> G{"遇到 40014 或 42001"}
    G -- 是 --> H["这一轮停下<br/>下一轮前重新取 token"]
    G -- 否 --> B
    H --> B
```

第 1 轮发新通知和上次运行留下的可重发通知；每轮结束后重新查一次，这一轮又失败了、还能重发的，等 10 秒进入下一轮。因为第 2 个条件，同一条通知最多发 4 次（第一次 + 重发 3 次），程序不会无限循环。

每一轮都**重新从数据库查**，不在内存里记「哪些失败了」。这样程序中途崩溃、下次再运行，或者第 32 章每天定时运行，都按同一个规则接着处理。

### 超时以后重发，怎样不让人收到两条

![超时不等于没发出去：重发时靠重复消息检查挡住第二条](images/ch31-02-超时以后重发.png)

超时（等了 10 秒没拿到返回）有两种可能：请求没送到企业微信；请求送到了、消息已经投递，只是返回在路上丢了。程序分不清是哪一种。按「没发出去」重发，第二种情况下接收人就会收到两条一样的通知。

第 26 章讲过的重复消息检查正好解决这个问题：请求里写 `enable_duplicate_check = 1`，在 `duplicate_check_interval` 秒内，请求 JSON 完全相同的消息不会重复投递。要点有两个：

| 要点 | 原因 |
|---|---|
| **第一次发送就要带上**这两个字段 | 判断标准是「整个请求 JSON 相同」。第一次不带、重发时才带，两次的 JSON 不一样，挡不住 |
| 间隔设成最长的 14400 秒（4 小时） | 默认 1800 秒。第 32 章定时运行时，两次运行之间可能超过半小时 |

所以第 30 章的程序要换成本章的程序，以后所有通知都带这两个字段。它的代价是：4 小时内业务系统真的要给同一批人发一条一字不差的通知（例如两天的值班提醒内容完全一样），第二条会被挡掉。通知内容里带上日期就不会撞上。

### 第 1 步：发送并重发

项目 `Ch31Demo`，csproj 和第 30 章一样（两个 NuGet 包）。

```csharp
// Ch31Demo\Program.cs（第 1 步：发送待发送的通知，失败了该重发的自动重发，最多重发 3 次）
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
int maxRetry = 3;                       // 最多重发 3 次（全局错误码 -1 的说明：建议重试次数不超过 3 次）
int waitSeconds = 10;                   // 每一轮之间等几秒再重发

// 10 秒拿不到返回就算超时（HttpClient 默认等 100 秒）
var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/"), Timeout = TimeSpan.FromSeconds(10) };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// ② 选出这一轮要发的通知：没发过的（Status = 0），加上发送失败、原因可以重发、还没重发满 3 次的。
//    发了几次、最后一次是什么错误，都从发送记录里数，不在通知表里另记
string selectSql = """
    SELECT n.NoticeId, n.Title, n.Content, n.ToUser, n.ToParty, s.SendCount
    FROM dbo.Notice AS n
    CROSS APPLY (SELECT COUNT(*) AS SendCount FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId) AS s
    OUTER APPLY (SELECT TOP 1 l.ErrCode FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId ORDER BY l.LogId DESC) AS last
    WHERE n.Status = 0
       OR (n.Status = 2
           AND s.SendCount <= @MaxRetry                          -- 发过 1 次 = 重发过 0 次；发过 4 次就不再发
           AND last.ErrCode IN (-1, -99, 40014, 42001, 45009))   -- 可以重发的错误（31.1 节的表）
    ORDER BY n.NoticeId
    """;

int okCount = 0, failCount = 0;
bool needNewToken = false;              // 遇到 40014、42001 时设成 true
for (int round = 1; round <= maxRetry + 1; round++)
{
    var notices = new DataTable();
    var adapter = new SqlDataAdapter(selectSql, conn);
    adapter.SelectCommand.Parameters.AddWithValue("@MaxRetry", maxRetry);
    adapter.Fill(notices);
    if (notices.Rows.Count == 0) break;   // 没有要发的了
    if (round > 1)
    {
        Console.WriteLine($"等 {waitSeconds} 秒再重发");
        await Task.Delay(waitSeconds * 1000);
    }
    if (needNewToken)
    {
        tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
        if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
        token = (string)tokenJson["access_token"]!;
        needNewToken = false;
        Console.WriteLine("已重新取 access_token");
    }
    Console.WriteLine($"第 {round} 轮：要发送的通知 {notices.Rows.Count} 条");

    foreach (DataRow n in notices.Rows)
    {
        int noticeId = (int)n["NoticeId"];
        int times = (int)n["SendCount"] + 1;          // 这是第几次发
        string toUser = n["ToUser"] as string ?? "";
        string toParty = n["ToParty"] as string ?? "";

        // ③ 请求体和第 30 章一样，多了重复消息检查（第 26 章讲过）：
        //    超时的那一次可能已经投递了，重发时请求 JSON 一字不差，企业微信就不再投递第二次
        var body = new JsonObject
        {
            ["msgtype"] = "text",
            ["agentid"] = agentId,
            ["text"] = new JsonObject { ["content"] = $"【{n["Title"]}】\n{n["Content"]}" },
            ["enable_duplicate_check"] = 1,
            ["duplicate_check_interval"] = 14400,    // 最长 4 小时，盖住所有重发
        };
        if (toUser != "") body["touser"] = toUser;
        if (toParty != "") body["toparty"] = toParty;

        // ④ 发送。网络错误、超时都记成 -99（本程序约定的，第 30 章讲过）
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
        catch (TaskCanceledException)
        {
            errcode = -99;
            errmsg = $"超时：{http.Timeout.TotalSeconds} 秒内没有收到返回";
        }

        // ⑤ 写发送记录、更新状态（和第 30 章一样）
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
        cmd.Parameters.AddWithValue("@Status", errcode == 0 ? 1 : 2);
        cmd.ExecuteNonQuery();

        if (errcode == 0)
        {
            okCount++;
            Console.WriteLine($"  通知 {noticeId}【{n["Title"]}】第 {times} 次发送：成功，msgid：{result!["msgid"]}");
            foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
                if ($"{result[key]}" != "") Console.WriteLine($"      {key}：{result[key]}");
        }
        else
        {
            failCount++;
            Console.WriteLine($"  通知 {noticeId}【{n["Title"]}】第 {times} 次发送：失败 {errcode}：{errmsg}");
        }

        // ⑥ 40014、42001 是 token 的问题：后面的通知用同一个 token 也会失败，这一轮先停下，
        //    下一轮开始前重新取 token（原样重发还是同样的错）
        if (errcode is 40014 or 42001) { needNewToken = true; break; }

        await Task.Delay(2000);   // 每条之间等 2 秒（第 29 章讲过）
    }
}
Console.WriteLine($"本次成功 {okCount} 次，失败 {failCount} 次");

// 返回里的字段：不存在或是空字符串时写 NULL（第 30 章讲过）
static object Db(JsonNode? result, string key)
{
    string s = $"{result?[key]}";
    return s == "" ? DBNull.Value : s;
}
```

### 测试数据

本章的测试数据模拟「前几次运行以后」表里的样子。先执行第 30 章的 `01-create-tables.sql`（会清空两张表），再执行：

```sql
-- code\ch31\sql\02-retry-data.sql（第 31 章：测试数据，模拟「前几次运行以后」表里的样子）
-- 先执行第 30 章的 code\ch30\sql\01-create-tables.sql（会清空两张表），再执行本脚本
SET NOCOUNT ON;
DECLARE @t datetime2 = DATEADD(HOUR, -1, SYSDATETIME());   -- 一小时前那次运行

INSERT INTO dbo.Notice (Title, Content, ToUser, ToParty, Status, CreateTime) VALUES
(N'销售例会',     N'周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。', 'zhangsan|lisi', NULL, 2, @t),  -- 1 上次网络错误
(N'十二月销售数据', N'十二月销售数据已出，请登录 CRM 查看本部门排名。',    NULL,            '2',  2, @t),  -- 2 上次系统繁忙
(N'工位调整',     N'下周一起行政部搬到 5 楼，请提前整理个人物品。',       'sunqi',         NULL, 2, @t),  -- 3 81013
(N'没填接收人',   N'这条通知录入时忘了填接收人。',                       NULL,            NULL, 2, @t),  -- 4 82001
(N'客户回访',     N'本周请完成华东区重点客户回访。',                      NULL,            '3',  2, @t),  -- 5 已重发 3 次
(N'年会报名',     N'年会定于 1 月 18 日举行，请在本周五前报名。',          NULL,            '2',  0, SYSDATETIME());  -- 6 新通知

INSERT INTO dbo.NoticeSendLog (NoticeId, SendTime, ErrCode, ErrMsg) VALUES
(1, @t, -99,   N'网络错误：An error occurred while sending the request.'),
(2, @t, -1,    N'system busy'),
(3, @t, 81013, N'user & party & tag all invalid'),
(4, @t, 82001, N'All touser & toparty & totag invalid'),
(5, DATEADD(MINUTE, -40, @t), -1, N'system busy'),   -- 第 1 次
(5, DATEADD(MINUTE, -30, @t), -1, N'system busy'),   -- 重发第 1 次
(5, DATEADD(MINUTE, -20, @t), -1, N'system busy'),   -- 重发第 2 次
(5, DATEADD(MINUTE, -10, @t), -1, N'system busy');   -- 重发第 3 次，满了
```

| 通知 | 上次的结果 | 本次预期 |
|---|---|---|
| 1 销售例会 | -99 网络错误，发过 1 次 | 重发 |
| 2 十二月销售数据 | -1 系统繁忙，发过 1 次 | 重发 |
| 3 工位调整 | 81013 | 不重发 |
| 4 没填接收人 | 82001 | 不重发 |
| 5 客户回访 | -1，已经发过 4 次（重发满 3 次） | 不重发 |
| 6 年会报名 | 新通知 | 发送 |

### 运行结果 1：正常重发（模拟接口 + SQL Server 实测）

```
PS D:\wecom-msg\Ch31Demo> dotnet run
第 1 轮：要发送的通知 3 条
  通知 1【销售例会】第 2 次发送：成功，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  通知 2【十二月销售数据】第 2 次发送：成功，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
  通知 6【年会报名】第 1 次发送：成功，msgid：MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9
本次成功 3 次，失败 0 次
```

运行后查询：

```sql
SELECT n.NoticeId, n.Title, n.Status,
       (SELECT COUNT(*) FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId) AS SendCount
FROM dbo.Notice AS n;
SELECT LogId, NoticeId, ErrCode, LEFT(ErrMsg, 30) AS ErrMsg, LEFT(MsgId, 15) AS MsgId
FROM dbo.NoticeSendLog WHERE LogId > 8;      -- 测试数据里已有 8 条，只看这次写的
```

```
NoticeId|Title|Status|SendCount
--------|-----|------|---------
1|销售例会|1|2
2|十二月销售数据|1|2
3|工位调整|2|1
4|没填接收人|2|1
5|客户回访|2|4
6|年会报名|1|1
LogId|NoticeId|ErrCode|ErrMsg|MsgId
-----|--------|-------|------|-----
9|1|0|ok|MOCK_MSG_000001
10|2|0|ok|MOCK_MSG_000002
11|6|0|ok|MOCK_MSG_000003
```

通知 3、4、5 没有被选出来。第 1 轮全部成功，第 2 轮查不到要发的，程序结束。⚠ 真实企业的成功输出未实机验证。

### 运行结果 2：超时以后重发（模拟接口实测）

模拟接口的 `MOCK_SLOW_SEND=1` 让第 1 个 `message/send` 请求照常处理（消息已经投递），但 15 秒后才回复，程序等 10 秒就超时了：

```
第 1 轮：要发送的通知 3 条
  通知 1【销售例会】第 2 次发送：失败 -99：超时：10 秒内没有收到返回
  通知 2【十二月销售数据】第 2 次发送：成功，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
  通知 6【年会报名】第 1 次发送：成功，msgid：MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9
等 10 秒再重发
第 2 轮：要发送的通知 1 条
  通知 1【销售例会】第 3 次发送：成功，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
本次成功 3 次，失败 1 次
```

模拟接口的日志（删掉了通知 2、6 的投递行）：

```
[收到] zhangsan 张三  text  【销售例会】\n周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。
[收到] lisi 李四  text  【销售例会】\n周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。
[晚回复] 这个请求已经处理完，15 秒后才回复
……
[回复未送达] 程序已经断开连接（超时）
[不重复投递] 与 26 秒前的 MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9 内容相同（间隔 14400 秒内），这次不投递
```

```
LogId|NoticeId|ErrCode|ErrMsg|MsgId
-----|--------|-------|------|-----
9|1|-99|超时：10 秒内没有收到返回|NULL
10|2|0|ok|MOCK_MSG_000002
11|6|0|ok|MOCK_MSG_000003
12|1|0|ok|MOCK_MSG_000001
```

| 看哪里 | 说明 |
|---|---|
| 第 1 轮的通知 1 | 程序记了 -99，可张三、李四其实已经收到了（日志第 1、2 行） |
| 第 2 轮的通知 1 | 请求 JSON 和第 1 次一字不差，企业微信不再投递，张三、李四只收到 1 条 |
| 第 2 轮返回的 msgid | 和第 1 次的 `MOCK_MSG_000001` 相同。撤回时用它就能撤回张三、李四收到的那一条 |
| 通知 1 发了 3 次 | 测试数据里 1 次，这次 2 次。重发过 2 次，没超过 3 次 |

两点 ⚠：被挡掉的重复请求，真实服务器返回什么（是不是 errcode 0、msgid 是不是第一次的），官方文档没写，模拟接口按「成功 + 第一次的 msgid」处理，未实测；真实服务器超时那一次到底投没投递，程序无从知道，模拟接口按「已投递」处理，这是最需要防重复的情况。

### 运行结果 3：中途 token 过期（模拟接口实测）

模拟接口的 `MOCK_TOKEN_TTL=3` 让 access_token 3 秒后过期。发到第 3 条时已经过了 4 秒：

```
第 1 轮：要发送的通知 3 条
  通知 1【销售例会】第 2 次发送：成功，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  通知 2【十二月销售数据】第 2 次发送：成功，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
  通知 6【年会报名】第 1 次发送：失败 42001：access_token expired, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=42001
等 10 秒再重发
已重新取 access_token
第 2 轮：要发送的通知 1 条
  通知 6【年会报名】第 2 次发送：成功，msgid：MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9
本次成功 3 次，失败 1 次
```

模拟接口收到了 2 次 gettoken。通知 6 第一次失败 42001 以后，这一轮就停了（后面要是还有通知，用同一个 token 也会失败，白白用掉一次重发机会），下一轮开始前换了新 token。真实服务器的 token 有效期是 7200 秒（第 5 章），一次运行一般遇不到。

### 拆解

| 代码 | 作用 |
|---|---|
| `Timeout = TimeSpan.FromSeconds(10)` | HttpClient 默认等 100 秒。企业微信正常时一两秒内就返回，等 10 秒还没回来，按超时处理 |
| `CROSS APPLY (SELECT COUNT(*) ...) AS s` | 对每条通知数一次发送记录。`COUNT(*)` 没有 GROUP BY 时一定返回一行（没有记录就是 0），所以用 CROSS APPLY |
| `OUTER APPLY (SELECT TOP 1 l.ErrCode ... ORDER BY l.LogId DESC) AS last` | 每条通知最后一次的 ErrCode。新通知没有记录，`OUTER APPLY` 保留它，`last.ErrCode` 是 NULL（第 30 章练习 2） |
| `s.SendCount <= @MaxRetry` | 发过 1 次就是重发过 0 次；发过 4 次（重发过 3 次）就不再选出来 |
| `IN (-1, -99, 40014, 42001, 45009)` | 31.1 节表里「重发」和「先换 token」两类。只写在 SQL 里一处 |
| `for (int round = 1; round <= maxRetry + 1; round++)` | 最多 4 轮。实际上第 2 个条件已经保证同一条通知最多发 4 次，这里是双保险 |
| `if (notices.Rows.Count == 0) break;` | 没有要发的就结束，不等那 10 秒 |
| `["enable_duplicate_check"] = 1` 和 `["duplicate_check_interval"] = 14400` | 31.2 节：超时重发时不让人收到两条 |
| `catch (TaskCanceledException)` | HttpClient 超时抛的是这个异常，不是 HttpRequestException。两个都要接 |
| `needNewToken = true; break;` | 40014、42001：停下这一轮，下一轮开始前重新取 token |
| `int times = (int)n["SendCount"] + 1;` | 输出「第几次发送」，对照发送记录方便 |

**等 10 秒够不够？** 演示用的。系统繁忙、网络抖动一般几十秒到几分钟恢复。第 32 章每天定时运行，你可以把 `waitSeconds` 改成 60，4 轮最多多等 3 分钟；也可以设成 0、只跑 1 轮，失败的留给下一次运行，这时两次运行之间的间隔就是「等一会儿」。

## 31.3 撤回发错的通知

### 接口原始格式

第 28 章讲过：`message/recall` 用发送时返回的 msgid 撤回消息。（[撤回应用消息](https://developer.work.weixin.qq.com/document/path/94867)，内容已转述）

| 项 | 内容 |
|---|---|
| 地址 | `https://qyapi.weixin.qq.com/cgi-bin/message/recall?access_token=ACCESS_TOKEN` |
| 方法 | POST，请求体 JSON |
| 参数 | `msgid`（必须）：发送应用消息接口返回的消息 ID |
| 限制 | 只能撤回 24 小时内发送的消息；只能撤回企业微信里的，微信插件端收到的不能撤回 |

请求示例和返回示例：

```json
{ "msgid": "vcT8gGc-7dFb4bxT35ONjBDz901sLlXPZw1DAMC_Gc26qRpK-AK5sTJkkb0128t" }
```

```json
{ "errcode": 0, "errmsg": "ok" }
```

### 设计

![撤回发错的通知：从通知编号找到 msgid](images/ch31-03-撤回发错的通知.png)

| 设计 | 为什么 |
|---|---|
| 输入通知编号，不输入 msgid | 业务人员知道「哪条通知发错了」，不知道 msgid。msgid 由程序从发送记录里找 |
| 只撤回 Status = 1 的 | 0、2 没发出去，不用撤；3 已经撤过，再撤没有意义（同一条撤两次，模拟接口返回 40035，⚠ 真实服务器未实测） |
| 用 `ErrCode = 0` 的最后一条记录的 MsgId | 一条通知可能有好几条记录，只有成功的那条有 msgid。超时重发时（31.2 节运行结果 2），成功那条的 msgid 就是第一次投递的那条 |
| 撤回结果也写进 `dbo.NoticeSendLog`，ErrMsg 以「撤回：」开头 | 不改表结构，一条通知从发送到撤回的全部经过都在一张表里。查发送记录时看到「撤回：ok」就知道是撤回 |
| 成功才把 Status 改成 3 | 42052（超过 24 小时）时撤回没成功，消息还在接收人那里，状态保持 1 |

撤回记录也算在 `COUNT(*)` 里，会不会影响重发？不会：重发只选 Status = 2 的通知，撤回只发生在 Status = 1 的通知上，两者碰不到一起。

### 第 2 步：撤回程序

撤回和发送是两个程序：在 `D:\wecom-msg` 下另建一个文件夹 `Ch31Recall`，放一份和第 1 步一样的 `Ch31Demo.csproj`，再放下面的 Program.cs：

```csharp
// Ch31Demo\Program.cs（第 2 步：撤回发错的通知。按通知编号找到 msgid → message/recall → Status 改成 3）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// 要撤回哪条通知，从命令行传进来：dotnet run -- 6
if (args.Length == 0 || !int.TryParse(args[0], out int noticeId)) { Console.WriteLine("用法：dotnet run -- 通知编号"); return; }

using var conn = new SqlConnection(connStr);
conn.Open();

// ① 找到这条通知的状态，和最后一次发送成功时的 msgid
var find = new SqlCommand("""
    SELECT n.Title, n.Status,
           (SELECT TOP 1 l.MsgId FROM dbo.NoticeSendLog AS l
            WHERE l.NoticeId = n.NoticeId AND l.ErrCode = 0 AND l.MsgId IS NOT NULL
            ORDER BY l.LogId DESC) AS MsgId
    FROM dbo.Notice AS n
    WHERE n.NoticeId = @NoticeId
    """, conn);
find.Parameters.AddWithValue("@NoticeId", noticeId);
string title, msgId;
int status;
using (var r = find.ExecuteReader())
{
    if (!r.Read()) { Console.WriteLine($"通知 {noticeId} 不存在"); return; }
    title = (string)r["Title"];
    status = Convert.ToInt32(r["Status"]);      // tinyint 读出来是 byte
    msgId = r["MsgId"] as string ?? "";
}
// 只有「已发送」的才能撤回：没发出去的不用撤，已经撤回的不要再撤
if (status != 1 || msgId == "") { Console.WriteLine($"通知 {noticeId}【{title}】的状态是 {status}，只有已发送（1）的通知才能撤回"); return; }
Console.WriteLine($"通知 {noticeId}【{title}】msgid：{msgId}");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 撤回（第 28 章讲过）：请求体只有 msgid 一个字段
var resp = await http.PostAsJsonAsync($"message/recall?access_token={token}", new { msgid = msgId }, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
int errcode = (int)result!["errcode"]!;
string errmsg = (string)result["errmsg"]!;

// ④ 撤回的结果也写进发送记录（ErrMsg 以「撤回：」开头），成功时 Status 改成 3
var cmd = new SqlCommand("""
    SET XACT_ABORT ON;
    BEGIN TRAN;
    INSERT INTO dbo.NoticeSendLog (NoticeId, ErrCode, ErrMsg, MsgId)
    VALUES (@NoticeId, @ErrCode, LEFT(N'撤回：' + @ErrMsg, 500), @MsgId);
    UPDATE dbo.Notice SET Status = 3 WHERE NoticeId = @NoticeId AND @ErrCode = 0;
    COMMIT;
    """, conn);
cmd.Parameters.AddWithValue("@NoticeId", noticeId);
cmd.Parameters.AddWithValue("@ErrCode", errcode);
cmd.Parameters.AddWithValue("@ErrMsg", errmsg);
cmd.Parameters.AddWithValue("@MsgId", msgId);
cmd.ExecuteNonQuery();

Console.WriteLine(errcode == 0 ? "已撤回，状态改成 3" : $"撤回失败 {errcode}：{errmsg}");
```

### 运行结果（模拟接口 + SQL Server 实测）

年会报名的通知（通知 6）发出去以后发现日期写错了。先用第 1 步发送，再用第 2 步撤回两次（三次运行的实测输出）：

```
PS D:\wecom-msg\Ch31Demo> dotnet run
第 1 轮：要发送的通知 3 条
  通知 1【销售例会】第 2 次发送：成功，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  通知 2【十二月销售数据】第 2 次发送：成功，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
  通知 6【年会报名】第 1 次发送：成功，msgid：MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9
本次成功 3 次，失败 0 次

PS D:\wecom-msg\Ch31Recall> dotnet run -- 6
通知 6【年会报名】msgid：MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9
已撤回，状态改成 3

PS D:\wecom-msg\Ch31Recall> dotnet run -- 6
通知 6【年会报名】的状态是 3，只有已发送（1）的通知才能撤回
```

`dotnet run -- 6` 里，`--` 后面的内容传给程序，程序里的 `args[0]` 就是 `"6"`。在 VS 2026 里调试时，参数在「项目属性 → 调试 → 常规 → 打开调试启动配置文件 UI → 命令行参数」里填（⚠ VS 界面未实机验证）。

模拟接口的日志：

```
POST /cgi-bin/message/recall?access_token=MOCK_ACCESS_TOKEN_0002_0123456789abcdef {"msgid":"MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9"}
[撤回] MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9  从这些人的会话里撤回：zhangsan 张三、lisi 李四、wangwu 王五、zhaoliu 赵六
```

```
NoticeId|Title|Status
--------|-----|------
1|销售例会|1
2|十二月销售数据|1
3|工位调整|2
4|没填接收人|2
5|客户回访|2
6|年会报名|3
LogId|NoticeId|ErrCode|ErrMsg|MsgId
-----|--------|-------|------|-----
9|1|0|ok|MOCK_MSG_000001
10|2|0|ok|MOCK_MSG_000002
11|6|0|ok|MOCK_MSG_000003
12|6|0|撤回：ok|MOCK_MSG_000003
```

第二次撤回时程序查到状态已经是 3，没有调接口，发送记录里也没有多出一行。

**这三次运行为什么是在同一个模拟接口进程里做的？** 模拟接口每次启动都是一份全新的数据，不记得上一次运行发过哪些消息。如果先运行发送程序、关掉模拟接口、再运行撤回程序，撤回时模拟接口里没有这个 msgid，只会返回「msgid 不存在」。所以实测时让发送和撤回连同一个模拟接口进程，和真实服务器的情况一致：真实服务器记得 24 小时内发过的每一条消息，你在自己电脑上隔几个小时再运行撤回程序也可以。撤回以后，接收人的会话里看到什么，⚠ 未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `int.TryParse(args[0], out int noticeId)` | 命令行参数都是字符串。不是数字就提示用法，不往下执行 |
| 先查数据库，再取 token | 状态不对就不用调任何接口 |
| `Convert.ToInt32(r["Status"])` | Status 是 tinyint，读出来是 `byte`，直接 `(int)` 强转会抛 InvalidCastException |
| `l.ErrCode = 0 AND l.MsgId IS NOT NULL ORDER BY l.LogId DESC` | 最后一次成功发送的 msgid |
| `new { msgid = msgId }` | 请求体只有一个字段，用匿名对象 |
| `LEFT(N'撤回：' + @ErrMsg, 500)` | 撤回记录的 ErrMsg 加前缀，和发送记录区分开 |
| `UPDATE ... WHERE NoticeId = @NoticeId AND @ErrCode = 0` | errcode 不是 0 时，这句 UPDATE 一行都不改，不用在 C# 里写 if |

## 31.4 改坏一处试试

### 改坏 1：重发时不开重复消息检查

删掉请求体里的 `enable_duplicate_check` 和 `duplicate_check_interval` 两行，和运行结果 2 一样让第 1 个请求晚回复（模拟接口实测）：

```
第 1 轮：要发送的通知 3 条
  通知 1【销售例会】第 2 次发送：失败 -99：超时：10 秒内没有收到返回
  ……
等 10 秒再重发
第 2 轮：要发送的通知 1 条
  通知 1【销售例会】第 3 次发送：成功，msgid：MOCK_MSG_000004_vcT8gGc7dFb4bxT35ONjBDz9
本次成功 3 次，失败 1 次
```

```
[收到] zhangsan 张三  text  【销售例会】\n周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。
[收到] lisi 李四  text  【销售例会】\n周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。
[晚回复] 这个请求已经处理完，15 秒后才回复
[回复未送达] 程序已经断开连接（超时）
[收到] zhangsan 张三  text  【销售例会】\n周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。
[收到] lisi 李四  text  【销售例会】\n周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。
```

张三、李四各收到两条一样的通知。程序的输出和运行结果 2 几乎一样，只有 msgid 不同（`000004`，是新投递的一条），**光看程序输出发现不了**。更麻烦的是：要撤回这条通知时，程序只知道 `000004`，第一次投递的那条（msgid 程序从没拿到过）撤不回来。

### 改坏 2：把 81013 也当成可以重发的

在重发条件里加上 81013：

```sql
           AND last.ErrCode IN (-1, -99, 40014, 42001, 45009, 81013))
```

运行（模拟接口实测）：

```
第 1 轮：要发送的通知 4 条
  通知 1【销售例会】第 2 次发送：成功，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  通知 2【十二月销售数据】第 2 次发送：成功，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
  通知 3【工位调整】第 2 次发送：失败 81013：user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013
  通知 6【年会报名】第 1 次发送：成功，msgid：MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9
等 10 秒再重发
第 2 轮：要发送的通知 1 条
  通知 3【工位调整】第 3 次发送：失败 81013：……
等 10 秒再重发
第 3 轮：要发送的通知 1 条
  通知 3【工位调整】第 4 次发送：失败 81013：……
本次成功 3 次，失败 3 次
```

```
NoticeId|Title|Status|SendCount
--------|-----|------|---------
3|工位调整|2|4
```

孙七不在可见范围，重发 3 次都是 81013，程序多等了 20 秒，发送记录多了 3 行，结果没有任何变化。正确的做法是让人去改可见范围或接收人，改好后把状态改回 0（第 30 章 30.6 节）。

### 改坏 3：撤回超过 24 小时的通知

模拟接口的 `MOCK_RECALL_EXPIRED=1` 让所有撤回都按「超过 24 小时」处理（模拟接口实测）：

```
PS D:\wecom-msg\Ch31Recall> dotnet run -- 6
通知 6【年会报名】msgid：MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9
撤回失败 42052：msgid expired, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=42052
```

```
NoticeId|Title|Status
--------|-----|------
6|年会报名|1
LogId|NoticeId|ErrCode|ErrMsg|MsgId
-----|--------|-------|------|-----
11|6|0|ok|MOCK_MSG_000003
12|6|42052|撤回：msgid expired, hint: [mock]|MOCK_MSG_000003
```

状态还是 1，撤回失败也记下了。消息撤不回来时只能补发一条更正通知：往 `dbo.Notice` 插一条新通知，标题写「更正：年会报名」。42052 是全局错误码里的「msgid 已过期，仅可撤回 24 小时内的消息」，真实服务器的返回 ⚠ 未实测。

另外两种情况也实测过：撤回 Status = 2 的通知 3，程序输出「通知 3【工位调整】的状态是 2，只有已发送（1）的通知才能撤回」，不调接口；撤回已撤回的通知，见 31.3 节运行结果的最后一次。

### 真实服务器（✅ 真实服务器）

两个程序连真实服务器时，示例企业 ID 是假的，在取 token 时得到 40013。用 curl 带假 access_token 调撤回接口，得到 40014（实测）：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}' "https://qyapi.weixin.qq.com/cgi-bin/message/recall?access_token=FAKE"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797466206494180283838101], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

发送程序遇到 40014 时会停下这一轮，下一轮前重新取 token。用假 token 时重新取也一样是假企业 ID，gettoken 返回 40013，程序输出错误后结束。

## 31.5 出错了怎么办

| 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 同一条通知一直重发，每次都失败 | 错误码被当成了可以重发的（改坏 2） | 按 31.1 节的表核对重发条件 | 模拟接口；⚠ 真实服务器未实测 |
| 重发满 3 次还是 -1 / -99 | 企业微信长时间不可用，或者服务器的网络有问题 | 查网络；恢复后把状态改回 0 | 模拟接口（测试数据）；⚠ 真实服务器未实测 |
| 接收人收到两条一样的通知 | 超时后重发，但没开重复消息检查（改坏 1） | 第一次发送就带上 `enable_duplicate_check` | 模拟接口；⚠ 真实服务器未实测 |
| 4 小时内两条不同业务的通知，第二条没人收到 | 两条通知标题、内容、接收人一字不差，被重复检查挡掉了 | 内容里带上日期或编号 | 模拟接口（第 26 章）；⚠ 真实服务器未实测 |
| 42001 / 40014 | access_token 过期或不对 | 程序下一轮前自动重新取 | 模拟接口（42001，⚠ 真实服务器未实测）、✅ 真实服务器（40014） |
| 撤回返回 42052 | 超过 24 小时 | 补发更正通知 | 模拟接口；⚠ 真实服务器未实测 |
| 撤回返回 40035 或其他错误 | msgid 写错，或同一条撤了两次（第 28 章） | 本章程序只撤 Status = 1 的，不会撤两次；msgid 从发送记录取，不手工输入 | 模拟接口（第 28 章）；⚠ 真实服务器未实测 |
| 撤回成功，有的人手机上还看得到 | 他是在微信插件端收的，微信里的消息撤不回 | 补发更正通知 | ⚠ 未实测 |
| 「只有已发送（1）的通知才能撤回」 | 通知没发出去，或已经撤回 | 查 `dbo.Notice` 的状态 | 模拟接口；⚠ 真实服务器未实测 |

---

## 🧱 类比

还是公司前台的收发室（第 30 章）：

| 收发室 | 本章 |
|---|---|
| 快递员说「今天爆仓，明天再来收」 | -1 系统繁忙：等一会儿再寄 |
| 打电话没人接，不知道件到了没有 | 超时：不知道投递了没有 |
| 寄件前在包裹上贴同一个单号，快递公司见到重复单号就不再派送 | 重复消息检查：同样的请求 JSON 不再投递 |
| 地址写的人不在这栋楼（退件） | 81013：再寄多少次都退回，要改地址 |
| 同一件最多寄 3 次，还不行就交给寄件部门 | 最多重发 3 次，剩下的人工处理（练习 1） |
| 寄错了，凭快递单号拦截，24 小时内才拦得住 | 凭 msgid 撤回，24 小时内有效 |
| 登记本上记一笔「已拦截」 | 发送记录写一行「撤回：ok」，Status 改成 3 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 超时重发后接收人收到两条 | 超时时消息可能已经投递，重发又投一次 | 第一次发送就开重复消息检查，重发时请求 JSON 不能变（改坏 1） |
| 重发时把内容改成「【重发】销售例会」，接收人收到两条 | 请求 JSON 变了，重复检查认为是新消息 | 重发时原样发，不加任何字样 |
| 81013 也自动重发 | 把「失败」都当成「可以重发」 | 只重发 31.1 节表里的几种（改坏 2） |
| HttpClient 超时没被接住，程序崩溃 | 超时抛的是 `TaskCanceledException`，只 catch 了 `HttpRequestException` | 两个都 catch |
| 撤回时报 InvalidCastException | tinyint 读出来是 `byte`，`(int)r["Status"]` 强转失败 | `Convert.ToInt32` |
| token 过期后，后面的通知一条接一条失败，用掉了重发次数 | 遇到 42001 还继续用同一个 token 发 | 停下这一轮，下一轮前换 token |
| 想撤回却找不到 msgid | 发送记录里没存 msgid，或者存的是失败那次 | 第 30 章起成功时都存 MsgId；撤回时只找 ErrCode = 0 的 |

## 🎯 动手练习

### 练习 1：人工处理清单

写一条 SQL，列出**程序不会再自动重发**、需要人来处理的通知：Status = 2，并且最后一次的错误不能靠重发解决，或者重发次数已经用完。每行显示通知编号、标题、发过几次、最后的 ErrCode、ErrMsg 的前 40 个字，以及原因（「错误不能靠重发解决」或「重发次数用完」）。

**验收标准**：用本章的测试数据（还没运行第 1 步时）执行，列出通知 3、4、5 三行，通知 3、4 的原因是「错误不能靠重发解决」，通知 5 是「重发次数用完」；通知 1、2 不在里面（它们会被自动重发）。

卡住了看文末参考答案。

## 📌 一句话总结

只重发服务器忙、网络错、token 过期的失败，最多 3 次并开防重复；撤回按通知找 msgid。

## 下一章

发送、重发、撤回的程序都齐了，但还要有人手工运行。第 32 章把发送程序发布成 exe，Secret 和连接串挪出代码，用 Windows 任务计划程序每天 8:05 自动运行，并把输出写进日志文件：[第 32 章 用任务计划程序定时发送](ch32-scheduled-task.md)。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

思路：第 1 步的重发条件是「Status = 2 并且 次数没用完 并且 错误可以重发」，人工处理清单是「Status = 2 并且（次数用完 或 错误不能重发）」，正好相反。原因列用 CASE 区分。

```sql
-- code\ch31\sql\answer1-manual-list.sql（练习 1：程序不会再自动重发、要人来处理的通知）
SELECT n.NoticeId, n.Title, s.SendCount, last.ErrCode, last.ErrMsg,
       CASE WHEN last.ErrCode NOT IN (-1, -99, 40014, 42001, 45009) THEN N'错误不能靠重发解决'
            ELSE N'重发次数用完' END AS Reason
FROM dbo.Notice AS n
CROSS APPLY (SELECT COUNT(*) AS SendCount FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId) AS s
CROSS APPLY (SELECT TOP 1 l.ErrCode, LEFT(l.ErrMsg, 40) AS ErrMsg FROM dbo.NoticeSendLog AS l
             WHERE l.NoticeId = n.NoticeId ORDER BY l.LogId DESC) AS last
WHERE n.Status = 2
  AND (last.ErrCode NOT IN (-1, -99, 40014, 42001, 45009) OR s.SendCount > 3)   -- 和第 1 步的条件正好相反
ORDER BY n.NoticeId;
```

用本章测试数据执行（SQL Server 2022 实测）：

```
NoticeId|Title|SendCount|ErrCode|ErrMsg|Reason
--------|-----|---------|-------|------|------
3|工位调整|1|81013|user & party & tag all invalid|错误不能靠重发解决
4|没填接收人|1|82001|All touser & toparty & totag invalid|错误不能靠重发解决
5|客户回访|4|-1|system busy|重发次数用完
```

两处 `CROSS APPLY` 都可以用：Status = 2 的通知一定至少有一条发送记录。错误码列表在第 1 步的程序里和这里各写了一次，以后要改，两处一起改；也可以在库里建一张「可重发错误码」表，两边都 JOIN 它，本书为了简单没有这样做。重发次数用完的通知处理好以后，把状态改回 0，第 1 步会把它当新通知再发一次。但它的发送记录已经有 4 条，这一次如果又失败，就不会再自动重发；想让它重新有 3 次机会，就把它复制成一条新通知。
