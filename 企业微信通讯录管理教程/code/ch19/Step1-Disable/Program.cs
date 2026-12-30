// Ch19Demo\Program.cs（第 1 步：禁用一个成员）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 改通讯录只能用它（第 3 章）
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取两个 access_token：通讯录同步的用来改，自建应用的用来读（第 14 章）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

string userId = "zhangsan";

// ② 禁用前读一次状态
var before = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
Console.WriteLine($"禁用前：{before["name"]}  status={before["status"]}（{StatusText((int)before["status"]!)}）");

// ③ 禁用就是 user/update 只传一个 enable = 0
var resp = await http.PostAsJsonAsync($"user/update?access_token={syncToken}", new { userid = userId, enable = 0 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ④ user/get 不返回 enable，要看 status
var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
Console.WriteLine($"禁用后：{after!["name"]}  status={after["status"]}（{StatusText((int)after["status"]!)}）  部门={after["department"]!.ToJsonString()}  手机={after["mobile"]}");

// status 的含义见官方文档「读取成员」
static string StatusText(int status) => status switch
{
    1 => "已激活",
    2 => "已禁用",
    4 => "未激活",
    5 => "退出企业",
    _ => "未知",
};
