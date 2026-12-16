// Ch07Demo\Program.cs（第 2 步：不指定群主）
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

// ② 建群：这次不写 owner，服务器从 userlist 里选一个人当群主
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "销售部周例会群",
    userlist = new[] { "zhangsan", "lisi", "zhaoliu" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
string chatId = (string)result["chatid"]!;
Console.WriteLine($"建群成功，chatid：{chatId}");

// ③ 想知道群主是谁，建群的返回里没有，只能再查一次。
//    这里先借用第 11 章的 appchat/get，只取群主一个字段
var info = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)info!["errcode"]! != 0) { Console.WriteLine(info.ToJsonString()); return; }
Console.WriteLine($"服务器选的群主：{info["chat_info"]!["owner"]}");
