// Ch18Demo\Program.cs（第 1 步：只改职务，其他字段不动）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret，应用的 Secret 不能改通讯录

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 修改前先读一次（第 14 章的 user/get），留作对比
var before = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid=lisi");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
Console.WriteLine($"修改前：{before["name"]}  职务={before["position"]}  手机={before["mobile"]}  部门={before["department"]!.ToJsonString()}");

// ③ 只传 userid 和要改的字段，没写进请求体的字段企业微信不动
var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", new { userid = "lisi", position = "销售主管" });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ④ 再读一次，看哪些变了、哪些没变
var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid=lisi");
Console.WriteLine($"修改后：{after!["name"]}  职务={after["position"]}  手机={after["mobile"]}  部门={after["department"]!.ToJsonString()}");
