// Ch13Demo\Program.cs（第 3 步：逐个账号对照返回，列出谁收到、谁没收到）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 名单可能来自别的系统，大小写不统一：ZhangSan、SunQi
string[] toUsers = { "ZhangSan", "lisi", "SunQi", "zhouba", "zhaoliu" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 发消息（第 9 章讲过）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", toUsers),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");

// ④ 返回包里的 userid 统一是小写（官方文档写明），所以两边都转成小写再比
var invalid = $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
var unlicensed = $"{result["unlicenseduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
int okCount = 0;
foreach (string u in toUsers)
{
    string id = u.ToLowerInvariant();
    if (invalid.Contains(id)) Console.WriteLine($"  × {u}：在 invaliduser 里");
    else if (unlicensed.Contains(id)) Console.WriteLine($"  × {u}：在 unlicenseduser 里");
    else { Console.WriteLine($"  √ {u}"); okCount++; }
}
Console.WriteLine($"共 {toUsers.Length} 人，{okCount} 人可以收到，{toUsers.Length - okCount} 人收不到。");
