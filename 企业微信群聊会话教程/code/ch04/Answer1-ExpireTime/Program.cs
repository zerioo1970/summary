// Ch04Demo\Program.cs（练习 1：输出 token 在几点几分失效）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// expires_in 是「从现在起还能用多少秒」，所以发请求前先记下当前时间
DateTime getTime = DateTime.Now;
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }

string token = (string)tokenJson["access_token"]!;
int expiresIn = (int)tokenJson["expires_in"]!;
DateTime expireTime = getTime.AddSeconds(expiresIn);   // 用返回的秒数算，不写死 2 小时

Console.WriteLine($"access_token 长度：{token.Length} 个字符");
Console.WriteLine($"获取时间：{getTime:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"失效时间：{expireTime:yyyy-MM-dd HH:mm:ss}（{expiresIn} 秒后）");
