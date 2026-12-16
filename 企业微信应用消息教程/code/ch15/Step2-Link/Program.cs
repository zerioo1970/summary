// Ch15Demo\Program.cs（第 2 步：文本里放一个超链接，点了打开审批详情页）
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

// ② 链接地址要写全，带 https://
string url = "https://oa.example.com/expense/view?no=BX20261216-008";

// 普通字符串里，href 两边的双引号写成 \"
string content = "【报销审批通过】\n单号：BX20261216-008\n" +
                 $"<a href=\"{url}\">点这里查看审批详情</a>";

var body = new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content },
};
// 看一眼 JSON：双引号在 JSON 里也要写成 \"，这一步由序列化自动完成
Console.WriteLine(JsonSerializer.Serialize(body, json));

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
