// Ch16Demo\Program.cs（第 1 步：用 markdown 发一条报销审批结果）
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

// ② markdown 内容：只用官方列出的语法（标题、加粗、引用、三种颜色、行内代码、链接）
string no = "BX20261216-008";
string content = $"""
    ## 报销审批结果
    **单号**：{no}
    > 申请人：张三
    > 金额：<font color="warning">1,280.00 元</font>
    > 状态：<font color="info">已通过</font>
    > 审批时间：<font color="comment">2026-12-16 10:15</font>

    可以在 `我的报销` 里查看，或者点击：[查看审批详情](https://oa.example.com/expense/view?no={no})
    """;
content = content.ReplaceLineEndings("\n");   // 和文本消息一样，换行统一用 \n（第 15 章）

// markdown 也是最长 2048 字节，这里先算出来看看
Console.WriteLine($"markdown 共 {Encoding.UTF8.GetByteCount(content)} 字节（上限 2048）");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "markdown",          // 类型换成 markdown
    agentid = agentId,
    markdown = new { content },    // 字段名和 msgtype 一样，里面同样只有 content
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
