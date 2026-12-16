// Ch13Demo\Program.cs（练习 1 参考答案：统计每个部门有多少人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 这次要的是「部门 → 人数」，所以每条记录的部门号都要留下，不去重
var deptIds = new List<int>();
string cursor = "";
do
{
    var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { cursor, limit = 10000 });
    var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

    foreach (var item in page["dept_user"]!.AsArray())
        deptIds.Add((int)item!["department"]!);

    cursor = (string?)page["next_cursor"] ?? "";
} while (cursor != "");

// 一条记录就是「一个人在一个部门」，按部门分组数条数就是这个部门的人数
foreach (var g in deptIds.GroupBy(id => id).OrderBy(g => g.Key))
    Console.WriteLine($"部门 {g.Key}：{g.Count()} 人");
