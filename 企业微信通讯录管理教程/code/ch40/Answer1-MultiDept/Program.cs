// Ch40Demo\Program.cs（练习参考答案：一个人填多个部门，用分号隔开）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取 ID、写入（user/create、user/update、department/create）用它
string appSecret = "自建应用的Secret";       // 读部门名称（department/get）用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 部门：和第 1 步一样，建「完整路径 → 部门 ID」字典
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var parentOf = new Dictionary<int, int>();
foreach (var d in list["department_id"]!.AsArray())
    parentOf[(int)d!["id"]!] = (int)d["parentid"]!;

var deptNames = new Dictionary<int, string>();
foreach (int id in parentOf.Keys)
{
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{dj.ToJsonString()}"); return; }
    deptNames[id] = (string)dj["department"]!["name"]!;
}

int rootId = parentOf.First(p => p.Value == 0).Key;
string rootName = deptNames[rootId];
string FullPath(int id) =>
    id == rootId ? rootName
    : parentOf[id] == rootId ? deptNames[id]
    : FullPath(parentOf[id]) + "/" + deptNames[id];
string Show(int id) => $"{FullPath(id)}（{id}）";   // 输出时带上 ID，两个「销售部」才分得清

var pathToId = new Dictionary<string, int> { [rootName] = rootId };
foreach (int id in parentOf.Keys.Where(id => id != rootId))
{
    pathToId[FullPath(id)] = id;
    pathToId[rootName + "/" + FullPath(id)] = id;
}
var deepNames = parentOf.Keys.Where(id => id != rootId && parentOf[id] != rootId)
    .Select(id => deptNames[id]).ToHashSet();

// ② 账号集合和每个人现在在哪些部门：只用 user/list_id（第 13 章），不逐个调 user/get
//    账号不区分大小写（第 17 章），所以字典用 OrdinalIgnoreCase
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
var currentDepts = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
foreach (var x in page["dept_user"]!.AsArray())
{
    string uid = (string)x!["userid"]!;
    if (!currentDepts.ContainsKey(uid)) currentDepts[uid] = new HashSet<int>();
    currentDepts[uid].Add((int)x["department"]!);
}

// ③ 打开 Excel，先核对标题行（第 39 章练习 1）
using var workbook = new XLWorkbook("员工.xlsx");
var sheet = workbook.Worksheet(1);
string[] expected = { "员工ID", "姓名", "手机号", "部门名称" };
var header = Enumerable.Range(1, 4).Select(c => sheet.Cell(1, c).GetString().Trim()).ToArray();
if (!header.SequenceEqual(expected))
{
    Console.WriteLine($"标题行应该是 {string.Join("、", expected)}，实际是 {string.Join("、", header)}");
    return;
}

int created = 0, updated = 0, skipped = 0, failed = 0, mobileSent = 0;
var newDepts = new List<string>();
var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

// ④ 逐行处理
foreach (var row in sheet.RowsUsed().Skip(1))
{
    string userId = row.Cell(1).GetString().Trim();
    string name = row.Cell(2).GetString().Trim();
    string mobile = row.Cell(3).GetString().Trim();
    string deptPath = row.Cell(4).GetString().Trim();
    string head = $"第 {row.RowNumber()} 行 {userId} {name}：";

    if (userId == "" || name == "" || deptPath == "")
    {
        skipped++; Console.WriteLine(head + "跳过，员工ID、姓名、部门名称都要填"); continue;
    }
    if (!seen.Add(userId))
    {
        skipped++; Console.WriteLine(head + "跳过，员工ID 和前面的行重复（账号不区分大小写）"); continue;
    }

    // ⑤ 一格里可以写几个部门，用分号隔开。中文分号也认，前后空格去掉，写重复的只算一次
    var paths = deptPath.Split(new[] { ';', '；' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Distinct().ToList();

    // ⑥ 先检查每个部门写得清不清楚，有一个分不清，整行跳过（不能只放进一部分部门）
    var unclear = paths.FirstOrDefault(p => !p.Contains('/') && deepNames.Contains(p));
    if (unclear != null)
    {
        var candidates = pathToId.Keys.Where(k => !k.StartsWith(rootName + "/") && k.Split('/')[^1] == unclear);
        skipped++;
        Console.WriteLine(head + $"跳过，「{unclear}」分不清是哪个部门：{string.Join("、", candidates)}。"
            + $"请写完整路径，一级部门写成「{rootName}/{unclear}」");
        continue;
    }

    // ⑦ 逐个换成部门 ID，没有的部门一级一级建；有一个建不了，整行算失败
    var deptIds = new List<int>();
    string deptError = "";
    foreach (var p in paths)
    {
        var (id, error) = await ResolveDept(p);
        if (id == 0) { deptError = error; break; }
        if (!deptIds.Contains(id)) deptIds.Add(id);   // 「华东区」和「示例科技有限公司/华东区」是同一个部门
    }
    if (deptError != "") { failed++; Console.WriteLine(head + deptError); continue; }

    // ⑧ 部门集合和现在一样就不传 department，原来的负责人身份和排序都保留
    bool exists = currentDepts.TryGetValue(userId, out var nowDepts);
    var body = new JsonObject { ["userid"] = userId, ["name"] = name };
    if (mobile != "") body["mobile"] = mobile;
    bool deptChanged = !exists || !nowDepts!.SetEquals(deptIds);
    if (deptChanged) body["department"] = new JsonArray(deptIds.Select(id => (JsonNode)id).ToArray());
    if (!exists) body["to_invite"] = false;

    string api = exists ? "user/update" : "user/create";
    var r = await (await http.PostAsJsonAsync($"{api}?access_token={syncToken}", body)).Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)r!["errcode"]!;
    if (errcode != 0)
    {
        failed++;
        Console.WriteLine(head + $"{(exists ? "修改" : "新增")}失败，{errcode} {((string)r["errmsg"]!).Split(',')[0]}");
        continue;
    }

    if (!exists) { created++; Console.WriteLine(head + $"已新增，部门 {string.Join("、", deptIds.Select(Show))}"); continue; }
    updated++;
    if (mobile != "") mobileSent++;
    Console.WriteLine(head + "已修改，" + (deptChanged
        ? $"部门 {string.Join("、", nowDepts!.Select(Show))} → {string.Join("、", deptIds.Select(Show))}"
        : "部门不变"));
}

// ⑧ 汇总
Console.WriteLine($"汇总：新增 {created} 人，修改 {updated} 人，新建部门 {newDepts.Count} 个，跳过 {skipped} 行，失败 {failed} 行");
foreach (var nd in newDepts) Console.WriteLine("新建的部门：" + nd);
if (mobileSent > 0)
    Console.WriteLine($"提示：修改的人里有 {mobileSent} 人填了手机号。已激活的成员，接口不会改他的手机号，也不报错（第 18 章 18.6）");
int untouched = currentDepts.Keys.Count(k => !seen.Contains(k));
Console.WriteLine($"企业微信里有、表格里没有的 {untouched} 人没有改动（第 41 章处理）");

// 完整路径 → 部门 ID。路径里没有的部门，从上往下一级一级调 department/create（第 29 章）
async Task<(int Id, string Error)> ResolveDept(string path)
{
    var parts = path.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
    if (parts.Count > 0 && parts[0] == rootName) parts.RemoveAt(0);   // 开头写了公司名的，去掉
    int parent = rootId;
    string soFar = "";
    foreach (var part in parts)
    {
        soFar = soFar == "" ? part : soFar + "/" + part;
        if (pathToId.TryGetValue(soFar, out int id)) { parent = id; continue; }

        var cr = await (await http.PostAsJsonAsync($"department/create?access_token={syncToken}",
            new { name = part, parentid = parent })).Content.ReadFromJsonAsync<JsonNode>();
        if ((int)cr!["errcode"]! != 0)
            return (0, $"新建部门「{soFar}」失败，{cr["errcode"]} {((string)cr["errmsg"]!).Split(',')[0]}");

        int newId = (int)cr["id"]!;
        parentOf[newId] = parent;   // 记下新部门，后面的行和 FullPath 都能用上
        deptNames[newId] = part;
        pathToId[soFar] = newId;
        pathToId[rootName + "/" + soFar] = newId;
        if (parent != rootId) deepNames.Add(part);
        newDepts.Add($"{soFar}（ID {newId}）");
        Console.WriteLine($"    新建部门 {soFar}，ID {newId}");
        parent = newId;
    }
    return (parent, "");
}
