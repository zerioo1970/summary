// Ch06Demo\Program.cs（练习 2 参考答案：字段不存在时显示默认值）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=lisi");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }

// 字段不存在时 (string?) 得到 null，?? 把 null 换成右边的默认值
string position = (string?)user["position"] ?? "（无）";
string englishName = (string?)user["english_name"] ?? "（无）";
Console.WriteLine($"职务：{position}");
Console.WriteLine($"英文名：{englishName}");
