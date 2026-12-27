// D:\webapi-study\WebApiStudy\Program.cs
var builder = WebApplication.CreateBuilder(args);

// 跨域：允许来自 http://localhost:5081 的页面调用本网站的接口
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5081")   // 只放行这个来源，不要写成允许所有
              .AllowAnyHeader()                        // 允许 Content-Type 等请求头
              .AllowAnyMethod();                       // 允许 GET、POST、PUT、DELETE
    });
});

var app = builder.Build();

// 在网站的控制台窗口里打印每个收到的请求，用来证明“请求确实到了后端”
app.Use(async (context, next) =>
{
    // 第 34 章起多打印一项：这个请求有没有带上登录用的 session cookie
    var hasSession = context.Request.Cookies.ContainsKey("session") ? "带了 session" : "没带 session";
    Console.WriteLine($"收到请求：{context.Request.Method} {context.Request.Path}  Origin={context.Request.Headers.Origin}  {hasSession}");
    await next();
});

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();

// 数据放在内存的 List 里，不用数据库；网站重启后恢复成这几条
var products = new List<Product>
{
    new(1, "P001", "探头 A", "探头", 3800),
    new(2, "H001", "主机 B", "主机", 52000),
    new(3, "C001", "耗材 C", "耗材", 120),
    new(4, "P002", "探头 D", "探头", 6500),
    new(5, "A005", "穿刺架 #2", "附件", 260),
};

// GET /api/products?keyword=探头&category=探头&minPrice=5000
// 查询字符串里的参数按名字自动传给同名的参数；没传的是 null，表示不按这个条件筛选
app.MapGet("/api/products", (string? keyword, string? category, decimal? minPrice) =>
{
    var result = products.AsEnumerable();
    if (!string.IsNullOrEmpty(keyword))
    {
        result = result.Where(p => p.Name.Contains(keyword));
    }
    if (!string.IsNullOrEmpty(category))
    {
        result = result.Where(p => p.Category == category);
    }
    if (minPrice is not null)
    {
        result = result.Where(p => p.Price >= minPrice);
    }
    return result;
});

// GET /api/products/paged?category=探头&page=2&pageSize=3（第 40 章）：分页查询
// 返回 { items: 这一页的产品, total: 符合条件的总条数, page, pageSize }
app.MapGet("/api/products/paged", (string? keyword, string? category, decimal? minPrice, int? page, int? pageSize) =>
{
    var size = Math.Clamp(pageSize ?? 10, 1, 50);      // 每页 1～50 条，防止一次要太多
    var result = products.AsEnumerable();
    if (!string.IsNullOrEmpty(keyword))
    {
        result = result.Where(p => p.Name.Contains(keyword));
    }
    if (!string.IsNullOrEmpty(category))
    {
        result = result.Where(p => p.Category == category);
    }
    if (minPrice is not null)
    {
        result = result.Where(p => p.Price >= minPrice);
    }
    var list = result.ToList();
    var current = Math.Max(page ?? 1, 1);
    var items = list.Skip((current - 1) * size).Take(size);
    return Results.Ok(new { items, total = list.Count, page = current, pageSize = size });
});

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

// POST /api/products：新增。请求体是 JSON，框架自动转成 ProductInput
app.MapPost("/api/products", (ProductInput input) =>
{
    var errors = Validate(input);
    if (errors.Count > 0)
    {
        // 400，响应体里带上每个字段的错误信息
        return Results.ValidationProblem(errors);
    }
    var id = products.Count == 0 ? 1 : products.Max(p => p.Id) + 1;
    var product = new Product(id, input.Code!, input.Name!, input.Category!, input.Price!.Value);
    products.Add(product);
    // 201 Created，响应体是新建的产品（带上后端分配的 id）
    return Results.Created($"/api/products/{id}", product);
});

// PUT /api/products/2：修改。返回修改后的产品
app.MapPut("/api/products/{id:int}", (int id, ProductInput input) =>
{
    var index = products.FindIndex(p => p.Id == id);
    if (index < 0)
    {
        return Results.NotFound();
    }
    var errors = Validate(input);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }
    products[index] = new Product(id, input.Code!, input.Name!, input.Category!, input.Price!.Value);
    return Results.Ok(products[index]);
});

// DELETE /api/products/2：删除。成功时返回 204，没有响应体
app.MapDelete("/api/products/{id:int}", (int id) =>
{
    var removed = products.RemoveAll(p => p.Id == id);
    return removed == 0 ? Results.NotFound() : Results.NoContent();
});

// POST /api/products/2/image：上传产品图片。请求体是 multipart/form-data，文件字段名叫 file
app.MapPost("/api/products/{id:int}/image", async (int id, IFormFile file, IWebHostEnvironment env) =>
{
    if (!products.Any(p => p.Id == id))
    {
        return Results.NotFound();
    }
    // 只收图片，最大 2 MB。扩展名用白名单判断，不相信前端
    var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
    var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
    var errors = new Dictionary<string, string[]>();
    if (!allowed.Contains(ext))
    {
        errors["file"] = ["只能上传 jpg、png、gif、webp 图片"];
    }
    else if (file.Length > 2 * 1024 * 1024)
    {
        errors["file"] = ["图片不能超过 2 MB"];
    }
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    // 文件名用 Guid 重新起，避免重名覆盖，也避免用户起的文件名里有奇怪的字符
    var fileName = Guid.NewGuid().ToString("N") + ext;
    var folder = Path.Combine(env.WebRootPath, "uploads");
    Directory.CreateDirectory(folder);
    await using (var stream = File.Create(Path.Combine(folder, fileName)))
    {
        await file.CopyToAsync(stream);
    }
    // 返回图片的访问地址：文件在 wwwroot\uploads 下，UseStaticFiles 会直接提供它
    return Results.Ok(new { url = "/uploads/" + fileName, size = file.Length });
})
.DisableAntiforgery();   // 本教程不做防跨站请求伪造的令牌校验；不写这一行，上传会失败

// GET /api/search?keyword=主&delay=1500：故意等 delay 毫秒再返回，用来模拟慢接口
app.MapGet("/api/search", async (string? keyword, int? delay) =>
{
    await Task.Delay(delay ?? 0);
    return products.Where(p => string.IsNullOrEmpty(keyword) || p.Name.Contains(keyword));
});

// ---------- 登录（第 34 章）：演示 cookie，不是完整的登录方案 ----------
// 已登录的会话：令牌 → 工号。放在内存里，网站重启后全部失效
var sessions = new Dictionary<string, string>();

// POST /api/login：密码对了就生成一个随机令牌，用 HttpOnly cookie 发给浏览器
app.MapPost("/api/login", (LoginInput input, HttpContext context) =>
{
    if (input.User is null || input.Password != "123456")
    {
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["password"] = ["工号或密码错误"] });
    }
    var token = Guid.NewGuid().ToString("N");
    sessions[token] = input.User;
    context.Response.Cookies.Append("session", token, new CookieOptions
    {
        HttpOnly = true,                 // JS 的 document.cookie 读不到它
        SameSite = SameSiteMode.Lax,     // 别的网站发起的请求（除了点链接跳转）不带它
        Path = "/",
    });
    return Results.Ok(new { user = input.User });
});

// GET /api/me：浏览器会自动带上 cookie，后端从里面取出令牌，查出是谁
app.MapGet("/api/me", (HttpContext context) =>
{
    var token = context.Request.Cookies["session"];
    if (token is null || !sessions.TryGetValue(token, out var user))
    {
        return Results.Unauthorized();   // 401：没登录
    }
    return Results.Ok(new { user, cookieHeader = context.Request.Headers.Cookie.ToString() });
});

// POST /api/logout：删除会话，并让浏览器删掉 cookie
app.MapPost("/api/logout", (HttpContext context) =>
{
    var token = context.Request.Cookies["session"];
    // 没带有效的 session（没登录，或者是别的网站发来的请求）就什么都不做
    if (token is null || !sessions.Remove(token))
    {
        return Results.Unauthorized();
    }
    context.Response.Cookies.Delete("session");
    return Results.NoContent();
});

// 第 36 章：/ch36/ 下面不像文件名的地址（如 /ch36/products/2），都返回 ch36/index.html，
// 由页面里的 JS 根据地址决定显示什么。
// :nonfile 表示“不带扩展名的路径”，这样 /ch36/app.js 这类真实文件仍由 UseStaticFiles 提供
app.MapFallbackToFile("/ch36/{*path:nonfile}", "ch36/index.html");

app.Run();

// 校验：键是字段名（和 JSON 里的属性名一致），值是这个字段的错误信息
static Dictionary<string, string[]> Validate(ProductInput input)
{
    var errors = new Dictionary<string, string[]>();
    if (string.IsNullOrWhiteSpace(input.Code))
    {
        errors["code"] = ["编码必填"];
    }
    if (string.IsNullOrWhiteSpace(input.Name))
    {
        errors["name"] = ["名称必填"];
    }
    if (string.IsNullOrWhiteSpace(input.Category))
    {
        errors["category"] = ["分类必填"];
    }
    if (input.Price is null || input.Price <= 0)
    {
        errors["price"] = ["价格必须大于 0"];
    }
    return errors;
}

// 新增、修改时前端发来的数据：没有 id（id 由后端决定），每一项都可能没填，所以都允许为 null
record ProductInput(string? Code, string? Name, string? Category, decimal? Price);

// 登录时前端发来的数据
record LoginInput(string? User, string? Password);

// 产品：record 是只读的数据类型，属性名在 JSON 里会变成小写开头（id、code、name……）
record Product(int Id, string Code, string Name, string Category, decimal Price);
