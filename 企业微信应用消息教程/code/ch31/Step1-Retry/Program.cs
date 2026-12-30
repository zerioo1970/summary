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
