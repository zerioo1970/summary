// Ch07Demo\Program.cs（第 1 步：实验，同时看 HTTP 状态码和 errcode 两层结果）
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

// ① 取 token。这次用 GetAsync，拿到的是整个 HTTP 回答，能看到状态码
var tokenResp = await http.GetAsync($"gettoken?corpid={corpId}&corpsecret={secret}");
string tokenText = await tokenResp.Content.ReadAsStringAsync();
Console.WriteLine($"① gettoken       HTTP {(int)tokenResp.StatusCode}  {tokenText}");

// 这个实验故意不判断 errcode，看看出错时会怎样。正式程序不要这样写
string? token = (string?)JsonNode.Parse(tokenText)!["access_token"];

// ② 只发给孙七：他不在「通知助手」的可见范围内（第 3 章）
var resp2 = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "sunqi",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "明天上午 9 点消防演练。" },
}, json);
Console.WriteLine($"② message/send   HTTP {(int)resp2.StatusCode}  {await resp2.Content.ReadAsStringAsync()}");

// ③ 接口名拼错：send 多了一个 d
var resp3 = await http.PostAsJsonAsync($"message/sendd?access_token={token}", new { touser = "zhangsan" }, json);
string text3 = await resp3.Content.ReadAsStringAsync();
Console.WriteLine($"③ message/sendd  HTTP {(int)resp3.StatusCode}  正文有 {text3.Length} 个字符：{text3}");
