# 第 34 章 cookie

## 这一章解决什么问题

用户登录以后，后续的每个请求后端都要知道「这是谁」。第 32 章的 localStorage 只在浏览器里，后端看不到；而且同一个来源的任何 JS 都能读它，第 7 章那样的 XSS 脚本一运行就能把登录凭证偷走。浏览器为这个场景提供了另一种存储：**cookie**。它会随每个请求**自动发给后端**，还可以由后端设置成 **JS 读不到**。这一章用一个最简单的登录演示 cookie 的这两个特点，并和前端自己写的 cookie 对比。

## 开始之前

- 第 23 章：请求头、响应头；第 31 章：`api()`；第 32 章：localStorage。
- 第 30 章：跨域、来源。网站仍同时监听 5080 和 5081。
- 本章要**改 `Program.cs`**，加登录、查询当前用户、退出三个接口。改完重启网站。
- 本章文件放在 `wwwroot\ch34\`，打开 `http://localhost:5080/ch34/`。

---

## 34.1 document.cookie：JS 读写 cookie

### 白话定义

**cookie** 是浏览器按网站保存的一些「名字=值」，每一个还带着几个属性：

| 属性 | 含义 |
|---|---|
| `max-age=秒数` / `expires=日期` | 保存多久。都不写时是**会话 cookie**，关掉浏览器就没了 |
| `path=/` | 网站里哪些路径的请求会带上它，`/` 表示全部 |
| `HttpOnly` | JS 读不到、改不了，只能由后端设置（34.3） |
| `SameSite=Lax` | 别的网站发起的请求（除了点链接跳转过来）不带它 |

JS 用 **`document.cookie`** 读写：

- **读**：得到一个字符串，是所有 JS 能看到的 cookie，格式 `名字=值; 名字=值`，属性不会出现。
- **写**：`document.cookie = '名字=值; max-age=秒数; path=/'`。**每次赋值只写（或更新）一个 cookie**，不会覆盖其他的。
- **删**：写一个同名、`max-age=0` 的 cookie。

### 💻 最小可运行代码

后端（完整的 Program.cs 在 34.2 列出）先不用看，页面和脚本：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch34\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 34 章 cookie</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>cookie</h1>

  <h2>① JS 自己写的 cookie</h2>
  <p>
    <button id="setTheme">写入 theme=dark（保存 7 天）</button>
    <button id="delTheme">删除 theme</button>
  </p>

  <h2>② 后端写的登录 cookie</h2>
  <form id="login">
    工号：<input name="user" value="10086">
    密码：<input name="password" type="password" value="123456">
    <button>登录</button>
  </form>
  <p>
    <button id="me">我是谁（GET /api/me）</button>
    <button id="logout">退出登录</button>
  </p>

  <p>document.cookie：<code id="cookie"></code></p>
  <p id="message"></p>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch34\app.js
import { api } from '/js/api.js';

const message = document.querySelector('#message');
function showCookie() {
  // document.cookie 读出的是一个字符串：所有 JS 能看到的 cookie，用“; ”隔开
  document.querySelector('#cookie').textContent = document.cookie === '' ? '（空）' : document.cookie;
}

// 1. JS 写 cookie：每次赋值只写一个；max-age 是保存的秒数，path=/ 表示整个网站都能用
document.querySelector('#setTheme').addEventListener('click', () => {
  document.cookie = 'theme=dark; max-age=' + 7 * 24 * 3600 + '; path=/';
  showCookie();
});
// 删除：写一个 max-age=0 的同名 cookie
document.querySelector('#delTheme').addEventListener('click', () => {
  document.cookie = 'theme=; max-age=0; path=/';
  showCookie();
});

// 2. 登录：后端在响应里写 HttpOnly 的 session cookie
document.querySelector('#login').addEventListener('submit', async (event) => {
  event.preventDefault();
  try {
    const result = await api('/api/login', { method: 'POST', body: Object.fromEntries(new FormData(event.target)) });
    message.textContent = '登录成功：' + result.user;
  } catch (error) {
    message.textContent = '登录失败：' + (error.errors.password ?? [error.message]).join('');
  }
  showCookie();
});

// 3. 之后的请求，浏览器自动带上 cookie，前端什么都不用做
document.querySelector('#me').addEventListener('click', async () => {
  try {
    const me = await api('/api/me');
    message.textContent = '当前用户：' + me.user + '；后端收到的 Cookie 请求头：' + me.cookieHeader;
  } catch (error) {
    message.textContent = '未登录（状态码 ' + error.status + '）';
  }
});

document.querySelector('#logout').addEventListener('click', async () => {
  try {
    await api('/api/logout', { method: 'POST' });
    message.textContent = '已退出';
  } catch {
    message.textContent = '本来就没有登录';
  }
  showCookie();
});

showCookie();
```

本节看第 1 段。

### 🔍 拆解运行结果

打开页面，实测 `document.cookie` 显示 `（空）`。点「写入 theme=dark」，显示 `theme=dark`。用测试工具查看浏览器里保存的这个 cookie：名字 `theme`、值 `dark`、path `/`、不是 HttpOnly、过期时间在 7 天后。

在 Console 里试几次赋值（实测）：

| 代码 | 之后的 `document.cookie` |
|---|---|
| `document.cookie = 'a=1; path=/'`，再 `document.cookie = 'b=2; path=/'` | `theme=dark; a=1; b=2`：赋值是**添加**，不是替换 |
| `document.cookie = 'name=张三; path=/'` | `...; name=张三` |
| `document.cookie = 'name=' + encodeURIComponent('张三') + '; path=/'` | `...; name=%E5%BC%A0%E4%B8%89` |

中文值浏览器能存，但 cookie 的规范只允许部分字符，后端读取时可能出问题，习惯上用 `encodeURIComponent` 编码后再存。

在开发者工具的 **Application → Storage → Cookies** 下能看到每个 cookie 的全部属性（⚠️ 界面未实机验证）。

### 什么时候不该用 JS 写 cookie

前端自己的设置（主题、每页条数）用 localStorage 更方便：API 简单、容量大，而且**不会随每个请求发给后端**白白占用流量。JS 写 cookie 只在「后端也需要读这个值」时才有意义。

---

## 34.2 cookie 会自动随请求发给后端

### 💻 后端：登录、查询当前用户、退出

在第 30 章 Program.cs 的基础上：`app.Run();` 之前加三个接口；文件末尾加一个 `LoginInput` 类型；打印请求的中间件多打印一项「这个请求有没有带 session cookie」（34.4 要用）。完整文件：

```csharp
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
```

| 代码 | 作用 |
|---|---|
| `context.Response.Cookies.Append("session", token, ...)` | 在响应里加一个 `Set-Cookie` 响应头，浏览器收到后保存 |
| `context.Request.Cookies["session"]` | 读请求里带来的 cookie |
| `Results.Unauthorized()` | 401：没登录 |
| `context.Response.Cookies.Delete("session")` | 让浏览器删掉这个 cookie |
| 退出接口里的 `sessions.Remove(token)` | 没带有效的 session 时返回 401，什么都不做 |

> 本章的登录只为演示 cookie：密码写死为 `123456`，会话放在内存里。正式系统要用框架提供的身份验证组件。

### 🔍 拆解运行结果

接着上一节（已有 `theme=dark`），实测依次操作：

| 操作 | 结果 |
|---|---|
| 点「我是谁」 | `未登录（状态码 401）` |
| 密码改成 000，点「登录」 | `登录失败：工号或密码错误` |
| 密码 123456，点「登录」 | `登录成功：10086` |
| 再点「我是谁」 | `当前用户：10086；后端收到的 Cookie 请求头：theme=dark; session=0adfeba70bcb40609d3f0ce50e3798e1` |
| 点「退出登录」，再点「我是谁」 | `已退出`，然后 `未登录（状态码 401）` |

登录响应里的响应头（实测）：

```text
Set-Cookie: session=0adfeba70bcb40609d3f0ce50e3798e1; path=/; samesite=lax; httponly
```

之后点「我是谁」时，浏览器发出的请求头（实测）：

```text
Cookie: theme=dark; session=0adfeba70bcb40609d3f0ce50e3798e1
```

![登录后查询当前用户](images/ch34-01-登录后.png)

`app.js` 的第 3 段里，fetch 没有写任何和 cookie 有关的代码，**浏览器自动把这个网站的 cookie 都带上了**，包括 JS 写的 `theme`。这就是 cookie 和 localStorage 最大的区别。

### 🖼 图解

```mermaid
graph TB
  A["POST /api/login"] --> B["响应头 Set-Cookie: session=令牌<br/>HttpOnly"]
  B --> C["浏览器保存 cookie"]
  C --> D["之后每个请求<br/>自动带上 Cookie: session=令牌"]
  D --> E["后端用令牌查出是谁"]
```

---

## 34.3 HttpOnly：JS 读不到的 cookie

### 白话定义

带 **HttpOnly** 属性的 cookie，`document.cookie` **读不到**，JS 也**改不了**，它只在浏览器和后端之间来回传。

### 🔍 拆解运行结果

登录后，页面上的 `document.cookie` 实测仍然只显示 `theme=dark`，看不到 `session`。用测试工具查看浏览器里保存的 cookie：有两个，`theme`（HttpOnly 为 false）和 `session`（HttpOnly 为 true，没有过期时间，是会话 cookie）。

在 Console 里试着覆盖它：

```js
document.cookie = 'session=fake; path=/'
```

实测之后 `document.cookie` 仍是 `theme=dark`，浏览器里保存的 `session` 值没变，「我是谁」照样显示 `10086`。**JS 无法读取或覆盖 HttpOnly cookie**。

这就是为什么登录凭证应该由后端放在 HttpOnly cookie 里：即使页面有 XSS 漏洞，注入的脚本也拿不到登录令牌。放在 localStorage 里则一读就到。

| 对比 | localStorage | JS 写的 cookie | 后端写的 HttpOnly cookie |
|---|---|---|---|
| 随请求自动发给后端 | 不会 | 会 | 会 |
| JS 能读 | 能 | 能 | **不能** |
| 容量 | 约 5 MB | 每个约 4 KB（⚠️ 未实测） | 同左 |
| 适合 | 前端设置 | 前后端都要读的小设置 | 登录凭证 |

### 改坏一处试试：跨域请求不带 cookie

从 `http://localhost:5081/ch34/` 页面（已在 5080 登录过）里请求 `http://localhost:5080/api/me`，实测：

| 写法 | 结果 |
|---|---|
| `fetch('http://localhost:5080/api/me')` | 401：fetch 默认只在**同源**请求时带 cookie |
| `fetch(..., { credentials: 'include' })` | `Failed to fetch`，Console：`The value of the 'Access-Control-Allow-Credentials' header in the response is '' which must be 'true' when the request's credentials mode is 'include'.` |

跨域还要带 cookie，前端要写 `credentials: 'include'`，后端的 CORS 规则也要加 `AllowCredentials()`。本教程的页面和接口在同一个网站，不需要这样做；这也是「页面和接口放在同源」的又一个好处。

### 什么时候不该用 cookie

| 场景 | 原因 |
|---|---|
| 存较大的数据 | cookie 每个请求都要带上，数据越大每个请求越慢 |
| 只有前端用的设置 | 用 localStorage，不要让它跟着每个请求跑 |

---

## 34.4 SameSite：防止别的网站冒用你的登录

### 白话定义

cookie 会自动随请求发出去，这带来一个风险：你登录了价格系统，又打开了一个恶意网站，恶意页面里放一个表单，`action` 指向价格系统的接口。你一点按钮，**浏览器替你发出了这个请求，并自动带上了价格系统的 cookie**，后端以为是你本人在操作。这叫**跨站请求伪造**（CSRF，Cross-Site Request Forgery）。

恶意页面看不到响应（第 30 章：跨域读不到响应），但它不需要看，请求本身已经把事情做了（退出登录、提交申请、删数据）。

cookie 的 **SameSite** 属性决定「别的网站发起的请求，要不要带上这个 cookie」：

| 值 | 别的网站发起的请求 |
|---|---|
| `Strict` | 一律不带 |
| `Lax`（本章用的；没写时 Chrome 也按它处理） | 不带；只有用户点链接**跳转过来**（GET 导航）时才带 |
| `None` | 都带（必须同时设置 `Secure`） |

**同站**看的是网站的域名部分：`localhost:5080` 和 `localhost:5081` 算同站，`localhost` 和 `127.0.0.1` 不同站。这和第 30 章的**同源**不一样，同源还要比较端口。

### 💻 最小可运行代码：一个“恶意页面”

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch34\evil.html -->
<!-- 用 http://127.0.0.1:5081/ch34/evil.html 打开，模拟“另一个网站”上的恶意页面 -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>恭喜中奖</title>
</head>
<body>
  <h1>恭喜你中奖了！</h1>
  <!-- 看起来是领奖按钮，实际是向价格系统提交“退出登录” -->
  <form method="post" action="http://localhost:5080/api/logout">
    <button>点击领奖</button>
  </form>
  <!-- 普通链接：点一下跳到价格系统的 /api/me -->
  <p><a href="http://localhost:5080/api/me">查看我的价格系统账号</a></p>
</body>
</html>
```

用 `http://127.0.0.1:5081/ch34/evil.html` 打开它，对 `localhost:5080` 来说就是「别的网站」。

### 🔍 拆解运行结果

先在 `http://localhost:5080/ch34/` 登录，再打开恶意页面。实测网站控制台窗口里的日志和结果：

| 操作 | 后端日志 | 结果 |
|---|---|---|
| 点「点击领奖」（跨站 POST 到 /api/logout） | `收到请求：POST /api/logout  Origin=http://127.0.0.1:5081  没带 session` | 后端返回 401；回到价格系统点「我是谁」，**仍然登录着** |
| 点「查看我的价格系统账号」（跨站链接，GET 跳转） | `收到请求：GET /api/me  Origin=  带了 session` | 页面跳到 /api/me，显示自己的账号信息 |

作为对照，把 Program.cs 里的 `SameSite = SameSiteMode.Lax` 临时改成 `SameSite = SameSiteMode.None, Secure = true,` 重启再试，实测：

| 操作 | 后端日志 | 结果 |
|---|---|---|
| 点「点击领奖」 | `收到请求：POST /api/logout  Origin=http://127.0.0.1:5081  带了 session` | **被退出了登录**：回到价格系统点「我是谁」显示 `未登录（状态码 401）` |

> `Secure` 本来要求只在 https 下发送，浏览器对 localhost 例外，所以本机能做这个对照。实验完记得改回 Lax。

![SameSite 对跨站请求的影响](images/ch34-02-SameSite.png)

```mermaid
graph TB
  A["恶意页面诱导用户点按钮<br/>表单 POST 到价格系统"] --> B["浏览器准备发请求<br/>要不要带价格系统的 cookie？"]
  B --> C["SameSite=Lax：跨站 POST 不带<br/>后端认为没登录，什么都不做"]
  B --> D["SameSite=None：带上<br/>后端以为是本人，执行了操作"]
```

### 什么时候不能只靠 SameSite

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 用 GET 接口修改数据（例如 `GET /api/delete?id=2`） | Lax 允许跨站的 GET 跳转带 cookie，别人发一个链接就能删数据 | 修改数据一律用 POST / PUT / DELETE |
| 子域名不可信（`a.example.com` 和 `b.example.com` 算同站） | SameSite 拦不住同站的页面 | 再加上框架提供的防伪令牌（antiforgery），也就是第 28 章临时关掉的那个功能 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `document.cookie` 里看不到后端设置的登录 cookie | 它是 HttpOnly 的（实测） | 这是预期的；要知道是否登录，调 `/api/me` 这类接口 |
| 以为 `document.cookie = 'a=1'` 会清掉其他 cookie | 每次赋值只写一个（实测是添加） | 删除用 `max-age=0` |
| 删不掉 cookie | 删除时的 `path` 和写入时不一致 | 删除时带上相同的 `path=/` |
| 关掉浏览器后登录就没了 | 会话 cookie（没写过期时间）随浏览器关闭清除（实测 session 没有过期时间） | 需要「记住我」时后端设置 Expires / MaxAge |
| 跨域请求后端说没登录 | fetch 跨域默认不带 cookie（实测 401） | 尽量同源；必须跨域时 `credentials: 'include'` + 后端 `AllowCredentials()` |
| 用 localStorage 存登录令牌 | XSS 脚本可以直接读走 | 用后端设置的 HttpOnly cookie |

## 🎯 动手练习

新建 `answers\welcome.html`，内容如下；再写 `answers\welcome.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch34\answers\welcome.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 34 章 练习：登录状态</title>
  <script type="module" src="welcome.js"></script>
</head>
<body>
  <h1>价格系统</h1>
  <p id="welcome"></p>
  <p><a href="/ch34/">去登录</a></p>
  <p>读取 cookie 的值：<code id="theme"></code></p>
</body>
</html>
```

**练习 1：显示登录状态**

页面打开时请求 `/api/me`：已登录显示「欢迎你，工号」，未登录（401）显示「你还没有登录」。

验收标准：在 `/ch34/` 登录后打开本页显示 `欢迎你，10086`；退出后刷新显示 `你还没有登录`。

**练习 2：读出某一个 cookie**

写一个 `getCookie(name)` 函数，从 `document.cookie` 字符串里取出指定名字的值，没有时返回 `null`。显示 `theme` 和 `session` 两个的值。

验收标准：写入过 theme 并已登录时，显示 `theme = dark，session = null`，并能说出 session 为什么是 null。

卡住了看文末参考答案。

## 📌 一句话总结

cookie 随请求自动发给后端；登录凭证用后端设置的 HttpOnly cookie，JS 读不到也偷不走。

## 下一章

第五部分结束。第六部分讲网址和导航：第 35 章用 `location` 读取当前网址的各个部分、跳转到别的页面，并比较 `assign` 和 `replace` 对「后退」按钮的影响。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch34\answers\welcome.js
import { api } from '/js/api.js';

// 练习 1：打开页面就问后端“我是谁”，401 表示没登录
try {
  const me = await api('/api/me');
  document.querySelector('#welcome').textContent = '欢迎你，' + me.user;
} catch (error) {
  document.querySelector('#welcome').textContent = error.status === 401 ? '你还没有登录' : error.message;
}

// 练习 2：从 document.cookie 这个字符串里取出某一个 cookie 的值
function getCookie(name) {
  for (const part of document.cookie.split('; ')) {
    const [key, value] = part.split('=');
    if (key === name) {
      return value;
    }
  }
  return null;
}
document.querySelector('#theme').textContent = 'theme = ' + getCookie('theme') + '，session = ' + getCookie('session');
```

思路：

- 练习 1：登录状态由后端判断，前端只问一句 `/api/me`；401 表示没登录。本文件是模块，最外层可以直接 `await`（第 21 章）。
- 练习 2：`document.cookie` 是 `名字=值; 名字=值` 的字符串，按 `'; '` 拆成一段段，再按 `=` 拆出名字和值。`session` 是 HttpOnly 的，不在 `document.cookie` 里，所以是 `null`。

实测：登录后打开显示 `欢迎你，10086`、`theme = dark，session = null`；退出后刷新显示 `你还没有登录`。
