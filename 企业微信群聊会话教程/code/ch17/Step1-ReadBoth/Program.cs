// Ch17Demo\Program.cs（第 1 步：读两个名单：数据库里的项目成员、企业微信里的群成员）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string projectNo = "2026";
string chatId = "proj" + projectNo;      // 第 8 章的命名规则

// ① 数据库名单：负责人排第一个，后面按账号排序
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

// ③ 群成员名单（第 11 章）
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
string owner = (string)chat["chat_info"]!["owner"]!;
var groupList = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

Console.WriteLine($"数据库名单（项目 {projectNo}）：{string.Join("、", dbList)}");
Console.WriteLine($"群成员名单（{chatId}）：{string.Join("、", groupList)}，群主 {owner}");
