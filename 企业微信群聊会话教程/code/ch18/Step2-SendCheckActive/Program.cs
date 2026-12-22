// Ch18Demo\Program.cs（第 2 步：发消息前先查 IsActive，停用的群不发）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string[] targets = { "notice01", "proj2026", "proj2099" };   // 要发通知的群（实际从业务数据来）
string content = "明天上午 10 点在三楼会议室开月度例会。";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();
foreach (var chatId in targets)
{
    // ② 发之前查自己的表。企业微信不知道你「停用」了这个群，往里发照样成功，只能自己拦
    using var cmd = new SqlCommand("SELECT IsActive FROM dbo.WeComAppChat WHERE ChatId = @ChatId", conn);
    cmd.Parameters.AddWithValue("@ChatId", chatId);
    object? isActive = cmd.ExecuteScalar();
    if (isActive == null) { Console.WriteLine($"{chatId}：表里没有，不发"); continue; }
    if (!(bool)isActive) { Console.WriteLine($"{chatId}：已停用，不发"); continue; }

    // ③ 在用的群才发（第 19 章细讲 appchat/send）
    var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = chatId,
        msgtype = "text",
        text = new { content },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    Console.WriteLine((int)result!["errcode"]! == 0 ? $"{chatId}：已发送" : $"{chatId}：发送失败 {result["errcode"]}");
}
