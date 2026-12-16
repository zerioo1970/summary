// Ch12Demo\Program.cs（第 3 步：以企业微信为准，把最新的群名和群主写回数据库）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// ① 读表（第 1、2 步）。这次连群主也读出来，后面要比对
var chats = new List<(string ChatId, string ChatName, string OwnerId)>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT ChatId, ChatName, OwnerId FROM dbo.WeComAppChat WHERE IsActive = 1 ORDER BY CreateTime", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        chats.Add((((string)reader["ChatId"]).Trim(), (string)reader["ChatName"], (string)reader["OwnerId"]));
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 逐个查，只把「和库里不一样」的群记进 changes。查不到的跳过，不改库
var changes = new List<(string ChatId, string Name, string Owner)>();
foreach (var c in chats)
{
    var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={c.ChatId}");
    if ((int)result!["errcode"]! != 0)
    {
        Console.WriteLine($"× {c.ChatId,-10} 查询失败 {result["errcode"]}，跳过");
        continue;
    }
    string name = (string)result["chat_info"]!["name"]!;
    string owner = (string)result["chat_info"]!["owner"]!;
    if (name == c.ChatName && owner == c.OwnerId)
    {
        Console.WriteLine($"√ {c.ChatId,-10} 和库里一致");
        continue;
    }
    if (name != c.ChatName) Console.WriteLine($"! {c.ChatId,-10} 群名要更新：「{c.ChatName}」→「{name}」");
    if (owner != c.OwnerId) Console.WriteLine($"! {c.ChatId,-10} 群主要更新：{c.OwnerId} → {owner}");
    changes.Add((c.ChatId, name, owner));
}

// ④ 全部查完再统一写库：只开一次连接，每个要改的群执行一次同样的 UPDATE
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    foreach (var ch in changes)
    {
        using var cmd = new SqlCommand(
            "UPDATE dbo.WeComAppChat SET ChatName = @ChatName, OwnerId = @OwnerId WHERE ChatId = @ChatId", conn);
        cmd.Parameters.AddWithValue("@ChatName", ch.Name);
        cmd.Parameters.AddWithValue("@OwnerId", ch.Owner);
        cmd.Parameters.AddWithValue("@ChatId", ch.ChatId);
        cmd.ExecuteNonQuery();
    }
}
Console.WriteLine($"已写回数据库：{changes.Count} 个群");
