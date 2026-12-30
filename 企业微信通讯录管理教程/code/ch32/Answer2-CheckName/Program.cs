// Ch32Demo\Program.cs（练习 2 参考答案：发请求前先在本地检查标签名）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 用通讯录同步的 Secret 建标签（32.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

string[] names = { "  ", new string('长', 33), "  仓库管理员 " };

foreach (var raw in names)
{
    // ① 去掉首尾空格。从 Excel 或文本框来的名称常带空格
    string name = raw.Trim();

    // ② 文档：标签名不能为空，32 个字以内。不合格的不发请求
    if (name.Length == 0) { Console.WriteLine("（空白）：名称为空，不提交"); continue; }
    if (name.Length > 32) { Console.WriteLine($"{name[..5]}……：{name.Length} 个字，超过 32 个，不提交"); continue; }

    var resp = await http.PostAsJsonAsync($"tag/create?access_token={syncToken}", new { tagname = name });
    var json = await resp.Content.ReadFromJsonAsync<JsonNode>();
    Console.WriteLine($"「{name}」：{json!.ToJsonString()}");
}
