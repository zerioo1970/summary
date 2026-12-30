// Ch08Demo\Program.cs（练习 1 参考答案：直属上级是字符串数组，有值才传）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // user/get 以外的接口用它；真实企业里 user/get 要用自建应用的 Secret（第 14 章）

string userId = "lisi";
string newPosition = "";                  // 空字符串表示不改
string[] newLeaders = { "zhangsan" };     // 空数组表示不改

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var body = new JsonObject { ["userid"] = userId };
if (newPosition != "") body["position"] = newPosition;

// 字符串数组和数字数组的写法一样：逐个 Add 进 JsonArray
if (newLeaders.Length > 0)
{
    var leaders = new JsonArray();
    foreach (var l in newLeaders)
        leaders.Add(l);
    body["direct_leader"] = leaders;
}
Console.WriteLine($"请求体：{body.ToJsonString()}");

var resp = await http.PostAsJsonAsync($"user/update?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString()}");
if ((int)result["errcode"]! != 0) return;

var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={userId}");
Console.WriteLine($"修改后：职务 {(string)user!["position"]!}，直属上级 {user["direct_leader"]!.ToJsonString()}");
