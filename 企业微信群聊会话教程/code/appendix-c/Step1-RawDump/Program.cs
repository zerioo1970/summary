// AppCDemo\Program.cs（附录 C：打印地址、请求体和返回原文）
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

// ② 地址和请求体先放进变量：打印的和发出去的是同一份（第 5 章练习 1）
string url = $"appchat/send?access_token={token}";
var body = new
{
    chatid = "proj2026",
    msgtype = "text",
    text = new { content = "附录 C 调试用的测试消息" },
};

// ③ 第一样：地址。token 只显示前 8 个字符，日志里不留完整的凭证
string shown = token.Length > 8 ? url.Replace(token, token[..8] + "…") : url;
Console.WriteLine($"地址：{http.BaseAddress}{shown}");
// ④ 第二样：请求体。用发送时同一个 json 设置序列化，打印出来的就是发出去的
Console.WriteLine($"请求体：{JsonSerializer.Serialize(body, json)}");

var resp = await http.PostAsJsonAsync(url, body, json);
// ⑤ 第三样：返回原文。先按字符串读：地址错时正文是空的，这样不会在解析时抛 JsonException（第 6 章 6.1 节）
string text = await resp.Content.ReadAsStringAsync();
Console.WriteLine($"HTTP {(int)resp.StatusCode}，返回原文：{text}");
if (text.Length == 0) { Console.WriteLine("正文是空的：请求没到接口，先对照官方文档检查地址"); return; }

// ⑥ 原文看过了，再解析、判断 errcode
var result = JsonNode.Parse(text);
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"出错了：errcode {result["errcode"]}，到附录 B 查含义"); return; }
Console.WriteLine("发送成功");
