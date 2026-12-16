// Ch06Demo\Program.cs（第 2 步：用 PostAsJsonAsync 把请求体发给 message/send）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② POST：access_token 照旧放在地址里，消息内容写成匿名对象，PostAsJsonAsync 把它序列化成请求体
//    请求体先照抄，第 8 章逐个讲这几个字段
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "你的报销单已审批通过。" },
});

// ③ resp 是整个 HTTP 回答，ReadFromJsonAsync 把回答的正文读成 JsonNode
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
Console.WriteLine($"errcode：{result["errcode"]}，msgid：{result["msgid"]}");
