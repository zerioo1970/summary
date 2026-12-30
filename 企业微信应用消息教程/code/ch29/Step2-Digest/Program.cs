// Ch29Demo\Program.cs（第 2 步：同一个人的多条通知合并成一条汇总）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 待发的通知：（接收人, 订单号）。张三 35 个订单，李四 3 个
var items = new List<(string User, string OrderNo)>();
for (int i = 1; i <= 35; i++) items.Add(("zhangsan", $"DD20260305{i:000}"));
for (int i = 36; i <= 38; i++) items.Add(("lisi", $"DD20260305{i:000}"));

// 按接收人分组，每人只发一条。订单号最多列 20 个，免得超过 2048 字节（第 15 章）
foreach (var g in items.GroupBy(x => x.User))
{
    var orders = g.Select(x => x.OrderNo).ToList();
    string list = string.Join("\n", orders.Take(20));
    if (orders.Count > 20) list += $"\n……共 {orders.Count} 个，其余请在系统里查看";
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = g.Key,
        msgtype = "text",
        agentid = agentId,
        text = new { content = $"你负责的 {orders.Count} 个订单已发货：\n{list}" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发给 {g.Key} 失败：{result.ToJsonString(json)}"); continue; }
    Console.WriteLine($"已发给 {g.Key}：{orders.Count} 个订单合成 1 条，msgid：{result["msgid"]}");
}
