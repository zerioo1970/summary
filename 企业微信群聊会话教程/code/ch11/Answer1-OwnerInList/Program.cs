// Ch11Demo\Program.cs（练习 1 参考答案：群主是否在成员列表里）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 两个群都查一遍，代码只写一份
foreach (string chatId in new[] { "proj2026", "notice01" })
{
    var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{chatId}：{result.ToJsonString()}"); continue; }
    var chat = result["chat_info"]!;
    string owner = (string)chat["owner"]!;

    // ③ 先把 JsonArray 转成 string 列表，再用 Contains 判断
    var userIds = chat["userlist"]!.AsArray().Select(u => (string)u!).ToList();
    bool inList = userIds.Contains(owner);
    Console.WriteLine($"{chatId}：群主 {owner}，在成员列表里：{(inList ? "是" : "否")}");
}
