// Ch20Demo\Program.cs（第 2 步：删除前先显示是谁，输入 y 才删）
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

string userId = "lisi";

// ② 先读出这个人，让操作的人看清楚要删的是谁；账号不存在在这里就停下
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
Console.WriteLine($"即将删除：{user["name"]}（{user["userid"]}）  职务={user["position"]}  手机={user["mobile"]}  部门={user["department"]!.ToJsonString()}");
Console.WriteLine("删除后不能恢复，成员的信息和消息记录都会被清除。");

// ③ 只有输入 y（或 Y）才继续；直接回车、输入 n 或别的内容都算取消
Console.Write("确定要删除吗？输入 y 确认：");
string? answer = Console.ReadLine();
if (answer?.Trim().ToLower() != "y")
{
    Console.WriteLine("已取消，没有删除任何人。");
    return;
}

// ④ 删除
var result = await http.GetFromJsonAsync<JsonNode>($"user/delete?access_token={syncToken}&userid={userId}");
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

var check = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
Console.WriteLine($"删除后再读 {userId}：errcode={check!["errcode"]}");
