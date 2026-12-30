// Ch14Demo\Program.cs（第 1 步：读一个人，先看原始 JSON）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string appSecret = "自建应用的Secret";    // 读取成员要用哪个 Secret，见 14.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② user/get 是 GET 请求，要读的账号放在网址里
string userId = "zhangsan";
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");

// ③ 先原样打印。第一次调一个接口，看原始 JSON 最直观
Console.WriteLine(user!.ToJsonString());
