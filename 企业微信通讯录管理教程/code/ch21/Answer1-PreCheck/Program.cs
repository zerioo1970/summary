// Ch21Demo\Program.cs（练习 1：删除前逐个核对名单，去掉不存在的账号）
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

// ② 别人交给你的名单，里面可能有写错的
string[] userIds = { "lisi", "nobody", "sunqi" };

// ③ 逐个 user/get：存在的显示姓名和部门，不存在的单独列出
var valid = new List<string>();
Console.WriteLine("将被删除：");
foreach (var userId in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! == 0)
    {
        Console.WriteLine($"  {u["name"]}（{userId}）  部门={u["department"]!.ToJsonString()}");
        valid.Add(userId);
    }
    else
    {
        Console.WriteLine($"  [跳过] {userId}：账号不存在，errcode={u["errcode"]}");
    }
}
if (valid.Count == 0) { Console.WriteLine("没有可以删除的账号"); return; }

// ④ 确认后，只把存在的账号交给 batchdelete，避免整批失败
Console.Write($"删除后不能恢复。确定删除这 {valid.Count} 个账号吗？输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何人。"); return; }

var resp = await http.PostAsJsonAsync($"user/batchdelete?access_token={syncToken}", new { useridlist = valid });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
