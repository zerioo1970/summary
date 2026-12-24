// Ch09Demo\Program.cs（练习 1：从数组发给 3 人，逐个输出没收到的人）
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

// ② 接收人放在数组里，用 | 连成一个字符串。touser 是字符串，不是 JSON 数组
string[] users = { "zhangsan", "lisi", "sunqi" };
string touser = string.Join("|", users);
Console.WriteLine($"touser：{touser}");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser,
    msgtype = "text",
    agentid = agentId,
    text = new { content = "明天上午 9 点销售例会，请准时参加。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");

// invaliduser 是 | 分隔的字符串，拆开后逐个输出；为空时 Split 得到空数组，不输出
string[] invalid = $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries);
Console.WriteLine($"有效 {users.Length - invalid.Length} 人，无效 {invalid.Length} 人");
foreach (string u in invalid)
    Console.WriteLine($"  没收到：{u}");
