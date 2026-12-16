// Ch09Demo\Program.cs（第 2 步：建群成功后，马上把 chatid 写进数据库）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// 要建的群（实际项目里从立项表读出来，第 8 章的命名规则）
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

// ② 先建群（第 7、8 章）
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = chatName,
    owner = owner,
    userlist = members,
    chatid = chatId,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
// 建群失败就到此为止，数据库里不写任何东西
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// 先打印到屏幕：万一下面写库失败，至少屏幕上还有 chatid，可以手工补录
string newChatId = (string)result["chatid"]!;
Console.WriteLine($"建群成功，chatid：{newChatId}");

// ③ 再写库：参数化 SqlCommand，和 WebForm 里的写法一样
using var conn = new SqlConnection(connStr);
conn.Open();
using var cmd = new SqlCommand(
    "INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId) VALUES (@ChatId, @ChatName, @OwnerId)", conn);
cmd.Parameters.AddWithValue("@ChatId", newChatId);     // 用返回里的 chatid，不用自己算的那个
cmd.Parameters.AddWithValue("@ChatName", chatName);
cmd.Parameters.AddWithValue("@OwnerId", owner);
int rows = cmd.ExecuteNonQuery();
Console.WriteLine($"已写入 dbo.WeComAppChat：{rows} 行");
