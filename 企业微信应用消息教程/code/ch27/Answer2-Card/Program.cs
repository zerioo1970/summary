// Ch27Demo\Program.cs（练习 2：模板卡片的一级标题里写申请人账号）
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

// ② 文本通知型模板卡片（第 24 章）：main_title.title、main_title.desc、sub_title_text 等字段支持 id 转译
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "text_notice",
        main_title = new { title = "$userName=zhaoliu$ 的报销单待审批", desc = "$departmentName=3$" },
        sub_title_text = "金额 1,280.00 元，提交时间 3 月 5 日",
        card_action = new { type = 1, url = "https://example.com/expense/BX20260305" },
    },
    enable_id_trans = 1,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
