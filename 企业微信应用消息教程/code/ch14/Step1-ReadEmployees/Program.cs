// Ch14Demo\Program.cs（第 1 步：从 dbo.Employee 按部门名读出在职员工的账号）
using Microsoft.Data.SqlClient;

string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string deptName = "销售部";               // 要通知的部门，按 HR 系统里的叫法

var userIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT UserId, EmpName FROM dbo.Employee WHERE DeptName = @DeptName AND IsActive = 1 ORDER BY UserId", conn);
    cmd.Parameters.AddWithValue("@DeptName", deptName);   // 参数化，和 WebForm 里一样
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        string userId = ((string)reader["UserId"]).Trim();   // 从 Excel 导入的数据末尾常带空格
        Console.WriteLine($"{userId,-10} {reader["EmpName"]}");
        userIds.Add(userId);
    }
}   // 读完就关连接，下面调接口时不占着数据库
Console.WriteLine($"{deptName}在职 {userIds.Count} 人");
