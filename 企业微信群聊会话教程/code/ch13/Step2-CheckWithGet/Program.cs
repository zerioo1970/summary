// Ch13Demo\Program.cs（第 2 步：加人前后各查一次，确认真的加进去了）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";             // 要改的群
string newUser = "zhaoliu";             // 要加的人

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 加人前先查一次（第 11 章的 appchat/get），留作对比
var before = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
var beforeUsers = before["chat_info"]!["userlist"]!.AsArray();
Console.WriteLine($"加人前：{beforeUsers.Count} 人 {beforeUsers.ToJsonString()}");

// ③ 加人
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    add_user_list = new[] { newUser },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"update 返回：{result.ToJsonString()}");

// ④ 再查一次。update 的返回里没有成员名单，只有再调 get 才知道现在群里有谁
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var afterUsers = after["chat_info"]!["userlist"]!.AsArray();
Console.WriteLine($"加人后：{afterUsers.Count} 人 {afterUsers.ToJsonString()}");

// ⑤ 在成员名单里找新加的人。JsonArray 的元素是 JsonNode，转成 string 再比较
bool found = afterUsers.Any(u => (string)u! == newUser);
Console.WriteLine(found ? $"确认：{newUser} 已在群里" : $"注意：群里没有找到 {newUser}");
