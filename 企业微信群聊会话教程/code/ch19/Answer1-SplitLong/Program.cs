// Ch19Demo\Program.cs（练习 1：超长消息按 2000 字节拆成几条发）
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

// ② 造一段超长的文字：60 行，每行约 68 字节，一共 4000 多字节
var all = new StringBuilder();
for (int i = 1; i <= 60; i++)
    all.Append($"第 {i} 项：本周已完成客户回访，下周继续跟进报价。\n");
string content = all.ToString();
Console.WriteLine($"全文 {Encoding.UTF8.GetByteCount(content)} 字节");

// ③ 按字符逐个累加字节数，快超过 2000 就另起一段。
//    Rune 是「一个完整的字符」，Utf8SequenceLength 是它占几个字节，这样不会把一个汉字切成两半。
//    留 48 字节的余量，给每段开头的「（1/3）」用
var parts = new List<string>();
var part = new StringBuilder();
int size = 0;
foreach (Rune r in content.EnumerateRunes())
{
    if (size + r.Utf8SequenceLength > 2000)
    {
        parts.Add(part.ToString());
        part.Clear();
        size = 0;
    }
    part.Append(r.ToString());
    size += r.Utf8SequenceLength;
}
if (part.Length > 0) parts.Add(part.ToString());

// ④ 一段一段发，每段开头标上第几段
for (int i = 0; i < parts.Count; i++)
{
    string text = $"（{i + 1}/{parts.Count}）\n{parts[i]}";
    var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = "proj2026",
        msgtype = "text",
        text = new { content = text },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    Console.WriteLine($"第 {i + 1} 段已发出，{Encoding.UTF8.GetByteCount(text)} 字节");
}
