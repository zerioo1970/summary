// Ch29Demo\Program.cs（练习 1 参考答案：建「华南区」，再在它下面建两个办事处）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 写入接口用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// 新建一个部门，成功返回新 ID，失败打印返回并返回 0
async Task<int> Create(string name, int parentId)
{
    var resp = await http.PostAsJsonAsync($"department/create?access_token={syncToken}", new { name, parentid = parentId });
    var json = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)json!["errcode"]! != 0) { Console.WriteLine($"新建「{name}」失败：{json.ToJsonString()}"); return 0; }
    Console.WriteLine($"新建「{name}」成功，ID {json["id"]}，上级 {parentId}");
    return (int)json["id"]!;
}

// ① 先建上级，拿到它的 ID
int southId = await Create("华南区", 1);
if (southId == 0) return;

// ② 下级的 parentid 用上一步返回的 ID，不要写死数字
await Create("广州办事处", southId);
await Create("深圳办事处", southId);

// ③ simplelist 带 id，只看华南区这一支
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}&id={southId}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
Console.WriteLine($"部门 {southId} 这一支共 {list["department_id"]!.AsArray().Count} 个部门：");
foreach (var d in list["department_id"]!.AsArray())
    Console.WriteLine($"  部门 {d!["id"]}\t上级 {d["parentid"]}");
