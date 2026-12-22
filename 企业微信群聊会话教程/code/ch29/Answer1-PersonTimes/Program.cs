// Ch29Demo\Program.cs（练习 1：算人次，以及每个成员收到几条）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

// 先用题目里的数字算一遍：5 个 300 人的群，各发 1 条
int groups = 5, size = 300;
int perRound = groups * size;
Console.WriteLine($"5 个 300 人的群各发 1 条：{groups} × {size} = {perRound} 人次");
Console.WriteLine($"每分钟 2 万人次以内，最多发 {20000 / perRound} 轮（{20000 / perRound * groups} 条）");
Console.WriteLine();

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 再用真实的群算：proj2026 和 notice01 各发 1 条
string[] chatIds = { "proj2026", "notice01" };
int personTimes = 0;
var received = new Dictionary<string, int>();   // 每个成员会收到几条

foreach (var chatId in chatIds)
{
    var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
    if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
    var userlist = chat["chat_info"]!["userlist"]!.AsArray();

    personTimes += userlist.Count;
    Console.WriteLine($"{chatId}：{userlist.Count} 人 → {userlist.Count} 人次");
    foreach (var u in userlist)
    {
        string userId = (string)u!;
        received[userId] = received.GetValueOrDefault(userId) + 1;
    }
}
Console.WriteLine($"两个群各发 1 条，共 {personTimes} 人次");

// ③ 「每人每分钟 200 条」是按人算的：在两个群里的人，两个群的消息都算他的
foreach (var (userId, count) in received.OrderByDescending(x => x.Value))
    Console.WriteLine($"  {userId} 收到 {count} 条");
