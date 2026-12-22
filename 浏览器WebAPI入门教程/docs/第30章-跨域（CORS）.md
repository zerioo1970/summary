# 第 30 章 跨域（CORS）

## 这一章解决什么问题

到目前为止，页面和接口都在同一个网站 `http://localhost:5080`。实际项目里经常不是这样：前端页面放在一台服务器（或者前端开发时用的另一个端口），接口在另一台。这时页面里的 fetch 会失败，Console 里一大段红字 `blocked by CORS policy`。很多人以为是接口坏了，其实接口好好的，请求甚至已经到了后端，是**浏览器**拦下了响应。这一章讲清楚浏览器为什么要拦、拦的是什么，以及为什么这个问题只能在**后端**解决。

## 开始之前

- 第 23 章：请求头、响应头；第 25 章：网络错误 `Failed to fetch`；第 27 章：POST JSON。
- 本章要**改 `Program.cs` 和 `launchSettings.json`**，改完重启网站。
- 本章页面放在 `wwwroot\ch30\`。

---

## 30.1 同源和跨域

### 白话定义

一个网址的**来源**（origin）由三部分组成：**协议 + 主机名 + 端口**。三者完全相同才叫**同源**，有一个不同就是**跨域**（cross-origin）。

| 页面地址 | 请求地址 | 同源吗 | 原因 |
|---|---|---|---|
| `http://localhost:5080/ch30/` | `http://localhost:5080/api/products` | 是 | 三者都相同 |
| `http://localhost:5081/ch30/` | `http://localhost:5080/api/products` | **否** | 端口不同 |
| `http://127.0.0.1:5081/ch30/` | `http://localhost:5081/...` | **否** | 主机名不同（虽然是同一台电脑） |
| `https://www.example.com` | `http://www.example.com` | **否** | 协议不同 |

浏览器的**同源策略**（same-origin policy）规定：页面里的 JS **默认不能读取**跨域请求的响应。原因是安全：你登录了公司的审批系统，又打开了一个恶意网站，如果恶意网站的 JS 能随意请求审批系统的接口并读到结果，你的数据就泄露了。

**CORS**（Cross-Origin Resource Sharing，跨源资源共享）是「放行」的规则：接口所在的后端在响应头里写明「我允许哪些来源读取」，浏览器看到了才把响应交给页面。

---

## 30.2 让网站同时监听两个端口

为了在一台电脑上做出「跨域」，让 WebApiStudy 网站**同时**监听 5080 和 5081：同一个页面从 5080 打开是同源，从 5081 打开就是跨域。

把 `Properties\launchSettings.json` 整个替换成：

```json
{
  "$schema": "https://json.schemastore.org/launchsettings.json",
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "launchUrl": "ch30/",
      "applicationUrl": "http://localhost:5080;http://localhost:5081",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

`applicationUrl` 里用分号隔开两个地址。

页面固定调用 5080 端口的接口：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch30\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 30 章 跨域</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>跨域调用</h1>
  <p>当前页面的来源：<code id="origin"></code></p>
  <p>接口地址：<code>http://localhost:5080</code></p>
  <p>
    <button id="get">GET 产品列表</button>
    <button id="post">POST 新增产品（JSON）</button>
  </p>
  <p id="message"></p>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch30\app.js
// 接口固定写 5080 端口的完整地址；页面用 5080 打开是同源，用 5081 打开就是跨域
const API = 'http://localhost:5080';
const message = document.querySelector('#message');
document.querySelector('#origin').textContent = location.origin;

document.querySelector('#get').addEventListener('click', async () => {
  try {
    const response = await fetch(API + '/api/products');
    const products = await response.json();
    message.textContent = 'GET 成功：' + products.length + ' 条';
  } catch (error) {
    message.textContent = 'GET 失败：' + error.name + '：' + error.message;
  }
});

document.querySelector('#post').addEventListener('click', async () => {
  try {
    const response = await fetch(API + '/api/products', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ code: 'X001', name: '跨域新增', category: '测试', price: 1 }),
    });
    message.textContent = 'POST 成功：状态码 ' + response.status;
  } catch (error) {
    message.textContent = 'POST 失败：' + error.name + '：' + error.message;
  }
});
```

---

## 30.3 问题重现：浏览器拦下了响应

### 💻 先不加 CORS

`Program.cs` 先只加一个「打印每个请求」的中间件，**不加 CORS**。下面是本章最终的完整文件，**这一步先不要写其中「跨域」那一段（`AddCors`）和 `app.UseCors();` 这一行**：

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
    Console.WriteLine($"收到请求：{context.Request.Method} {context.Request.Path}  Origin={context.Request.Headers.Origin}");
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

// 产品：record 是只读的数据类型，属性名在 JSON 里会变成小写开头（id、code、name……）
record Product(int Id, string Code, string Name, string Category, decimal Price);
```

`app.Use(async (context, next) => { ... })` 是一个**中间件**：每个请求都会先经过它，它打印一行再交给后面（`await next()`）。打印出来的内容显示在网站的控制台窗口里。

### 🔍 拆解运行结果

重启网站，分别打开 `http://localhost:5080/ch30/` 和 `http://localhost:5081/ch30/`，各点一次两个按钮。实测：

| 页面来源 | GET | POST |
|---|---|---|
| `http://localhost:5080` | `GET 成功：5 条` | `POST 成功：状态码 201` |
| `http://localhost:5081` | `GET 失败：TypeError：Failed to fetch` | `POST 失败：TypeError：Failed to fetch` |

5081 页面的 Console（实测）：

```text
Access to fetch at 'http://localhost:5080/api/products' from origin 'http://localhost:5081' has been blocked by CORS policy: No 'Access-Control-Allow-Origin' header is present on the requested resource.
Failed to load resource: net::ERR_FAILED
Access to fetch at 'http://localhost:5080/api/products' from origin 'http://localhost:5081' has been blocked by CORS policy: Response to preflight request doesn't pass access control check: No 'Access-Control-Allow-Origin' header is present on the requested resource.
Failed to load resource: net::ERR_FAILED
```

![没有 CORS 时，5081 的页面调用失败](images/ch30-01-没有CORS被拦截.png)

第一段的意思：「从来源 5081 请求 5080 被 CORS 策略拦截：请求的资源上没有 `Access-Control-Allow-Origin` 响应头」。

再看网站控制台窗口里打印的请求（实测，只列 /api/ 的）：

```text
收到请求：GET /api/products  Origin=
收到请求：POST /api/products  Origin=http://localhost:5080
收到请求：GET /api/products  Origin=http://localhost:5081
收到请求：OPTIONS /api/products  Origin=http://localhost:5081
```

两个重要发现：

1. **5081 的 GET 请求到了后端**，后端也正常返回了 5 条数据。是浏览器发现响应里没有放行的响应头，**不把响应交给页面**，并让 fetch 报 `Failed to fetch`。
2. **5081 的 POST 根本没有发出**，后端只收到了一个 `OPTIONS` 请求。这是下面要讲的「预检」。

> 浏览器跨域请求时会自动带上 `Origin` 请求头，告诉后端「我来自哪里」。同源的 GET 一般不带（实测为空），同源的 POST 会带。

### 🖼 图解

```mermaid
graph TB
  A["5081 的页面<br/>fetch 5080 的接口"] --> B["浏览器发出请求<br/>带上 Origin: http://localhost:5081"]
  B --> C["后端照常处理，返回数据"]
  C --> D{"响应头里有<br/>Access-Control-Allow-Origin<br/>并且包含 5081 吗？"}
  D -- 没有 --> E["浏览器丢弃响应<br/>fetch 报 Failed to fetch"]
  D -- 有 --> F["响应交给页面<br/>fetch 正常返回"]
```

下图把浏览器、页面、后端三方的关系画在一起，包括下一节的预检：

![CORS 的流程](images/ch30-03-CORS流程.png)

---

## 30.4 预检请求：先问一声再发

### 白话定义

有些跨域请求浏览器认为「可能会改数据」，会先发一个 **OPTIONS** 方法的**预检请求**（preflight），问后端：「来自 5081 的页面，想用 POST、带 `Content-Type: application/json` 请求头访问你，行不行？」后端在响应头里回答允许，浏览器才发出真正的 POST；不允许，真正的请求就不发了。

需要预检的常见情况：方法是 PUT、DELETE；POST 时 `Content-Type` 是 `application/json`；带了自定义请求头。普通的 GET 不需要预检。

所以上面 POST 的报错是 `Response to preflight request doesn't pass access control check`（预检响应没有通过检查），而且后端没有收到 POST。

---

## 30.5 后端放行：AddCors 和 UseCors

### 💻 最小可运行代码

把 30.3 里先不写的两处加上（就是完整的 Program.cs）：

```csharp
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5081")   // 只放行这个来源，不要写成允许所有
              .AllowAnyHeader()                        // 允许 Content-Type 等请求头
              .AllowAnyMethod();                       // 允许 GET、POST、PUT、DELETE
    });
});
```

以及 `app.UseStaticFiles();` 后面的 `app.UseCors();`。

| 代码 | 作用 |
|---|---|
| `AddCors` + `AddDefaultPolicy` | 定义默认的跨域规则 |
| `WithOrigins("http://localhost:5081")` | 只允许这个来源；可以写多个，用逗号隔开 |
| `AllowAnyHeader()` | 预检时允许任何请求头（包括 Content-Type） |
| `AllowAnyMethod()` | 预检时允许任何方法 |
| `app.UseCors()` | 让规则生效：给响应加上放行的响应头、回答预检请求 |

### 🔍 拆解运行结果

重启网站，再从 5081 打开，点两个按钮。实测：

| 请求 | 结果 | 响应头 `Access-Control-Allow-Origin` |
|---|---|---|
| GET | `GET 成功：6 条`（前面的测试已新增过一条） | `http://localhost:5081` |
| POST | `POST 成功：状态码 201` | `http://localhost:5081` |

网站控制台打印的请求（实测）：

```text
收到请求：GET /api/products  Origin=http://localhost:5081
收到请求：OPTIONS /api/products  Origin=http://localhost:5081
收到请求：POST /api/products  Origin=http://localhost:5081
```

这次 OPTIONS 预检通过了，后面跟着真正的 POST。

![加上 CORS 后，5081 的页面调用成功](images/ch30-02-加上CORS后成功.png)

### 改坏一处试试：漏了 AllowAnyHeader

去掉 `.AllowAnyHeader()`，重启。实测 5081 的 GET 成功，POST 失败，Console：

```text
Access to fetch at 'http://localhost:5080/api/products' from origin 'http://localhost:5081' has been blocked by CORS policy: Request header field content-type is not allowed by Access-Control-Allow-Headers in preflight response.
```

预检时浏览器问「能带 content-type 请求头吗」，后端没有允许。CORS 报错的后半句会说明是哪一项没通过，**一定要读完**。

### 为什么必须在后端解决

| 常见误区 | 为什么不行 |
|---|---|
| 在 fetch 的 headers 里加 `Access-Control-Allow-Origin` | 这是**响应头**，必须由后端返回；前端加在请求上毫无作用 |
| fetch 加 `mode: 'no-cors'` | 请求能发出去，但响应变成「不透明」的，JS 读不到任何内容（状态码是 0） |
| 让用户装浏览器插件关掉检查 | 只能骗过你自己的电脑，用户的浏览器照样拦 |

放行与否是**接口的主人**说了算，所以只能改后端。

### 什么时候不该用 CORS

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 页面和接口可以放在同一个网站 | 同源就不需要 CORS，配置更少、更安全 | 页面放进后端的 wwwroot（本教程的做法），或者用 nginx 等把两者代理到同一个域名下 |
| 为了省事写 `AllowAnyOrigin()` 允许所有来源 | 任何网站的页面都能调用你的接口 | 只列出确实需要的来源 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `No 'Access-Control-Allow-Origin' header is present` | 后端没配置 CORS，或者没有放行这个来源（实测） | 后端 `AddCors` + `UseCors`，`WithOrigins` 写上页面的来源 |
| 后端日志显示请求已经处理，前端却报 `Failed to fetch` | 浏览器拿到了响应但不给页面（实测 GET 到了后端） | 同上；跨域问题不是后端处理失败 |
| POST 没到后端，只看到一个 OPTIONS | 预检没通过（实测） | 后端允许相应的方法和请求头 |
| `content-type is not allowed by Access-Control-Allow-Headers` | 没有允许 Content-Type 请求头（实测） | `AllowAnyHeader()` 或 `WithHeaders("Content-Type")` |
| `localhost` 能用，换成 `127.0.0.1` 打开页面就不行 | 主机名不同，是另一个来源（练习实测） | `WithOrigins` 里两个都写上，或者统一用一种地址访问 |
| 来源写成 `http://localhost:5081/`（末尾带斜杠） | 来源不含路径，带斜杠匹配不上（⚠️ 未实测） | 写成 `http://localhost:5081` |

## 🎯 动手练习

**练习 1：判断是否跨域**

页面地址是 `http://localhost:5081/ch30/`，判断下面的请求是否跨域：

1. `http://localhost:5081/api/products`
2. `http://localhost:5080/api/products`
3. `/api/products`
4. `http://127.0.0.1:5081/api/products`

验收标准：能说出每一个的答案和原因。

**练习 2：放行 127.0.0.1**

用 `http://127.0.0.1:5081/ch30/` 打开页面，点「GET 产品列表」，看到 CORS 报错；修改 `Program.cs`，让它也能成功。

验收标准：从 `http://127.0.0.1:5081/ch30/` 点 GET 显示 `GET 成功：N 条`，Console 没有 CORS 报错。

卡住了看文末参考答案。

## 📌 一句话总结

跨域时浏览器拦的是响应；只能由后端用 CORS 响应头放行来源、方法和请求头。

## 下一章

第 24–30 章每次调接口都要写 fetch、判断 ok、处理 JSON、处理错误和超时，代码重复越来越多。第 31 章把这些整理成一个 `api()` 函数放进单独的模块，所有页面共用。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

| 请求 | 跨域吗 | 原因 |
|---|---|---|
| `http://localhost:5081/api/products` | 否 | 协议、主机名、端口都和页面相同 |
| `http://localhost:5080/api/products` | 是 | 端口不同 |
| `/api/products` | 否 | 以 `/` 开头的地址是当前网站，就是 `http://localhost:5081/api/products` |
| `http://127.0.0.1:5081/api/products` | 是 | 主机名不同 |

### 练习 2

把 `WithOrigins` 那一行改成：

```csharp
policy.WithOrigins("http://localhost:5081", "http://127.0.0.1:5081")
```

思路：Console 报错里写明了 `from origin 'http://127.0.0.1:5081'`，把这个来源加进放行列表即可。改完重启网站。

实测：修改前从 `http://127.0.0.1:5081/ch30/` 点 GET 显示 `GET 失败：TypeError：Failed to fetch`，Console 报 `Access to fetch at 'http://localhost:5080/api/products' from origin 'http://127.0.0.1:5081' has been blocked by CORS policy: No 'Access-Control-Allow-Origin' header is present on the requested resource.`；修改后显示 `GET 成功：5 条`，没有 CORS 报错。
