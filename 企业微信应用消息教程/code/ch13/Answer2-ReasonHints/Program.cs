// Ch13Demo\Program.cs（练习 2：逐个输出原因提示，并追加到日志文件）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 名单可能来自别的系统，大小写不统一：ZhangSan、SunQi
string[] toUsers = { "ZhangSan", "lisi", "SunQi", "zhouba", "zhaoliu" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 发消息（第 9 章讲过）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", toUsers),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");

// ④ 返回包里的 userid 统一是小写（官方文档写明），所以两边都转成小写再比
var invalid = $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
var unlicensed = $"{result["unlicenseduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
var logLines = new List<string>();
foreach (string u in toUsers)
{
    string id = u.ToLowerInvariant();
    string? reason = null;
    // invaliduser 不区分「不在可见范围」「账号不存在」「已离职」，只能把几种可能都列出来
    if (invalid.Contains(id)) reason = "invaliduser：不在可见范围，或账号不存在、已离职。先在通讯录里搜这个账号";
    else if (unlicensed.Contains(id)) reason = "unlicenseduser：在可见范围内，但没有基础接口许可。联系管理员或服务商";
    if (reason == null) { Console.WriteLine($"  √ {u}"); continue; }
    Console.WriteLine($"  × {u}  {reason}");
    logLines.Add($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{result["msgid"]}\t{id}\t{reason}");
}

// ⑤ 追加到日志文件，留给管理员核对。不自动重发：名单不改，重发结果一样
if (logLines.Count > 0)
{
    File.AppendAllLines("invalid-receivers.log", logLines);
    Console.WriteLine($"{logLines.Count} 个无效接收人已追加到 {Path.GetFullPath("invalid-receivers.log")}");
}
