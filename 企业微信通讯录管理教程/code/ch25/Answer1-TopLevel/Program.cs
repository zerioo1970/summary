// Ch25Demo\Program.cs（练习 1 参考答案：列出一级部门，按后台的显示顺序排列）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 部门 ID 列表用通讯录同步的 Secret 能取到全部部门（25.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

// 一级部门：上级是根部门（ID 1）的部门。order 大的排在前面，所以用 OrderByDescending
var top = list["department_id"]!.AsArray()
    .Where(d => (int)d!["parentid"]! == 1)
    .OrderByDescending(d => (long)d!["order"]!)
    .ToList();

Console.WriteLine($"一级部门共 {top.Count} 个：");
foreach (var d in top)
    Console.WriteLine($"部门 {d!["id"]}\torder {d["order"]}");
