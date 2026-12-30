// Ch27Demo\Program.cs（练习参考答案：保存成 CSV，用 Excel 打开）
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取 ID 用它：user/list_id、department/simplelist
string appSecret = "自建应用的Secret";       // 读详情用它：user/get、department/get

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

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

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// CSV 里一个格子含逗号或双引号时，要用双引号包起来，里面的双引号写两次
string Csv(string s) => s.Contains(',') || s.Contains('"') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

var lines = new List<string> { "账号,姓名,部门,手机号" };
var failed = new List<string>();
foreach (var userId in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0) { failed.Add($"{userId}：{u["errcode"]} {u["errmsg"]}"); continue; }
    var deptText = string.Join("、", u["department"]!.AsArray()
        .Select(x => (int)x!)
        .Select(id => deptNames.GetValueOrDefault(id, $"部门{id}")));
    string[] cells = { (string)u["userid"]!, (string)u["name"]!, deptText, (string?)u["mobile"] ?? "" };
    lines.Add(string.Join(",", cells.Select(Csv)));
}

// new UTF8Encoding(true)：文件开头写 3 个字节 EF BB BF（BOM），Excel 看到它才按 UTF-8 打开
File.WriteAllLines("members.csv", lines, new UTF8Encoding(true));

Console.WriteLine($"已保存 {lines.Count - 1} 人到 {Path.GetFullPath("members.csv")}");
foreach (var f in failed)
    Console.WriteLine("失败：" + f);

// 检查文件开头的字节，确认 BOM 写进去了
var head = File.ReadAllBytes("members.csv").Take(6).ToArray();
Console.WriteLine($"文件开头 6 个字节：{BitConverter.ToString(head)}");
