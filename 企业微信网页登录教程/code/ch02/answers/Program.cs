// D:\wecom-login\WeComLogin\Program.cs（练习 1、2 的参考答案）
using System.Data;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// 从 appsettings.json 的 "ConnectionStrings": { "HRDB": ... } 读连接串
// 末尾的 ! 表示"我确定配置里有它"；真没配时，下面 OpenAsync 会报错
string connStr = builder.Configuration.GetConnectionString("HRDB")!;

app.MapGet("/", () => "WeComLogin 正在运行");

// {loginName} 是路由参数，会自动传给同名的 lambda 参数 loginName
app.MapGet("/api/employees/{loginName}", async (string loginName) =>
{
    // 写一行日志，运行时在 VS 的控制台窗口里能看到每次查的是谁
    app.Logger.LogInformation("查询员工：{LoginName}", loginName);

    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(
        "SELECT LoginName, EmpName, Mobile FROM dbo.Employee WHERE LoginName = @LoginName", conn);
    // 用参数传值，不拼接字符串：地址栏里输入什么都只会被当成一个登录名
    cmd.Parameters.Add("@LoginName", SqlDbType.VarChar, 64).Value = loginName;

    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        app.Logger.LogWarning("没有这个员工：{LoginName}", loginName);
        // 查不到返回 404，前端据此显示"没有这个员工"
        return Results.NotFound(new { message = $"找不到登录名为 {loginName} 的员工" });
    }

    // 匿名对象会被自动转成 JSON，属性名就是 JSON 的字段名
    return Results.Ok(new
    {
        loginName = reader.GetString(0),
        empName = reader.GetString(1),
        mobile = reader.IsDBNull(2) ? null : reader.GetString(2)
    });
});

// 🟨 练习 1：列出全部员工，按登录名排序
app.MapGet("/api/employees", async () =>
{
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(
        "SELECT LoginName, EmpName, Mobile FROM dbo.Employee ORDER BY LoginName", conn);
    await using var reader = await cmd.ExecuteReaderAsync();

    // 用 List<object> 装匿名对象，转成 JSON 就是一个数组
    var list = new List<object>();
    while (await reader.ReadAsync())
    {
        list.Add(new
        {
            loginName = reader.GetString(0),
            empName = reader.GetString(1),
            mobile = reader.IsDBNull(2) ? null : reader.GetString(2)
        });
    }
    return Results.Ok(list);
});

// 🟨 练习 2：按手机号查员工，路由多了一段 by-mobile，不会和 {loginName} 冲突
app.MapGet("/api/employees/by-mobile/{mobile}", async (string mobile) =>
{
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(
        "SELECT LoginName, EmpName, Mobile FROM dbo.Employee WHERE Mobile = @Mobile", conn);
    cmd.Parameters.Add("@Mobile", SqlDbType.VarChar, 20).Value = mobile;

    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        return Results.NotFound(new { message = $"找不到手机号为 {mobile} 的员工" });
    }
    return Results.Ok(new
    {
        loginName = reader.GetString(0),
        empName = reader.GetString(1),
        mobile = reader.GetString(2)
    });
});

app.Run();
