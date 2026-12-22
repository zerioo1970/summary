// Ch20Demo\Program.cs（练习 1：从数据库读群的负责人，发消息时 @ 他）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string chatId = "proj2026";

// ① 从第 9 章的 dbo.WeComAppChat 表读出这个群的群主账号，当作负责人
string? ownerId;
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    var cmd = new SqlCommand("SELECT OwnerId FROM dbo.WeComAppChat WHERE ChatId = @ChatId AND IsActive = 1", conn);
    cmd.Parameters.AddWithValue("@ChatId", chatId);
    ownerId = cmd.ExecuteScalar() as string;      // 查不到时是 null
}
if (ownerId == null) { Console.WriteLine($"表里没有启用中的群 {chatId}"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 读出来的账号放进 mentioned_list
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,
    msgtype = "text",
    text = new
    {
        content = "本周项目周报还没有提交，请负责人今天处理。",
        mentioned_list = new[] { ownerId },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"消息已发出，提醒了 {ownerId}");
