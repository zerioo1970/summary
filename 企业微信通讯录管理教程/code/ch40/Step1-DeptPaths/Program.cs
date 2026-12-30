// Ch40Demo\Program.cs（第 1 步：读全部部门，建「完整路径 → 部门 ID」字典）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取部门 ID 用它（第 25 章）
string appSecret = "自建应用的Secret";       // 读部门名称用它（第 26 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 第 25 章：全部部门的 ID 和上级
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var parentOf = new Dictionary<int, int>();
foreach (var d in list["department_id"]!.AsArray())
    parentOf[(int)d!["id"]!] = (int)d["parentid"]!;

// ② 第 26 章：每个部门的名称。读不到名称就拼不出路径，直接停下
var deptNames = new Dictionary<int, string>();
foreach (int id in parentOf.Keys)
{
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{dj.ToJsonString()}"); return; }
    deptNames[id] = (string)dj["department"]!["name"]!;
}

// ③ 第 28 章练习 1：从一级部门开始的完整路径，根部门（公司名）不写进去
int rootId = parentOf.First(p => p.Value == 0).Key;
string FullPath(int id) =>
    parentOf[id] == rootId ? deptNames[id] : FullPath(parentOf[id]) + "/" + deptNames[id];

// ④ 「完整路径 → 部门 ID」字典。根部门用公司名做键；每条路径前面加上公司名也能找到
string rootName = deptNames[rootId];
var pathToId = new Dictionary<string, int> { [rootName] = rootId };
foreach (int id in parentOf.Keys.Where(id => id != rootId))
{
    pathToId[FullPath(id)] = id;
    pathToId[rootName + "/" + FullPath(id)] = id;
}

foreach (var (path, id) in pathToId.OrderBy(p => p.Value))
    Console.WriteLine($"{path}\t→ {id}");

// ⑤ 二级以下部门的名称。表格里只写一个名字、又和它们重名时，分不清要的是哪个（40.2）
var deepNames = parentOf.Keys.Where(id => id != rootId && parentOf[id] != rootId)
    .Select(id => deptNames[id]).ToHashSet();
Console.WriteLine("只写一个名字时会分不清的部门名称：" + string.Join("、", deepNames));
