// Ch15Demo\Program.cs（练习 1：在原群名前加「【已结束】」）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string prefix = "【已结束】";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 读出现在的群名。不用数据库里的，因为有人可能在手机上改过（第 12 章）
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
string oldName = (string)chat["chat_info"]!["name"]!;

// ③ 已经加过前缀的不再加，程序运行两次也不会变成「【已结束】【已结束】…」
if (oldName.StartsWith(prefix)) { Console.WriteLine($"群名已经是「{oldName}」，不用改"); return; }

// ④ 加上前缀后超过 50 个字，末尾会被截掉，先停下来让人决定怎么缩短
string newName = prefix + oldName;
if (newName.Length > 50) { Console.WriteLine($"加前缀后 {newName.Length} 个字，超过 50 个字，请先缩短原群名"); return; }

var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    name = newName,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
Console.WriteLine($"{oldName} → {after!["chat_info"]!["name"]}");
