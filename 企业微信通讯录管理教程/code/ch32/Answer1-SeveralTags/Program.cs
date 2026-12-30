// Ch32Demo\Program.cs（练习 1 参考答案：一次建几个标签，重名的跳过）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 用通讯录同步的 Secret 建标签（32.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// 「管理层」是示例企业里已有的标签
string[] names = { "消防安全员", "管理层", "新员工导师" };
var created = new Dictionary<string, int>();

foreach (var name in names)
{
    var resp = await http.PostAsJsonAsync($"tag/create?access_token={syncToken}", new { tagname = name });
    var json = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int code = (int)json!["errcode"]!;
    if (code == 0) { created[name] = (int)json["tagid"]!; Console.WriteLine($"{name}：成功，tagid {json["tagid"]}"); }
    else if (code == 40071) Console.WriteLine($"{name}：已有同名标签，跳过");
    else Console.WriteLine($"{name}：失败，errcode={code}");
}

Console.WriteLine($"共 {names.Length} 个，新建 {created.Count} 个：{string.Join("、", created.Select(x => $"{x.Key}={x.Value}"))}");
