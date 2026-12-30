// Ch02Demo\Program.cs（练习 1 参考答案：输出凭证时只显示开头几位）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 换成你的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// 屏幕和日志里只留开头 4 位和总长度，够你核对「是不是同一个」，别人看到了也用不了
Console.WriteLine($"企业 ID：{corpId}");
Console.WriteLine($"Secret：{Mask(syncSecret)}");
Console.WriteLine($"access_token：{Mask(syncToken)}");

static string Mask(string s) => s.Length <= 4 ? "****" : $"{s[..4]}****（共 {s.Length} 位）";
