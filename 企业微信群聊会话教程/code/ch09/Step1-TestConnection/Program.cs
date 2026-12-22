// Ch09Demo\Program.cs（第 1 步：连上 WeComDemo 库，数一数表里有几个群）
using Microsoft.Data.SqlClient;

// Windows 身份验证：用你登录 Windows 的账号连 SQL Server，连接串里不写密码
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
// SQL 登录：换成下面这行，User Id 和 Password 换成你的
// string connStr = "Server=.;Database=WeComDemo;User Id=wecom;Password=你的密码;TrustServerCertificate=True;";

using var conn = new SqlConnection(connStr);
conn.Open();
Console.WriteLine($"已连上：{conn.DataSource}，库 {conn.Database}，SQL Server 版本 {conn.ServerVersion}");

using var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.WeComAppChat", conn);
int count = (int)cmd.ExecuteScalar();
Console.WriteLine($"dbo.WeComAppChat 里现在有 {count} 个群");
