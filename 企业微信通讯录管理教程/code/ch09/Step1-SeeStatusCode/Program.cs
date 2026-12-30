// Ch09Demo\Program.cs（第 1 步：同时看 HTTP 状态码和返回的 JSON）
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token。这次用 GetAsync，拿到的是整个 HTTP 回答，能看到状态码
var tokenResp = await http.GetAsync($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
string tokenText = await tokenResp.Content.ReadAsStringAsync();
Console.WriteLine($"gettoken  HTTP 状态码：{(int)tokenResp.StatusCode}");
Console.WriteLine(tokenText);

// ② 这一步故意不判断 errcode，看看出错时会怎样
string? syncToken = (string?)JsonNode.Parse(tokenText)!["access_token"];

// ③ 读一个不存在的账号
var userResp = await http.GetAsync($"user/get?access_token={syncToken}&userid=wangxiaoming");
Console.WriteLine($"user/get  HTTP 状态码：{(int)userResp.StatusCode}");
Console.WriteLine(await userResp.Content.ReadAsStringAsync());
