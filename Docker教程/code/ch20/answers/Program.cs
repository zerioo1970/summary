// api/Program.cs：价格接口，数据从 SQL Server 读取，支持按关键字查询
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var connStr = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("没有配置连接串 ConnectionStrings__Default");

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

// GET /api/products?keyword=探头&sort=price
app.MapGet("/api/products", async (string? keyword, string? sort) =>
{
    // 只接受固定的选项，其他值一律按 Id 排序；绝不把 sort 的原文拼进 SQL
    var orderBy = sort == "price" ? "Price, Id" : "Id";

    var list = new List<Product>();
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new SqlCommand(
        "SELECT Id, Code, Name, Price FROM dbo.Products " +
        "WHERE @kw IS NULL OR Code LIKE N'%' + @kw + N'%' OR Name LIKE N'%' + @kw + N'%' " +
        "ORDER BY " + orderBy, conn);
    cmd.Parameters.AddWithValue("@kw", string.IsNullOrWhiteSpace(keyword) ? DBNull.Value : keyword.Trim());
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        list.Add(new Product(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetDecimal(3)));
    }
    return list;
});

app.Run();

record Product(int Id, string Code, string Name, decimal Price);
