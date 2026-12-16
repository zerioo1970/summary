// D:\webapi-study\WebApiStudy\Program.cs
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// 数据放在内存的 List 里，不用数据库；网站重启后恢复成这几条
var products = new List<Product>
{
    new(1, "P001", "探头 A", "探头", 3800),
    new(2, "H001", "主机 B", "主机", 52000),
    new(3, "C001", "耗材 C", "耗材", 120),
    new(4, "P002", "探头 D", "探头", 6500),
};

// GET /api/products：返回全部产品，ASP.NET Core 自动转成 JSON
app.MapGet("/api/products", () => products);

// GET /api/products/2：按 id 返回一个产品；找不到返回 404
app.MapGet("/api/products/{id:int}", (int id) =>
{
    var product = products.FirstOrDefault(p => p.Id == id);
    return product is null ? Results.NotFound() : Results.Ok(product);
});

// GET /api/error：故意抛出异常，模拟服务器内部出错（500）
app.MapGet("/api/error", () =>
{
    throw new InvalidOperationException("模拟服务器内部错误");
});

app.Run();

// 产品：record 是只读的数据类型，属性名在 JSON 里会变成小写开头（id、code、name……）
record Product(int Id, string Code, string Name, string Category, decimal Price);
