// Ch35Demo\Program.cs（第 2 步：逐个取出 tagid 和 tagname）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 自建应用的 Secret 也能读到全部标签（35.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 读全部标签。出错时返回里也可能带一个空的 taglist，所以先判断 errcode（35.6 改坏 1）
var json = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={syncToken}");
if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }

// ③ taglist 是数组，每一项只有 tagid（数字）和 tagname（字符串）
var taglist = json["taglist"]!.AsArray();
Console.WriteLine($"企业里共 {taglist.Count} 个标签：");
foreach (var t in taglist)
{
    int tagId = (int)t!["tagid"]!;
    string tagName = (string)t["tagname"]!;
    Console.WriteLine($"{tagId}\t{tagName}");
}
