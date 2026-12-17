// Ch18Demo\Program.cs（第 2 步：一次发三条图文，第一条大图、后面小图）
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

// ① 三条通知。真实程序里从通知表查出来（第 30 章）
string site = "https://www.example.com/notice/";
var notices = new[]
{
    (Title: "2026 年度销售大会日程公布", Page: "2026-sales-meeting", Pic: "banner-1068x455.png"),
    (Title: "华东区 12 月业绩排名", Page: "2026-12-ranking", Pic: "thumb-ranking.png"),
    (Title: "春节值班安排征集意见", Page: "2027-spring-duty", Pic: "thumb-duty.png"),
};

// ② 用 Select 把每条通知变成一个匿名对象，ToArray 后序列化成 JSON 数组
var articles = notices.Select(n => new
{
    title = n.Title,
    url = site + n.Page,
    picurl = "https://www.example.com/img/" + n.Pic,
}).ToArray();
Console.WriteLine($"共 {articles.Length} 条图文（上限 8 条）");

// ③ 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "news",
    agentid = agentId,
    news = new { articles },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
