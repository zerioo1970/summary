// Ch25Demo\Program.cs（练习 1：客户答谢会报名通知，大图 + 三项垂直内容 + 引用区 + 两个跳转）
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

string signUrl = "https://oa.example.com/event/2027-thanks/signup";

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    totag = "2",                   // 标签「管理层」：张三、王五、孙七（孙七不在可见范围内，第 11 章）
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "news_notice",
        source = new { desc = "市场部", desc_color = 3 },                // 3 绿色
        main_title = new { title = "2027 客户答谢会", desc = "请在 12 月 25 日前报名" },
        card_image = new { url = "https://www.example.com/images/thanks-2027.jpg", aspect_ratio = 1.8 },
        quote_area = new { title = "总经理寄语", quote_text = "感谢每一位客户经理一年的付出。" },
        vertical_content_list = new[]
        {
            new { title = "时间", desc = "2027 年 1 月 8 日 14:00–17:30" },
            new { title = "地点", desc = "公司 3 楼多功能厅" },
            new { title = "名额", desc = "每位客户经理可邀请 2 位客户" },
        },
        jump_list = new[]
        {
            new { type = 1, title = "立即报名", url = signUrl },
            new { type = 1, title = "查看议程", url = "https://oa.example.com/event/2027-thanks/agenda" },
        },
        card_action = new { type = 1, url = signUrl },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
