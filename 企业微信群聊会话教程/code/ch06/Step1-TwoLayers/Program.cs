// Ch06Demo\Program.cs（实验：同时看 HTTP 状态码和 errcode 两层结果）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 token。这次用 GetAsync，拿到的是整个 HTTP 回答，能看到状态码
var tokenResp = await http.GetAsync($"gettoken?corpid={corpId}&corpsecret={secret}");
string tokenText = await tokenResp.Content.ReadAsStringAsync();
Console.WriteLine($"① gettoken       HTTP {(int)tokenResp.StatusCode}  {tokenText}");

// 这个实验故意不判断 errcode，看看出错时会怎样。正式程序不要这样写
string? token = (string?)JsonNode.Parse(tokenText)!["access_token"];

// ② 建群，成员只放 1 个人（文档要求至少 2 人）
var resp2 = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "测试群",
    userlist = new[] { "zhangsan" },
}, json);
Console.WriteLine($"② appchat/create HTTP {(int)resp2.StatusCode}  {await resp2.Content.ReadAsStringAsync()}");

// ③ 接口名拼错：create 少了一个 e
var resp3 = await http.PostAsJsonAsync($"appchat/creat?access_token={token}", new { name = "测试群" }, json);
string text3 = await resp3.Content.ReadAsStringAsync();
Console.WriteLine($"③ appchat/creat  HTTP {(int)resp3.StatusCode}  正文有 {text3.Length} 个字符：{text3}");
