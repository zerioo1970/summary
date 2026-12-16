// Ch05Demo\Program.cs（第 3 步：请求体里的中文原样发出，不转成 \uXXXX）
using System.Net.Http.Json;
using System.Text.Encodings.Web;   // JavaScriptEncoder 在这里
using System.Text.Json;            // JsonSerializerOptions、JsonSerializer 在这里
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var body = new
{
    name = "2026年超声项目群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
};

// 同一个对象，两种设置序列化，对比一下
string escaped = JsonSerializer.Serialize(body, JsonSerializerOptions.Web);   // 第 2 步 PostAsJsonAsync 发出去的样子
string relaxed = JsonSerializer.Serialize(body, json);                         // 加了 json 设置之后发出去的样子
Console.WriteLine($"① 默认设置：{escaped}");
Console.WriteLine($"② json 设置：{relaxed}");

// 默认设置连 < > & 也转义，后面发 @某人、markdown、带参数的链接时会遇到
var symbols = new { content = "<@lisi> A&B" };
Console.WriteLine($"③ 符号：{JsonSerializer.Serialize(symbols, JsonSerializerOptions.Web)} 和 {JsonSerializer.Serialize(symbols, json)}");

// 按 JSON 标准两种写法是同一个字符串：各自解析回来，比较群名
Console.WriteLine($"④ 解析后群名相同：{(string)JsonNode.Parse(escaped)!["name"]! == (string)JsonNode.Parse(relaxed)!["name"]!}");

// 发送时把 json 传给第三个参数，请求体就是 ② 的样子
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
string chatid = (string)result["chatid"]!;
Console.WriteLine($"⑤ 建群成功，chatid：{chatid}");

// 用 appchat/get 读回来。ToJsonString() 打印时也会转义中文，传 json 就不会
var info = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatid}");
if ((int)info!["errcode"]! != 0) { Console.WriteLine(info.ToJsonString()); return; }
Console.WriteLine($"⑥ ToJsonString()：{info["chat_info"]!.ToJsonString()}");
Console.WriteLine($"⑦ ToJsonString(json)：{info["chat_info"]!.ToJsonString(json)}");
Console.WriteLine($"⑧ 按字段取：群名 = {info["chat_info"]!["name"]}");
