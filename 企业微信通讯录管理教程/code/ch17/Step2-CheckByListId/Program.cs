// Ch17Demo\Program.cs（第 2 步：新增后用 user/list_id 确认人在不在）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var body = new
{
    userid = "zhouba",
    name = "周八",
    mobile = "13900000006",
    department = new[] { 2 },
    position = "销售员",
    gender = "1",
    to_invite = false
};
var resp = await http.PostAsJsonAsync($"user/create?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ① 返回里有 created_department_list，说明写了不存在的部门，企业微信自动建了部门
if (result["created_department_list"] is JsonNode created)
    Console.WriteLine("注意：自动新建了部门 " + created.ToJsonString());

// ② 用第 13 章的 user/list_id 确认：同一个 Secret 就能调，不需要自建应用
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

var mine = page["dept_user"]!.AsArray().Where(x => (string)x!["userid"]! == body.userid).ToList();
Console.WriteLine($"{body.userid} 在 {mine.Count} 个部门里：" + string.Join("、", mine.Select(x => $"部门 {x!["department"]}")));
