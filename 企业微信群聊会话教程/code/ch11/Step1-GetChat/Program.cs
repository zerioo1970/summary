// Ch11Demo\Program.cs（第 1 步：查 proj2026 的群名、群主、成员）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 查群是 GET：chatid 和 access_token 一样放在地址里，没有请求体
string chatId = "proj2026";
var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ③ 群的信息都在 chat_info 里面，先取出这一层
var chat = result["chat_info"]!;
Console.WriteLine($"chatid：{chat["chatid"]}");
Console.WriteLine($"群名：{chat["name"]}");
Console.WriteLine($"群主：{chat["owner"]}");
Console.WriteLine($"成员：{chat["userlist"]!.ToJsonString()}");
Console.WriteLine($"群类型：{chat["chat_type"]}（0 普通群，1 课程群）");
