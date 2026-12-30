// Ch03Demo\Program.cs（练习 1 参考答案：Secret 从环境变量读，不写在代码里）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 企业 ID 不是秘密，可以写在代码里

// Secret 放在环境变量 WECOM_CONTACT_SECRET 里，代码提交到哪里都不会带上它
string? syncSecret = Environment.GetEnvironmentVariable("WECOM_CONTACT_SECRET");
if (string.IsNullOrEmpty(syncSecret))
{
    Console.WriteLine("没有找到环境变量 WECOM_CONTACT_SECRET，请先设置再运行");
    return;
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");

if ((int)syncJson!["errcode"]! == 0)
    Console.WriteLine($"Secret 正确：换到了 access_token，有效期 {syncJson["expires_in"]} 秒");
else
    Console.WriteLine(syncJson.ToJsonString());
