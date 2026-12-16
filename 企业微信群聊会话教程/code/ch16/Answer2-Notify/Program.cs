// Ch16Demo\Program.cs（练习 2：换群主后在群里发一条通知）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string newOwner = "wangwu";
string newOwnerName = "王五";            // 接口只给账号不给姓名（第 11 章），这里直接写

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 换群主
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    owner = newOwner,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"群主已换成 {newOwner}");

// ③ 发一条文本消息告诉大家（appchat/send 第 19 章细讲，这里只用最简单的文本）
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,
    msgtype = "text",
    text = new { content = $"本群群主已变更为{newOwnerName}，群管理事宜请联系{newOwnerName}。" },
}, json);
var sendResult = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendResult!["errcode"]! != 0)
{
    // 群主已经换好了，只是通知没发出去：说清楚是哪一步失败，免得有人重复换群主
    Console.WriteLine($"群主已换好，但通知没发出去：{sendResult.ToJsonString()}");
    return;
}
Console.WriteLine("通知已发到群里");
