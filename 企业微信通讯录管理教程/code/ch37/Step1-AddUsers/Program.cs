// Ch37Demo\Program.cs（第 1 步：给两个人加上「管理层」标签）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 写入接口用通讯录同步的 Secret，见 37.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② tagid 用第 35 章按名称查到的值。userlist 是账号数组，一次最多 1000 个
int tagId = 1;
string[] users = { "lisi", "sunqi" };
var resp = await http.PostAsJsonAsync($"tag/addtagusers?access_token={syncToken}", new { tagid = tagId, userlist = users });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 第 36 章：再读一次标签核对。用通讯录同步的 token，只取 userid（第 36 章 36.2）
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={syncToken}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
var ids = tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!);
Console.WriteLine($"标签 {tagId} 现在的成员：{string.Join(", ", ids)}");
