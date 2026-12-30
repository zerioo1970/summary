// Ch13Demo\Program.cs（练习 2 参考答案：把全部账号保存到 userids.txt）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

var userIds = new List<string>();
foreach (var item in page["dept_user"]!.AsArray())
    userIds.Add((string)item!["userid"]!);

// 去重后每个账号写一行；文件在程序运行的当前目录
var distinctIds = userIds.Distinct().ToList();
File.WriteAllLines("userids.txt", distinctIds);
Console.WriteLine($"已保存 {distinctIds.Count} 个账号到 {Path.GetFullPath("userids.txt")}");
