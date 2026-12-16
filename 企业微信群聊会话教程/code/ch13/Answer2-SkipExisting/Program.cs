// Ch13Demo\Program.cs（练习 2：加之前先查，已在群里的人不再加）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string[] wanted = { "lisi", "zhaoliu" };  // lisi 已经在群里，zhaoliu 不在

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先查现在的成员，把 JsonArray 变成 List<string>，方便用 Contains 判断
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
var current = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

// ③ 只留下不在群里的人
var toAdd = new List<string>();
foreach (var u in wanted)
{
    if (current.Contains(u)) Console.WriteLine($"{u} 已在群里，跳过");
    else toAdd.Add(u);
}
if (toAdd.Count == 0) { Console.WriteLine("没有要加的人，不调用 update"); return; }

// ④ 只把真正要加的人传过去
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    add_user_list = toAdd,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"已加入：{string.Join("、", toAdd)}");
