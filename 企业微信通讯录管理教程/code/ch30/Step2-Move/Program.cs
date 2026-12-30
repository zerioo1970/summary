// Ch30Demo\Program.cs（第 2 步：把「华东区」整个移到「销售部」下面）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 修改部门和读部门 ID 都用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

await ShowParents("移动前");

// ② 只传 id 和新的 parentid。华东区下面的部门、华东区里的人都不用动
var resp = await http.PostAsJsonAsync($"department/update?access_token={syncToken}", new { id = 3, parentid = 2 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

await ShowParents("移动后");

// 用 simplelist 列出每个部门的上级（第 25 章）
async Task ShowParents(string title)
{
    var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
    if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
    var pairs = list["department_id"]!.AsArray().Select(d => $"{d!["id"]}←{d["parentid"]}");
    Console.WriteLine($"{title}（部门←上级）：{string.Join("  ", pairs)}");
}
