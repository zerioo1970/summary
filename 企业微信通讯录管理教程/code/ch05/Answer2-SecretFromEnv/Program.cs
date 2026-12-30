// Ch05Demo\Program.cs（练习 2 参考答案：Secret 从环境变量读取，不写在代码里）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 企业 ID 不算机密，可以写在代码里

// 环境变量没设置时 GetEnvironmentVariable 返回 null，这时给出提示并结束
string? syncSecret = Environment.GetEnvironmentVariable("WECOM_SECRET");
if (string.IsNullOrEmpty(syncSecret))
{
    Console.WriteLine("没有找到环境变量 WECOM_SECRET，请先设置通讯录同步的 Secret");
    return;
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }

Console.WriteLine($"access_token：{(string)syncJson["access_token"]!}");
Console.WriteLine($"有效期：{(int)syncJson["expires_in"]!} 秒");
