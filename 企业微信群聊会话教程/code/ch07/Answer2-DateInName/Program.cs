// Ch07Demo\Program.cs（练习 2 参考答案：群名带上当天日期）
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

// ② 群名在发请求前拼好。yyyy-MM-dd 固定格式，不受电脑区域设置影响
string name = $"{DateTime.Today:yyyy-MM-dd} 例会群";

var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name,                                    // 等于 name = name
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"建群成功：{name}，chatid：{result["chatid"]}");
