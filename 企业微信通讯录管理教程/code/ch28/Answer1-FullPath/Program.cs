// Ch28Demo\Program.cs（练习 1 参考答案：输出每个部门的完整路径）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部部门 ID 用它（第 25 章）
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

// 每个部门的上级，用来从下往上找
var parentOf = depts.ToDictionary(d => d.Id, d => d.ParentId);

// 往上一直找到根部门为止。根部门（公司名）不写进路径，路径从一级部门开始
string FullPath(int id)
{
    string name = deptNames.GetValueOrDefault(id, $"部门{id}");
    int parent = parentOf[id];
    if (!parentOf.ContainsKey(parent) || parentOf[parent] == 0)   // 上级是根部门，或者上级不在列表里
        return name;
    return FullPath(parent) + "/" + name;
}

foreach (var d in depts.Where(d => d.ParentId != 0))   // 根部门自己没有路径
    Console.WriteLine($"{d.Id}\t{FullPath(d.Id)}");
