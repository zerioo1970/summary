// Ch25Demo\Program.cs（第 1 步：取全部部门，先看原始 JSON）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 部门 ID 列表用通讯录同步的 Secret 能取到全部部门（25.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② department/simplelist 是 GET 请求；不带 id 参数，取全部部门
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
Console.WriteLine(list.ToJsonString());

// ③ 每一项只有 3 个数字：部门 ID、上级部门 ID、排序值。没有部门名称
var depts = list["department_id"]!.AsArray();
foreach (var d in depts)
    Console.WriteLine($"部门 {d!["id"]}\t上级 {d["parentid"]}\torder {d["order"]}");
Console.WriteLine($"共 {depts.Count} 个部门");
