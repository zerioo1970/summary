// Ch35Demo\Program.cs（第 1 步：先看看 tag/list 返回了什么）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 自建应用的 Secret 也能读到全部标签（35.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② tag/list 是 GET，除了 access_token 没有别的参数
var json = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={syncToken}");
Console.WriteLine(json!.ToJsonString());
