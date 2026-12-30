// Ch30Demo\Program.cs（第 3 步：改 order，让「华东区」排到「销售部」前面）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 修改部门和读部门 ID 都用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

await ShowOrder("修改前");

// ② 销售部的 order 是 99999000，华东区改成比它大的数就排到前面
var resp = await http.PostAsJsonAsync($"department/update?access_token={syncToken}", new { id = 3, order = 99999500 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

await ShowOrder("修改后");

// 根部门的直接下级，按 order 从大到小排，就是后台的显示顺序
async Task ShowOrder(string title)
{
    var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
    if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
    var top = list["department_id"]!.AsArray()
        .Where(d => (int)d!["parentid"]! == 1)
        .OrderByDescending(d => (long)d!["order"]!)
        .Select(d => $"部门 {d!["id"]}（order {d["order"]}）");
    Console.WriteLine($"{title}：{string.Join(" → ", top)}");
}
