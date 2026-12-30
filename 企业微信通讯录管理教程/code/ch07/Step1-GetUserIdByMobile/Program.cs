// Ch07Demo\Program.cs（第 1 步：POST 请求，用手机号查账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 5 章）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 发 POST 请求：access_token 还在网址里，其他参数放在请求体里
//    匿名对象 new { mobile = … } 会被转成 JSON {"mobile":"13800000001"}
var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={syncToken}", new { mobile = "13800000001" });

// ③ POST 返回的是 HttpResponseMessage，要再读一次内容，才能得到 JSON
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

Console.WriteLine($"手机号 13800000001 的账号是：{(string)result["userid"]!}");
