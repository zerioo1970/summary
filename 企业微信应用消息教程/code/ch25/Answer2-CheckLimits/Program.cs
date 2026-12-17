// Ch25Demo\Program.cs（练习 2：发送前在本地检查图文展示型卡片的各项限制）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 卡片内容：实际工作中由业务系统填，条数不固定
string mainTitle = "新品上市：US-300 便携超声";
string? imageUrl = "https://www.example.com/images/us-300-banner.jpg";
double aspectRatio = 2.0;
var vertical = new[]
{
    new { title = "整机 2.8 公斤", desc = "单手可提" },
    new { title = "续航 4 小时", desc = "内置电池" },
    new { title = "开机 15 秒", desc = "随开随用" },
    new { title = "保修 3 年", desc = "含探头" },
};
var horizontal = new[] { new { keyname = "建议零售价", value = "128,000 元" } };
var jumps = new[] { new { type = 1, title = "产品资料", url = "https://www.example.com/products/us-300/docs" } };

// ⓪ 把所有问题一次列出来，而不是遇到第一个就停：改的人一次就能改完
var problems = new List<string>();
if (string.IsNullOrWhiteSpace(mainTitle)) problems.Add("main_title.title 必填");
if (imageUrl == null) problems.Add("card_image 和 image_text_area 必须填一个");
// 文档：宽高比要大于 1.3、小于 2.25，不填默认 1.3。这里允许等于 1.3（默认值本身）
if (aspectRatio < 1.3 || aspectRatio >= 2.25) problems.Add($"aspect_ratio 是 {aspectRatio}，要在 1.3–2.25 之间");
if (vertical.Length > 4) problems.Add($"vertical_content_list 有 {vertical.Length} 项，最多 4 项");
if (horizontal.Length > 6) problems.Add($"horizontal_content_list 有 {horizontal.Length} 项，最多 6 项");
if (jumps.Length > 3) problems.Add($"jump_list 有 {jumps.Length} 项，最多 3 项");
if (problems.Count > 0)
{
    Console.WriteLine("卡片不符合限制，没有发送：");
    foreach (var p in problems) Console.WriteLine($"  - {p}");
    return;
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "news_notice",
        main_title = new { title = mainTitle },
        card_image = new { url = imageUrl, aspect_ratio = aspectRatio },
        vertical_content_list = vertical,          // 检查过的数组直接放进去
        horizontal_content_list = horizontal,
        jump_list = jumps,
        card_action = new { type = 1, url = "https://www.example.com/products/us-300" },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"检查通过，已发送（垂直内容 {vertical.Length} 项），msgid：{result["msgid"]}");
