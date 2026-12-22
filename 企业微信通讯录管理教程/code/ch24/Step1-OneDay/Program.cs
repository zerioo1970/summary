// Ch24Demo\Program.cs（第 1 步：查某一天的活跃成员数，先看返回）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 日期写死一天试试。只能查 30 天以内的，运行前改成最近的日期
var resp = await http.PostAsJsonAsync($"user/get_active_stat?access_token={token}", new { date = "2026-12-14" });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 先看原始 JSON
Console.WriteLine(result!.ToJsonString());
