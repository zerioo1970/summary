// Ch10Demo\Program.cs（练习 1 参考答案：最后报告重新取了几次 token）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

string? syncToken = await GetToken();
if (syncToken == null) return;

int refreshCount = 0;   // 重新取 token 的次数，不算开头那一次
string[] userIds = ["zhangsan", "lisi", "wangwu", "zhaoliu", "sunqi"];
foreach (var id in userIds)
{
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={id}");
    int errcode = (int)user!["errcode"]!;
    if (errcode == 42001 || errcode == 40014)
    {
        syncToken = await GetToken();
        if (syncToken == null) return;
        refreshCount++;
        user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={id}");
    }
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}");

    await Task.Delay(TimeSpan.FromSeconds(2));   // 演示用
}
Console.WriteLine($"读完 {userIds.Length} 人，中途重新取了 {refreshCount} 次 token");

async Task<string?> GetToken()
{
    var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
    if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return null; }
    return (string)syncJson["access_token"]!;
}
