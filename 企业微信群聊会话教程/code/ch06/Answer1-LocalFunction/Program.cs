// Ch06Demo\Program.cs（练习 1：把检查 errcode 的几行写成本地函数，用在两次调用上）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if (Failed("取 token", tokenJson)) return;
string token = (string)tokenJson!["access_token"]!;

var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "2026年超声项目群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if (Failed("建群", result)) return;

Console.WriteLine($"建群成功，chatid：{result!["chatid"]}");

// 本地函数：顶级语句的程序里，函数写在文件最后。
// 出错时打印「哪一步」和整个返回，返回 true；成功返回 false。
// return 不能写在函数里：函数里的 return 只结束函数，结束不了程序，所以由调用的地方 return
bool Failed(string step, JsonNode? r)
{
    if ((int)r!["errcode"]! == 0) return false;
    Console.WriteLine($"【{step}】失败：{r.ToJsonString()}");
    return true;
}
