// Ch28Demo\Program.cs（练习 2 参考答案：人数包含下级部门，一个人只算一次）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取部门 ID、成员 ID 用它（第 13、25 章）
string appSecret = "自建应用的Secret";       // 读部门名称用它（第 26 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var depts = list["department_id"]!.AsArray()
    .Select(d => (Id: (int)d!["id"]!, ParentId: (int)d["parentid"]!, Order: (long)d["order"]!))
    .ToList();

var deptNames = new Dictionary<int, string>();
foreach (var d in depts)
{
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={d.Id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {d.Id} 失败：{dj.ToJsonString()}"); continue; }
    deptNames[d.Id] = (string)dj["department"]!["name"]!;
}

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var records = page["dept_user"]!.AsArray()
    .Select(x => (UserId: (string)x!["userid"]!, Dept: (int)x["department"]!))
    .ToList();

// 一个部门自己加上它所有层级的下级部门
List<int> SelfAndBelow(int id)
{
    var result = new List<int> { id };
    foreach (var child in depts.Where(d => d.ParentId == id))
        result.AddRange(SelfAndBelow(child.Id));
    return result;
}

void Print(int id, int level)
{
    var range = SelfAndBelow(id);
    // 赵六同时在部门 3 和部门 4，数部门 3 的总人数时只能算一次，所以按账号去重
    int total = records.Where(r => range.Contains(r.Dept)).Select(r => r.UserId).Distinct().Count();
    Console.WriteLine($"{new string(' ', level * 2)}{deptNames.GetValueOrDefault(id, $"部门{id}")}（共 {total} 人）");
    foreach (var child in depts.Where(d => d.ParentId == id).OrderByDescending(d => d.Order))
        Print(child.Id, level + 1);
}

var ids = depts.Select(d => d.Id).ToHashSet();
foreach (var root in depts.Where(d => !ids.Contains(d.ParentId)).OrderByDescending(d => d.Order))
    Print(root.Id, 0);
