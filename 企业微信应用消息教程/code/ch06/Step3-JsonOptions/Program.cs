// Ch06Demo\Program.cs（第 3 步：加上 json 设置，请求体里的中文原样发出）
using System.Net.Http.Json;
using System.Text.Encodings.Web;   // JavaScriptEncoder 在这里
using System.Text.Json;            // JsonSerializerOptions、JsonSerializer 在这里
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（6.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）。出错时用 ToJsonString(json) 打印，中文也能看懂
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var body = new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "你的报销单<1024号>已审批通过 & 已付款。" },
};

// 同一个对象，两种设置序列化，对比一下
string escaped = JsonSerializer.Serialize(body, JsonSerializerOptions.Web);   // 第 2 步发出去的样子
string relaxed = JsonSerializer.Serialize(body, json);                         // 加了 json 设置之后发出去的样子
Console.WriteLine($"① 默认设置：{escaped}");
Console.WriteLine($"② json 设置：{relaxed}");

// 按 JSON 标准两种写法是同一个字符串：各自解析回来，比较消息内容
Console.WriteLine($"③ 解析后内容相同：{(string)JsonNode.Parse(escaped)!["text"]!["content"]! == (string)JsonNode.Parse(relaxed)!["text"]!["content"]!}");

// ② 发消息：第三个参数传 json，请求体就是 ② 的样子
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"④ 返回：{result!.ToJsonString(json)}");

// 打印含中文的 JsonNode：不带参数的 ToJsonString() 又会转义，传 json 才是原样
var node = JsonNode.Parse(relaxed)!;
Console.WriteLine($"⑤ ToJsonString()：{node["text"]!.ToJsonString()}");
Console.WriteLine($"⑥ ToJsonString(json)：{node["text"]!.ToJsonString(json)}");
Console.WriteLine($"⑦ 按字段取：{node["text"]!["content"]}");
