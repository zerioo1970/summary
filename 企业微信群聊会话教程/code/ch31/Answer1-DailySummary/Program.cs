// Ch31Demo\Program.cs（练习 1：每天早上 8 点运行一次，把昨天的发送情况汇总成一条 markdown 发到群里）
using System.Data;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

// 配置和日志的写法同第 1 步（相对路径，任务里要设「起始于」）
var config = JsonNode.Parse(File.ReadAllText("appsettings.json"))!;
string corpId = (string)config["CorpId"]!;
string secret = (string)config["Secret"]!;
string connStr = (string)config["ConnectionString"]!;
string summaryChatId = (string)config["SummaryChatId"]!;   // 汇总发到哪个群，例如管理员群

Directory.CreateDirectory("logs");
string logFile = Path.Combine("logs", $"summary-{DateTime.Now:yyyyMMdd}.log");
void Log(string text)
{
    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}";
    Console.WriteLine(line);
    File.AppendAllText(logFile, line + Environment.NewLine);
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Log("取 access_token 失败：" + tokenJson.ToJsonString()); return 2; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// ① 昨天的发送次数：昨天 0 点 <= SendTime < 今天 0 点（第 30 章练习 2 的写法）
DateTime today = DateTime.Today;
var stats = new SqlCommand("""
    SELECT SUM(CASE WHEN ErrCode = 0 THEN 1 ELSE 0 END)  AS OkCount,
           SUM(CASE WHEN ErrCode <> 0 THEN 1 ELSE 0 END) AS FailCount
    FROM dbo.NoticeSendLog
    WHERE SendTime >= @From AND SendTime < @To
    """, conn);
stats.Parameters.Add("@From", SqlDbType.DateTime2).Value = today.AddDays(-1);
stats.Parameters.Add("@To", SqlDbType.DateTime2).Value = today;
int okCount = 0, failCount = 0;
using (var reader = stats.ExecuteReader())
{
    reader.Read();   // 聚合查询总是返回一行；没有记录时 SUM 是 NULL
    okCount = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
    failCount = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
}

// ② 放弃发送（failed）的通知：每天都列出来，直到有人处理
var failed = new DataTable();
new SqlDataAdapter(
    "SELECT NoticeId, Title, Purpose FROM dbo.Notice WHERE Status = 'failed' ORDER BY NoticeId",
    conn).Fill(failed);

// ③ 拼 markdown（第 21 章）
var sb = new StringBuilder();
sb.Append($"## 群通知发送汇总（{today.AddDays(-1):yyyy-MM-dd}）\n");
sb.Append($"> 发送成功：<font color=\"info\">{okCount}</font> 次\n");
sb.Append($"> 发送失败：<font color=\"warning\">{failCount}</font> 次（含重发）\n");
if (failed.Rows.Count == 0)
{
    sb.Append("没有放弃发送的通知");
}
else
{
    sb.Append($"**放弃发送的通知 {failed.Rows.Count} 条，请检查：**\n");
    foreach (DataRow r in failed.Rows)
        sb.Append($"{r["NoticeId"]}.【{r["Title"]}】用途：{r["Purpose"]}\n");
}
string content = sb.ToString();
Log("汇总内容：\n" + content);

// ④ 发到汇总群
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = summaryChatId,
    msgtype = "markdown",
    markdown = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Log("汇总发送失败：" + result.ToJsonString(json)); return 1; }
Log($"汇总已发到 {summaryChatId}");
return 0;
