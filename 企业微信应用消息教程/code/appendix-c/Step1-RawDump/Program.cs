// AppCDemo\Program.cs（附录 C：打印地址、请求体和返回原文）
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

// ① 取 access_token：先按字符串读，打印状态码和原文（第 7 章 7.1 节的写法）
var tokenResp = await http.GetAsync($"gettoken?corpid={corpId}&corpsecret={secret}");
string tokenText = await tokenResp.Content.ReadAsStringAsync();
// gettoken 的地址里有 Secret，所以这里只打印返回，不打印地址
Console.WriteLine($"gettoken  HTTP {(int)tokenResp.StatusCode}  {tokenText}");
var tokenJson = JsonNode.Parse(tokenText);
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine("取 token 失败：后面的接口不用看了，先按 errcode 查附录 B"); return; }
string token = (string)tokenJson["access_token"]!;

// ② 地址和请求体先放进变量：打印的和发出去的是同一份（第 6 章练习 2）
string url = $"message/send?access_token={token}";
var body = new
{
    touser = "zhangsan|sunqi",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "附录 C 调试用的测试消息。" },
};

// ③ 第一样：地址。token 只显示前 8 个字符，日志里不留完整的凭证
string shown = token.Length > 8 ? url.Replace(token, token[..8] + "…") : url;
Console.WriteLine($"地址：{http.BaseAddress}{shown}");
// ④ 第二样：请求体。用发送时同一个 json 设置序列化，打印出来的就是发出去的
Console.WriteLine($"请求体：{JsonSerializer.Serialize(body, json)}");

var resp = await http.PostAsJsonAsync(url, body, json);
// ⑤ 第三样：状态码和返回原文。先按字符串读：地址错时正文是空的，直接解析会抛 JsonException（第 7 章）
string text = await resp.Content.ReadAsStringAsync();
Console.WriteLine($"HTTP {(int)resp.StatusCode}，返回原文：{text}");
if (text.Length == 0) { Console.WriteLine("正文是空的：请求没到接口，先对照官方文档检查地址"); return; }

// ⑥ 原文看过了，再解析、判断（第 7 章讲过）：先看 errcode，再看有没有人没收到
var result = JsonNode.Parse(text);
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：errcode {result["errcode"]}，按附录 B 查含义"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
