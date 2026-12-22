// Ch21Demo\Program.cs（练习 2：带一个「查看详情」链接）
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

// ② 链接地址里带上调价单号。地址写完整，带 https://
string noticeNo = "TJ20270101";
string url = $"https://erp.example.com/price/notice.aspx?no={noticeNo}";

// ③ [文字](地址) 就是链接：方括号里是显示的文字，圆括号里是地址
string content = $"""
    ## 价格调整通知
    调价单 {noticeNo} 已审批通过，自 2027 年 1 月 1 日起执行。
    [查看详情]({url})
    """;
content = content.ReplaceLineEndings("\n");
Console.WriteLine(content);

var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "markdown",
    markdown = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("markdown 消息已发出");
