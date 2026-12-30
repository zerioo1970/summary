// Ch32Demo\Program.cs（第 2 步：自己指定 tagid，再用 tag/list 看一眼全部标签）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 用通讯录同步的 Secret 建标签（32.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② tagid 是非负整数，指定了就用你给的，不能和已有标签重复
var resp = await http.PostAsJsonAsync($"tag/create?access_token={syncToken}", new { tagname = "消防安全员", tagid = 100 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ tag/list 列出全部标签（第 35 章细讲），这里只用来确认新标签在里面
var list = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
foreach (var t in list["taglist"]!.AsArray())
    Console.WriteLine($"标签 {t!["tagid"]}\t{t["tagname"]}");
