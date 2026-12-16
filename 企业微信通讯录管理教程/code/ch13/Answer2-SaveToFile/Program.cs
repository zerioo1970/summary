// Ch13Demo\Program.cs（练习 2 参考答案：把全部账号保存到 userids.txt）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret
int limit = 10000;

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var userIds = new List<string>();
string cursor = "";
do
{
    var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { cursor, limit });
    var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

    foreach (var item in page["dept_user"]!.AsArray())
        userIds.Add((string)item!["userid"]!);

    cursor = (string?)page["next_cursor"] ?? "";
} while (cursor != "");

// 去重后每个账号写一行；文件在程序运行的当前目录（dotnet run 时就是项目文件夹）
var distinctIds = userIds.Distinct().ToList();
File.WriteAllLines("userids.txt", distinctIds);
Console.WriteLine($"已保存 {distinctIds.Count} 个账号到 {Path.GetFullPath("userids.txt")}");
