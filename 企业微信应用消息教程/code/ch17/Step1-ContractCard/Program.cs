// Ch17Demo\Program.cs（第 1 步：发一张合同到期的文本卡片）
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

// ② 卡片的四个字段
string contractNo = "HT-2026-0158";
string title = "合同到期提醒";
// description 里用 div 的 class 选颜色：gray 灰色、normal 黑色、highlight 高亮；<br> 换行
string description =
    "<div class=\"gray\">2026年12月16日</div>" +
    $"<div class=\"normal\">合同号：{contractNo}<br>客户：示例客户有限公司<br>到期日：2026-12-31</div>" +
    "<div class=\"highlight\">请在 12 月 25 日前完成续签</div>";
string url = $"https://oa.example.com/contract/view?no={contractNo}";   // 必须带 https:// 或 http://
string btntxt = "查看合同";                                             // 不超过 4 个字

// 官方：title 不超过 128 个字符、description 不超过 512 个字符，超过会被自动截断
Console.WriteLine($"title {title.Length} 个字符，description {description.Length} 个字符，btntxt {btntxt.Length} 个字");
if (description.Length > 512) Console.WriteLine("description 超过 512 个字符，后面的内容会被截断");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "textcard",
    agentid = agentId,
    textcard = new { title, description, url, btntxt },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
