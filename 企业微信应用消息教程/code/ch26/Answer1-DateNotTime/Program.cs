// Ch26Demo\Program.cs（练习 1：日报提醒里写日期，不写时刻）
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

// ② 连发两次，模拟任务计划程序同一天触发了两次。
//    内容里只写日期：同一天里两次生成的内容一样，重复检查能拦住；第二天日期变了，照常发出
string content = $"{DateTime.Today:yyyy-MM-dd} 的销售日报已生成，请在 10:00 前查看。";
for (int i = 1; i <= 2; i++)
{
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = "zhangsan",
        msgtype = "text",
        agentid = agentId,
        text = new { content = content },
        enable_duplicate_check = 1,        // 打开重复消息检查
        duplicate_check_interval = 14400,  // 最长 4 小时，覆盖「上午重跑了一次」
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 次发送失败：{result.ToJsonString(json)}"); return; }
    Console.WriteLine($"第 {i} 次：errcode 0，msgid：{result["msgid"]}");
    foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
        if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
}
