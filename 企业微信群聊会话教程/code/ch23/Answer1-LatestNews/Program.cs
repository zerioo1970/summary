// Ch23Demo\Program.cs（练习 1：从数据库读最近 3 条新闻发出）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// ① 读最近 3 条新闻，每一行变成一个 JsonObject，放进 JsonArray。
//    行数是运行时才知道的，所以不用匿名对象数组，用 JsonArray 一条条加
var articles = new JsonArray();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    var cmd = new SqlCommand("SELECT TOP 3 Title, Summary, Url, PicUrl FROM dbo.CompanyNews ORDER BY PublishTime DESC", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        articles.Add(new JsonObject
        {
            ["title"] = reader.GetString(0),
            ["description"] = reader.GetString(1),
            ["url"] = reader.GetString(2),
            ["picurl"] = reader.GetString(3),
        });
    }
}
if (articles.Count == 0) { Console.WriteLine("表里没有新闻，不发送"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ JsonArray 可以直接放进匿名对象，序列化后就是 JSON 数组
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "news",
    news = new { articles },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"图文消息已发出，共 {articles.Count} 条");
