// Ch05Demo\Program.cs（练习 2：Secret 是空字符串时服务器回什么）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 示例企业 ID，不用换：这个练习看的是 Secret 为空时的报错
string secret = "";                     // 模拟「Secret 忘了粘贴」

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");

// 出错时只有 errcode 和 errmsg 两个字段，分开打印
Console.WriteLine($"errcode：{tokenJson!["errcode"]}");
Console.WriteLine($"errmsg：{tokenJson["errmsg"]}");
Console.WriteLine($"有没有 access_token 字段：{tokenJson["access_token"] is not null}");
