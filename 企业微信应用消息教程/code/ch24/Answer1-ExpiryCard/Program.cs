// Ch24Demo\Program.cs（练习 1：合同到期提醒卡片，关键数据是「还剩几天」）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 合同数据。实际工作中从合同表查出来（第 14 章）
string contractNo = "HT-2026-0158";
string customer = "示例客户有限公司";
DateTime expire = new DateTime(2026, 12, 31);
DateTime today = args.Length > 0 ? DateTime.Parse(args[0]) : DateTime.Today;   // 可以在命令行指定「今天」来测试
int days = (expire - today).Days;
string url = $"https://oa.example.com/contract/view?no={contractNo}";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "text_notice",
        // 剩 7 天以内来源文字用红色（2），否则黑色（1）
        source = new { desc = "合同管理", desc_color = days <= 7 ? 2 : 1 },
        main_title = new { title = "合同即将到期", desc = $"{contractNo}，{customer}" },
        emphasis_content = new { title = $"{days} 天", desc = $"距到期（{expire:yyyy-MM-dd}）" },
        horizontal_content_list = new[]
        {
            new { keyname = "客户", value = customer },
            new { keyname = "到期日", value = $"{expire:yyyy-MM-dd}" },
            new { keyname = "负责人", value = "张三" },
        },
        jump_list = new[]
        {
            new { type = 1, title = "查看合同", url },
            new { type = 1, title = "发起续签", url = $"https://oa.example.com/contract/renew?no={contractNo}" },
        },
        card_action = new { type = 1, url },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已提醒张三：{contractNo} 还剩 {days} 天，msgid：{result["msgid"]}");
