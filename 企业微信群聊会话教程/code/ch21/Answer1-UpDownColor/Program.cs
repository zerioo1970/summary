// Ch21Demo\Program.cs（练习 1：用颜色标出涨价和降价）
using System.Net.Http.Json;
using System.Text;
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

// ② 三个产品的原价和新价（真实程序里从数据库读）
var prices = new[]
{
    (Name: "超声探头 L12-5", Old: 12800, New: 13500),
    (Name: "超声探头 C5-2", Old: 11600, New: 10900),
    (Name: "耦合剂 250ml", Old: 35, New: 35),
};

// ③ 涨价用 warning（橙红色），降价用 info（绿色），不变用 comment（灰色）
var sb = new StringBuilder();
sb.Append("## 价格调整通知\n");
foreach (var p in prices)
{
    string color = p.New > p.Old ? "warning" : p.New < p.Old ? "info" : "comment";
    string change = p.New > p.Old ? "涨价" : p.New < p.Old ? "降价" : "不变";
    // 原始字符串加 $ 就能插值：{ } 里是 C# 表达式，" 照原样写
    sb.Append($"""> {p.Name}：{p.Old} → <font color="{color}">{p.New} 元（{change}）</font>""");
    sb.Append('\n');
}
string content = sb.ToString();
Console.Write(content);

int bytes = Encoding.UTF8.GetByteCount(content);
if (bytes > 2048) { Console.WriteLine("超过 2048 字节，没有发送"); return; }

var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "markdown",
    markdown = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"markdown 消息已发出，{bytes} 个字节");
