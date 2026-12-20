// Ch04ADemo\Program.cs（练习 1 参考答案：syncToken 取部门 ID，appToken 读部门名称）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // department/simplelist 用它
string appSecret = "自建应用的Secret";       // department/get 用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 部门 ID 列表：只有 ID 和上级，用 syncToken（第 25 章）
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine("department/simplelist 失败：" + list.ToJsonString()); return; }

// ② 逐个读部门名称：department/get 用 appToken（第 26 章）
foreach (var d in list["department_id"]!.AsArray())
{
    int id = (int)d!["id"]!;
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"部门 {id}：读取失败 {dj["errcode"]}"); continue; }
    Console.WriteLine($"部门 {id}：{dj["department"]!["name"]}（上级 {d["parentid"]}）");
}
