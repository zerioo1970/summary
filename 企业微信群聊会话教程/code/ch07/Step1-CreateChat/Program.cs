// Ch07Demo\Program.cs（第 1 步：建一个 3 人的群）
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

// ② 建群：群名、群主、成员。这里没写 chatid，由服务器生成
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "2026年超声项目群",                          // 群名，最多 50 个字，超过会被截断
    owner = "zhangsan",                                  // 群主，必须是 userlist 里的人
    userlist = new[] { "zhangsan", "lisi", "wangwu" },   // 成员账号，至少 2 人
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());               // 先看一眼服务器的原始返回

// ③ errcode 不是 0 就停（第 6 章讲过）；是 0 才取 chatid
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"建群成功，chatid：{result["chatid"]}");
Console.WriteLine("这个 chatid 只返回这一次，请记下来（第 9 章改成存进数据库）");
