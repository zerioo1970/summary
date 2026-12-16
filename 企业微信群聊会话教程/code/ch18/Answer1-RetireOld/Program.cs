// Ch18Demo\Program.cs（练习 1 参考答案：批量停用 IsActive = 1 且创建超过一年的群）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string prefix = "【已停用】";

// ① 「超过一年」在 SQL 里算：以数据库服务器的时间为准，和 CreateTime 的默认值用的是同一个时钟
var chatIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT ChatId FROM dbo.WeComAppChat WHERE IsActive = 1 AND CreateTime < DATEADD(YEAR, -1, SYSDATETIME()) ORDER BY CreateTime", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        chatIds.Add(((string)reader["ChatId"]).Trim());
}
Console.WriteLine($"创建超过一年、还在用的群：{(chatIds.Count == 0 ? "无" : string.Join("、", chatIds))}");
if (chatIds.Count == 0) return;

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 每个群做第 1 步的事。一个群失败 continue，不影响下一个（第 12 章）
int done = 0;
foreach (var chatId in chatIds)
{
    var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
    if ((int)chat!["errcode"]! != 0) { Console.WriteLine($"× {chatId} 查询失败 {chat["errcode"]}，跳过"); continue; }
    string name = (string)chat["chat_info"]!["name"]!;

    var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = chatId,
        msgtype = "text",
        text = new { content = $"「{name}」已建立超过一年，本群停用：程序不再往这里发通知，也不再同步成员。聊天记录保留。" },
    }, json);
    var sendResult = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)sendResult!["errcode"]! != 0) { Console.WriteLine($"× {chatId} 发说明失败 {sendResult["errcode"]}，跳过"); continue; }

    string newName = name.StartsWith(prefix) ? name : prefix + name;
    if (newName.Length > 50) newName = newName[..50];
    var updResp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new { chatid = chatId, name = newName }, json);
    var updResult = await updResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)updResult!["errcode"]! != 0) { Console.WriteLine($"× {chatId} 改名失败 {updResult["errcode"]}，跳过"); continue; }

    using var conn = new SqlConnection(connStr);
    conn.Open();
    using var cmd = new SqlCommand("UPDATE dbo.WeComAppChat SET IsActive = 0, ChatName = @ChatName WHERE ChatId = @ChatId", conn);
    cmd.Parameters.AddWithValue("@ChatName", newName);
    cmd.Parameters.AddWithValue("@ChatId", chatId);
    cmd.ExecuteNonQuery();
    Console.WriteLine($"√ {chatId} 已停用：{newName}");
    done++;
}
Console.WriteLine($"停用了 {done} 个群");
