// Ch17Demo\Program.cs（练习 2：按几条合同数据逐条发卡片给华东区，链接里的中文要编码）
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

// ② 这几条数据在真实程序里来自数据库（第 14、30 章），这里直接写在数组里
var contracts = new[]
{
    (No: "HT-2026-0158", Customer: "示例客户有限公司", Expire: new DateTime(2026, 12, 31)),
    (No: "HT-2026-0163", Customer: "华东贸易 & 物流", Expire: new DateTime(2027, 1, 5)),
};

foreach (var c in contracts)
{
    int days = (c.Expire - DateTime.Today).Days;
    // 链接里的中文、空格、& 要用 Uri.EscapeDataString 编码，否则 & 会被当成参数分隔符
    string url = $"https://oa.example.com/contract/view?no={c.No}&customer={Uri.EscapeDataString(c.Customer)}";
    string description =
        $"<div class=\"gray\">到期日 {c.Expire:yyyy-MM-dd}</div>" +
        $"<div class=\"normal\">合同号：{c.No}<br>客户：{c.Customer}</div>" +
        $"<div class=\"highlight\">还有 {days} 天到期</div>";
    Console.WriteLine(url);

    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        toparty = "3",                 // 部门 3 华东区（第 10 章）
        msgtype = "textcard",
        agentid = agentId,
        textcard = new { title = $"合同 {c.No} 即将到期", description, url, btntxt = "查看合同" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）：一条失败不影响下一条
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"  {c.No} 发送失败：{result.ToJsonString(json)}"); continue; }
    Console.WriteLine($"  {c.No} 已发送，msgid：{result["msgid"]}");
    foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
        if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
}
