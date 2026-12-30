// Ch18Demo\Program.cs（第 1 步：只改职务，其他字段不动）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 改通讯录只能用它（第 3 章）
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取两个 access_token：通讯录同步的用来改，自建应用的用来读（第 14 章）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② 修改前先读一次（第 14 章的 user/get），留作对比
var before = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=lisi");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
Console.WriteLine($"修改前：{before["name"]}  职务={before["position"]}  手机={before["mobile"]}  部门={before["department"]!.ToJsonString()}");

// ③ 只传 userid 和要改的字段，没写进请求体的字段企业微信不动
var resp = await http.PostAsJsonAsync($"user/update?access_token={syncToken}", new { userid = "lisi", position = "销售主管" });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ④ 再读一次，看哪些变了、哪些没变
var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=lisi");
Console.WriteLine($"修改后：{after!["name"]}  职务={after["position"]}  手机={after["mobile"]}  部门={after["department"]!.ToJsonString()}");
