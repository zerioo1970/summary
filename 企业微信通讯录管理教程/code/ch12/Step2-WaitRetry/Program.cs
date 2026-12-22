// Ch12Demo\Program.cs（第 2 步：遇到 45009 等 60 秒再试一次）
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // user/get 以外的接口用它；真实企业里 user/get 要用自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var watch = Stopwatch.StartNew();

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

foreach (var id in userIds)
{
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={id}");

    // 45009：调用太频繁。按分钟的限制被拦截后 60 秒解除，所以等 60 秒再读这个人一次
    if ((int)user!["errcode"]! == 45009)
    {
        Console.WriteLine($"{id}：调用太频繁（45009），等 60 秒后重试  [{watch.Elapsed.TotalSeconds:F0} 秒]");
        await Task.Delay(TimeSpan.FromSeconds(60));
        user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={id}");
    }

    // 重试以后还不是 0，按第 9 章的写法结束
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}  [{watch.Elapsed.TotalSeconds:F0} 秒]");
    await Task.Delay(100);
}
