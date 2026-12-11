// PriceApi/Program.cs：产品价格接口（第 21 章：放宽 Kestrel 的请求大小限制）
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

// nginx 把真实的来访 IP 放在 X-Forwarded-For，把 http/https 放在 X-Forwarded-Proto。
// 只有来自"已知代理"（默认只有本机 127.0.0.1、::1）的请求，才采用这两个头。
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

// 允许最大 100 MB 的请求内容（Kestrel 默认 30000000 字节，约 28.6 MB）
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 100 * 1024 * 1024);

var app = builder.Build();

// 必须放在其他中间件前面：后面的代码读 RemoteIpAddress、Scheme 时已经是换好的值
app.UseForwardedHeaders();

var products = new List<Product>
{
    new(1, "US-100", "便携超声主机", 12800m),
    new(2, "US-200", "台式超声主机", 25600m),
    new(3, "PR-01", "线阵探头", 3200m),
};

// 产品列表和单个产品
app.MapGet("/api/products", () => products);
app.MapGet("/api/products/{id:int}", (int id) =>
    products.FirstOrDefault(p => p.Id == id) is { } p ? Results.Ok(p) : Results.NotFound());

// 显示程序"看到的"请求信息：第 12 章用它对比经过 nginx 前后的差别
app.MapGet("/api/whoami", (HttpContext ctx) => new
{
    instance = app.Configuration["Instance"] ?? "1",          // 附录 B 运行两份程序时区分是哪一份
    remoteIp = ctx.Connection.RemoteIpAddress?.ToString(),  // 来访者的 IP
    scheme = ctx.Request.Scheme,                            // http 还是 https
    host = ctx.Request.Host.ToString(),                     // 请求里的 Host
    xForwardedFor = ctx.Request.Headers["X-Forwarded-For"].ToString(),
});

// 故意慢的接口：第 21 章演示超时（504）
app.MapGet("/api/slow", async (int seconds) =>
{
    await Task.Delay(TimeSpan.FromSeconds(seconds));
    return Results.Ok(new { waited = seconds });
});

// 接收上传的数据，只统计字节数：第 21 章演示上传大小限制（413）
app.MapPost("/api/upload", async (HttpRequest request) =>
{
    long total = 0;
    var buffer = new byte[81920];
    int read;
    while ((read = await request.Body.ReadAsync(buffer)) > 0) total += read;
    return Results.Ok(new { bytes = total });
});

app.Run();

record Product(int Id, string Code, string Name, decimal Price);
