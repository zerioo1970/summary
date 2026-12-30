// Ch23Demo\Program.cs（第 1 步：取加入企业二维码的链接）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② GET 请求，参数都在网址里。size_type=2 是 399 x 399
var result = await http.GetFromJsonAsync<JsonNode>($"corp/get_join_qrcode?access_token={syncToken}&size_type=2");

// ③ 先看原始 JSON
Console.WriteLine(result!.ToJsonString());
