// Ch05Demo\Program.cs（练习 1：发请求前先打印请求体 JSON）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 先把匿名对象放进变量，打印和发送用的是同一个对象，打印出来的就是发出去的
var body = new
{
    name = "2026年超声项目群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
};

// 打印用的设置：复制一份 json 设置（中文同样不转义），再打开 WriteIndented 让 JSON 分行缩进
var forHuman = new JsonSerializerOptions(json) { WriteIndented = true };
Console.WriteLine("要发送的请求体：");
Console.WriteLine(JsonSerializer.Serialize(body, forHuman));

var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", body, json);   // 发送用 json 设置：一行，不缩进
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString()}");
