// Ch03Demo\Program.cs（第 1 步：验证企业 ID 和通讯录同步 Secret 是不是对的）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成后台「我的企业」页面下方的企业ID
string secret = "通讯录同步的Secret";     // 换成「通讯录同步」页面查看到的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// 能换到 access_token，就说明企业 ID 和 Secret 都对
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");

if ((int)tokenJson!["errcode"]! == 0)
{
    string token = (string)tokenJson["access_token"]!;
    // 只输出长度，不输出 token 本身：验证用不着看到它
    Console.WriteLine($"Secret 正确：换到了 access_token（{token.Length} 个字符），有效期 {tokenJson["expires_in"]} 秒");
}
else
{
    Console.WriteLine("换 access_token 失败，企业微信的回答是：");
    Console.WriteLine(tokenJson.ToJsonString());
}
