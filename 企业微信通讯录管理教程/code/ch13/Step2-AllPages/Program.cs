// Ch13Demo\Program.cs（第 2 步：取全部页并去重）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret
int limit = 2;                          // 每页条数。先设 2 方便看清分页，正式使用改成 10000（最大值）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 一页一页地取，直到 next_cursor 为空
var userIds = new List<string>();
string cursor = "";                     // 第一次传空字符串，表示从头开始
int pageNo = 0;
do
{
    pageNo++;
    var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { cursor, limit });
    var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

    var records = page["dept_user"]!.AsArray();
    Console.WriteLine($"第 {pageNo} 页：{records.Count} 条，next_cursor = \"{page["next_cursor"]}\"");

    foreach (var item in records)
        userIds.Add((string)item!["userid"]!);

    // 把这一页返回的游标交给下一次请求；返回空（或没有这个字段）表示已经是最后一页
    cursor = (string?)page["next_cursor"] ?? "";
} while (cursor != "");

// ③ 同一个人在几个部门就出现几次，所以要去重
Console.WriteLine($"记录共 {userIds.Count} 条");
var distinctIds = userIds.Distinct().ToList();
Console.WriteLine($"去重后共 {distinctIds.Count} 人：");
foreach (var id in distinctIds)
    Console.WriteLine(id);
