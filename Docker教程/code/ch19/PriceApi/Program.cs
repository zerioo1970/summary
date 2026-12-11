// Program.cs：价格接口，数据从 SQL Server 读取（连接串来自环境变量 ConnectionStrings__Default）
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// 和 appsettings.json 里的 ConnectionStrings:Default 是同一个配置；容器里用环境变量传进来
var connStr = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("没有配置连接串 ConnectionStrings__Default");

// 健康检查：顺便查一下数据库，返回数据库服务器名
app.MapGet("/api/health", async () =>
{
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new SqlCommand("SELECT @@SERVERNAME", conn);
    var dbServer = (string?)await cmd.ExecuteScalarAsync();
    return new
    {
        status = "ok",
        machine = Environment.MachineName,
        db = dbServer,
        time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
    };
});

app.MapGet("/api/products", async () =>
{
    var list = new List<Product>();
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new SqlCommand("SELECT Id, Code, Name, Price FROM dbo.Products ORDER BY Id", conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        list.Add(new Product(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetDecimal(3)));
    }
    return list;
});

app.Run();

record Product(int Id, string Code, string Name, decimal Price);
