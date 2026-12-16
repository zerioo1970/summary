// Ch12Demo\Program.cs（第 1 步：从 dbo.WeComAppChat 读出全部在用的群）
using Microsoft.Data.SqlClient;

string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

using var conn = new SqlConnection(connStr);
conn.Open();
using var cmd = new SqlCommand(
    "SELECT ChatId, ChatName, OwnerId, CreateTime FROM dbo.WeComAppChat WHERE IsActive = 1 ORDER BY CreateTime", conn);
using var reader = cmd.ExecuteReader();

int count = 0;
while (reader.Read())
{
    // 和 WebForm 里一样按列名取值；datetime2 读出来是 DateTime
    string chatId = (string)reader["ChatId"];
    string chatName = (string)reader["ChatName"];
    string ownerId = (string)reader["OwnerId"];
    DateTime createTime = (DateTime)reader["CreateTime"];
    Console.WriteLine($"{chatId,-10} {createTime:yyyy-MM-dd}  群主 {ownerId,-9} {chatName}");
    count++;
}
Console.WriteLine($"共 {count} 个在用的群");
