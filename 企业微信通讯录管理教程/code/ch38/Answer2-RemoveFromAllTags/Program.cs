// Ch38Demo\Program.cs（练习 2 参考答案：把一个人从他直接所在的全部标签里去掉）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 写入接口用通讯录同步的 Secret；读标签时只取 ID

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

string userId = "zhaoliu";

// ① 第 35 章：取全部标签；第 36 章：逐个读，找出直接包含这个人的
var list = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

int removed = 0;
foreach (var t in list["taglist"]!.AsArray())
{
    int tagId = (int)t!["tagid"]!;
    var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={syncToken}&tagid={tagId}");
    if ((int)tag!["errcode"]! != 0) { Console.WriteLine($"读标签 {tagId} 失败：{tag.ToJsonString()}"); continue; }
    if (!tag["userlist"]!.AsArray().Any(u => (string)u!["userid"]! == userId)) continue;

    // ② 从这个标签里去掉
    var resp = await http.PostAsJsonAsync($"tag/deltagusers?access_token={syncToken}", new { tagid = tagId, userlist = new[] { userId } });
    var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
    string bad = (string?)r!["invalidlist"] ?? "";
    bool ok = (int)r["errcode"]! == 0 && bad == "";
    if (ok) removed++;
    Console.WriteLine($"标签 {tagId}（{t["tagname"]}）：{(ok ? "已去掉" : "失败 " + r.ToJsonString())}");

    // ③ 去掉以后，这个标签里如果还有部门，提醒一下：他可能还通过部门被这个标签覆盖（38.4）
    var parties = tag["partylist"]!.AsArray().Select(p => (int)p!).ToList();
    if (parties.Count > 0)
        Console.WriteLine($"  注意：这个标签里还有部门 {string.Join("、", parties)}，如果 {userId} 在这些部门里，仍会被标签覆盖");
}
Console.WriteLine($"共从 {removed} 个标签中去掉了 {userId}");
