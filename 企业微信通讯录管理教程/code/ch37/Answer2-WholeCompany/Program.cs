// Ch37Demo\Program.cs（练习 2 参考答案：给全公司的人加标签，每批最多 1000 个）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // user/list_id 和 addtagusers 都用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 第 13 章：取全部账号并去重
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var all = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
Console.WriteLine($"企业共 {all.Count} 人");

// ② 第 21 章的 Chunk：userlist 一次最多 1000 个，2000 人分 2 批
int tagId = 1;
int added = 0;
foreach (var batch in all.Chunk(1000))
{
    var resp = await http.PostAsJsonAsync($"tag/addtagusers?access_token={syncToken}", new { tagid = tagId, userlist = batch });
    var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
    string[] bad = ((string?)r!["invalidlist"] ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
    if ((int)r["errcode"]! != 0)
    {
        Console.WriteLine($"本批 {batch.Length} 个（{batch[0]} ~ {batch[^1]}）失败：{r.ToJsonString()}");
        continue;
    }
    added += batch.Length - bad.Length;
    Console.WriteLine($"本批 {batch.Length} 个（{batch[0]} ~ {batch[^1]}）：加上 {batch.Length - bad.Length} 个，无效 {bad.Length} 个");
}

// ③ 核对
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={syncToken}&tagid={tagId}");
Console.WriteLine($"共加上 {added} 人，标签 {tagId} 现在有 {tag!["userlist"]!.AsArray().Count} 人");
