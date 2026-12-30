// Ch24Demo\Program.cs（第 2 步：算出昨天的日期，查昨天的活跃成员数）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 今天 0 点减 1 天就是昨天。格式必须是 yyyy-MM-dd：MM 大写是月，小写 mm 是分钟
string date = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd");

var resp = await http.PostAsJsonAsync($"user/get_active_stat?access_token={syncToken}", new { date });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ③ active_cnt 是数字
int count = (int)result["active_cnt"]!;
Console.WriteLine($"{date} 活跃成员 {count} 人");
