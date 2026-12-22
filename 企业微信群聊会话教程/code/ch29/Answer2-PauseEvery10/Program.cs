// Ch29Demo\Program.cs（练习 2：每发 10 条暂停一次）
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

// 每个成员每分钟最多 200 条：10 条至少要占 10 × 60000 / 200 = 3000 毫秒。
// 10 条本身几乎瞬间发完，所以暂停至少 3 秒；取 4 秒留余量。只暂停 1 秒会到每分钟 600 条
int batch = 10;
int pauseMs = 4000;
int total = 25;

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
var watch = Stopwatch.StartNew();

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

for (int i = 1; i <= total; i++)
{
    var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = "proj2026",
        msgtype = "text",
        text = new { content = $"第 {i}/{total} 条：设备 {i:D3} 巡检提醒" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 条发送失败：{result.ToJsonString()}"); return; }

    // 每发完 10 条（而且后面还有）暂停一次
    if (i % batch == 0 && i < total)
    {
        Console.WriteLine($"[{watch.Elapsed.TotalSeconds:F1} 秒] 已发 {i} 条，暂停 {pauseMs / 1000} 秒");
        await Task.Delay(pauseMs);
    }
}
Console.WriteLine($"[{watch.Elapsed.TotalSeconds:F1} 秒] 共发 {total} 条");
