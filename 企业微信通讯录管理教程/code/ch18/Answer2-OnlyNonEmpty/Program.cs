// Ch18Demo\Program.cs（练习 2：只把有值的字段放进请求体）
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

// ② 假设这是从人事系统读出来的一行：空字符串表示「这一项不改」
string userId = "lisi";
string newName = "";
string newPosition = "销售主管";
string newTelephone = "";

// ③ 用 JsonObject 按条件加字段（第 8 章）。不传才是「不改」，传 "" 的效果文档没写，不冒这个险
var body = new JsonObject { ["userid"] = userId };
if (newName != "") body["name"] = newName;
if (newPosition != "") body["position"] = newPosition;
if (newTelephone != "") body["telephone"] = newTelephone;
Console.WriteLine($"请求体里的字段：{string.Join(", ", body.Select(p => p.Key))}");

var resp = await http.PostAsJsonAsync($"user/update?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
Console.WriteLine($"修改后：{after!["name"]}  职务={after["position"]}  座机=\"{after["telephone"]}\"");
