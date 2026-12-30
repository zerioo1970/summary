// Ch30Demo\Program.cs（第 1 步：把「华东区」改名为「华东大区」，再读名称确认）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 修改部门是写入接口，用它（30.2）
string appSecret = "自建应用的Secret";       // 读部门名称用它（第 26 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 两个 Secret 各换一个 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

int deptId = 3;
await ShowDept("修改前");

// ② 只传 id 和要改的 name。没传的 parentid、order 不变
var resp = await http.PostAsJsonAsync($"department/update?access_token={syncToken}", new { id = deptId, name = "华东大区" });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

await ShowDept("修改后");

// 用自建应用的 token 读部门详情（第 26 章）
async Task ShowDept(string title)
{
    var json = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={deptId}");
    if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }
    var d = json["department"]!;
    Console.WriteLine($"{title}：ID {d["id"]}  名称={d["name"]}  上级={d["parentid"]}  order={d["order"]}");
}
