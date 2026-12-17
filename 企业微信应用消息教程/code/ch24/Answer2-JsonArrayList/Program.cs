// Ch24Demo\Program.cs（练习 2：horizontal_content_list 按数据生成，有链接的项才加 type 和 url）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 每行：标题、文字、链接（没有链接写 null）。实际工作中是查询结果
var rows = new (string Key, string Value, string? Url)[]
{
    ("申请人", "李四", null),
    ("费用类型", "差旅费", null),
    ("报销单", "点击查看", "https://oa.example.com/expense/view?no=BX-2026-1216-007"),
    ("发票", "3 张", "https://oa.example.com/expense/invoice?no=BX-2026-1216-007"),
};
if (rows.Length > 6) { Console.WriteLine("horizontal_content_list 最多 6 项"); return; }

// 用 JsonArray 一项一项加：字段可以按条件增减，不受匿名类型的限制
var list = new JsonArray();
foreach (var (key, value, url) in rows)
{
    var item = new JsonObject { ["keyname"] = key, ["value"] = value };
    if (url != null) { item["type"] = 1; item["url"] = url; }
    list.Add(item);
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 其余部分仍用匿名对象，只有列表这一个字段是 JsonArray，两种写法可以混用
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "lisi",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "text_notice",
        main_title = new { title = "报销审批通过", desc = "单号 BX-2026-1216-007" },
        horizontal_content_list = list,
        card_action = new { type = 1, url = "https://oa.example.com/expense/view?no=BX-2026-1216-007" },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送（列表 {list.Count} 项），msgid：{result["msgid"]}");
