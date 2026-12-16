// Ch12Demo\Program.cs（第 2 步：逐个调 appchat/get，输出清单，查不到的跳过并记下来）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// ① 先把表里的群全部读进一个 List，读完就关连接。后面调接口要花时间，不占着连接
var chats = new List<(string ChatId, string ChatName)>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT ChatId, ChatName FROM dbo.WeComAppChat WHERE IsActive = 1 ORDER BY CreateTime", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        chats.Add((((string)reader["ChatId"]).Trim(), (string)reader["ChatName"]));   // Trim：防止录入时多了空格
}
Console.WriteLine($"表里有 {chats.Count} 个在用的群，逐个查询：");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token（第 4 章讲过）。一个 token 查完全部群，不用每个群取一次
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 逐个查。一个群查不到，记下来，接着查下一个
var failed = new List<string>();
foreach (var c in chats)
{
    var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={c.ChatId}");
    int errcode = (int)result!["errcode"]!;
    if (errcode != 0)
    {
        string reason = ((string)result["errmsg"]!).Split(',')[0];   // 只要逗号前的错误说明，去掉 hint 等
        Console.WriteLine($"× {c.ChatId,-10} 查询失败 {errcode}：{reason}");
        failed.Add($"{c.ChatId}（{errcode}）");
        continue;                     // 不是 return：别的群还要查
    }

    var info = result["chat_info"]!;
    string name = (string)info["name"]!;
    int memberCount = info["userlist"]!.AsArray().Count;
    Console.WriteLine($"√ {c.ChatId,-10} {name}  群主 {info["owner"]}  {memberCount} 人");
    if (name != c.ChatName)
        Console.WriteLine($"    群名和库里不一致：库里是「{c.ChatName}」，企业微信里是「{name}」");
}

Console.WriteLine($"查询完毕：成功 {chats.Count - failed.Count} 个，失败 {failed.Count} 个");
if (failed.Count > 0) Console.WriteLine($"查不到的群：{string.Join("、", failed)}");
