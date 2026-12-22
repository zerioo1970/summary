// Ch14Demo\Program.cs（练习 2：移出后少于 2 人时不执行）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string[] removeUsers = { "lisi", "wangwu" };   // 移出后只剩张三 1 个人

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 查现有成员，在本地先算出移出后还剩谁
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
var current = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();
var remain = current.Except(removeUsers).ToList();
Console.WriteLine($"现有 {current.Count} 人，移出后剩 {remain.Count} 人 {string.Join(",", remain)}");

// ③ 建群时至少要 2 人（第 7 章）。改群时文档没写下限，所以由程序自己守住
if (remain.Count < 2) { Console.WriteLine("移出后不到 2 人，不执行。群不用了请按第 18 章停用"); return; }

var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    del_user_list = removeUsers,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
