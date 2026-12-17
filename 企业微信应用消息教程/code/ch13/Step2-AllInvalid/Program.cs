// Ch13Demo\Program.cs（第 2 步：名单全部无效，返回 81013）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 两个账号都收不到：孙七不在可见范围，周八已离职
string[] toUsers = { "sunqi", "zhouba" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 发消息。请求体单独放在一个变量里，下面打印出来方便核对
var body = new
{
    touser = string.Join("|", toUsers),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
};
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果：81013 单独处理。它说明名单本身有问题，原样再发一次结果不会变，所以不重试
int errcode = (int)result!["errcode"]!;
if (errcode == 81013)
{
    Console.WriteLine($"没有一个接收人有效（81013），这次什么也没发出去。");
    Console.WriteLine($"  原始返回：{result.ToJsonString(json)}");
    Console.WriteLine($"  请求的 touser：{body.touser}");
    Console.WriteLine("  请检查：账号是否拼错、是否已离职，是否在「通知助手」的可见范围内。");
    return;
}
if (errcode != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
