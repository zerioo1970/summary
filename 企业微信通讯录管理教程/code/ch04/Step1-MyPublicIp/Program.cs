// Ch04Demo\Program.cs（第 1 步：从企业微信的报错里取出自己的公网 IP）
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

var http = new HttpClient();

// ① 故意不带任何参数调 gettoken：一定会报错，而报错的 errmsg 里有 from ip。不需要企业 ID 和 Secret
string body = await http.GetStringAsync("https://qyapi.weixin.qq.com/cgi-bin/gettoken");
Console.WriteLine($"企业微信的回答：{body}");

// ② 取出 errmsg，在里面找 "from ip: " 后面那一串数字和点
string errmsg = (string)JsonNode.Parse(body)!["errmsg"]!;
var match = Regex.Match(errmsg, @"from ip: ([0-9.]+)");

if (match.Success)
    Console.WriteLine($"企业微信看到的你的公网 IP：{match.Groups[1].Value}");
else
    Console.WriteLine("errmsg 里没有 from ip，换一个一定会报错的请求再试");
