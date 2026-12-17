// Ch26Demo\Program.cs（练习 2：超时以后重发一次，靠重复检查避免张三收到两条）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 等 2 秒拿不到返回就算超时（HttpClient 默认等 100 秒，这里改短是为了演示）
var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/"), Timeout = TimeSpan.FromSeconds(2) };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 请求体先放进变量：重发时用同一个对象，保证两次的 JSON 一字不差
var body = new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "3 月 5 日 9:00 销售例会，请准时参加。" },
    enable_duplicate_check = 1,
    duplicate_check_interval = 1800,
};

JsonNode? result = null;
for (int attempt = 1; attempt <= 2 && result == null; attempt++)
{
    try
    {
        var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
        result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    }
    catch (TaskCanceledException)
    {
        // 超时：不知道服务器有没有收到、有没有投递，只能重发
        Console.WriteLine($"第 {attempt} 次：等了 2 秒没有返回（超时）");
    }
}
if (result == null) { Console.WriteLine("重发后还是超时，停下来人工查"); return; }

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
