// Ch17Demo\Program.cs（练习 2 参考答案：新增一个在两个部门的人，并指定主部门和负责人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// department、order、is_leader_in_dept 三个数组个数必须一样，按位置对应（第 14 章 14.4）
var body = new
{
    userid = "zhouba",
    name = "周八",
    mobile = "13900000006",
    department = new[] { 2, 4 },        // 部门 2「销售部」和部门 4「华东区/销售部」
    order = new[] { 0, 0 },
    is_leader_in_dept = new[] { 0, 1 }, // 在部门 4 是负责人
    main_department = 4,                // 主部门是部门 ID，不是下标
    position = "华东销售主管",
    to_invite = false
};
var resp = await http.PostAsJsonAsync($"user/create?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
foreach (var x in page["dept_user"]!.AsArray().Where(x => (string)x!["userid"]! == body.userid))
    Console.WriteLine($"{x!["userid"]}\t部门 {x["department"]}");
