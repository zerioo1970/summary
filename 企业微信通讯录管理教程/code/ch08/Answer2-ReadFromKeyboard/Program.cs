// Ch08Demo\Program.cs（练习 2 参考答案：从键盘输入要改的内容，直接回车表示不改）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // user/get 以外的接口用它；真实企业里 user/get 要用自建应用的 Secret（第 14 章）
string userId = "lisi";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ReadLine 在输入结束时返回 null，?? "" 把它当成直接回车；Trim 去掉误输入的空格
Console.Write("新职务（直接回车不改）：");
string newPosition = (Console.ReadLine() ?? "").Trim();
Console.Write("新手机号（直接回车不改）：");
string newMobile = (Console.ReadLine() ?? "").Trim();

var body = new JsonObject { ["userid"] = userId };
if (newPosition != "") body["position"] = newPosition;
if (newMobile != "") body["mobile"] = newMobile;

// 除了 userid 什么都没填，就不用发请求了
if (body.Count == 1)
{
    Console.WriteLine("没有要修改的内容");
    return;
}
Console.WriteLine($"请求体：{body.ToJsonString()}");

var resp = await http.PostAsJsonAsync($"user/update?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString()}");
if ((int)result["errcode"]! != 0) return;

var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={userId}");
Console.WriteLine($"修改后：职务 {(string)user!["position"]!}，手机 {(string)user["mobile"]!}");
