// Ch16Demo\Program.cs（第 2 步：原群主离职，移出他并同时指定新群主）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string leaving = "zhangsan";            // 要离开的人（现在是群主）
string newOwner = "wangwu";             // 接任群主的人

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先查：要离开的人是不是群主？新群主在不在群里、是不是也要离开？
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
var info = chat["chat_info"]!;
string owner = (string)info["owner"]!;
var users = info["userlist"]!.AsArray().Select(u => (string)u!).ToList();
Console.WriteLine($"现在：群主={owner}  成员={string.Join(",", users)}");

// 他不是群主时不用换群主，按第 14 章直接移出就行；这里再传 owner 反而会把群主换掉
if (leaving != owner) { Console.WriteLine($"{leaving} 不是群主，按第 14 章直接移出即可"); return; }
if (!users.Contains(newOwner) || newOwner == leaving)
{
    Console.WriteLine($"{newOwner} 不能当新群主：不在群里，或者也要离开");
    return;
}

// ③ del_user_list 和 owner 写在同一次调用里（文档：del_user_list 包含群主时 owner 必填）
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    owner = newOwner,
    del_user_list = new[] { leaving },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ④ 再查一次
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var a = after["chat_info"]!;
Console.WriteLine($"之后：群主={a["owner"]}  成员={a["userlist"]!.ToJsonString()}");
