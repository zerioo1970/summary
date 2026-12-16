// Ch23Demo\Program.cs（第 2 步：一次发 3 条图文）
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

// ② 先把 3 条图文放进一个数组。每个匿名对象的字段名和类型都一样，C# 才能把它们放进同一个数组。
//    示例图片用官方文档里的那张，换成你们自己网站上的图片地址
string pic = "https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png";
var articles = new[]
{
    new { title = "超声项目一期顺利验收", description = "客户对设备性能和培训服务给予了高度评价。", url = "https://work.weixin.qq.com/", picurl = pic },
    new { title = "华东区 12 月销售额创新高", description = "同比增长 35%，感谢各位同事。", url = "https://work.weixin.qq.com/", picurl = pic },
    new { title = "2027 年春节放假安排", description = "1 月 28 日至 2 月 4 日放假，共 8 天。", url = "https://work.weixin.qq.com/", picurl = pic },
};

// ③ 官方限制 1 到 8 条，发之前自己检查
if (articles.Length < 1 || articles.Length > 8) { Console.WriteLine($"图文有 {articles.Length} 条，只能是 1 到 8 条"); return; }

var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "news",
    news = new { articles },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"图文消息已发出，共 {articles.Length} 条");
