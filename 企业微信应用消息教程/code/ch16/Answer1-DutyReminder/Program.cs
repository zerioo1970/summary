// Ch16Demo\Program.cs（练习 1：给值班人员发一条 markdown 值班提醒）
using System.Net.Http.Json;
using System.Text;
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

// ② 值班日期用当天日期；重点用 warning（橙红色），次要信息用 comment（灰色）
string today = DateTime.Now.ToString("yyyy-MM-dd");
string content = $"""
    ### 今晚值班提醒
    **值班日期**：<font color="warning">{today}</font>
    **值班时间**：20:00 - 次日 08:00
    > 交接地点：3 楼监控室
    > <font color="comment">如需换班，请提前 1 天在 OA 里提交申请</font>

    [查看值班表](https://oa.example.com/duty/list?date={today})
    """.ReplaceLineEndings("\n");
Console.WriteLine(content);
Console.WriteLine($"共 {Encoding.UTF8.GetByteCount(content)} 字节");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    totag = "1",                   // 标签 1「值班人员」（第 11 章）
    msgtype = "markdown",
    agentid = agentId,
    markdown = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
