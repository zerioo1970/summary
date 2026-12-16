// Ch04Demo\Program.cs（第 1 步：用企业 ID 和 Secret 换 access_token）
using System.Net.Http.Json;      // GetFromJsonAsync 在这个命名空间里，ImplicitUsings 不会自动加
using System.Text.Json.Nodes;    // JsonNode 在这个命名空间里

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章 2.5 节）
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章 2.3 节）

// 所有接口的地址都以这一段开头。末尾的 / 不能少，否则 cgi-bin 会在拼地址时丢掉
var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// 发 GET 请求，把返回的 JSON 文本解析成 JsonNode，之后按字段名取值
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");

// 第一次调接口，先把服务器回的原始 JSON 整个打印出来看看
Console.WriteLine(tokenJson!.ToJsonString());

// errcode 不是 0 说明出错了。上一行已经打印了错误内容，直接结束程序（第 6 章细讲）
if ((int)tokenJson["errcode"]! != 0) return;

string token = (string)tokenJson["access_token"]!;   // 调用凭证，后面每个接口的地址里都要带上它
int expiresIn = (int)tokenJson["expires_in"]!;        // 有效秒数，正常是 7200，以返回值为准

Console.WriteLine($"access_token：{token}");
Console.WriteLine($"有效期：{expiresIn} 秒");
