// Ch15Demo\Program.cs（第 2 步：改名后读回实际群名，作为写回数据库的值）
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

// ② 先在本地挡住明显不对的群名：空的不发；超过 50 个字会被截断，先提示
if (string.IsNullOrWhiteSpace(newName)) { Console.WriteLine("群名为空，不调用 update"); return; }
if (newName.Length > 50) Console.WriteLine($"注意：群名 {newName.Length} 个字，超过 50 个字的部分会被截断");

// ③ 先改企业微信
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    name = newName,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ④ 再读回来。企业微信里实际保存的群名才是要写进数据库的值（可能被截断过）
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
string savedName = (string)after["chat_info"]!["name"]!;

Console.WriteLine($"要改成：{newName}");
Console.WriteLine($"实际是：{savedName}");
if (savedName != newName) Console.WriteLine("两者不一致，数据库里以「实际是」为准");

// ⑤ 写回数据库用的参数（本章不连数据库，ADO.NET 写法见第 9、12 章）
Console.WriteLine($"UPDATE dbo.WeComAppChat SET ChatName = @name WHERE ChatId = @chatId");
Console.WriteLine($"  @name = {savedName}");
Console.WriteLine($"  @chatId = {chatId}");
