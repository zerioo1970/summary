// Ch05Demo\Program.cs（练习 2：用匿名对象写 appchat/update 的请求体）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 字段名照抄官方文档「修改群聊会话」：chatid、name、add_user_list，带下划线、全小写
var body = new
{
    chatid = "proj2026",
    name = "2026年超声项目群（二期）",
    add_user_list = new[] { "zhaoliu" },
};

var forHuman = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
Console.WriteLine($"请求体：{JsonSerializer.Serialize(body, forHuman)}");

var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString()}");
