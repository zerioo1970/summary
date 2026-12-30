// Ch12Demo\Program.cs（练习 1 参考答案：按实测的平均用时估算 2000 人要多久）
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // user/get 以外的接口用它；真实企业里 user/get 要用自建应用的 Secret（第 14 章）
int planned = 2000;                      // 要估算的人数

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// 只给逐个读详情这一段计时：估算时它占了几乎全部时间
var watch = Stopwatch.StartNew();
foreach (var id in userIds)
{
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={id}");
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    await Task.Delay(100);
}

double perUser = watch.Elapsed.TotalSeconds / userIds.Count;   // 每人平均几秒（含 100 毫秒等待）
Console.WriteLine($"读了 {userIds.Count} 人，平均每人 {perUser:F3} 秒");
Console.WriteLine($"{planned} 人约需 {planned * perUser / 60:F1} 分钟，每分钟约 {60 / perUser:F0} 次 user/get");
