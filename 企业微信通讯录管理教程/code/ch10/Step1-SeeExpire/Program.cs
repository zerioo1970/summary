// Ch10Demo\Program.cs（第 1 步：看看 token 过期后会怎样）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token，顺便看看有效期 expires_in
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;
Console.WriteLine($"取得 access_token，有效期 {syncJson["expires_in"]} 秒");

// ② 马上用它读一个成员
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=zhangsan");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
Console.WriteLine($"第 1 次读取：{user["name"]}");

// ③ 等 5 秒，再用同一个 token 读一次
await Task.Delay(TimeSpan.FromSeconds(5));
user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=zhangsan");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
Console.WriteLine($"5 秒后第 2 次读取：{user["name"]}");
