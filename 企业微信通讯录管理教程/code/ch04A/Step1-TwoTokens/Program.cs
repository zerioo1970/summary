// Ch04ADemo\Program.cs（第 1 步：两个 Secret 各换一个 token，各调各的接口）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取 ID 和写入用它：user/list_id、user/create 等（第 3 章）
string appSecret = "自建应用的Secret";       // 读详情用它：user/get、department/get 等（本章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 两个 Secret 各换一个 access_token。写法一样，只是 corpsecret 不同
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② 取全部账号：user/list_id 只能用 syncToken（第 13 章）
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine("user/list_id 失败：" + page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
Console.WriteLine($"syncToken 调 user/list_id：{userIds.Count} 个账号 {string.Join("、", userIds)}");

// ③ 读一个人的详情：user/get 用 appToken（第 14 章）
var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=zhangsan");
if ((int)u!["errcode"]! != 0) { Console.WriteLine("user/get 失败：" + u.ToJsonString()); return; }
Console.WriteLine($"appToken 调 user/get：{u["userid"]} {u["name"]} {u["position"]}");
