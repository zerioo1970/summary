// Ch17Demo\Program.cs（第 2 步：两个名单求差集，列出要加的人和要移出的人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string projectNo = "2026";
string chatId = "proj" + projectNo;      // 第 8 章的命名规则

// ① 数据库名单（第 1 步）
var dbList = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT UserId FROM dbo.ProjectMember WHERE ProjectNo = @ProjectNo ORDER BY IsLeader DESC, UserId", conn);
    cmd.Parameters.AddWithValue("@ProjectNo", projectNo);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        dbList.Add(((string)reader["UserId"]).Trim());
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 群成员名单（第 1 步）
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
var groupList = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

// ④ 差集：A.Except(B) = 在 A 里、不在 B 里的
var toAdd = dbList.Except(groupList).ToList();     // 名单上有、群里没有：要加
var toDel = groupList.Except(dbList).ToList();     // 群里有、名单上没有：要移出
var keep = dbList.Intersect(groupList).ToList();   // 两边都有：不动

Console.WriteLine($"要加的人：{(toAdd.Count == 0 ? "无" : string.Join("、", toAdd))}");
Console.WriteLine($"要移出的人：{(toDel.Count == 0 ? "无" : string.Join("、", toDel))}");
Console.WriteLine($"不动的人：{string.Join("、", keep)}");
