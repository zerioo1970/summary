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
