// Ch14Demo\Program.cs（练习 1 参考答案：逐个读出全部成员的姓名、职务、状态）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // user/list_id 只能用它（第 13 章）
string appSecret = "自建应用的Secret";       // user/get 用它（14.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 两个 Secret 各换一个 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② 第 13 章：取全部账号并去重
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// ③ 逐个读详情。读某个人失败时记下来，接着读下一个
var failed = new List<string>();
foreach (var id in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={id}");
    if ((int)u!["errcode"]! != 0)
    {
        failed.Add($"{id}：{u["errcode"]} {u["errmsg"]}");
        continue;
    }
    Console.WriteLine($"{u["userid"]}\t{u["name"]}\t{u["position"]}\t状态 {u["status"]}");
}

Console.WriteLine($"共 {userIds.Count} 人，读取成功 {userIds.Count - failed.Count} 人，失败 {failed.Count} 人");
foreach (var f in failed)
    Console.WriteLine("失败：" + f);
