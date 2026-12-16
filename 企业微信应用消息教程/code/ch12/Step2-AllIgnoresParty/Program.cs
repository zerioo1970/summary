// Ch12Demo\Program.cs（第 2 步：写了 @all，toparty、totag 就不起作用）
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

// ② 发消息：@all、toparty、totag 三个都写，看谁起作用
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "@all",
    toparty = "1",            // 根部门，不在可见范围内；单独写会出现在 invalidparty（第 10 章）
    totag = "2",              // 管理层，里面有孙七；单独写时孙七收不到（第 11 章）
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
// 官方文档：touser 为 @all 时忽略 toparty、totag。所以 invalidparty 是空的，接收人也没有变多
Console.WriteLine("toparty、totag 被忽略，接收人仍是可见范围内的全部成员。");
