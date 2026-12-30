// Ch15Demo\Program.cs（第 3 步：数一数字节数，看超过 2048 字节时会怎样）
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 先看几种字符各占几个字节：Length 数的是 char，GetByteCount 数的是 UTF-8 字节
foreach (var s in new[] { "A", "8", "\n", "好", "，", "😀" })
    Console.WriteLine($"{(s == "\n" ? "\\n" : s)}  Length={s.Length}  UTF-8 字节={Encoding.UTF8.GetByteCount(s)}");

// ② 拼一份 40 行的销售日报，每行「第 N 行：…」
var sb = new StringBuilder("【销售日报】\n");
for (int i = 1; i <= 40; i++)
    sb.Append($"第 {i} 行：华东区今日新签客户 3 家，回款 2 笔。\n");
string content = sb.ToString();
int bytes = Encoding.UTF8.GetByteCount(content);
Console.WriteLine($"日报共 {content.Length} 个字符，{bytes} 个字节，上限 2048");
if (bytes > 2048) Console.WriteLine($"超出 {bytes - 2048} 个字节，后面的内容会被截断");

// ③ 取 access_token（第 5 章讲过），照原样发出去，看服务器怎样处理
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
