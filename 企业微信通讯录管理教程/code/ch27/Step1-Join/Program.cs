// Ch27Demo\Program.cs（第 1 步：四个接口串起来，输出每个人的账号、姓名、部门名称、手机号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取 ID 用它：user/list_id、department/simplelist
string appSecret = "自建应用的Secret";       // 读详情用它：user/get、department/get

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 两个 Secret 各换一个 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② 第 25、26 章：先把全部部门的名称读进字典
var deptList = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)deptList!["errcode"]! != 0) { Console.WriteLine(deptList.ToJsonString()); return; }

var deptNames = new Dictionary<int, string>();
foreach (var d in deptList["department_id"]!.AsArray())
{
    int id = (int)d!["id"]!;
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{dj.ToJsonString()}"); continue; }
    deptNames[id] = (string)dj["department"]!["name"]!;
}

// ③ 第 13 章：取全部账号并去重
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// ④ 第 14 章：逐个读详情。读某个人失败时记下来，接着读下一个
var failed = new List<string>();
foreach (var userId in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0)
    {
        failed.Add($"{userId}：{u["errcode"]} {u["errmsg"]}");
        continue;
    }

    // ⑤ 把部门 ID 换成名称：查字典，查不到就显示 ID，几个部门用顿号连起来
    var deptText = string.Join("、", u["department"]!.AsArray()
        .Select(x => (int)x!)
        .Select(id => deptNames.GetValueOrDefault(id, $"部门{id}")));

    // 新建的自建应用读不到手机号（第 14 章 14.2），这时显示空白
    string mobile = (string?)u["mobile"] ?? "";
    Console.WriteLine($"{u["userid"]}\t{u["name"]}\t{deptText}\t{mobile}");
}

// ⑥ 最后统一报告失败名单
Console.WriteLine($"共 {userIds.Count} 人，成功 {userIds.Count - failed.Count} 人，失败 {failed.Count} 人");
foreach (var f in failed)
    Console.WriteLine("失败：" + f);
