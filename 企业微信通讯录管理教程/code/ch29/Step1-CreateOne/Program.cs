// Ch29Demo\Program.cs（第 1 步：在根部门下新建「华南区」，再用 simplelist 确认）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 新增部门是写入接口，只能用通讯录同步的 Secret（29.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 只传两个必填字段：名称和上级部门。id 不传，由企业微信生成
var resp = await http.PostAsJsonAsync($"department/create?access_token={syncToken}", new { name = "华南区", parentid = 1 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 返回里的 id 就是新部门的 ID，以后改它、删它、往里加人都靠这个数字
int newId = (int)result["id"]!;
Console.WriteLine($"新部门的 ID：{newId}");

// ④ 用第 25 章的 simplelist 确认新部门已经在组织架构里（同一个 Secret 就能调）
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
foreach (var d in list["department_id"]!.AsArray())
{
    string mark = (int)d!["id"]! == newId ? "\t← 新建的" : "";
    Console.WriteLine($"部门 {d["id"]}\t上级 {d["parentid"]}\torder {d["order"]}{mark}");
}
