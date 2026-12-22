// Ch18Demo\Program.cs（练习 2 参考答案：停用前把群成员名单存档到表里）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string chatId = "proj2026";
string prefix = "【已停用】";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 读现在的群：群名、群主、成员。存档要的就是这一刻的名单
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
string name = (string)chat["chat_info"]!["name"]!;
string owner = (string)chat["chat_info"]!["owner"]!;
var users = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

// ③ 发说明、改名（第 1 步）
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,
    msgtype = "text",
    text = new { content = $"「{name}」对应的工作已经结束，本群停用：程序不再往这里发通知，也不再同步成员。聊天记录保留。" },
}, json);
var sendResult = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendResult!["errcode"]! != 0) { Console.WriteLine(sendResult.ToJsonString()); return; }

string newName = name.StartsWith(prefix) ? name : prefix + name;
if (newName.Length > 50) newName = newName[..50];
var updResp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new { chatid = chatId, name = newName }, json);
var updResult = await updResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)updResult!["errcode"]! != 0) { Console.WriteLine(updResult.ToJsonString()); return; }

// ④ 存档和停用放在同一个事务里：要么都写进去，要么都不写，不会出现「停用了却没存档」
using var conn = new SqlConnection(connStr);
conn.Open();
using var tran = conn.BeginTransaction();
foreach (var u in users)
{
    using var ins = new SqlCommand(
        "INSERT INTO dbo.WeComAppChatMemberArchive (ChatId, UserId, IsOwner) VALUES (@ChatId, @UserId, @IsOwner)", conn, tran);
    ins.Parameters.AddWithValue("@ChatId", chatId);
    ins.Parameters.AddWithValue("@UserId", u);
    ins.Parameters.AddWithValue("@IsOwner", u == owner);
    ins.ExecuteNonQuery();
}
using var upd = new SqlCommand(
    "UPDATE dbo.WeComAppChat SET IsActive = 0, ChatName = @ChatName WHERE ChatId = @ChatId", conn, tran);
upd.Parameters.AddWithValue("@ChatName", newName);
upd.Parameters.AddWithValue("@ChatId", chatId);
upd.ExecuteNonQuery();
tran.Commit();
Console.WriteLine($"{chatId} 已停用，存档了 {users.Count} 个成员（群主 {owner}）");
