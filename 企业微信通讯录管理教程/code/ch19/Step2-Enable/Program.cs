// Ch19Demo\Program.cs（第 2 步：禁用以后重新启用）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 改通讯录只能用它（第 3 章）
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取两个 access_token：通讯录同步的用来改，自建应用的用来读（第 14 章）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

string userId = "zhangsan";
await ShowStatus("一开始");

// ② 先禁用（模拟接口每次启动都是初始数据，所以在同一个程序里先禁用再启用）
foreach (int enable in new[] { 0, 1 })
{
    var resp = await http.PostAsJsonAsync($"user/update?access_token={syncToken}", new { userid = userId, enable });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    await ShowStatus(enable == 0 ? "enable=0 以后" : "enable=1 以后");
}

// 读一次 user/get，输出 status
async Task ShowStatus(string title)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0) { Console.WriteLine(u.ToJsonString()); return; }
    Console.WriteLine($"{title}：{u["name"]}  status={u["status"]}");
}
