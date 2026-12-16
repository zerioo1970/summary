// Ch19Demo\Program.cs（练习 1：未激活的成员禁用再启用，status 会回到几？）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

string userId = "lisi";   // 李四还没激活企业微信
await ShowStatus("一开始");

foreach (int enable in new[] { 0, 1 })
{
    var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", new { userid = userId, enable });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    await ShowStatus(enable == 0 ? "enable=0 以后" : "enable=1 以后");
}

async Task ShowStatus(string title)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={userId}");
    if ((int)u!["errcode"]! != 0) { Console.WriteLine(u.ToJsonString()); return; }
    Console.WriteLine($"{title}：{u["name"]}  status={u["status"]}");
}
