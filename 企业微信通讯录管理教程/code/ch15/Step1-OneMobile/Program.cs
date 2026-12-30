// Ch15Demo\Program.cs（第 1 步：用一个手机号查账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 这个接口不在通讯录同步的停用名单里，新 IP 能否调用未实机验证，见 15.3

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② POST，手机号放在请求体里（不是网址里）
string mobile = "13800000003";
var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={syncToken}", new { mobile });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());

// ③ 46004 是「查无此人」，属于正常的业务结果，和其他错误分开处理
int errcode = (int)result["errcode"]!;
if (errcode == 0)
    Console.WriteLine($"手机号 {mobile} 的账号是 {result["userid"]}");
else if (errcode == 46004)
    Console.WriteLine($"企业微信里没有手机号是 {mobile} 的人");
else
    Console.WriteLine($"调用出错：{errcode}");
