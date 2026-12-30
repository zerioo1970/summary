// Ch13Demo\Program.cs（练习 1：发给张三、孙七、nobody）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 张三正常；孙七不在可见范围；nobody 企业里没有这个账号
string[] toUsers = { "zhangsan", "sunqi", "nobody" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 发消息（第 9 章讲过：多个账号用 | 连起来）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", toUsers),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"原始返回：{result!.ToJsonString(json)}");

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
int bad = 0;
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
{
    string value = $"{result[key]}";                 // 字段不存在时得到空字符串
    if (value == "") continue;
    string[] ids = value.Split('|');
    bad += ids.Length;
    Console.WriteLine($"  {key}（{ids.Length} 个）：{string.Join("、", ids)}");
}
Console.WriteLine($"提交 {toUsers.Length} 个账号，其中 {bad} 个没收到。");
