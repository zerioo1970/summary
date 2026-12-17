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
