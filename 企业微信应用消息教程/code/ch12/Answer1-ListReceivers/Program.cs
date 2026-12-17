// Ch12Demo\Program.cs（练习 1：发 @all，再向模拟接口查实际接收人）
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

// ② 发消息：touser 写 "@all"，不用列出任何账号
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "@all",          // 必须是小写的 @all，前面有 @（12.6 节改坏一处）
    msgtype = "text",
    agentid = agentId,
    text = new { content = "本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");

// ④ 只有模拟接口才有 mock/messages：列出它投递过的消息和接收人。真实服务器没有这个接口
string msgId = (string)result["msgid"]!;
var list = await http.GetFromJsonAsync<JsonNode>("mock/messages");
var msg = list!["messages"]!.AsArray().FirstOrDefault(m => (string)m!["msgid"]! == msgId);
var to = msg!["to"]!.AsArray().Select(x => (string)x!).ToList();
Console.WriteLine($"实际接收人 {to.Count} 个：{string.Join("、", to)}");
