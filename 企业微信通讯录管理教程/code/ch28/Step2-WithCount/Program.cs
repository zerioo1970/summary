// Ch28Demo\Program.cs（第 2 步：每个部门后面显示人数）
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

// ① 第 13 章练习 1：每条「人-部门」记录算一人，按部门分组数条数，得到每个部门的直属人数
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
var counts = page["dept_user"]!.AsArray()
    .GroupBy(x => (int)x!["department"]!)
    .ToDictionary(g => g.Key, g => g.Count());

void Print(int id, int level)
{
    // ② 没有人的部门在 counts 里没有记录，GetValueOrDefault 返回 0
    string name = deptNames.GetValueOrDefault(id, $"部门{id}");
    Console.WriteLine($"{new string(' ', level * 2)}{name}（{counts.GetValueOrDefault(id)} 人）");
    foreach (var child in depts.Where(d => d.ParentId == id).OrderByDescending(d => d.Order))
        Print(child.Id, level + 1);
}

var ids = depts.Select(d => d.Id).ToHashSet();
foreach (var root in depts.Where(d => !ids.Contains(d.ParentId)).OrderByDescending(d => d.Order))
    Print(root.Id, 0);
Console.WriteLine("人数只算直接在这个部门的人，不含下级部门");
