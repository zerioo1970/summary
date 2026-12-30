// Ch33Demo\Program.cs（练习 1 参考答案：tagid 和新名称从命令行传进来）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 和第 32 章新建标签时用同一个 Secret

// ① 先检查参数，参数不对就不调任何接口
if (args.Length != 2 || !int.TryParse(args[0], out int tagId))
{
    Console.WriteLine("用法：dotnet run -- 标签ID 新名称");
    return;
}
string newName = args[1].Trim();
if (newName.Length == 0 || newName.Length > 32)
{
    Console.WriteLine($"标签名称要 1 到 32 个字，现在是 {newName.Length} 个字，没有提交。");
    return;
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ③ 改名
var resp = await http.PostAsJsonAsync($"tag/update?access_token={syncToken}", new { tagid = tagId, tagname = newName });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"改名失败：{result.ToJsonString()}"); return; }
Console.WriteLine($"标签 {tagId} 已改名为「{newName}」");
