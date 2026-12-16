// Ch09Demo\Program.cs（练习 1 参考答案：建群时同时写入用途说明）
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
string purpose = "2027年彩超新品项目，立项单号 LX2027001";   // 只存在自己的库里，企业微信不知道

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 建群。请求体里没有 purpose：appchat/create 没有这个参数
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

// ③ 写库时多一列 Purpose
using var conn = new SqlConnection(connStr);
conn.Open();
using var cmd = new SqlCommand(
    "INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose) VALUES (@ChatId, @ChatName, @OwnerId, @Purpose)", conn);
cmd.Parameters.AddWithValue("@ChatId", newChatId);
cmd.Parameters.AddWithValue("@ChatName", chatName);
cmd.Parameters.AddWithValue("@OwnerId", owner);
cmd.Parameters.AddWithValue("@Purpose", purpose);
cmd.ExecuteNonQuery();
Console.WriteLine($"已写入 dbo.WeComAppChat，用途：{purpose}");
