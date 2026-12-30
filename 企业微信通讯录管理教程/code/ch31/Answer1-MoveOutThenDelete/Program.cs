// Ch31Demo\Program.cs（练习 1 参考答案：先把赵六移出部门 4，再删除部门 4）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 改成员、删部门、读 ID 都用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

int deptId = 4;

// ① 用 user/list_id 找出部门 4 里有哪些人（第 13 章），以及每个人还在哪些部门
var users = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var usersJson = await users.Content.ReadFromJsonAsync<JsonNode>();
if ((int)usersJson!["errcode"]! != 0) { Console.WriteLine(usersJson.ToJsonString()); return; }
var records = usersJson["dept_user"]!.AsArray()
    .Select(x => (UserId: (string)x!["userid"]!, Dept: (int)x["department"]!)).ToList();
var inDept = records.Where(r => r.Dept == deptId).Select(r => r.UserId).Distinct().ToList();
Console.WriteLine($"部门 {deptId} 里有 {inDept.Count} 人：{string.Join("、", inDept)}");

// ② 逐个移走：department 会被整体替换（第 18 章），所以传「去掉部门 4 以后剩下的部门」
foreach (var userId in inDept)
{
    var rest = records.Where(r => r.UserId == userId && r.Dept != deptId).Select(r => r.Dept).ToList();
    if (rest.Count == 0) rest.Add(1);   // 只在部门 4 的人，放到根部门，不能让他没有部门
    var resp = await http.PostAsJsonAsync($"user/update?access_token={syncToken}", new { userid = userId, department = rest });
    var json = await resp.Content.ReadFromJsonAsync<JsonNode>();
    Console.WriteLine($"{userId} 改到部门 [{string.Join(",", rest)}]：{json!.ToJsonString()}");
    if ((int)json["errcode"]! != 0) return;
}

// ③ 部门空了，再删
var result = await http.GetFromJsonAsync<JsonNode>($"department/delete?access_token={syncToken}&id={deptId}");
Console.WriteLine($"删除部门 {deptId}：{result!.ToJsonString()}");
if ((int)result["errcode"]! != 0) return;

// ④ 确认：simplelist 里没有部门 4
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
var ids = list!["department_id"]!.AsArray().Select(d => (int)d!["id"]!);
Console.WriteLine($"现在的部门：{string.Join(",", ids)}");
