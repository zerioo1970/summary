// Ch09Demo\Program.cs（练习 2 参考答案：写库失败时把 chatid 追加到 lost-chatid.txt）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

string chatId = "proj2027001";
string chatName = "2027年彩超新品项目群";
string owner = "zhangsan";
string[] members = { "zhangsan", "lisi", "wangwu" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 建群
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = chatName,
    owner = owner,
    userlist = members,
    chatid = chatId,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
string newChatId = (string)result["chatid"]!;
Console.WriteLine($"建群成功，chatid：{newChatId}");

// ③ 写库。只包住写库这一段：群已经建好了，这里出什么错都不能让 chatid 丢掉
try
{
    using var conn = new SqlConnection(connStr);
    conn.Open();
    using var cmd = new SqlCommand(
        "INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId) VALUES (@ChatId, @ChatName, @OwnerId)", conn);
    cmd.Parameters.AddWithValue("@ChatId", newChatId);
    cmd.Parameters.AddWithValue("@ChatName", chatName);
    cmd.Parameters.AddWithValue("@OwnerId", owner);
    cmd.ExecuteNonQuery();
    Console.WriteLine("已写入 dbo.WeComAppChat");
}
catch (SqlException ex)
{
    // 一行一个群，用 Tab 隔开：以后可以直接粘进 Excel，或照着写 INSERT 补录
    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{newChatId}\t{chatName}\t{owner}\t错误号 {ex.Number}：{ex.Message}";
    File.AppendAllText("lost-chatid.txt", line.ReplaceLineEndings(" ") + Environment.NewLine);   // 错误信息里的换行换成空格，保证一个群一行
    Console.WriteLine($"写库失败（错误号 {ex.Number}），chatid 已追加到 {Path.GetFullPath("lost-chatid.txt")}");
    Environment.ExitCode = 1;     // 让调用它的人（以后是任务计划程序，第 31 章）知道这次没有完全成功
}
