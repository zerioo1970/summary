// Ch22Demo\Program.cs（第 1 步：邀请一个人，先看看返回了什么）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 本教程统一用「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 邀请李四。user 是数组，只邀请一个人也要写成数组
var resp = await http.PostAsJsonAsync($"batch/invite?access_token={syncToken}", new { user = new[] { "lisi" } });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 第一次调用，先把原始 JSON 打印出来
Console.WriteLine(result!.ToJsonString());
