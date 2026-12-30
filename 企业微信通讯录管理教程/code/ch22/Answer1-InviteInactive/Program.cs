// Ch22Demo\Program.cs（练习参考答案：找出全部未激活的人，再邀请）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // user/list_id、batch/invite 用它
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 第 13 章：取出全部账号并去重
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// ② 第 14 章：逐个读详情，status 是 4 的就是未激活
var inactive = new List<string>();
foreach (var id in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={id}");
    if ((int)u!["errcode"]! != 0) { Console.WriteLine($"读取 {id} 失败：{u.ToJsonString()}"); continue; }
    if ((int)u["status"]! == 4)
    {
        inactive.Add(id);
        Console.WriteLine($"未激活：{id} {u["name"]}");
    }
}
if (inactive.Count == 0) { Console.WriteLine("没有未激活的成员，不用邀请"); return; }

// ③ 一次最多邀请 1000 个账号，Chunk(1000) 把名单切成每份不超过 1000 个
foreach (var batch in inactive.Chunk(1000))
{
    var r = await http.PostAsJsonAsync($"batch/invite?access_token={syncToken}", new { user = batch });
    var result = await r.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    var bad = result["invaliduser"]?.AsArray() ?? new JsonArray();
    Console.WriteLine($"已提交邀请 {batch.Length} 人，无效 {bad.Count} 人");
    foreach (var b in bad) Console.WriteLine($"  无效账号 {b}");
}
