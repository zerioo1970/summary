// Ch05Demo\Program.cs（第 2 步：用 PostAsJsonAsync 把请求体发给 appchat/create）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② POST：access_token 照旧放在地址里，业务数据写成匿名对象，PostAsJsonAsync 把它序列化成请求体
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "2026年超声项目群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
});

// ③ resp 是整个 HTTP 回答，ReadFromJsonAsync 把回答的正文读成 JsonNode
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());

if ((int)result["errcode"]! != 0) return;   // 出错时上一行已经打印了原因
Console.WriteLine($"建群成功，chatid：{result["chatid"]}");
