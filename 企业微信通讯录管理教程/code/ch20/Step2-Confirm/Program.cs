// Ch20Demo\Program.cs（第 2 步：删除前先显示是谁，输入 y 才删）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

string userId = "lisi";

// ② 先读出这个人，让操作的人看清楚要删的是谁；账号不存在在这里就停下
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={userId}");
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
var result = await http.GetFromJsonAsync<JsonNode>($"user/delete?access_token={token}&userid={userId}");
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

var check = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={userId}");
Console.WriteLine($"删除后再读 {userId}：errcode={check!["errcode"]}");
