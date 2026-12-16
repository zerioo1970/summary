# 第 28 章 上传文件

## 这一章解决什么问题

产品要配一张图片。图片是二进制文件，不能放进 JSON 里发送。这一章用 `<input type="file">` 让用户选文件，在上传之前先在页面上预览，再用 `FormData` 把文件发给后端；后端检查类型和大小，保存到 `wwwroot\uploads`，返回图片地址，页面马上就能显示它。

## 开始之前

- 第 18 章：FormData；第 27 章：fetch 的 `method`、`body`，读取 400 的 `errors`。
- 本章要**改 `Program.cs`**，加一个上传接口。改完重启网站。
- 本章文件放在 `wwwroot\ch28\`，打开 `http://localhost:5080/ch28/`。

---

## 28.1 后端：接收上传的文件

### 白话定义

上传文件时，请求体的格式是 **multipart/form-data**：请求体被一个随机的**分隔符**（boundary）分成若干段，每一段是一个字段，可以是普通文字，也可以是一个文件的全部字节。HTML 表单上传、FormData 上传都是这个格式。

ASP.NET Core 里，处理函数的参数类型写 **`IFormFile`**，框架就从请求体里按**参数名**找到那个文件字段。

### 💻 完整的 Program.cs

和第 27 章相比，在 `app.Run();` 之前加了上传接口：

```csharp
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

| 代码 | 作用 |
|---|---|
| `IFormFile file` | 请求体里名为 `file` 的文件字段 |
| `IWebHostEnvironment env` | 框架自动传入，`env.WebRootPath` 是 wwwroot 文件夹的完整路径 |
| `Path.GetExtension(file.FileName)` | 取扩展名，按白名单判断 |
| `Guid.NewGuid().ToString("N")` | 生成一个随机的唯一编号做文件名 |
| `.DisableAntiforgery()` | 见下面的改坏实验 |

在 `wwwroot` 下建一个空的 `uploads` 文件夹（代码里的 `Directory.CreateDirectory` 也会自动建）。

### 改坏一处试试：去掉 DisableAntiforgery

去掉最后的 `.DisableAntiforgery()`，重启后上传任何文件，实测都返回 500：

```text
System.InvalidOperationException: Endpoint HTTP: POST /api/products/{id:int}/image contains anti-forgery metadata, but a middleware was not found that supports anti-forgery.
```

接收表单和文件的接口，ASP.NET Core 默认要求做「防跨站请求伪造」（antiforgery）令牌校验，防止别的网站诱导用户提交表单。正式项目要按框架的要求配置令牌；本教程是本机练习，直接关掉。

---

## 28.2 input type="file" 和 File 对象

### 白话定义

**`<input type="file">`** 是选择文件的控件。用户选好后，**`input.files`** 是一个文件列表，`input.files[0]` 是第一个文件，它是一个 **File** 对象：

| 属性 | 含义 | 例子（实测） |
|---|---|---|
| `file.name` | 文件名（不含路径） | `'报价单.png'` |
| `file.size` | 大小，字节 | `5` |
| `file.type` | 文件类型（按扩展名猜的） | `'image/png'` |

浏览器出于安全考虑，**不会告诉页面文件在电脑上的完整路径**，JS 也不能自己去读用户硬盘上的任意文件，只能读用户主动选中的。

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch28\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 28 章 上传文件</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>上传产品图片</h1>
  <form id="upload">
    <p>
      产品：
      <select name="id">
        <option value="1">探头 A</option>
        <option value="2">主机 B</option>
      </select>
    </p>
    <!-- accept 让选择文件的对话框默认只显示图片；它只是提示，不能代替后端检查 -->
    <p><input id="file" name="file" type="file" accept="image/*" required></p>
    <p id="info"></p>
    <p><img id="preview" alt="预览" hidden></p>
    <p><button>上传</button></p>
  </form>
  <p id="message"></p>
  <p><img id="uploaded" alt="已上传" hidden></p>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch28\style.css */
img { max-width: 200px; max-height: 120px; border: 1px solid #ccc; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch28\app.js
const form = document.querySelector('#upload');
const fileInput = document.querySelector('#file');
const info = document.querySelector('#info');
const preview = document.querySelector('#preview');
const message = document.querySelector('#message');

// 1. 选了文件：input.files 是一个文件列表，files[0] 是第一个文件（File 对象）
fileInput.addEventListener('change', () => {
  const file = fileInput.files[0];
  if (file === undefined) {
    info.textContent = '';
    preview.hidden = true;
    return;
  }
  info.textContent = file.name + '，' + Math.round(file.size / 1024) + ' KB，类型 ' + file.type;

  // 2. 本地预览：给这个文件生成一个临时地址，不用先上传
  preview.src = URL.createObjectURL(file);
  preview.hidden = false;
});

// 3. 上传：FormData 里放进文件，作为 fetch 的 body
form.addEventListener('submit', async (event) => {
  event.preventDefault();
  const data = new FormData(form);      // 包含 id 和 file 两项
  const id = data.get('id');

  message.textContent = '上传中……';
  const response = await fetch('/api/products/' + id + '/image', {
    method: 'POST',
    // 不要写 Content-Type：浏览器会自动设置成 multipart/form-data 并带上分隔符
    body: data,
  });

  if (response.status === 400) {
    const problem = await response.json();
    message.textContent = '上传失败：' + problem.errors.file.join('；');
    return;
  }
  if (!response.ok) {
    message.textContent = '上传失败，状态码 ' + response.status;
    return;
  }
  const result = await response.json();
  message.textContent = '上传成功：' + result.url + '（' + result.size + ' 字节）';
  const uploaded = document.querySelector('#uploaded');
  uploaded.src = result.url;
  uploaded.hidden = false;
});
```

本节看第 1、2 段。

### 🔍 拆解运行结果

选一张图片（实测用的是一张 80×50 像素、142 字节的 PNG，文件名 `探头A.png`），实测：

- 下方显示 `探头A.png，0 KB，类型 image/png`（142 字节不到 1 KB，四舍五入是 0）。
- 预览图出现，它的 `src` 是 `blob:http://localhost:5080/03bbdf45-...` 这样的地址。

**`URL.createObjectURL(file)`** 给这个文件生成一个**临时地址**，只在当前页面有效，`<img>` 可以直接用它显示，不需要先上传。页面关掉后这个地址就失效了。

### 改坏一处试试

想把文件放进 JSON 一起发：实测 `JSON.stringify({ file: 文件对象 })` 得到 `{"file":{}}`，文件内容全丢了。**文件只能用 FormData 发**。

---

## 28.3 用 FormData 上传

### 白话定义

把 File 放进 FormData（`new FormData(form)` 会自动包含文件控件；也可以 `data.append('file', 文件)`），作为 fetch 的 `body`。**不要写 `Content-Type` 请求头**，浏览器会自动设置成 `multipart/form-data; boundary=...`。

### 请求体里到底是什么

用一个只负责「把收到的请求原样打印出来」的小测试服务，从浏览器用 FormData 上传了一个字段 `id=1` 和一个文本文件 `a.txt`（内容「探头 A 的说明」），服务器收到的原文（实测）：

```text
Content-Type: multipart/form-data; boundary=----WebKitFormBoundaryCuVGZrMXMmonz70N

------WebKitFormBoundaryCuVGZrMXMmonz70N
Content-Disposition: form-data; name="id"

1
------WebKitFormBoundaryCuVGZrMXMmonz70N
Content-Disposition: form-data; name="file"; filename="a.txt"
Content-Type: text/plain

探头 A 的说明
------WebKitFormBoundaryCuVGZrMXMmonz70N--
```

![multipart 请求体的结构](images/ch28-02-multipart请求体.png)

后端（ASP.NET Core）按请求头里的 boundary 把请求体切成一段段，按每段的 `name` 找到对应的参数：`name="file"` 的那一段就是 `IFormFile file`。所以：

- 请求头里没有 boundary，后端不知道怎么切（28.3 的「手动写 Content-Type」）。
- 字段名和参数名不一致，后端找不到这一段（28.3 的「字段名对不上」）。

### 🖼 图解

```mermaid
graph TB
  A["用户选文件<br/>input.files[0] 是 File 对象"] --> B["new FormData(form)<br/>包含 id 和 file"]
  B --> C["fetch POST，body 是 FormData<br/>浏览器自动加 multipart 和 boundary"]
  C --> D["后端 IFormFile file<br/>检查类型、大小，存进 wwwroot/uploads"]
  D --> E["返回 { url: '/uploads/xxx.png' }<br/>页面用这个地址显示图片"]
```

### 🔍 拆解运行结果

选好图片，产品选「探头 A」，点「上传」。实测：

| 项 | 值 |
|---|---|
| 请求地址 | `http://localhost:5080/api/products/1/image` |
| 请求的 `Content-Type` | `multipart/form-data; boundary=----WebKitFormBoundaryHeUqErUSypq6qCj1`（浏览器自动加的，分隔符每次不同） |
| 页面提示 | `上传成功：/uploads/d87a44ffa36b49de9932105a22fa767e.png（142 字节）` |
| 访问这个地址 | `200`，`image/png`，142 字节 |

![上传成功](images/ch28-01-上传成功.png)

文件已经保存在 `D:\webapi-study\WebApiStudy\wwwroot\uploads\` 下，在 VS 的解决方案资源管理器里能看到。

再试几种不合格的文件（实测）：

| 选择 | 提示 |
|---|---|
| `说明书.pdf` | `上传失败：只能上传 jpg、png、gif、webp 图片` |
| 3 MB 的 png | `上传失败：图片不能超过 2 MB` |
| 不选文件直接点上传 | 浏览器校验拦下（`required`），提示 `Please select a file.`（英文环境），请求没有发出 |
| 上传到不存在的产品 99 | `404` |

### 改坏一处试试：手动写 Content-Type

在 fetch 里加上 `headers: { 'Content-Type': 'multipart/form-data' }`，实测返回 400：

```text
Microsoft.AspNetCore.Http.BadHttpRequestException: Failed to read parameter "IFormFile file" from the request body as form.
 ---> System.IO.InvalidDataException: Missing content-type boundary.
```

手写的请求头里缺少 boundary，后端不知道请求体在哪里分段。**上传时不要写 Content-Type。**

### 改坏一处试试：字段名对不上

把 `<input name="file">` 改成 `name="image"`（或 `append('image', ...)`），实测 400：

```text
Microsoft.AspNetCore.Http.BadHttpRequestException: Required parameter "IFormFile file" was not provided from form file.
```

后端的参数名是 `file`，前端的字段名也必须是 `file`。

### 业务场景

产品图片、合同扫描件、报价单 PDF、Excel 批量导入，都是这个写法，只是后端检查的类型和大小不同。

### 什么时候不该只在前端检查

`accept="image/*"` 只是让选择文件的对话框默认过滤，用户切换成「所有文件」照样能选 PDF；前端检查 `file.size` 也能被绕过。**类型、大小、文件名必须在后端检查**，本章后端用的是扩展名白名单 + 大小限制 + 重新命名。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 上传返回 500，提示 anti-forgery | 接收文件的接口没有 `.DisableAntiforgery()`，也没配置令牌（实测） | 练习环境加 `.DisableAntiforgery()`；正式项目按框架要求配置 |
| 400：`Missing content-type boundary.` | 手动写了 `Content-Type: multipart/form-data`（实测） | 去掉 Content-Type，让浏览器自己设 |
| 400：`Required parameter "IFormFile file" was not provided` | 前端字段名和后端参数名不一致（实测） | 两边都叫 `file` |
| 想用 JSON 发文件，后端收到的是空对象 | File 不能被 JSON.stringify（实测 `{"file":{}}`） | 用 FormData |
| 上传成功但页面显示不出图片 | 文件没存在 wwwroot 下，或返回的地址不对 | 存到 `env.WebRootPath` 下的文件夹，返回以 `/` 开头的地址 |
| 两个用户上传同名文件，前一个被覆盖 | 用了用户的原文件名保存 | 用 Guid 重新命名（本章做法） |

## 🎯 动手练习

新建 `answers\check.html`，内容如下；再写 `answers\check.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch28\answers\check.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 28 章 练习：上传前检查</title>
  <script type="module" src="check.js"></script>
</head>
<body>
  <h1>上传主机 B 的图片</h1>
  <p><input id="file" type="file" accept="image/*"></p>
  <p><button id="send" disabled>上传</button></p>
  <p id="message"></p>
</body>
</html>
```

**练习 1：上传前检查大小**

选完文件后，大于 2 MB 时显示「图片不能超过 2 MB，当前 X.X MB」，「上传」按钮保持禁用；不超过时显示「可以上传：文件名」，按钮可用。

验收标准：选 3 MB 的文件显示 `图片不能超过 2 MB，当前 3.0 MB`，按钮禁用；换一张小图片后按钮可用。

**练习 2：自己组装 FormData**

页面上没有 form。点「上传」时 `new FormData()`，用 `append` 放入文件，上传到 `/api/products/2/image`。

验收标准：上传成功后显示 `上传成功：/uploads/xxx.png`。

卡住了看文末参考答案。

## 📌 一句话总结

input.files[0] 是 File，放进 FormData 作为 body 上传，不写 Content-Type，后端必须再检查。

## 下一章

用户连续切换查询条件时，先发的慢请求可能比后发的快请求更晚回来，把新结果覆盖掉；请求卡住时也不能让用户一直等。第 29 章用 `AbortController` 取消请求和设置超时。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch28\answers\check.js
const fileInput = document.querySelector('#file');
const sendBtn = document.querySelector('#send');
const message = document.querySelector('#message');
const maxSize = 2 * 1024 * 1024;

// 练习 1：选完文件先在前端检查大小，太大就不让上传（后端仍然会再检查一次）
fileInput.addEventListener('change', () => {
  const file = fileInput.files[0];
  sendBtn.disabled = true;
  if (file === undefined) {
    message.textContent = '';
    return;
  }
  if (file.size > maxSize) {
    message.textContent = '图片不能超过 2 MB，当前 ' + (file.size / 1024 / 1024).toFixed(1) + ' MB';
    return;
  }
  message.textContent = '可以上传：' + file.name;
  sendBtn.disabled = false;
});

// 练习 2：不用 form，自己 new FormData() 再 append 文件
sendBtn.addEventListener('click', async () => {
  const data = new FormData();
  data.append('file', fileInput.files[0]);
  sendBtn.disabled = true;
  const response = await fetch('/api/products/2/image', { method: 'POST', body: data });
  if (!response.ok) {
    message.textContent = '上传失败，状态码 ' + response.status;
    sendBtn.disabled = false;
    return;
  }
  const result = await response.json();
  message.textContent = '上传成功：' + result.url;
});
```

思路：

- 练习 1：`file.size` 是字节数，`2 * 1024 * 1024` 是 2 MB；`toFixed(1)` 保留一位小数。前端检查是为了让用户马上知道，后端照样会检查。
- 练习 2：`new FormData()` 是空的，`append('file', 文件)` 的字段名要和后端参数名 `file` 一致。

实测：选 3 MB 文件时显示 `图片不能超过 2 MB，当前 3.0 MB`、按钮 `disabled` 为 `true`；换成 `主机B.png` 后显示 `可以上传：主机B.png`、按钮可用；上传后显示 `上传成功：/uploads/f1b456355b6d4730894ceea9c44e2b41.png`（文件名每次不同）。
