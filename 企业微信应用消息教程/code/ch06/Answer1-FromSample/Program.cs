// Ch06Demo\Program.cs（练习 1：把一段请求示例 JSON 改写成匿名对象）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（6.4 节）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// 题目给的示例 JSON（C# 11 的原始字符串 """…"""，里面的双引号不用转义）
string sample = """
{"touser":"lisi|zhaoliu","msgtype":"text","agentid":1000002,"text":{"content":"今晚 20:00 值班交接，请提前 10 分钟到岗。"},"safe":0}
""";

// 一个 JSON 字段对应一个属性；{ } 对应 new { }；数字不加引号
var body = new
{
    touser = "lisi|zhaoliu",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "今晚 20:00 值班交接，请提前 10 分钟到岗。" },
    safe = 0,
};

// 序列化成 JsonNode 和示例比较。DeepEquals 逐个字段比较值，不管字段顺序和空格
Console.WriteLine($"匿名对象：{JsonSerializer.Serialize(body, json)}");
Console.WriteLine($"和示例一致：{JsonNode.DeepEquals(JsonNode.Parse(sample), JsonSerializer.SerializeToNode(body, json))}");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString(json)}");
