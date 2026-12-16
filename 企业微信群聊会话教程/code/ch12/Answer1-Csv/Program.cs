// Ch12Demo\Program.cs（练习 1 参考答案：把查询结果输出成 CSV 清单）
using System.Net.Http.Json;
using System.Text;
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

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// CSV 的一格：两边加双引号，里面的双引号写两遍。群名里有逗号也不会错列
string Csv(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";

// ③ 逐个查，成功的写一行；查不到的只在屏幕上提示
var lines = new List<string> { "chatid,群名,群主,人数" };
foreach (var chatId in chatIds)
{
    var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"× {chatId} 查询失败 {result["errcode"]}，不写进清单"); continue; }
    var info = result["chat_info"]!;
    lines.Add(string.Join(",", Csv(chatId), Csv((string)info["name"]!), Csv((string)info["owner"]!),
        info["userlist"]!.AsArray().Count));
}

// ④ 用带 BOM 的 UTF-8 保存：Excel 双击打开时才能认出中文，否则是乱码
File.WriteAllLines("chats.csv", lines, Encoding.UTF8);
Console.WriteLine($"已写入 {Path.GetFullPath("chats.csv")}，共 {lines.Count - 1} 个群");
