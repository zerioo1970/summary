// Ch38Demo\Program.cs（第 2 步：判断是全部成功、部分成功还是全部失败）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 写入接口用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① wangwu 在标签 1 里；nobody 不存在；lisi 存在但本来就不在标签 1 里；部门 99 不存在
int tagId = 1;
string[] users = { "wangwu", "nobody", "lisi" };
int[] parties = { 99 };
var resp = await http.PostAsJsonAsync($"tag/deltagusers?access_token={syncToken}",
    new { tagid = tagId, userlist = users, partylist = parties });
var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(r!.ToJsonString());

// ② 和第 37 章 37.6 一样分三步判断。全部无效时这里是 40031，不是 40070
if ((int)r["errcode"]! != 0)
{
    Console.WriteLine("全部失败：一个都没有去掉");
    return;
}

string[] badUsers = ((string?)r["invalidlist"] ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
var badParties = r["invalidparty"]?.AsArray().Select(p => (int)p!).ToList() ?? new List<int>();

if (badUsers.Length == 0 && badParties.Count == 0)
{
    Console.WriteLine("全部成功");
    return;
}

var okUsers = users.Where(u => !badUsers.Contains(u, StringComparer.OrdinalIgnoreCase)).ToList();
Console.WriteLine("部分成功：");
Console.WriteLine($"  已处理 {okUsers.Count} 人：{string.Join(", ", okUsers)}");
Console.WriteLine($"  无效的账号 {badUsers.Length} 个：{string.Join(", ", badUsers)}");
Console.WriteLine($"  无效的部门 {badParties.Count} 个：{string.Join(", ", badParties)}");
