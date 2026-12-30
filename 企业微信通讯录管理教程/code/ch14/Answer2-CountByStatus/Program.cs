// Ch14Demo\Program.cs（练习 2 参考答案：按激活状态统计人数）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // user/list_id 只能用它（第 13 章）
string appSecret = "自建应用的Secret";       // user/get 用它（14.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// 状态值 → 中文，和 14.3 的表一致
var names = new Dictionary<int, string> { [1] = "已激活", [2] = "已禁用", [4] = "未激活", [5] = "退出企业" };
var count = new Dictionary<int, int>();
var notActive = new List<string>();

foreach (var id in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={id}");
    if ((int)u!["errcode"]! != 0) { Console.WriteLine($"读取 {id} 失败：{u.ToJsonString()}"); continue; }

    int status = (int)u["status"]!;
    count[status] = count.GetValueOrDefault(status) + 1;
    if (status == 4)
        notActive.Add($"{u["userid"]}（{u["name"]}）");
}

foreach (var (status, n) in count.OrderBy(x => x.Key))
    Console.WriteLine($"{names.GetValueOrDefault(status, "其他")}：{n} 人");
Console.WriteLine("未激活的人：" + string.Join("、", notActive));
