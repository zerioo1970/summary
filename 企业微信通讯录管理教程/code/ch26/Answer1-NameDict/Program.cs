// Ch26Demo\Program.cs（练习 1 参考答案：建「部门 ID → 名称」字典）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部部门 ID 用它（第 25 章）
string appSecret = "自建应用的Secret";       // 读部门名称用它（26.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 两个 Secret 各换一个 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② 第 25 章：取全部部门 ID
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

// ③ 逐个读名称，放进字典。读不到的部门打印出来，不放进字典
var deptNames = new Dictionary<int, string>();
foreach (var d in list["department_id"]!.AsArray())
{
    int id = (int)d!["id"]!;
    var json = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)json!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{json.ToJsonString()}"); continue; }
    deptNames[id] = (string)json["department"]!["name"]!;
}

Console.WriteLine($"字典里共 {deptNames.Count} 个部门：");
foreach (var (id, name) in deptNames)
    Console.WriteLine($"{id} → {name}");

// ④ 用法：拿成员的部门号查名称。查不到时 GetValueOrDefault 返回第二个参数，不抛异常
Console.WriteLine($"部门 4 的名称：{deptNames.GetValueOrDefault(4, "（未知部门）")}");
Console.WriteLine($"部门 99 的名称：{deptNames.GetValueOrDefault(99, "（未知部门）")}");
