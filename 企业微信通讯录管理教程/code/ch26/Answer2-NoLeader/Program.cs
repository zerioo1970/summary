// Ch26Demo\Program.cs（练习 2 参考答案：找出没有设置负责人的部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部部门 ID 用它（第 25 章）
string appSecret = "自建应用的Secret";       // 读部门详情用它（26.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

var noLeader = new List<string>();
foreach (var d in list["department_id"]!.AsArray())
{
    int id = (int)d!["id"]!;
    var json = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)json!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{json.ToJsonString()}"); continue; }

    var dept = json["department"]!;
    // 负责人数组是空的，就是没设置负责人
    if (dept["department_leader"]!.AsArray().Count == 0)
        noLeader.Add($"{id} {dept["name"]}");
}

Console.WriteLine($"没有设置负责人的部门共 {noLeader.Count} 个：");
foreach (var x in noLeader)
    Console.WriteLine(x);
