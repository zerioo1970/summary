// Ch05Demo\Program.cs（练习 1：打印 token 的剩余有效时间和失效时刻）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// expires_in 是「从现在起还能用多少秒」，所以发请求前先记下当前时间
DateTime getTime = DateTime.Now;
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }

int expiresIn = (int)tokenJson["expires_in"]!;
TimeSpan left = TimeSpan.FromSeconds(expiresIn);      // 秒数换成「几小时几分」，方便人看
DateTime expireTime = getTime.AddSeconds(expiresIn);  // 用返回的秒数算，不写死 2 小时

Console.WriteLine($"剩余有效时间：{expiresIn} 秒，即 {(int)left.TotalHours} 小时 {left.Minutes} 分");
Console.WriteLine($"获取时间：{getTime:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"失效时间：{expireTime:yyyy-MM-dd HH:mm:ss}");
