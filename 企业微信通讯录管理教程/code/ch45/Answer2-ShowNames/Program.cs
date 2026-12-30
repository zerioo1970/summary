// Ch45Demo\Program.cs（练习 2 参考答案：预览时用自建应用读出部门名称，列出改名的部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // simplelist 用它
string appSecret = "自建应用的Secret";    // department/get 读名称用它（第 26 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var depts = new[]
{
    (Name: "示例科技有限公司", Id: 1, ParentId: 0, Order: 0),
    (Name: "销售部", Id: 2, ParentId: 1, Order: 0),
    (Name: "华东大区", Id: 3, ParentId: 1, Order: 99998500),
    (Name: "市场部", Id: 5, ParentId: 1, Order: 0),
};

// ① 现有部门 ID（通讯录同步）
var sl = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)sl!["errcode"]! != 0) { Console.WriteLine(sl.ToJsonString()); return; }
var currentIds = sl["department_id"]!.AsArray().Select(d => (int)d!["id"]!).ToHashSet();

// ② 文件里每个已存在的部门，用 department/get 读出现在的名称，和文件对比
foreach (var d in depts)
{
    if (!currentIds.Contains(d.Id)) { Console.WriteLine($"部门 {d.Id}：新建「{d.Name}」"); continue; }
    var g = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={d.Id}");
    if ((int)g!["errcode"]! != 0) { Console.WriteLine($"部门 {d.Id}：读名称失败 {g.ToJsonString()}"); continue; }
    string oldName = (string)g["department"]!["name"]!;
    Console.WriteLine(oldName == d.Name ? $"部门 {d.Id}：名称不变「{d.Name}」" : $"部门 {d.Id}：改名「{oldName}」→「{d.Name}」");
}
