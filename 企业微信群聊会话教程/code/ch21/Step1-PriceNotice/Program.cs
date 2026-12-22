// Ch21Demo\Program.cs（第 1 步：发一条价格调整通知）
using System.Net.Http.Json;
using System.Text;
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

// ② markdown 正文。原始字符串字面量（第 19 章）里的双引号不用转义，
//    <font color="warning"> 可以照原样写
string content = """
    ## 价格调整通知
    **自 2027 年 1 月 1 日起执行**
    > 产品：超声探头 L12-5
    > 原价：12800 元
    > 新价：<font color="warning">13500 元</font>
    > 原因：<font color="comment">原材料涨价</font>
    已签合同按原价执行，详见 [价格政策说明](https://work.weixin.qq.com/)
    """;
content = content.ReplaceLineEndings("\n");

// ③ markdown 的长度上限也是 2048 字节
int bytes = Encoding.UTF8.GetByteCount(content);
Console.WriteLine($"{bytes} 个字节");
if (bytes > 2048) { Console.WriteLine("超过 2048 字节，没有发送"); return; }

// ④ msgtype 换成 markdown，同名字段也换成 markdown，里面还是 content
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "markdown",
    markdown = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("markdown 消息已发出");
