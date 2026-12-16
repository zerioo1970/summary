// Ch29Demo\Program.cs（第 2 步：遇到 45009 等 60 秒，再发这一条一次）
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
var watch = Stopwatch.StartNew();

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 查群人数，算等待时间（同第 1 步）
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
int members = chat["chat_info"]!["userlist"]!.AsArray().Count;
int waitMs = Math.Max(300, members * 3) * 2;

int total = 5;
for (int i = 1; i <= total; i++)
{
    var body = new
    {
        chatid = chatId,
        msgtype = "text",
        text = new { content = $"第 {i}/{total} 条：设备巡检提醒，请在今天下班前填写巡检表" },
    };
    var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", body, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 45009：按分钟的频率拦截，60 秒后解除。被拦下的这一条没有发出去，等够了再发一次
    if ((int)result!["errcode"]! == 45009)
    {
        Console.WriteLine($"[{watch.Elapsed.TotalSeconds:F0} 秒] 第 {i} 条：发送太频繁（45009），等 60 秒后重发");
        await Task.Delay(TimeSpan.FromSeconds(60));
        resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", body, json);
        result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    }

    // 重发以后还不是 0，按第 6 章的写法结束
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 条发送失败：{result.ToJsonString()}"); return; }
    Console.WriteLine($"[{watch.Elapsed.TotalSeconds:F0} 秒] 第 {i} 条已发");
    if (i < total) await Task.Delay(waitMs);
}
