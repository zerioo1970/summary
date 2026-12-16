// Ch05Demo\Program.cs（第 3 步：请求体里的中文会变成 \uXXXX，服务器能不能认出来）
using System.Net.Http.Json;
using System.Text.Encodings.Web;   // JavaScriptEncoder 在这里
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var body = new { name = "测试群", userlist = new[] { "zhangsan", "lisi" } };

// ① 默认设置：中文被转成 \uXXXX。这就是 PostAsJsonAsync 实际发出去的样子
Console.WriteLine($"① 默认：{JsonSerializer.Serialize(body, JsonSerializerOptions.Web)}");

// ② 只为了给人看：换一个不转义中文的编码器。发请求时不需要这样做
var forHuman = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
Console.WriteLine($"② 给人看：{JsonSerializer.Serialize(body, forHuman)}");

// ③ 照默认方式发出去，再用 appchat/get 把群名读回来，看服务器存下的是什么
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
string chatid = (string)result["chatid"]!;

var info = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatid}");
if ((int)info!["errcode"]! != 0) { Console.WriteLine(info.ToJsonString()); return; }

// ④ 同一个返回，两种打印方式：ToJsonString() 又会转义；按字段取出来是正常中文
Console.WriteLine($"③ ToJsonString()：{info["chat_info"]!.ToJsonString()}");
Console.WriteLine($"④ 按字段取：群名 = {info["chat_info"]!["name"]}");

// ⑤ PostAsJsonAsync 的第三个参数可以指定序列化设置。传 forHuman，发出去的请求体里就是原样的中文
var resp2 = await http.PostAsJsonAsync($"appchat/create?access_token={token}", body, forHuman);
var result2 = await resp2.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"⑤ 不转义中文再建一个群：{result2!.ToJsonString()}");
