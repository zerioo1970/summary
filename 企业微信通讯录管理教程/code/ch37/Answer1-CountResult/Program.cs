// Ch37Demo\Program.cs（练习 1 参考答案：无效账号写进文件，并用 tag/get 核对）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 写入接口用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

int tagId = 1;
string[] users = { "lisi", "nobody", "sunqi", "wangxiaoer" };
var resp = await http.PostAsJsonAsync($"tag/addtagusers?access_token={syncToken}", new { tagid = tagId, userlist = users });
var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)r!["errcode"]! != 0) { Console.WriteLine("全部失败：" + r.ToJsonString()); return; }

// ① 拆出无效账号，写进文件，每行一个
string[] badUsers = ((string?)r["invalidlist"] ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
var okUsers = users.Where(u => !badUsers.Contains(u, StringComparer.OrdinalIgnoreCase)).ToList();
Console.WriteLine($"请求 {users.Length} 人，无效 {badUsers.Length} 人，应该加上 {okUsers.Count} 人");
string file = Path.GetFullPath("invalid.txt");
File.WriteAllLines(file, badUsers);
Console.WriteLine($"无效账号已保存到 {file}");

// ② 读标签核对：应该加上的人，是不是真的都在标签里了
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={syncToken}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
var inTag = tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!).ToList();
foreach (var u in okUsers)
    Console.WriteLine($"  {u}：{(inTag.Contains(u, StringComparer.OrdinalIgnoreCase) ? "已在标签里" : "不在标签里！")}");
