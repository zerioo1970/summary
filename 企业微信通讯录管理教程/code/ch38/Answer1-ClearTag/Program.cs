// Ch38Demo\Program.cs（练习 1 参考答案：清空一个标签，标签本身保留）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 写入接口用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 第 36 章：先读出标签里现有的人和部门
int tagId = 2;
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={syncToken}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
var users = tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!).ToList();
var parties = tag["partylist"]!.AsArray().Select(p => (int)p!).ToList();
Console.WriteLine($"清空前：成员 {users.Count} 个 [{string.Join(", ", users)}]，部门 {parties.Count} 个 [{string.Join(", ", parties)}]");

// ② 两个列表都空时不用调（接口要求不能同时为空）
if (users.Count == 0 && parties.Count == 0) { Console.WriteLine("标签本来就是空的"); return; }

// ③ 人和部门一次传进去。2000 人以内的企业：userlist 超过 1000 时要像第 37 章练习 2 那样分批
var resp = await http.PostAsJsonAsync($"tag/deltagusers?access_token={syncToken}",
    new { tagid = tagId, userlist = users, partylist = parties });
var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(r!.ToJsonString());
if ((int)r["errcode"]! != 0) return;

// ④ 核对：标签里空了，但标签还在 tag/list 里
var after = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={syncToken}&tagid={tagId}");
Console.WriteLine($"清空后：成员 {after!["userlist"]!.AsArray().Count} 个，部门 {after["partylist"]!.AsArray().Count} 个");
var list = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={syncToken}");
bool exists = list!["taglist"]!.AsArray().Any(t => (int)t!["tagid"]! == tagId);
Console.WriteLine($"标签 {tagId} 还在标签列表里：{(exists ? "是" : "否")}");
