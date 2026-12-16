// Ch12Demo\Program.cs（练习 2 参考答案：把查不到的群的 IsActive 改成 0）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// ① 读表（第 1 步）
var chatIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand("SELECT ChatId FROM dbo.WeComAppChat WHERE IsActive = 1 ORDER BY CreateTime", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        chatIds.Add(((string)reader["ChatId"]).Trim());
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token（第 4 章讲过）。token 都取不到时直接结束，一个群也不改
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 只有 86003（群不存在）和 86008（不是本应用建的）才算「这个群程序管不了」。
//    其他错误（频率超限、网络问题等）下次可能就好了，不能因此把群停用
int[] notOurs = { 86003, 86008 };
var toDeactivate = new List<string>();
foreach (var chatId in chatIds)
{
    var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
    int errcode = (int)result!["errcode"]!;
    if (errcode == 0) { Console.WriteLine($"√ {chatId}"); continue; }
    if (notOurs.Contains(errcode)) { Console.WriteLine($"× {chatId} {errcode}，停用"); toDeactivate.Add(chatId); }
    else Console.WriteLine($"? {chatId} {errcode}，原因不确定，这次不改");
}

// ④ 统一写库
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    foreach (var chatId in toDeactivate)
    {
        using var cmd = new SqlCommand("UPDATE dbo.WeComAppChat SET IsActive = 0 WHERE ChatId = @ChatId", conn);
        cmd.Parameters.AddWithValue("@ChatId", chatId);
        cmd.ExecuteNonQuery();
    }
}
Console.WriteLine($"已停用 {toDeactivate.Count} 个群");
