// Ch34Demo\Program.cs（练习 1 参考答案：要删的 tagid 从命令行传进来）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 和第 32 章新建标签时用同一个 Secret

// ① 参数必须是一个数字，否则不调任何接口
if (args.Length != 1 || !int.TryParse(args[0], out int tagId))
{
    Console.WriteLine("用法：dotnet run -- 要删除的标签ID");
    return;
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ③ 先读出标签，显示名称和人数
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={syncToken}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine($"找不到标签 {tagId}：{tag.ToJsonString()}"); return; }
Console.WriteLine($"即将删除标签：{tag["tagname"]}（tagid={tagId}），成员 {tag["userlist"]!.AsArray().Count} 人，部门 {tag["partylist"]!.AsArray().Count} 个");

// ④ 输入 y 才删
Console.Write("确定要删除吗？输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何标签。"); return; }

var result = await http.GetFromJsonAsync<JsonNode>($"tag/delete?access_token={syncToken}&tagid={tagId}");
Console.WriteLine(result!.ToJsonString());
