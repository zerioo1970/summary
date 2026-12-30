// Ch45Demo\Program.cs（第 1 步：提交全量覆盖部门之前，先列出会新建、移动、删除哪些部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // simplelist、list_id 用通讯录同步的 Secret 就能调（第 13、25 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 以它为准的组织架构。部门 4「华东区/销售部」撤销了，不在里面；排序 0 表示不改排序
var depts = new[]
{
    (Name: "示例科技有限公司", Id: 1, ParentId: 0, Order: 0),
    (Name: "销售部", Id: 2, ParentId: 1, Order: 0),
    (Name: "华东大区", Id: 3, ParentId: 1, Order: 99998500),   // 改名，并调整排序
    (Name: "市场部", Id: 5, ParentId: 1, Order: 0),            // 新部门
};

// ② 企业微信里现在的部门（第 25 章）：只有 ID、上级、排序，没有名称
var sl = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)sl!["errcode"]! != 0) { Console.WriteLine(sl.ToJsonString()); return; }
var current = sl["department_id"]!.AsArray()
    .ToDictionary(d => (int)d!["id"]!, d => (ParentId: (int)d!["parentid"]!, Order: (int)d["order"]!));

// ③ 每个部门有几个人（第 13 章的 dept_user，按部门数记录条数）
var lr = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var list = await lr.Content.ReadFromJsonAsync<JsonNode>();
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var members = list["dept_user"]!.AsArray().GroupBy(x => (int)x!["department"]!).ToDictionary(g => g.Key, g => g.Count());

// ④ 文件里的部门：新建，或者对比上级、排序
foreach (var d in depts)
{
    if (!current.TryGetValue(d.Id, out var c)) { Console.WriteLine($"新建　部门 {d.Id}「{d.Name}」，上级 {d.ParentId}"); continue; }
    var changes = new List<string>();
    if (c.ParentId != d.ParentId) changes.Add($"上级 {c.ParentId} → {d.ParentId}");
    if (d.Order != 0 && c.Order != d.Order) changes.Add($"排序 {c.Order} → {d.Order}");
    Console.WriteLine($"保留　部门 {d.Id}「{d.Name}」{(changes.Count > 0 ? "，" + string.Join("，", changes) : "")}");
}

// ⑤ 文件里没有的部门：没有成员、没有子部门才删除；否则暂不删除（文档 90982）
var inFile = depts.Select(d => d.Id).ToHashSet();
foreach (var id in current.Keys.Where(id => !inFile.Contains(id)))
{
    var subs = current.Where(c => c.Value.ParentId == id).Select(c => c.Key).ToList();
    if (members.ContainsKey(id))
        Console.WriteLine($"暂不删除　部门 {id}：还有 {members[id]} 人，把人移出这个部门后才会删除");
    else if (subs.Count > 0)
        Console.WriteLine($"暂不删除　部门 {id}：下面还有子部门 {string.Join("、", subs)}，子部门删掉后才会删除");
    else
        Console.WriteLine($"删除　部门 {id}：没有成员，也没有子部门");
}
Console.WriteLine("部门名称有没有改，simplelist 看不出来（它不返回名称），要用自建应用调 department/get（练习 2）");
