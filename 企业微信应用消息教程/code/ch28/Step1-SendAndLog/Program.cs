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
