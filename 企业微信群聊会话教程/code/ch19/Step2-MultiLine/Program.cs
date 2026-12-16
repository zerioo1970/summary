// Ch19Demo\Program.cs（第 2 步：发多行文字，发之前检查长度）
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

// ② 多行文字用原始字符串字面量（三个双引号）来写，源代码里怎么换行，消息里就怎么换行。
//    结尾的 """ 前面有几个空格，每一行开头就去掉几个空格
string content = """
    【项目例会通知】
    时间：周五下午 3 点
    地点：3 楼会议室
    议程：
    1. 上周进度回顾
    2. 下周计划
    请准时参加。
    """;

// ③ Windows 上源文件的换行是 \r\n，统一换成文档要求的 \n
content = content.ReplaceLineEndings("\n");

// ④ 官方限制是 2048 个字节，不是 2048 个字。按 UTF-8 数字节，超了就不发
int bytes = Encoding.UTF8.GetByteCount(content);
Console.WriteLine($"共 {content.Length} 个字符，{bytes} 个字节");
if (bytes > 2048) { Console.WriteLine("超过 2048 字节，没有发送"); return; }

// ⑤ 发送，和第 1 步一样
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "text",
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("消息已发出");
