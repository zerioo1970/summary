// Ch13Demo\Program.cs（练习 1：一次加两个人）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string[] newUsers = { "zhaoliu", "sunqi" };   // add_user_list 是数组，放几个人都是一次调用

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 加人前查一次
var before = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
Console.WriteLine($"加人前：{before["chat_info"]!["userlist"]!.AsArray().Count} 人");

// ③ 一次调用加两个人
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    add_user_list = newUsers,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ④ 加人后再查一次
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var afterUsers = after["chat_info"]!["userlist"]!.AsArray();
Console.WriteLine($"加人后：{afterUsers.Count} 人 {afterUsers.ToJsonString()}");
