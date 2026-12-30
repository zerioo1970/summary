// Ch35Demo\Program.cs（练习 1 参考答案：按名称找 tagid）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 自建应用的 Secret 也能读到全部标签

// ① 要找的名称从命令行传进来，去掉前后空格
if (args.Length != 1 || args[0].Trim() == "")
{
    Console.WriteLine("用法：dotnet run -- 标签名称");
    return;
}
string name = args[0].Trim();

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ③ 读全部标签
var json = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={syncToken}");
if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }

// ④ 名称完全相同才算找到。标签名在企业里不重复，所以最多找到一个
var found = json["taglist"]!.AsArray().FirstOrDefault(t => (string)t!["tagname"]! == name);
if (found == null)
{
    Console.WriteLine($"找不到名称为「{name}」的标签");
    return;
}
int tagId = (int)found["tagid"]!;
Console.WriteLine($"「{name}」的 tagid 是 {tagId}");
