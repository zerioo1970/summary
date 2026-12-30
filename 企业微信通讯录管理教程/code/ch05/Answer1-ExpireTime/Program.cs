// Ch05Demo\Program.cs（练习 1 参考答案：算出 access_token 什么时候过期）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 换成「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// 记下发请求的时刻。过期时间从企业微信发出 token 时开始算，用发请求前的时间更保守
DateTime requestTime = DateTime.Now;
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }

string syncToken = (string)syncJson["access_token"]!;
int expiresIn = (int)syncJson["expires_in"]!;

// expires_in 是「从现在起还能用多少秒」，不是一个时刻，要自己加到当前时间上
DateTime expireTime = requestTime.AddSeconds(expiresIn);

Console.WriteLine($"access_token 长度：{syncToken.Length} 个字符");
Console.WriteLine($"获取时间：{requestTime:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"过期时间：{expireTime:yyyy-MM-dd HH:mm:ss}");
