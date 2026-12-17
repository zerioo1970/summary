// Ch09Demo\Program.cs（第 2 步：1001 个账号一次发，看服务器怎样拒绝）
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

// ② 凑一份 1001 人的名单：3 个真实账号 + 998 个演示用的假账号
//    （示例企业只有 5 个人，假账号只为凑够人数，它们会进 invaliduser）
var users = new List<string> { "zhangsan", "lisi" };
users.AddRange(Enumerable.Range(1, 998).Select(i => $"test{i:D4}"));
users.Add("wangwu");
Console.WriteLine($"名单共 {users.Count} 人，一次发送");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", users),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "明天上午 9 点销售例会，请准时参加。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
