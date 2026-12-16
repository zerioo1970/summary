// Ch14Demo\Program.cs（第 2 步：先列出要移出的人，键盘输入 y 才执行）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string[] removeUsers = { "lisi" };      // 要移出的人，可以写几个

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先查群，确认群名和要移出的人都对得上
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
var info = chat["chat_info"]!;
var current = info["userlist"]!.AsArray().Select(u => (string)u!).ToList();

Console.WriteLine($"群：{info["name"]}（{chatId}），现有 {current.Count} 人");
Console.WriteLine("将要移出：");
foreach (var u in removeUsers)
{
    // 不在群里的人也列出来，让操作员看到名单可能写错了
    Console.WriteLine(current.Contains(u) ? $"  {u}" : $"  {u}（不在群里）");
}

// ③ 移出是不容易撤回的操作：被移出的人马上看不到这个群。让人确认一次再执行
Console.Write("确认移出吗？输入 y 回车执行，直接回车取消：");
string? answer = Console.ReadLine();
if (answer?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有调用 update"); return; }

// ④ 执行
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    del_user_list = removeUsers,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ⑤ 再查一次，输出结果
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var afterUsers = after["chat_info"]!["userlist"]!.AsArray();
Console.WriteLine($"已移出。现有 {afterUsers.Count} 人 {afterUsers.ToJsonString()}");
