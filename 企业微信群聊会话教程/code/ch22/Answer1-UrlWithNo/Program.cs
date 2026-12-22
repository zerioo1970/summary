// Ch22Demo\Program.cs（练习 1：卡片链接带上单据编号参数）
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

// ② 单据编号和客户名放进地址的查询字符串。
//    中文、空格、& 这些字符不能直接放进地址，用 Uri.EscapeDataString 编码
string quoteNo = "BJ2026120";
string customer = "华东医院";
string url = $"https://erp.example.com/quote/view.aspx?no={Uri.EscapeDataString(quoteNo)}&customer={Uri.EscapeDataString(customer)}";
Console.WriteLine(url);

var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "textcard",
    textcard = new
    {
        title = $"报价单 {quoteNo} 审批通过",
        description = $"""<div class="normal">客户：{customer}</div>""",
        url,
        btntxt = "查看",
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("文本卡片已发出");
