// Ch35Demo\Program.cs（练习 2 参考答案：按关键字搜索标签）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 自建应用的 Secret 也能读到全部标签

string keyword = args.Length > 0 ? args[0].Trim() : "";
if (keyword == "") { Console.WriteLine("用法：dotnet run -- 关键字"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 读全部标签
var json = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={syncToken}");
if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }

// ③ 名称里包含关键字的都列出来；英文字母不区分大小写
var matches = json["taglist"]!.AsArray()
    .Where(t => ((string)t!["tagname"]!).Contains(keyword, StringComparison.OrdinalIgnoreCase))
    .ToList();
Console.WriteLine($"名称包含「{keyword}」的标签共 {matches.Count} 个：");
foreach (var t in matches)
    Console.WriteLine($"{t!["tagid"]}\t{t["tagname"]}");
