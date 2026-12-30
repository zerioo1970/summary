// Ch09Demo\Program.cs（第 2 步：每次调用后先判断 errcode）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token：errcode 不是 0 就打印整个返回，然后结束程序
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 读一个成员：同样先判断 errcode，再取字段
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=zhangsan");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }

// ③ 走到这里，说明 errcode 是 0，字段一定是有的
Console.WriteLine($"{user["userid"]}  {user["name"]}  {user["mobile"]}  在 {user["department"]!.AsArray().Count} 个部门");
