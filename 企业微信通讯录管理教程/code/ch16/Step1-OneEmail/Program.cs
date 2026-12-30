// Ch16Demo\Program.cs（第 1 步：用个人邮箱查账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 和第 15 章一样，见 16.3

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① email_type：1 = 企业邮箱（不传时默认是 1），2 = 个人邮箱
//    人事系统里记的一般是个人邮箱，所以这里明确传 2
string email = "zhangsan@example.com";
var resp = await http.PostAsJsonAsync($"user/get_userid_by_email?access_token={syncToken}",
    new { email, email_type = 2 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());

// ② 和第 15 章一样：46004 是查无此人，其他是调用出错
int errcode = (int)result["errcode"]!;
if (errcode == 0)
    Console.WriteLine($"邮箱 {email} 的账号是 {result["userid"]}");
else if (errcode == 46004)
    Console.WriteLine($"企业微信里没有个人邮箱是 {email} 的人");
else
    Console.WriteLine($"调用出错：{errcode}");
