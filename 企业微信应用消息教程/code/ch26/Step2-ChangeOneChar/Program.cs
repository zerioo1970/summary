// Ch26Demo\Program.cs（第 2 步：改一个字再发，重复检查不再拦）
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

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先发原来的通知，再发一条只改了一个字（5 日改成 6 日）的通知
string[] contents =
{
    "3 月 5 日 9:00 销售例会，请准时参加。",
    "3 月 6 日 9:00 销售例会，请准时参加。",
};
for (int i = 1; i <= contents.Length; i++)
{
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = "zhangsan",
        msgtype = "text",
        agentid = agentId,
        text = new { content = contents[i - 1] },
        enable_duplicate_check = 1,        // 打开重复消息检查
        duplicate_check_interval = 1800,   // 1800 秒（半小时）内，同样的请求只投递一次
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 次发送失败：{result.ToJsonString(json)}"); return; }
    Console.WriteLine($"第 {i} 次：errcode 0，msgid：{result["msgid"]}");
    foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
        if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
}
