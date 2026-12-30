// Ch13Demo\Program.cs（第 1 步：先看看返回了什么）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret，应用的 Secret 不能调这个接口

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 5 章讲过）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 调用 user/list_id：POST，请求体里写一次最多要多少条
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();

// 先把原始 JSON 打印出来，看清企业微信到底返回了什么
Console.WriteLine(page!.ToJsonString());

// ③ errcode 不是 0 就是出错了，这时 dept_user 里没有可用的数据
if ((int)page["errcode"]! != 0) return;

// ④ dept_user 是一个数组，每一项是「一个人在一个部门」
foreach (var item in page["dept_user"]!.AsArray())
{
    Console.WriteLine($"{item!["userid"]}\t部门 {item["department"]}");
}
