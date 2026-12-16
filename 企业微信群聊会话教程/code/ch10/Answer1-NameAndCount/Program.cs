// Ch10Demo\Program.cs（练习 1 参考答案：欢迎消息里写上群名和成员人数）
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

string chatId = "proj2027001";
string chatName = "2027年彩超新品项目群";
string[] members = { "zhangsan", "lisi", "wangwu" };   // 名单只写一次，建群和欢迎消息都用它

// ② 建群
var createResp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = chatName,
    owner = "zhangsan",
    userlist = members,
    chatid = chatId,
}, json);
var created = await createResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)created!["errcode"]! != 0) { Console.WriteLine($"建群失败：{created.ToJsonString()}"); return; }
Console.WriteLine($"建群成功，chatid：{chatId}");

// ③ 欢迎消息：\n 是换行
string content = $"欢迎加入「{chatName}」\n本群共 {members.Length} 人，项目通知会发在这里。";
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,
    msgtype = "text",
    text = new { content },             // 等于 content = content
}, json);
var sent = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sent!["errcode"]! != 0) { Console.WriteLine($"欢迎消息发送失败：{sent.ToJsonString()}"); return; }
Console.WriteLine("欢迎消息已发出：");
Console.WriteLine(content);
