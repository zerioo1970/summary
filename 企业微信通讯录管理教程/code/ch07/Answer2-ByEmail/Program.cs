// Ch07Demo\Program.cs（练习 2 参考答案：换一个 POST 接口，用邮箱查账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// 只换了接口名和匿名对象，其他和第 1 步一样
// email_type = 2 表示查个人邮箱（成员的 email 字段），不传时默认查企业邮箱，细节见第 16 章
var resp = await http.PostAsJsonAsync($"user/get_userid_by_email?access_token={syncToken}", new { email = "zhangsan@example.com", email_type = 2 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

Console.WriteLine($"邮箱 zhangsan@example.com 的账号是：{(string)result["userid"]!}");
