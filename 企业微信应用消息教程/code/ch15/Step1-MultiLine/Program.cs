// Ch15Demo\Program.cs（第 1 步：发一条多行的文本消息，先把要发的 JSON 打印出来看）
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

// ② 拼内容：原始字符串字面量（三个双引号）里直接换行写，和手机上看到的样子一致
string content = """
    【报销审批通过】
    单号：BX20261216-008
    金额：1,280.00 元
    预计 3 个工作日内到账。
    """;
// Windows 上保存的 .cs 文件换行是 \r\n，统一换成官方文档要求的 \n
content = content.ReplaceLineEndings("\n");

var body = new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content },
};
// 发之前看一眼：C# 字符串里的换行符，在 JSON 里写成反斜杠加 n
Console.WriteLine(JsonSerializer.Serialize(body, json));

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
