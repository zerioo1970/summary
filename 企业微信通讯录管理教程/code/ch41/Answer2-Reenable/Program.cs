// Ch41Demo\Program.cs（练习 2 参考答案：表格里有、企业微信里是禁用的人，确认后重新启用）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部账号、启用（user/update）用它
string appSecret = "自建应用的Secret";       // 读姓名和状态（user/get）用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var inExcel = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
using (var workbook = new XLWorkbook("员工.xlsx"))
{
    foreach (var row in workbook.Worksheet(1).RowsUsed().Skip(1))
    {
        string userId = row.Cell(1).GetString().Trim();
        if (userId != "") inExcel.Add(userId);
    }
}
if (inExcel.Count == 0) { Console.WriteLine("表格里一个员工ID 都没有读到，程序停止"); return; }

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var inWecom = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!)
    .ToHashSet(StringComparer.OrdinalIgnoreCase);

// ① 这次是交集：表格里有、企业微信里也有。逐个读 status，只挑出已禁用（2）的
var toEnable = new List<string>();
foreach (var userId in inWecom.Where(id => inExcel.Contains(id)))
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0) { Console.WriteLine($"  {userId}\t读不到状态：{u["errcode"]}，跳过"); continue; }
    if ((int)u["status"]! != 2) continue;
    Console.WriteLine($"  {userId}\t{u["name"]}\t已禁用，表格里有 → 将启用");
    toEnable.Add(userId);
}
if (toEnable.Count == 0) { Console.WriteLine("表格里的人都没有被禁用"); return; }

// ② 启用也要确认：表格里有可能是人事忘了删的离职员工
Console.Write($"以上 {toEnable.Count} 人会被重新启用。输入 y 确认：");
string answer = Console.ReadLine()?.Trim() ?? "";
Console.WriteLine();
if (!answer.Equals("y", StringComparison.OrdinalIgnoreCase)) { Console.WriteLine("已取消"); return; }

// ③ enable = 1（第 19 章），再读一次 status
foreach (var userId in toEnable)
{
    var r = await (await http.PostAsJsonAsync($"user/update?access_token={syncToken}", new { userid = userId, enable = 1 }))
        .Content.ReadFromJsonAsync<JsonNode>();
    if ((int)r!["errcode"]! != 0) { Console.WriteLine($"  {userId}\t启用失败，{r["errcode"]}"); continue; }
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    Console.WriteLine($"  {userId}\t已启用，status={u!["status"]}");
}
