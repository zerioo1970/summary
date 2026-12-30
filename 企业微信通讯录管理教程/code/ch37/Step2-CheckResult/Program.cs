// Ch37Demo\Program.cs（第 2 步：判断是全部成功、部分成功还是全部失败）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 写入接口用通讯录同步的 Secret，见 37.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 故意混进一个不存在的账号 nobody 和一个不存在的部门 99
int tagId = 1;
string[] users = { "lisi", "nobody", "sunqi" };
int[] parties = { 99 };
var resp = await http.PostAsJsonAsync($"tag/addtagusers?access_token={syncToken}",
    new { tagid = tagId, userlist = users, partylist = parties });
var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(r!.ToJsonString());

// ② errcode 不是 0：一个都没加上（全部无效时是 40070，37.4）
if ((int)r["errcode"]! != 0)
{
    Console.WriteLine("全部失败：一个都没有加上");
    return;
}

// ③ errcode 是 0 也不等于全部成功：再看 invalidlist（字符串，| 分隔）和 invalidparty（数字数组）
//    字段不存在、是空字符串、是空数组，都当作「没有无效的」
string[] badUsers = ((string?)r["invalidlist"] ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
var badParties = r["invalidparty"]?.AsArray().Select(p => (int)p!).ToList() ?? new List<int>();

if (badUsers.Length == 0 && badParties.Count == 0)
{
    Console.WriteLine("全部成功");
    return;
}

// ④ 部分成功：账号不区分大小写，比较时忽略大小写
var okUsers = users.Where(u => !badUsers.Contains(u, StringComparer.OrdinalIgnoreCase)).ToList();
Console.WriteLine("部分成功：");
Console.WriteLine($"  加上了 {okUsers.Count} 人：{string.Join(", ", okUsers)}");
Console.WriteLine($"  无效的账号 {badUsers.Length} 个：{string.Join(", ", badUsers)}");
Console.WriteLine($"  无效的部门 {badParties.Count} 个：{string.Join(", ", badParties)}");
