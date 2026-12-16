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
