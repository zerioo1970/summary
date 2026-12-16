// Ch20Demo\Program.cs（第 1 步：删除一个成员）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

string userId = "lisi";

// ② user/delete 是 GET 请求，账号放在网址里。删除不能恢复！
var result = await http.GetFromJsonAsync<JsonNode>($"user/delete?access_token={token}&userid={userId}");
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 再读一次，确认这个人已经不在了
var check = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={userId}");
Console.WriteLine($"删除后再读 {userId}：errcode={check!["errcode"]}");
