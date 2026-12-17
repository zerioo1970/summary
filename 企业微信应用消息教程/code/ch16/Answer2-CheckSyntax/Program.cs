// Ch16Demo\Program.cs（练习 2：发送前检查 markdown 里有没有不支持的写法，有就不发）
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// 命令行参数 ok 时发一份合格的内容，否则发一份有问题的内容，两种情况都能试
string content = args.Length > 0 && args[0] == "ok"
    ? """
      ## 报销审批结果
      **单号**：BX20261216-008
      > 状态：<font color="info">已通过</font>
      """
    : """
      ##报销审批结果
      | 费用项目 | 金额 |
      |---|---|
      ![报销单照片](https://oa.example.com/photo.png)
      > 状态：<font color="red">已通过</font>
      """;
content = content.ReplaceLineEndings("\n");

// ① 逐行检查：每条规则对应官方语法子集之外的一种写法
var problems = new List<string>();
string[] lines = content.Split('\n');
for (int i = 0; i < lines.Length; i++)
{
    string line = lines[i];
    if (Regex.IsMatch(line, @"^#{1,6}[^#\s]")) problems.Add($"第 {i + 1} 行：# 和标题文字之间要有空格");
    if (line.TrimStart().StartsWith('|')) problems.Add($"第 {i + 1} 行：不支持表格");
    if (line.Contains("![")) problems.Add($"第 {i + 1} 行：不支持图片");
    foreach (Match m in Regex.Matches(line, "<font color=\"([^\"]*)\">"))
        if (m.Groups[1].Value is not ("info" or "comment" or "warning"))
            problems.Add($"第 {i + 1} 行：颜色只能是 info、comment、warning，不能是 {m.Groups[1].Value}");
}
int bytes = Encoding.UTF8.GetByteCount(content);
if (bytes > 2048) problems.Add($"共 {bytes} 字节，超过 2048");

if (problems.Count > 0)
{
    Console.WriteLine("内容有问题，没有发送：");
    foreach (var p in problems) Console.WriteLine("  " + p);
    return;
}
Console.WriteLine($"检查通过，共 {bytes} 字节");

// ② 取 access_token（第 5 章讲过），然后发送
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "markdown",
    agentid = agentId,
    markdown = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
