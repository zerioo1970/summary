// Ch30Demo\Program.cs（第 1 步：读出待发通知，找到每条通知要发的群，先不发）
using System.Data;
using Microsoft.Data.SqlClient;

string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

using var conn = new SqlConnection(connStr);
conn.Open();

// ① 读出全部待发通知，放进 DataTable。
//    用 DataTable 而不是一边读 SqlDataReader 一边查别的表：
//    同一个连接上 reader 没关之前不能再执行别的命令
var notices = new DataTable();
new SqlDataAdapter(
    "SELECT NoticeId, Purpose, MsgType, Title FROM dbo.Notice WHERE Status = 'pending' ORDER BY NoticeId",
    conn).Fill(notices);
Console.WriteLine($"待发通知 {notices.Rows.Count} 条");

foreach (DataRow n in notices.Rows)
{
    // ② 按「目标群用途」找群：只找 IsActive = 1 的（第 18 章：停用的群不再发消息）
    var cmd = new SqlCommand(
        "SELECT TOP 1 ChatId FROM dbo.WeComAppChat WHERE Purpose = @Purpose AND IsActive = 1",
        conn);
    cmd.Parameters.Add("@Purpose", SqlDbType.NVarChar, 100).Value = n["Purpose"];
    var chatId = cmd.ExecuteScalar() as string;   // 查不到时 ExecuteScalar 返回 null

    Console.WriteLine($"  通知 {n["NoticeId"]}【{n["Title"]}】{n["MsgType"]}，用途「{n["Purpose"]}」 → {chatId ?? "没有可用的群"}");
}
