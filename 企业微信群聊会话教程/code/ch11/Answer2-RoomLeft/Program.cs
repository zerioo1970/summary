// Ch11Demo\Program.cs（练习 2 参考答案：群人数和离 2000 人上限还差多少）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 查群
string chatId = "proj2026";
var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
var chat = result["chat_info"]!;

// ③ 人数就是 userlist 的元素个数。
//    官方上限是 2000 人（含应用），后台还可能设了更小的上限，这里按 2000 算
const int MaxMembers = 2000;
int count = chat["userlist"]!.AsArray().Count;
Console.WriteLine($"{chat["name"]}：现有 {count} 人，离 {MaxMembers} 人上限还差 {MaxMembers - count} 人");
