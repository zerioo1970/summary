// Ch27Demo\Program.cs（第 2 步：输出成对齐的表格，并统计请求次数和用时）
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取 ID 用它：user/list_id、department/simplelist
string appSecret = "自建应用的Secret";       // 读详情用它：user/get、department/get

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var watch = Stopwatch.StartNew();
int requests = 0;   // 每发一个请求加 1，用来估算人多时的用时

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}"); requests++;
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}"); requests++;
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var deptList = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}"); requests++;
if ((int)deptList!["errcode"]! != 0) { Console.WriteLine(deptList.ToJsonString()); return; }

var deptNames = new Dictionary<int, string>();
foreach (var d in deptList["department_id"]!.AsArray())
{
    int id = (int)d!["id"]!;
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}"); requests++;
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{dj.ToJsonString()}"); continue; }
    deptNames[id] = (string)dj["department"]!["name"]!;
}

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 }); requests++;
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// ① 先把每一行放进列表，全部读完再输出，这样才知道每列要多宽
var rows = new List<string[]> { new[] { "账号", "姓名", "部门", "手机号" } };
var failed = new List<string>();
foreach (var userId in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}"); requests++;
    if ((int)u!["errcode"]! != 0) { failed.Add($"{userId}：{u["errcode"]} {u["errmsg"]}"); continue; }

    var deptText = string.Join("、", u["department"]!.AsArray()
        .Select(x => (int)x!)
        .Select(id => deptNames.GetValueOrDefault(id, $"部门{id}")));
    rows.Add(new[] { (string)u["userid"]!, (string)u["name"]!, deptText, (string?)u["mobile"] ?? "" });
}

// ② 控制台里一个汉字占两个英文字母的宽度，PadRight 按字符数补空格会对不齐，所以自己算显示宽度
int Width(string s) => s.Sum(c => c > 0x7F ? 2 : 1);
string Pad(string s, int w) => s + new string(' ', w - Width(s));

int[] widths = Enumerable.Range(0, 4).Select(i => rows.Max(r => Width(r[i]))).ToArray();
foreach (var r in rows)
    Console.WriteLine(string.Join("  ", r.Select((cell, i) => Pad(cell, widths[i]))).TrimEnd());

Console.WriteLine($"共 {userIds.Count} 人，成功 {userIds.Count - failed.Count} 人，失败 {failed.Count} 人");
foreach (var f in failed)
    Console.WriteLine("失败：" + f);
Console.WriteLine($"请求 {requests} 次，用时 {watch.Elapsed.TotalSeconds:F1} 秒");
