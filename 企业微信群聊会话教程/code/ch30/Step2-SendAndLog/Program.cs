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
