// Ch30Demo\Program.cs（练习 2：输出今天的发送统计）
using System.Data;
using Microsoft.Data.SqlClient;

string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

using var conn = new SqlConnection(connStr);
conn.Open();

// 「今天」= 今天 0 点 <= SendTime < 明天 0 点。这段条件是写死的文字，不含任何输入，所以可以直接拼进 SQL。
// 不写 CAST(SendTime AS date) = ...：对列做运算，SendTime 上有索引也用不上
string today = """
    SendTime >= CAST(CAST(SYSDATETIME() AS date) AS datetime2)
    AND SendTime < DATEADD(day, 1, CAST(CAST(SYSDATETIME() AS date) AS datetime2))
    """;

// ① 按群统计：每个群成功几次、失败几次
var byChat = new DataTable();
new SqlDataAdapter($"""
    SELECT ChatId,
           SUM(CASE WHEN ErrCode = 0 THEN 1 ELSE 0 END)  AS OkCount,
           SUM(CASE WHEN ErrCode <> 0 THEN 1 ELSE 0 END) AS FailCount
    FROM dbo.NoticeSendLog
    WHERE {today}
    GROUP BY ChatId
    ORDER BY ChatId
    """, conn).Fill(byChat);

Console.WriteLine($"今天（{DateTime.Today:yyyy-MM-dd}）的发送统计");
Console.WriteLine("按群：");
foreach (DataRow r in byChat.Rows)
    Console.WriteLine($"  {(r["ChatId"] is DBNull ? "(无)" : r["ChatId"]),-10} 成功 {r["OkCount"]} 次，失败 {r["FailCount"]} 次");

// ② 按错误码统计：失败主要是什么原因
var byCode = new DataTable();
new SqlDataAdapter($"""
    SELECT ErrCode, COUNT(*) AS Times, COUNT(DISTINCT NoticeId) AS Notices
    FROM dbo.NoticeSendLog
    WHERE {today}
    GROUP BY ErrCode
    ORDER BY ErrCode
    """, conn).Fill(byCode);

Console.WriteLine("按错误码：");
foreach (DataRow r in byCode.Rows)
    Console.WriteLine($"  {r["ErrCode"],6}：{r["Times"]} 次，涉及 {r["Notices"]} 条通知");
