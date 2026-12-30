// Ch36Demo\Program.cs（练习 1 参考答案：列出标签覆盖到的全部人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string appSecret = "自建应用的Secret";       // tag/get 用它（36.2）
string syncSecret = "通讯录同步的Secret";    // user/list_id 只能用它（第 13 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 读标签：直接加进来的人 + 加进来的部门
int tagId = 2;
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={appToken}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
var direct = tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!).ToList();
var parties = tag["partylist"]!.AsArray().Select(p => (int)p!).ToList();

// ② 第 13 章：取全部「人-部门」记录，挑出部门在 partylist 里的（只算部门的直属成员）
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var viaDept = page["dept_user"]!.AsArray()
    .Where(x => parties.Contains((int)x!["department"]!))
    .Select(x => (string)x!["userid"]!)
    .Distinct().ToList();

// ③ 合并、去重：同一个人可能既是直接加的，又在加进来的部门里
var all = direct.Concat(viaDept).Distinct().ToList();
Console.WriteLine($"标签 {tag["tagname"]}：直接 {direct.Count} 人，部门 {string.Join("、", parties)} 的直属成员 {viaDept.Count} 人");
Console.WriteLine($"合并去重后共 {all.Count} 人：");
foreach (var id in all)
{
    var from = new List<string>();
    if (direct.Contains(id)) from.Add("直接");
    if (viaDept.Contains(id)) from.Add("通过部门");
    Console.WriteLine($"  {id}\t{string.Join("+", from)}");
}
