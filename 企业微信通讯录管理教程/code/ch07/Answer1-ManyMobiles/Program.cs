// Ch07Demo\Program.cs（练习 1 参考答案：逐个查几个手机号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

string[] mobiles = { "13800000001", "13800000003", "13900000000" };
foreach (var m in mobiles)
{
    // 每个手机号发一次 POST，匿名对象里的值换成循环变量
    var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={syncToken}", new { mobile = m });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // 一个查不到不影响下一个：打印错误码，继续循环
    if ((int)result!["errcode"]! == 0)
        Console.WriteLine($"{m}：{(string)result["userid"]!}");
    else
        Console.WriteLine($"{m}：查不到（errcode {(int)result["errcode"]!}）");
}
