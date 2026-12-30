// Ch12Demo\Program.cs（练习 2：正式发送前要输入 yes 确认）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 测试模式：true 时只发给 myUserId，内容前加【测试】；确认无误后改成 false 才发给全员
bool testMode = false;   // 这次演示正式发送
string myUserId = "zhangsan";           // 换成你自己的账号

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

string toUser = testMode ? myUserId : "@all";
string content = "本周六 9:00–12:00 机房断电检修，期间 OA 系统暂停使用。";
if (testMode) content = "【测试】" + content;
Console.WriteLine(testMode ? $"测试模式：只发给 {myUserId}" : "正式发送：发给可见范围内的全部成员");

// 正式发送前多问一句。只有输入 yes 才继续，直接回车、输入 y、输入别的都不发
if (!testMode)
{
    Console.Write("确认发给全员？输入 yes 继续：");
    string? answer = Console.ReadLine();
    if (answer?.Trim() != "yes") { Console.WriteLine("已取消，没有发送。"); return; }
}

// ② 发消息：接收人和内容都由 testMode 决定，其余不变
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = toUser,
    msgtype = "text",
    agentid = agentId,
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
