// Ch02Demo\Program.cs（第 2 步：用 access_token 调一个业务接口）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 换成你的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 先换 access_token：这是 Secret 唯一出现在网络上的地方
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 业务接口只认 access_token，不认 Secret。这里调「获取子部门ID列表」（第 25 章细讲）
var result = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
Console.WriteLine(result!.ToJsonString());
