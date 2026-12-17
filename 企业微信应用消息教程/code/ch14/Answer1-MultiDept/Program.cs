// Ch14Demo\Program.cs（练习 1：部门名从命令行传入，可以一次传几个部门）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
// 用法：dotnet run -- 销售部,华东区　不传参数时默认销售部
string[] deptNames = (args.Length > 0 ? args[0] : "销售部")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

// ① 先读库：和第 1 步一样，读完就关连接
var userIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    // IN 里有几个部门就生成几个参数：@D0, @D1, …。SQL 里只有参数名，部门名本身不拼进 SQL
    var names = deptNames.Select((d, i) => $"@D{i}").ToList();
    using var cmd = new SqlCommand(
        $"SELECT UserId FROM dbo.Employee WHERE DeptName IN ({string.Join(", ", names)}) AND IsActive = 1 ORDER BY UserId", conn);
    for (int i = 0; i < deptNames.Length; i++) cmd.Parameters.AddWithValue(names[i], deptNames[i]);
    Console.WriteLine($"SQL：{cmd.CommandText}");
    using var reader = cmd.ExecuteReader();
    while (reader.Read()) userIds.Add(((string)reader["UserId"]).Trim());
}
Console.WriteLine($"从 dbo.Employee 查到{string.Join("、", deptNames)}在职 {userIds.Count} 人：{string.Join("、", userIds)}");

// 一个人都没查到就不发：touser 为空时接口报错（14.6 节改坏 1）
if (userIds.Count == 0) { Console.WriteLine("没有接收人，不发送。请检查部门名称。"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 发消息：账号用 | 连起来（第 9 章讲过）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", userIds),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
