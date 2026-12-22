// Ch04Demo\Program.cs（第 2 步：JsonNode 的几种取值写法）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }

// ① 按字段名取出来的还是一个 JsonNode，不是 int。GetValueKind() 看它在 JSON 里是什么类型
JsonNode? errcodeNode = tokenJson["errcode"];
Console.WriteLine($"① errcode 在 JSON 里是：{errcodeNode!.GetValueKind()}，access_token 是：{tokenJson["access_token"]!.GetValueKind()}");

// ② 两种转成 int 的写法，结果一样。本书统一用第一种 (int)
int a = (int)tokenJson["errcode"]!;
int b = tokenJson["errcode"]!.GetValue<int>();
Console.WriteLine($"② (int) 得到 {a}，GetValue<int>() 得到 {b}");

// ③ 字符串字段：(string) 和 ToString() 得到的是不带引号的内容，ToJsonString() 带引号
string token = (string)tokenJson["access_token"]!;
Console.WriteLine($"③ (string)：{token}");
Console.WriteLine($"   ToString()：{tokenJson["access_token"]}");
Console.WriteLine($"   ToJsonString()：{tokenJson["access_token"]!.ToJsonString()}");

// ④ 字段不存在时，按字段名取到的是 null，不会抛异常
JsonNode? missing = tokenJson["nickname"];
Console.WriteLine($"④ nickname 字段是 null 吗：{missing is null}");

// ⑤ 可能不存在的字段，转成 string? 再用 ?? 给默认值
string nickname = (string?)tokenJson["nickname"] ?? "（没有这个字段）";
Console.WriteLine($"⑤ nickname：{nickname}");
