// Ch24Demo\Program.cs（第 1 步：给李四发一张「报销审批通过」的文本通知型模板卡片）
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

string billNo = "BX-2026-1216-007";
string detailUrl = $"https://oa.example.com/expense/view?no={billNo}";

// ② 发模板卡片。卡片的内容全在 template_card 里，按卡片从上到下的顺序写
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "lisi",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "text_notice",                                   // 文本通知型
        source = new { desc = "报销系统", desc_color = 0 },           // 卡片左上角的来源，0 灰色
        main_title = new { title = "报销审批通过", desc = $"单号 {billNo}" },
        emphasis_content = new { title = "3,280.00", desc = "报销金额（元）" },   // 放大显示的关键数据
        quote_area = new { title = "审批意见", quote_text = "张三：费用合理，同意。" },
        sub_title_text = "款项预计 3 个工作日内打到工资卡。",
        // 二级标题 + 文本的列表，最多 6 项。这里每项字段都一样，new[] 能推断出同一个匿名类型
        horizontal_content_list = new[]
        {
            new { keyname = "申请人", value = "李四" },
            new { keyname = "费用类型", value = "差旅费" },
            new { keyname = "审批人", value = "张三" },
        },
        jump_list = new[] { new { type = 1, title = "查看报销单", url = detailUrl } },   // 卡片底部的跳转链接，最多 3 个
        card_action = new { type = 1, url = detailUrl },             // 点卡片空白处跳到哪里，文本通知型必填
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
