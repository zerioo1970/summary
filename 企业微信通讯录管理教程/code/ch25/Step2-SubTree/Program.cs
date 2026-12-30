// Ch25Demo\Program.cs（第 2 步：只取一个部门和它下面的部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 部门 ID 列表用通讯录同步的 Secret 能取到全部部门（25.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 带上 id：返回这个部门自己，加上它下面所有层级的部门
int rootId = 3;   // 示例企业里的「华东区」
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}&id={rootId}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

var depts = list["department_id"]!.AsArray();
Console.WriteLine($"部门 {rootId} 及其下级共 {depts.Count} 个部门：");
foreach (var d in depts)
{
    // ② 部门自己的那一项，parentid 是它的上级，不是 rootId
    string mark = (int)d!["id"]! == rootId ? "（本部门）" : "";
    Console.WriteLine($"部门 {d["id"]}\t上级 {d["parentid"]}\torder {d["order"]}{mark}");
}
