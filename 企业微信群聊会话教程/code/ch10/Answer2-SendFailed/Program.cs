// Ch10Demo\Program.cs（练习 2 参考答案：欢迎消息没发出去时说清楚群已经建好了）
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

// ② 建群：失败就停，后面没有意义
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

// ③ 发欢迎消息
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,
    msgtype = "text",
    text = new { content = $"大家好，「{chatName}」已建好，项目通知会发在这里。" },
}, json);
var sent = await sendResp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 发送失败时，群已经建好了，不能当成「什么都没发生」。
//    把 chatid 和错误都说清楚，方便人工补发（第 19 章的程序可以单独补发）
if ((int)sent!["errcode"]! != 0)
{
    Console.WriteLine($"群已建好（chatid：{chatId}），但欢迎消息没发出去");
    Console.WriteLine($"原因：{sent.ToJsonString()}");
    Console.WriteLine("群可能暂时不显示在成员的会话列表里，请补发一条消息");
    return;
}
Console.WriteLine("欢迎消息已发出");
