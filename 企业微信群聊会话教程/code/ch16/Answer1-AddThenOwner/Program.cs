// Ch16Demo\Program.cs（练习 1：新群主不在群里时，先加人再换群主）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string newOwner = "zhaoliu";            // 赵六现在不在 proj2026 里

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 查新群主在不在群里
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
var users = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

// ③ 不在就先加进来（第 13 章）。加失败就停下，不去换群主
if (!users.Contains(newOwner))
{
    var addResp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
    {
        chatid = chatId,
        add_user_list = new[] { newOwner },
    }, json);
    var addResult = await addResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)addResult!["errcode"]! != 0) { Console.WriteLine(addResult.ToJsonString()); return; }
    Console.WriteLine($"第 1 次 update：已把 {newOwner} 加进群");
}

// ④ 再换群主
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    owner = newOwner,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"第 2 次 update：群主已换成 {newOwner}");

var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
var a = after!["chat_info"]!;
Console.WriteLine($"现在：群主={a["owner"]}  成员={a["userlist"]!.ToJsonString()}");
