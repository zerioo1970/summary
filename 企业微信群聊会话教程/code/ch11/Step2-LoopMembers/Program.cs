// Ch11Demo\Program.cs（第 2 步：逐个列出群成员）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 查群（和第 1 步一样）
string chatId = "proj2026";
var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
var chat = result["chat_info"]!;
string owner = (string)chat["owner"]!;

// ③ userlist 是 JSON 数组：AsArray() 变成 JsonArray，就能 foreach
var users = chat["userlist"]!.AsArray();
Console.WriteLine($"{chat["name"]}（{chatId}）的成员：");
foreach (var u in users)
{
    string userId = (string)u!;                        // 数组里每一项是一个字符串
    string mark = userId == owner ? "（群主）" : "";
    Console.WriteLine($"  {userId}{mark}");
}
Console.WriteLine($"共 {users.Count} 人");
