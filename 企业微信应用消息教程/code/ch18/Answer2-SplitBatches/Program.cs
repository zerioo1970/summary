// Ch18Demo\Program.cs（练习 2：超过 8 条时按 8 条一批分几次发）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 造 11 条本周新闻
var articles = Enumerable.Range(1, 11).Select(i => new
{
    title = $"本周新闻 {i}",
    url = $"https://www.example.com/news/{i}",
}).ToArray();

// ② 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ③ Chunk(8) 把数组切成每段最多 8 个，每段发一次
int batch = 0;
foreach (var part in articles.Chunk(8))
{
    batch++;
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = "zhangsan",
        msgtype = "news",
        agentid = agentId,
        news = new { articles = part },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {batch} 批失败：{result.ToJsonString(json)}"); continue; }
    Console.WriteLine($"第 {batch} 批 {part.Length} 条已发送，msgid：{result["msgid"]}");
}
