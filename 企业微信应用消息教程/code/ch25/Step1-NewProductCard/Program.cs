// Ch25Demo\Program.cs（第 1 步：给销售部发一张带大图的新品通知卡片）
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

string productUrl = "https://www.example.com/products/us-300";

// ② 图文展示型：card_type 写 news_notice，比文本通知型多了 card_image、vertical_content_list
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "news_notice",
        source = new { desc = "产品中心", desc_color = 1 },
        main_title = new { title = "新品上市：US-300 便携超声", desc = "2027 年 1 月 5 日起接受订货" },   // 图文展示型必填
        // 图片用网址，不用上传。网址要能从手机打开；宽高比 1.3–2.25，这张图 900×450，比例 2
        card_image = new { url = "https://www.example.com/images/us-300-banner.jpg", aspect_ratio = 2.0 },
        // 卡片二级垂直内容：标题 + 一段文字，最多 4 项
        vertical_content_list = new[]
        {
            new { title = "整机 2.8 公斤", desc = "单手可提，适合床旁和上门检查。" },
            new { title = "续航 4 小时", desc = "内置电池，停电也能完成一上午的检查。" },
        },
        horizontal_content_list = new[]
        {
            new { keyname = "建议零售价", value = "128,000 元" },
            new { keyname = "产品经理", value = "王五" },
        },
        jump_list = new[] { new { type = 1, title = "产品资料下载", url = $"{productUrl}/docs" } },
        card_action = new { type = 1, url = productUrl },                 // 和文本通知型一样必填
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
