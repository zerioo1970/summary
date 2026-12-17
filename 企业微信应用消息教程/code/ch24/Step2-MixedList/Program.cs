// Ch24Demo\Program.cs（第 2 步：列表里有的项是普通文字、有的是链接、有的点开成员详情）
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

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "lisi",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "text_notice",
        source = new { desc = "报销系统", desc_color = 0 },
        main_title = new { title = "报销审批通过", desc = $"单号 {billNo}" },
        emphasis_content = new { title = "3,280.00", desc = "报销金额（元）" },
        // 三项的字段各不相同，匿名类型就不一样。数组声明成 object[]，每个元素按自己的实际类型序列化
        horizontal_content_list = new object[]
        {
            new { keyname = "申请人", value = "李四" },
            new { type = 1, keyname = "报销单", value = "点击查看", url = detailUrl },      // 1：跳转网址
            new { type = 3, keyname = "审批人", value = "张三", userid = "zhangsan" },     // 3：点开成员详情
        },
        card_action = new { type = 1, url = detailUrl },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ② 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
