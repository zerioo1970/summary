// Ch29Demo\Program.cs（第 3 步：同一个人的多条提醒，按间隔排队发送）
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

// ② 同一个人每分钟最多收 30 条（官方限制），所以每条之间至少隔 60 ÷ 30 = 2 秒，
//    再加 0.1 秒余量
int perMinute = 30;
int waitMs = 60_000 / perMinute + 100;
var watch = System.Diagnostics.Stopwatch.StartNew();
for (int i = 1; i <= 35; i++)
{
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = "zhangsan",
        msgtype = "text",
        agentid = agentId,
        text = new { content = $"订单 DD20260305{i:000} 已发货。" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 条发送失败：{result.ToJsonString(json)}"); return; }
    if (i % 5 == 0) Console.WriteLine($"[{watch.Elapsed.TotalSeconds:0.0} 秒] 已发 {i} 条");
    if (i < 35) await Task.Delay(waitMs);   // 最后一条后面不用等
}
Console.WriteLine($"35 条发完，用时 {watch.Elapsed.TotalSeconds:0} 秒");
