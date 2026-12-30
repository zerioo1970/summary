// Ch34Demo\Program.cs（第 1 步：删除一个标签，再看标签和人还在不在）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 和第 32 章新建标签时用同一个 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

int tagId = 2;

// ② tag/delete 是 GET 请求，tagid 放在网址里。删除不能恢复！
var result = await http.GetFromJsonAsync<JsonNode>($"tag/delete?access_token={syncToken}&tagid={tagId}");
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 标签还在不在：用 tag/list（第 35 章）看全部标签
var tags = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={syncToken}");
Console.WriteLine("删除后的标签：" + string.Join("、", tags!["taglist"]!.AsArray().Select(t => $"{t!["tagid"]} {t["tagname"]}")));

// ④ 标签里原来的人还在不在：用 user/list_id（第 13 章）看全部账号
var users = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await users.Content.ReadFromJsonAsync<JsonNode>();
var ids = page!["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct();
Console.WriteLine("删除后的成员：" + string.Join("、", ids));
