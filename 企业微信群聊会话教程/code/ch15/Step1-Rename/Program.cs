// Ch15Demo\Program.cs（第 1 步：只改 proj2026 的群名）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string newName = "2026年超声项目群（二期）";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 改名前查一次。群名有中文，按字段输出，不用 ToJsonString（第 5 章 5.4 节）
var before = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
var b = before["chat_info"]!;
Console.WriteLine($"改名前：群名={b["name"]}  群主={b["owner"]}  成员={b["userlist"]!.ToJsonString()}");

// ③ 请求体里只有 chatid 和 name。owner、成员不写，就不会被改
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    name = newName,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"update 返回：{result.ToJsonString()}");

// ④ 改名后再查一次，三项对比着看
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var a = after["chat_info"]!;
Console.WriteLine($"改名后：群名={a["name"]}  群主={a["owner"]}  成员={a["userlist"]!.ToJsonString()}");
