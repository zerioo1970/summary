// Ch23Demo\Program.cs（练习 2：有的图文没有图片）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 第 2 条没有图片，PicUrl 是 null
var news = new[]
{
    (Title: "超声项目一期顺利验收", Url: "https://work.weixin.qq.com/", PicUrl: (string?)"https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png"),
    (Title: "2027 年春节放假安排", Url: "https://work.weixin.qq.com/", PicUrl: (string?)null),
};

// ③ 有图片才加 picurl 字段：按条件加字段时用 JsonObject（匿名对象的字段是固定的）
var articles = new JsonArray();
foreach (var n in news)
{
    var a = new JsonObject { ["title"] = n.Title, ["url"] = n.Url };
    if (!string.IsNullOrEmpty(n.PicUrl)) a["picurl"] = n.PicUrl;
    articles.Add(a);
    Console.WriteLine($"{n.Title}：{(a.ContainsKey("picurl") ? "有 picurl" : "没有 picurl 字段")}");
}

var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "news",
    news = new { articles },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"图文消息已发出，共 {articles.Count} 条");
