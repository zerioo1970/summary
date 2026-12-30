// Ch22Demo\Program.cs（第 2 步：按人、部门、标签邀请，检查哪些无效）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 本教程统一用「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 三种范围可以一起传：账号是字符串，部门 ID 和标签 ID 是数字。
//    nobody、部门 99、标签 99 在示例企业里不存在，故意放进来看返回
var body = new
{
    user = new[] { "lisi", "nobody" },
    party = new[] { 2, 99 },
    tag = new[] { 2, 99 }
};
var resp = await http.PostAsJsonAsync($"batch/invite?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ③ errcode 是 0 只说明请求被接受了；无效的部分放在这三个数组里，要逐个看
//    数组可能是空的，也可能干脆没有这个字段，两种情况都按「没有无效的」处理
var badUsers = result["invaliduser"]?.AsArray() ?? new JsonArray();
var badParties = result["invalidparty"]?.AsArray() ?? new JsonArray();
var badTags = result["invalidtag"]?.AsArray() ?? new JsonArray();

if (badUsers.Count + badParties.Count + badTags.Count == 0)
{
    Console.WriteLine("邀请已提交，没有无效的账号、部门、标签");
    return;
}
Console.WriteLine("邀请已提交，但下面这些没有邀请到：");
foreach (var u in badUsers) Console.WriteLine($"  账号 {u}");
foreach (var p in badParties) Console.WriteLine($"  部门 {p}");
foreach (var t in badTags) Console.WriteLine($"  标签 {t}");
