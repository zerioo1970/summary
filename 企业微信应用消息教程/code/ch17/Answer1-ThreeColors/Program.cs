// Ch17Demo\Program.cs（练习 1：报销被驳回的卡片，三种颜色都用上）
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

// ② 原始字符串字面量里 class="gray" 的双引号不用转义；拼好后去掉换行，卡片里的换行只靠 <br> 和 div
string no = "BX20261216-009";
string description = $"""
    <div class="gray">{DateTime.Now:yyyy年M月d日 HH:mm}</div>
    <div class="normal">单号：{no}<br>金额：3,560.00 元</div>
    <div class="highlight">驳回原因：缺少住宿发票，请补齐后重新提交</div>
    """.ReplaceLineEndings("");
Console.WriteLine(description);

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "lisi",
    msgtype = "textcard",
    agentid = agentId,
    textcard = new
    {
        title = "报销单被驳回",
        description,
        url = $"https://oa.example.com/expense/edit?no={no}",
        btntxt = "重新提交",
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
