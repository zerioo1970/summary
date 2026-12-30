// Ch41Demo\Program.cs（练习 1 参考答案：禁用后把名单保存到文件，以后照着恢复）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部账号、禁用（user/update）用它
string appSecret = "自建应用的Secret";       // 读姓名和状态（user/get）用它

// 不管表格里有没有，都不禁用的人：运行程序的管理员本人、企业的创建人。
// 接口查不出谁是创建人（user/get 没有这个字段），自己写在这里，账号不区分大小写
var protectedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "zhangsan" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 表格里的员工ID（和第 1 步一样）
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

// ② 企业微信里的全部账号
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "") { Console.WriteLine("还有记录没有取到，程序停止"); return; }
var inWecom = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!)
    .ToHashSet(StringComparer.OrdinalIgnoreCase);

// ③ 集合差，再逐个读状态，分成三种：受保护的、已经禁用的、要禁用的
var toDisable = new List<string>();
var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // 账号 → 姓名，写文件用
Console.WriteLine("企业微信里有、表格里没有的人：");
foreach (var userId in inWecom.Where(id => !inExcel.Contains(id)))
{
    if (protectedIds.Contains(userId)) { Console.WriteLine($"  {userId}\t受保护（管理员或创建人），不禁用"); continue; }

    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0)
    {
        // 读不到详情（比如不在自建应用的可见范围里），状态不知道，照样列进名单，由你决定
        Console.WriteLine($"  {userId}\t（读不到姓名和状态：{u["errcode"]}）\t→ 将禁用");
        names[userId] = "";
        toDisable.Add(userId);
        continue;
    }
    if ((int)u["status"]! == 2) { Console.WriteLine($"  {userId}\t{u["name"]}\t已经是禁用，不再处理"); continue; }
    Console.WriteLine($"  {userId}\t{u["name"]}\tstatus={u["status"]}\t→ 将禁用");
    names[userId] = (string)u["name"]!;
    toDisable.Add(userId);
}

if (toDisable.Count == 0) { Console.WriteLine("没有需要禁用的人"); return; }

// ④ 先确认。只有输入 y（大小写都行）才继续，直接回车、输入别的、没有输入都算取消
Console.Write($"以上标「将禁用」的 {toDisable.Count} 人会被禁用（可以用 enable=1 恢复，第 19 章）。输入 y 确认：");
string answer = Console.ReadLine()?.Trim() ?? "";
Console.WriteLine();
if (!answer.Equals("y", StringComparison.OrdinalIgnoreCase)) { Console.WriteLine("已取消，没有禁用任何人"); return; }

// ⑤ 逐个禁用（第 19 章），再读一次 status 核对
int ok = 0;
var disabled = new List<string>();   // 真正禁用成功的，写进文件
var failed = new List<string>();
foreach (var userId in toDisable)
{
    var r = await (await http.PostAsJsonAsync($"user/update?access_token={syncToken}", new { userid = userId, enable = 0 }))
        .Content.ReadFromJsonAsync<JsonNode>();
    if ((int)r!["errcode"]! != 0) { failed.Add($"{userId}：{r["errcode"]}"); Console.WriteLine($"  {userId}\t禁用失败，{r["errcode"]}"); continue; }

    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    string check = (int)u!["errcode"]! == 0 ? $"status={u["status"]}" : "读不到状态";
    Console.WriteLine($"  {userId}\t已禁用，{check}");
    ok++;
    disabled.Add($"{userId}\t{names[userId]}");
}
Console.WriteLine($"汇总：要禁用 {toDisable.Count} 人，成功 {ok} 人，失败 {failed.Count} 人");
foreach (var f in failed) Console.WriteLine("失败：" + f);

// ⑥ 名单写进带时间的文件，第一行写明怎样恢复。文件名带时间，多次运行不会互相覆盖
if (disabled.Count > 0)
{
    string file = $"已禁用-{DateTime.Now:yyyyMMdd-HHmmss}.txt";
    File.WriteAllLines(file, new[] { "# 以下成员已用 enable=0 禁用。要恢复，对这些账号调 user/update 传 enable=1（第 19 章）" }.Concat(disabled));
    Console.WriteLine($"名单已保存到 {Path.GetFullPath(file)}");
}
