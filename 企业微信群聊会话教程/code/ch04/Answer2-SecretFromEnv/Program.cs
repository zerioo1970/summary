// Ch04Demo\Program.cs（练习 2：Secret 从环境变量读，代码里不出现 Secret）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 企业 ID 不算秘密，照旧写在代码里

// 读不到时返回 null。IsNullOrEmpty 同时挡住「没设置」和「设成了空字符串」
string? secret = Environment.GetEnvironmentVariable("WECOM_SECRET");
if (string.IsNullOrEmpty(secret))
{
    Console.WriteLine("没有找到环境变量 WECOM_SECRET，请先设置「群通知助手」的 Secret");
    return;   // 不发请求：空 Secret 发出去只会得到 41004
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }

string token = (string)tokenJson["access_token"]!;
Console.WriteLine($"Secret 正确，换到了 access_token（{token.Length} 个字符），有效期 {(int)tokenJson["expires_in"]!} 秒");
