// Ch21Demo\Program.cs（第 3 步：删除全部测试账号，超过 200 个就分批）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 取全部账号（第 13 章），挑出 test 开头的测试账号
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var allIds = list["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
var toDelete = allIds.Where(id => id.StartsWith("test")).ToList();
if (toDelete.Count == 0) { Console.WriteLine("没有要删除的测试账号"); return; }

// ③ 显示名单，确认后才删。人多时只列开头和结尾几个，总数一定要显示
Console.WriteLine($"企业共 {allIds.Count} 人，其中测试账号 {toDelete.Count} 个，将被删除：");
Console.WriteLine(toDelete.Count <= 10
    ? string.Join(", ", toDelete)
    : $"{string.Join(", ", toDelete.Take(5))} …… {string.Join(", ", toDelete.TakeLast(3))}");
Console.Write($"删除后不能恢复。确定删除这 {toDelete.Count} 个账号吗？输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何人。"); return; }

// ④ Chunk(200) 把名单切成每份最多 200 个，一份调一次 batchdelete
int deleted = 0;
foreach (var batch in toDelete.Chunk(200))
{
    var resp = await http.PostAsJsonAsync($"user/batchdelete?access_token={syncToken}", new { useridlist = batch });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    Console.WriteLine($"本批 {batch.Length} 个（{batch[0]} ~ {batch[^1]}）：{result!.ToJsonString()}");
    if ((int)result["errcode"]! == 0) deleted += batch.Length;
}
Console.WriteLine($"共删除 {deleted} 个账号");

// ⑤ 再取一次列表核对
var afterResp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var after = await afterResp.Content.ReadFromJsonAsync<JsonNode>();
var remaining = after!["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
Console.WriteLine($"现在企业共 {remaining.Count} 人，其中测试账号 {remaining.Count(id => id.StartsWith("test"))} 个");
