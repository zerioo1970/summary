// Ch41Demo\Program.cs（第 1 步：找出企业微信里有、表格里没有的人，只列出来，不改任何东西）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部账号（user/list_id）用它
string appSecret = "自建应用的Secret";       // 读姓名和状态（user/get）用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 表格里的员工ID。账号不区分大小写，集合也不区分（第 40 章 40.3）
var inExcel = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
using (var workbook = new XLWorkbook("员工.xlsx"))
{
    foreach (var row in workbook.Worksheet(1).RowsUsed().Skip(1))
    {
        string userId = row.Cell(1).GetString().Trim();
        if (userId != "") inExcel.Add(userId);
    }
}
// 一个人都没读到，多半是文件或工作表不对。这时继续下去，全公司的人都会出现在名单里
if (inExcel.Count == 0) { Console.WriteLine("表格里一个员工ID 都没有读到，程序停止"); return; }

// ② 企业微信里的全部账号（第 13 章）
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
{
    // 账号没取全，算出来的名单就不完整。这一章要据此禁用人，宁可停下
    Console.WriteLine("还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
    return;
}
var inWecom = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!)
    .ToHashSet(StringComparer.OrdinalIgnoreCase);

// ③ 集合差：企业微信里有、表格里没有
var missing = inWecom.Where(id => !inExcel.Contains(id)).ToList();
Console.WriteLine($"表格 {inExcel.Count} 人，企业微信 {inWecom.Count} 人，企业微信里有、表格里没有的 {missing.Count} 人：");

// ④ 只为这几个人读详情，拿到姓名和状态，名单才看得懂
foreach (var userId in missing)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0) { Console.WriteLine($"  {userId}\t（读不到详情：{u["errcode"]}）"); continue; }
    Console.WriteLine($"  {userId}\t{u["name"]}\tstatus={u["status"]}（{StatusText((int)u["status"]!)}）");
}

// 反过来：表格里有、企业微信里没有的，先运行第 40 章新增
var notInWecom = inExcel.Where(id => !inWecom.Contains(id)).ToList();
if (notInWecom.Count > 0)
    Console.WriteLine($"表格里有、企业微信里没有的 {notInWecom.Count} 人（请先运行第 40 章的程序）：{string.Join("、", notInWecom)}");

static string StatusText(int status) => status switch
{
    1 => "已激活",
    2 => "已禁用",
    4 => "未激活",
    5 => "退出企业",
    _ => "未知",
};
