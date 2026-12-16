// Ch18Demo\Program.cs（第 1 步：停用一个群：发说明 → 改名加「【已停用】」→ 数据库 IsActive 改成 0）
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

// ① 先查自己的表：没有这个群、或者已经停用过，就什么都不做
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand("SELECT IsActive FROM dbo.WeComAppChat WHERE ChatId = @ChatId", conn);
    cmd.Parameters.AddWithValue("@ChatId", chatId);
    object? isActive = cmd.ExecuteScalar();            // 查不到是 null；bit 列读出来是 bool
    if (isActive == null) { Console.WriteLine($"表里没有 {chatId}"); return; }
    if (!(bool)isActive) { Console.WriteLine($"{chatId} 已经停用过了"); return; }
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 读现在的群名（可能有人在手机上改过，第 12 章）
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
string name = (string)chat["chat_info"]!["name"]!;

// ④ 先发说明：让群成员知道发生了什么。这一步失败，后面什么都不改
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,
    msgtype = "text",
    text = new { content = $"「{name}」对应的工作已经结束，本群停用：程序不再往这里发通知，也不再同步成员。聊天记录保留，大家可以自行退群。" },
}, json);
var sendResult = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendResult!["errcode"]! != 0) { Console.WriteLine(sendResult.ToJsonString()); return; }
Console.WriteLine("已发停用说明");

// ⑤ 改群名：加前缀。已经有前缀就不重复加；超过 50 个字时自己先截断，和企业微信的截断结果一样（第 15 章）
string newName = name.StartsWith(prefix) ? name : prefix + name;
if (newName.Length > 50) newName = newName[..50];
var updResp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    name = newName,
}, json);
var updResult = await updResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)updResult!["errcode"]! != 0) { Console.WriteLine(updResult.ToJsonString()); return; }
Console.WriteLine($"群名已改成：{newName}");

// ⑥ 最后改数据库：企业微信两步都成功了才标记停用（先改企业微信，后改库，第 15 章）
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "UPDATE dbo.WeComAppChat SET IsActive = 0, ChatName = @ChatName WHERE ChatId = @ChatId", conn);
    cmd.Parameters.AddWithValue("@ChatName", newName);
    cmd.Parameters.AddWithValue("@ChatId", chatId);
    cmd.ExecuteNonQuery();
}
Console.WriteLine($"{chatId} 已停用（dbo.WeComAppChat.IsActive = 0）");
