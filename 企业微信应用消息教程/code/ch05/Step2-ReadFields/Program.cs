// Ch05Demo\Program.cs（第 3 步：JsonNode 的几种取值写法）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
// 这一行把「判断 errcode」和「出错时打印」合在一起，以后每个程序都这样写
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }

// ① 按字段名取出来的还是一个 JsonNode，不是 int。GetValueKind() 看它在 JSON 里是什么类型
Console.WriteLine($"① errcode 是 {tokenJson["errcode"]!.GetValueKind()}，access_token 是 {tokenJson["access_token"]!.GetValueKind()}");

// ② 两种转成 int 的写法，结果一样。本书统一用 (int)
int a = (int)tokenJson["errcode"]!;
int b = tokenJson["errcode"]!.GetValue<int>();
Console.WriteLine($"② (int) 得到 {a}，GetValue<int>() 得到 {b}");

// ③ 字符串字段：(string) 和 ToString() 得到不带引号的内容，ToJsonString() 带引号
Console.WriteLine($"③ (string)：{(string)tokenJson["access_token"]!}");
Console.WriteLine($"   ToString()：{tokenJson["access_token"]!.ToString()}");
Console.WriteLine($"   ToJsonString()：{tokenJson["access_token"]!.ToJsonString()}");

// ④ 直接插进 $"…" 里，等于调用 ToString()；节点是 null 时插进去是空字符串，不报错
Console.WriteLine($"④ 插值：[{tokenJson["expires_in"]}]，不存在的字段插值：[{tokenJson["nickname"]}]");

// ⑤ 字段不存在时，按字段名取到的是 null，不会抛异常
Console.WriteLine($"⑤ nickname 字段是 null 吗：{tokenJson["nickname"] is null}");

// ⑥ 可能不存在的字段，转成 string? 再用 ?? 给默认值
string nickname = (string?)tokenJson["nickname"] ?? "（没有这个字段）";
Console.WriteLine($"⑥ nickname：{nickname}");
