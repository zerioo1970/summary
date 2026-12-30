// Ch19Demo\Program.cs（练习 2：一次禁用几个人，某个人失败不影响其他人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 要禁用的人（nobody 是故意写错的账号）
string[] userIds = { "lisi", "nobody", "zhaoliu" };
var failed = new List<string>();

// ③ 没有「批量禁用」接口，只能逐个调 user/update
foreach (var userId in userIds)
{
    var resp = await http.PostAsJsonAsync($"user/update?access_token={syncToken}", new { userid = userId, enable = 0 });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)result!["errcode"]!;
    if (errcode == 0)
    {
        Console.WriteLine($"{userId}：已禁用");
    }
    else
    {
        Console.WriteLine($"{userId}：失败，errcode={errcode}");
        failed.Add(userId);
    }
}

Console.WriteLine($"共 {userIds.Length} 人，成功 {userIds.Length - failed.Count} 人，失败 {failed.Count} 人");
if (failed.Count > 0)
    Console.WriteLine($"失败的账号：{string.Join(", ", failed)}");
