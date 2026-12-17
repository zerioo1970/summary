// Ch14Demo\Program.cs（第 3 步：超过 1000 人时分批发送，每批单独检查）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string deptName = "销售部";

// ① 先读库：和第 1 步一样，读完就关连接
var userIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT UserId FROM dbo.Employee WHERE DeptName = @DeptName AND IsActive = 1 ORDER BY UserId", conn);
    cmd.Parameters.AddWithValue("@DeptName", deptName);
    using var reader = cmd.ExecuteReader();
    while (reader.Read()) userIds.Add(((string)reader["UserId"]).Trim());
}
Console.WriteLine($"从 dbo.Employee 查到{deptName}在职 {userIds.Count} 人");

// 一个人都没查到就不发：touser 为空时接口报错（14.6 节改坏 1）
if (userIds.Count == 0) { Console.WriteLine("没有接收人，不发送。请检查部门名称。"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 每批最多 1000 人（第 9 章讲过 Chunk(1000)），每批单独发、单独检查
var invalidAll = new List<string>();
int batchNo = 0, failedBatches = 0;
foreach (string[] batch in userIds.Chunk(1000))
{
    batchNo++;
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = string.Join("|", batch),
        msgtype = "text",
        agentid = agentId,
        text = new { content = "请于本周五前提交第四季度销售预测表。" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // 一批失败不影响下一批：记下来，continue
    int errcode = (int)result!["errcode"]!;
    if (errcode != 0)
    {
        failedBatches++;
        Console.WriteLine($"第 {batchNo} 批 {batch.Length} 人：发送失败 {errcode}，{result["errmsg"]}");
        continue;
    }
    var invalid = $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries);
    invalidAll.AddRange(invalid);
    Console.WriteLine($"第 {batchNo} 批 {batch.Length} 人：已发送，msgid {result["msgid"]}，invaliduser {invalid.Length} 个");
    if ($"{result["unlicenseduser"]}" != "") Console.WriteLine($"  unlicenseduser：{result["unlicenseduser"]}");
}

// ④ 汇总：名单长时只显示前 20 个
Console.WriteLine($"共 {batchNo} 批，失败 {failedBatches} 批；invaliduser 共 {invalidAll.Count} 个：" +
    string.Join("、", invalidAll.Take(20)) + (invalidAll.Count > 20 ? " …" : ""));
