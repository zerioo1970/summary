// Ch13Demo\Program.cs（第 2 步：取出全部账号并去重）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 一次最多取 10000 条记录，2000 人以内的企业一次就能取完
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

// ③ next_cursor 不为空，说明还有记录没取到；本教程不处理这种情况，只提示一下
string nextCursor = (string?)page["next_cursor"] ?? "";
if (nextCursor != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");

// ④ 取出每条记录的账号
var userIds = new List<string>();
foreach (var item in page["dept_user"]!.AsArray())
    userIds.Add((string)item!["userid"]!);
Console.WriteLine($"记录共 {userIds.Count} 条");

// ⑤ 同一个人在几个部门就出现几次，所以要去重
var distinctIds = userIds.Distinct().ToList();
Console.WriteLine($"去重后共 {distinctIds.Count} 人：");
foreach (var id in distinctIds)
    Console.WriteLine(id);
