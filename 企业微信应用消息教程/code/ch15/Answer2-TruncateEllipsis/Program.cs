// Ch15Demo\Program.cs（练习 2：发送前检查字节数，超出时自己截断并加「…」）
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

// ① 和第 3 步一样的 40 行日报，2610 字节
var sb = new StringBuilder("【销售日报】\n");
for (int i = 1; i <= 40; i++)
    sb.Append($"第 {i} 行：华东区今日新签客户 3 家，回款 2 笔。\n");
string content = sb.ToString();
Console.WriteLine($"截断前 {Encoding.UTF8.GetByteCount(content)} 字节");

content = CutUtf8(content, 2048);
string lastLine = content.Split('\n')[^1];
Console.WriteLine($"截断后 {Encoding.UTF8.GetByteCount(content)} 字节，最后一行：{lastLine}");

// ② 取 access_token（第 5 章讲过）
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

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");

// 不超过 maxBytes 就原样返回；超过时一个字一个字地累加，给「…」留出 3 个字节
static string CutUtf8(string s, int maxBytes)
{
    if (Encoding.UTF8.GetByteCount(s) <= maxBytes) return s;
    const string more = "…";
    int limit = maxBytes - Encoding.UTF8.GetByteCount(more);
    var cut = new StringBuilder();
    int used = 0;
    // Rune 是一个完整的字符（表情符号也算一个），按它累加不会切出半个字
    foreach (Rune r in s.EnumerateRunes())
    {
        if (used + r.Utf8SequenceLength > limit) break;
        cut.Append(r.ToString());
        used += r.Utf8SequenceLength;
    }
    return cut + more;
}
