// Ch44Demo\Program.cs（第 1 步：提交全量覆盖之前，先列出会新增谁、会删除谁）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 以它为准的名单（来自人事系统）。孙七已经离职，人事系统里没有他
var people = new[]
{
    (Name: "张三", UserId: "zhangsan", Mobile: "13800000001", Depts: new[] { 1, 2 }, Position: "销售经理"),
    (Name: "李四", UserId: "lisi", Mobile: "13800000002", Depts: new[] { 2 }, Position: "销售员"),
    (Name: "王五", UserId: "wangwu", Mobile: "13800000003", Depts: new[] { 3 }, Position: "区域经理"),
    (Name: "赵六", UserId: "zhaoliu", Mobile: "13800000004", Depts: new[] { 3, 4 }, Position: "销售员"),
    (Name: "周八", UserId: "zhouba", Mobile: "13900000006", Depts: new[] { 2 }, Position: "销售员"),   // 新人
};

// ② 企业微信里现在有谁（第 13 章，去重）。账号比较忽略大小写
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var current = list["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
var inFile = people.Select(p => p.UserId).ToHashSet(StringComparer.OrdinalIgnoreCase);
var inCorp = current.ToHashSet(StringComparer.OrdinalIgnoreCase);

// ③ 三种情况：只在文件里 → 新增；两边都有 → 以文件为准更新；只在企业里 → 删除
var toAdd = people.Where(p => !inCorp.Contains(p.UserId)).Select(p => p.UserId).ToList();
var toUpdate = people.Where(p => inCorp.Contains(p.UserId)).Select(p => p.UserId).ToList();
var toDelete = current.Where(id => !inFile.Contains(id)).ToList();

Console.WriteLine($"企业现有 {current.Count} 人，文件里 {people.Length} 人");
Console.WriteLine($"将新增 {toAdd.Count} 人：{string.Join(", ", toAdd)}");
Console.WriteLine($"将更新 {toUpdate.Count} 人：{string.Join(", ", toUpdate)}");
Console.WriteLine($"将删除 {toDelete.Count} 人：{string.Join(", ", toDelete)}");

// ④ 官方的删除保护（文档 90981）：超过就整个任务中止。先在本地算一遍
int n = toDelete.Count;
bool blocked = (n >= 50 && n > current.Count * 0.2) || (n < 50 && n > current.Count * 0.8);
Console.WriteLine(blocked
    ? $"删除 {n} 人，占现有人数的 {n * 100 / current.Count}%，会触发企业微信的删除保护，导入会被中止"
    : $"删除 {n} 人，占现有人数的 {n * 100 / current.Count}%，不会触发删除保护");
