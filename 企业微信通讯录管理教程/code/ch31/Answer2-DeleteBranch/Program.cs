// Ch31Demo\Program.cs（练习 2 参考答案：从下往上删除一整支空部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 建部门、删部门、读 ID 都用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 准备一支三层的空部门：华南区 → 广州办事处 → 天河小组（第 29 章）。真实企业里删掉这一段，直接填 rootId
async Task<int> Create(string name, int parentId)
{
    var resp = await http.PostAsJsonAsync($"department/create?access_token={syncToken}", new { name, parentid = parentId });
    var json = await resp.Content.ReadFromJsonAsync<JsonNode>();
    return (int)json!["errcode"]! == 0 ? (int)json["id"]! : 0;
}
int rootId = await Create("华南区", 1);
int gz = await Create("广州办事处", rootId);
await Create("天河小组", gz);
await Create("深圳办事处", rootId);

// ② 取这一支的全部部门，建「部门 ID → 上级 ID」
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}&id={rootId}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var parentOf = list["department_id"]!.AsArray().ToDictionary(d => (int)d!["id"]!, d => (int)d!["parentid"]!);

// ③ 递归：先删完所有下级，再删自己
async Task<bool> DeleteBranch(int id)
{
    foreach (int child in parentOf.Where(p => p.Value == id).Select(p => p.Key))
        if (!await DeleteBranch(child)) return false;    // 下级删不掉，自己也就删不掉，停下
    var result = await http.GetFromJsonAsync<JsonNode>($"department/delete?access_token={syncToken}&id={id}");
    Console.WriteLine($"删除部门 {id}：{result!.ToJsonString()}");
    return (int)result["errcode"]! == 0;
}

bool ok = await DeleteBranch(rootId);
Console.WriteLine(ok ? $"部门 {rootId} 这一支已全部删除" : "中途有部门删不掉，已停止");
