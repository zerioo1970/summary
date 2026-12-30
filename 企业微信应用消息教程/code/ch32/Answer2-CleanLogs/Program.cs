// Ch32Demo\Program.cs（练习 2：每次运行时删掉 30 天以前的日志文件）
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）。企业 ID 不是机密，可以写在代码里
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
// Secret 和连接串不写在代码里，从环境变量读（32.2 节）
string secret = Environment.GetEnvironmentVariable("WECOM_SECRET") ?? "";
string connStr = Environment.GetEnvironmentVariable("WECOM_DB") ?? "";
int maxRetry = 3;                       // 最多重发 3 次（第 31 章）
int waitSeconds = 10;                   // 每一轮之间等几秒再重发

// 日志放在 exe 所在文件夹的 logs 里，每天一个文件。用 AppContext.BaseDirectory，不受「起始于」影响（32.4 节）
string logDir = Path.Combine(AppContext.BaseDirectory, "logs");
Directory.CreateDirectory(logDir);
string logFile = Path.Combine(logDir, $"send-{DateTime.Now:yyyyMMdd}.log");
void Log(string text)
{
    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}";
    Console.WriteLine(line);
    File.AppendAllText(logFile, line + Environment.NewLine);
}
// 没有 catch 住的异常（例如数据库连不上）也写进日志，否则定时运行时谁也看不到
AppDomain.CurrentDomain.UnhandledException += (_, e) => Log($"程序异常结束：{e.ExceptionObject}");

Log("开始运行");
// 删掉 30 天以前的日志：只删本程序自己写的 send-*.log，按最后修改时间判断
foreach (string f in Directory.GetFiles(logDir, "send-*.log"))
{
    if (File.GetLastWriteTime(f) < DateTime.Now.AddDays(-30))
    {
        File.Delete(f);
        Log($"删除旧日志 {Path.GetFileName(f)}");
    }
}

if (secret == "" || connStr == "") { Log("没有设置环境变量 WECOM_SECRET 或 WECOM_DB，不发送"); return 1; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/"), Timeout = TimeSpan.FromSeconds(10) };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Log($"取 access_token 失败：{tokenJson.ToJsonString(json)}"); return 1; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// ② 选出要发的通知：新的 + 可以重发的（第 31 章）
string selectSql = """
    SELECT n.NoticeId, n.Title, n.Content, n.ToUser, n.ToParty, s.SendCount
    FROM dbo.Notice AS n
    CROSS APPLY (SELECT COUNT(*) AS SendCount FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId) AS s
    OUTER APPLY (SELECT TOP 1 l.ErrCode FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId ORDER BY l.LogId DESC) AS last
    WHERE n.Status = 0
       OR (n.Status = 2
           AND s.SendCount <= @MaxRetry
           AND last.ErrCode IN (-1, -99, 40014, 42001, 45009))
    ORDER BY n.NoticeId
    """;

int okCount = 0, failCount = 0;
bool needNewToken = false;
for (int round = 1; round <= maxRetry + 1; round++)
{
    var notices = new DataTable();
    var adapter = new SqlDataAdapter(selectSql, conn);
    adapter.SelectCommand.Parameters.AddWithValue("@MaxRetry", maxRetry);
    adapter.Fill(notices);
    if (notices.Rows.Count == 0) break;
    if (round > 1)
    {
        Log($"等 {waitSeconds} 秒再重发");
        await Task.Delay(waitSeconds * 1000);
    }
    if (needNewToken)
    {
        tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
        if ((int)tokenJson!["errcode"]! != 0) { Log($"取 access_token 失败：{tokenJson.ToJsonString(json)}"); return 1; }
        token = (string)tokenJson["access_token"]!;
        needNewToken = false;
        Log("已重新取 access_token");
    }
    Log($"第 {round} 轮：要发送的通知 {notices.Rows.Count} 条");

    foreach (DataRow n in notices.Rows)
    {
        int noticeId = (int)n["NoticeId"];
        int times = (int)n["SendCount"] + 1;
        string toUser = n["ToUser"] as string ?? "";
        string toParty = n["ToParty"] as string ?? "";

        var body = new JsonObject
        {
            ["msgtype"] = "text",
            ["agentid"] = agentId,
            ["text"] = new JsonObject { ["content"] = $"【{n["Title"]}】\n{n["Content"]}" },
            ["enable_duplicate_check"] = 1,
            ["duplicate_check_interval"] = 14400,
        };
        if (toUser != "") body["touser"] = toUser;
        if (toParty != "") body["toparty"] = toParty;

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
            Log($"  通知 {noticeId}【{n["Title"]}】第 {times} 次发送：成功，msgid：{result!["msgid"]}");
            foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
                if ($"{result[key]}" != "") Log($"      {key}：{result[key]}");
        }
        else
        {
            failCount++;
            Log($"  通知 {noticeId}【{n["Title"]}】第 {times} 次发送：失败 {errcode}：{errmsg}");
        }

        if (errcode is 40014 or 42001) { needNewToken = true; break; }
        await Task.Delay(2000);
    }
}
Log($"运行结束，成功 {okCount} 次，失败 {failCount} 次");
return 0;   // 0：程序正常跑完（个别通知失败也算，失败的看日志和发送记录）

static object Db(JsonNode? result, string key)
{
    string s = $"{result?[key]}";
    return s == "" ? DBNull.Value : s;
}
