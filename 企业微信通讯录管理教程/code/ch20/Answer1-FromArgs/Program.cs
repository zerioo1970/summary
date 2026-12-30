// Ch20Demo\Program.cs（练习 1：要删的账号从命令行参数传进来）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 改通讯录只能用它（第 3 章）
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

// ① 没给参数就提示用法，不要默认删谁
if (args.Length != 1)
{
    Console.WriteLine("用法：dotnet run -- 要删除的账号");
    return;
}
string userId = args[0];

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取两个 access_token：通讯录同步的用来改，自建应用的用来读（第 14 章）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ③ 先读出这个人；参数来自命令行，用 Uri.EscapeDataString 防止里面有 & 之类的字符把网址拼坏
string id = Uri.EscapeDataString(userId);
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={id}");
if ((int)user!["errcode"]! != 0) { Console.WriteLine($"找不到账号 {userId}：{user.ToJsonString()}"); return; }
Console.WriteLine($"即将删除：{user["name"]}（{user["userid"]}）  部门={user["department"]!.ToJsonString()}");

Console.Write("确定要删除吗？输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何人。"); return; }

var result = await http.GetFromJsonAsync<JsonNode>($"user/delete?access_token={syncToken}&userid={id}");
Console.WriteLine(result!.ToJsonString());
