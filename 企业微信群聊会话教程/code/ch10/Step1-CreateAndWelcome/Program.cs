// Ch10Demo\Program.cs（第 1 步：建群后马上发一条欢迎消息）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

string chatId = "proj2027001";          // 第 8 章的命名规则：proj + 项目编号
string chatName = "2027年彩超新品项目群";

// ② 建群（第 7、8 章讲过）
var createResp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = chatName,
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
    chatid = chatId,
}, json);
var created = await createResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)created!["errcode"]! != 0) { Console.WriteLine($"建群失败：{created.ToJsonString()}"); return; }
Console.WriteLine($"建群成功，chatid：{chatId}");
// （第 9 章在这里把 chatid 写进数据库，本章省略）

// ③ 马上往群里发一条文本消息，让群出现在成员的会话列表里（appchat/send 第 19 章细讲）
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,                    // 发到哪个群：就用刚建好的那个
    msgtype = "text",                   // 消息类型：文本
    text = new { content = $"大家好，「{chatName}」已建好，项目通知会发在这里。" },
}, json);
var sent = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sent!["errcode"]! != 0) { Console.WriteLine($"欢迎消息发送失败：{sent.ToJsonString()}"); return; }
Console.WriteLine("欢迎消息已发出");
