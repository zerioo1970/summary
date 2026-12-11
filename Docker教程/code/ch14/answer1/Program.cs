// Program.cs：最小的价格接口（数据先放在内存里，第 19 章改成读 SQL Server）
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var products = new List<Product>
{
    new(1, "P-001", "彩超主机 X5", 680000.00m),
    new(2, "P-002", "凸阵探头 C5-1", 45000.00m),
    new(3, "P-003", "耦合剂 250ml", 18.50m),
};

// 健康检查：返回运行环境信息，方便确认“我连到的是哪个容器”
app.MapGet("/api/health", () => new
{
    status = "ok",
    machine = Environment.MachineName,
    dotnet = Environment.Version.ToString(),
    time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
});

app.MapGet("/api/products", () => products);

// 按编码查询：找不到返回 404
app.MapGet("/api/products/{code}", (string code) =>
{
    var p = products.FirstOrDefault(x => x.Code == code);
    return p is null ? Results.NotFound() : Results.Ok(p);
});

app.Run();

record Product(int Id, string Code, string Name, decimal Price);
