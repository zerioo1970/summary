// Ch22Demo\Program.cs（第 1 步：发一张审批结果卡片）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 描述用 div 分段，class 选颜色：gray 灰色、normal 默认黑色、highlight 高亮。
//    源代码里一个 div 写一行，看得清楚；发之前把换行去掉，换行交给 div 自己
string description = """
    <div class="gray">2026年12月16日</div>
    <div class="normal">报价单 BJ2026120 已由王五审批通过，金额 128000 元。</div>
    <div class="highlight">请在 3 天内把报价单发给客户。</div>
    """;
description = description.ReplaceLineEndings("");

// ③ textcard 有四个字段：标题、描述、点击后打开的链接、按钮文字
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "textcard",
    textcard = new
    {
        title = "报价单审批通过",
        description,
        url = "https://erp.example.com/quote/view.aspx?no=BJ2026120",
        btntxt = "查看",
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("文本卡片已发出");
