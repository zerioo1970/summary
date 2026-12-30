// Ch21Demo\Program.cs（练习 2：分批删除时，某一批失败就停下，报告删了多少、还剩多少）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 取出测试账号，再故意在第 250 个位置插一个不存在的账号，让第 2 批失败
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var toDelete = list["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!)
    .Distinct().Where(id => id.StartsWith("test")).ToList();
toDelete.Insert(249, "nobody");

Console.Write($"将删除 {toDelete.Count} 个账号，输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何人。"); return; }

// ③ 逐批删除；失败就 return，后面的批次不再提交
var batches = toDelete.Chunk(200).ToList();
int deleted = 0;
for (int i = 0; i < batches.Count; i++)
{
    var resp = await http.PostAsJsonAsync($"user/batchdelete?access_token={syncToken}", new { useridlist = batches[i] });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)result!["errcode"]!;
    Console.WriteLine($"第 {i + 1}/{batches.Count} 批，{batches[i].Length} 个：errcode={errcode}");
    if (errcode != 0)
    {
        Console.WriteLine($"第 {i + 1} 批失败，停止。已删除 {deleted} 个，未删除 {toDelete.Count - deleted} 个（含这一批）");
        Console.WriteLine($"这一批从 {batches[i][0]} 到 {batches[i][^1]}，请核对后重新运行");
        return;
    }
    deleted += batches[i].Length;
}
Console.WriteLine($"全部完成，共删除 {deleted} 个");
