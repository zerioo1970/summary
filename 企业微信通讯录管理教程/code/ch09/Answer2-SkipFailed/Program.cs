// Ch09Demo\Program.cs（练习 2 参考答案：读几个账号，某个出错时跳过它继续读下一个）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// token 都取不到，后面一个也读不了，所以这里仍然是 return
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

string[] userIds = ["zhangsan", "wangxiaoming", "lisi"];
foreach (var id in userIds)
{
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={id}");
    // 一个人读不到，不影响其他人：打印出错的账号和返回，continue 跳到下一个
    if ((int)user!["errcode"]! != 0) { Console.WriteLine($"{id} 读取失败：{user.ToJsonString()}"); continue; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}");
}
