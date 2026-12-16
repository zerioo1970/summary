// Ch29Demo\Program.cs（第 1 步：连续发 5 条，每条之间按群人数等待）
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

// ② 先查群里有几个人（第 11 章）：往这个群发一条消息，就算这么多「人次」
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
int members = chat["chat_info"]!["userlist"]!.AsArray().Count;

// ③ 每条之间等多久：
//    每个成员每分钟最多收 200 条   → 至少隔 60000 / 200 = 300 毫秒
//    每个企业每分钟最多 2 万人次   → 一条算 members 人次，至少隔 60000 × members / 20000 = members × 3 毫秒
//    两个取大的，再乘 2，给同一企业的其他程序留一半额度
int waitMs = Math.Max(300, members * 3) * 2;
Console.WriteLine($"{chatId} 有 {members} 人，每条算 {members} 人次，每条之间等 {waitMs} 毫秒");

// ④ 连续发 5 条
int total = 5;
int personTimes = 0;
for (int i = 1; i <= total; i++)
{
    var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = chatId,
        msgtype = "text",
        text = new { content = $"第 {i}/{total} 条：设备巡检提醒，请在今天下班前填写巡检表" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {i} 条发送失败：{result.ToJsonString()}"); return; }

    personTimes += members;
    Console.WriteLine($"[{watch.Elapsed.TotalSeconds:F1} 秒] 第 {i} 条已发，累计 {personTimes} 人次");
    if (i < total) await Task.Delay(waitMs);   // 最后一条发完不用再等
}
