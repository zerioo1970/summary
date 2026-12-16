# 第 27 章 提交数据

## 这一章解决什么问题

前四章都是**读**数据。产品维护页还要能**新增**、**修改**、**删除**：把用户在表单里填的内容发给后端保存。这时请求不再只是一个地址，还要说明「做什么」（方法）、「发的是什么格式」（请求头）、「发了什么」（请求体）。后端也可能不接受：编码没填、价格是负数，要把它返回的错误逐项显示在对应的输入框旁边。这一章用 fetch 的第二个参数完成这些。

## 开始之前

- 第 23 章：请求由方法、地址、请求头、请求体组成；状态码 201、204、400、404。
- 第 18 章：FormData 读表单；第 16 章：事件委托；第 25 章：判断 `response.ok`。
- 本章要**改 `Program.cs`**：加上新增、修改、删除三个接口。改完重启网站。
- 本章文件放在 `wwwroot\ch27\`，打开 `http://localhost:5080/ch27/`。

---

## 27.1 后端：新增、修改、删除三个接口

### 白话定义

| 方法 | 地址 | 作用 | 成功时返回 |
|---|---|---|---|
| `POST` | `/api/products` | 新增一个产品，数据在请求体里 | `201 Created` + 新产品（含后端分配的 id） |
| `PUT` | `/api/products/2` | 修改 id 为 2 的产品，完整数据在请求体里 | `200 OK` + 修改后的产品 |
| `DELETE` | `/api/products/2` | 删除 id 为 2 的产品 | `204 No Content`，没有响应体 |

数据不对时返回 `400 Bad Request`，响应体是 ASP.NET Core 的 **ValidationProblem** 格式：`errors` 里按字段列出错误。

### 💻 完整的 Program.cs

和第 26 章相比，增加了三个 `Map...` 接口、一个 `Validate` 校验函数和一个 `ProductInput` 类型：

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
| `(ProductInput input)` | 参数是一个复杂类型时，框架从**请求体**里读 JSON 转换过来 |
| `Results.ValidationProblem(errors)` | 返回 400，响应体里带上 errors |
| `Results.Created(地址, 产品)` | 返回 201，响应头 `Location` 是新产品的地址 |
| `Results.NoContent()` | 返回 204，没有响应体 |
| `input.Code!`、`input.Price!.Value` | 校验已经保证不为 null，`!` 告诉编译器「这里不会是 null」 |

### 🔍 先用 curl.exe 验证接口

> 在 PowerShell 里用 curl.exe 发 JSON 时，双引号的转义规则比较绕，容易出错。下面的结果是在测试机上用 curl 实测得到的，**你可以直接跳到 27.2 在页面里测试**，不必在 PowerShell 里手敲。

| 请求 | 实测响应 |
|---|---|
| `POST`，`Content-Type: application/json`，体 `{"code":"P003","name":"探头 E","category":"探头","price":7200}` | `201 Created`，`Location: /api/products/6`，体 `{"id":6,"code":"P003","name":"探头 E","category":"探头","price":7200}` |
| `POST`，体 `{"code":"","name":"","category":"探头","price":0}` | `400 Bad Request`，`Content-Type: application/problem+json`（见下） |
| `POST`，**不带** `Content-Type` 请求头 | `415 Unsupported Media Type`，没有响应体 |
| `POST`，体是 `{'code':'P003'}`（单引号，不是合法 JSON） | `400 Bad Request`，`text/plain`，内容是 `BadHttpRequestException: Failed to read parameter "ProductInput input" from the request body as JSON.` |
| `PUT /api/products/2`，价格 49800 | `200 OK`，体是修改后的主机 B |
| `PUT /api/products/99` | `404 Not Found` |
| `DELETE /api/products/3` | `204 No Content` |
| 再 `DELETE /api/products/3` 一次 | `404 Not Found` |

校验失败时的响应体（实测）：

```json
{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"One or more validation errors occurred.","status":400,"errors":{"code":["编码必填"],"name":["名称必填"],"price":["价格必须大于 0"]}}
```

`errors` 的键是字段名，值是一个数组（同一个字段可能有多条错误）。前端就按这个结构显示。

---

## 27.2 fetch 的第二个参数：方法、请求头、请求体

### 白话定义

`fetch(地址, 选项)` 的第二个参数是一个对象：

| 选项 | 作用 | 本章写法 |
|---|---|---|
| `method` | 请求方法，不写时是 `'GET'` | `'POST'`、`'PUT'`、`'DELETE'` |
| `headers` | 请求头 | `{ 'Content-Type': 'application/json' }`：告诉后端「请求体是 JSON」 |
| `body` | 请求体，**必须是字符串**（或 FormData 等，第 28 章） | `JSON.stringify(数据对象)` |

### 🖼 图解

```mermaid
graph TB
  A["表单 → FormData → 普通对象<br/>价格转成数字"] --> B["JSON.stringify(对象)<br/>得到 JSON 文字"]
  B --> C["fetch(地址, { method, headers, body })"]
  C --> D{"状态码"}
  D -- "201 / 200" --> E["await response.json()<br/>拿到保存后的产品，刷新列表"]
  D -- 400 --> F["await response.json()<br/>读 errors，显示在输入框旁边"]
```

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch27\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 27 章 提交数据</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品维护</h1>

  <form id="edit" novalidate>
    <h2 id="formTitle">新增产品</h2>
    <p>编码：<input name="code"> <span class="error" data-for="code"></span></p>
    <p>名称：<input name="name"> <span class="error" data-for="name"></span></p>
    <p>分类：<input name="category"> <span class="error" data-for="category"></span></p>
    <p>价格：<input name="price" type="number"> <span class="error" data-for="price"></span></p>
    <p>
      <button>保存</button>
      <button type="button" id="cancel">取消修改</button>
    </p>
    <p id="message"></p>
  </form>

  <table>
    <thead>
      <tr><th>编码</th><th>名称</th><th>分类</th><th>价格</th><th>操作</th></tr>
    </thead>
    <tbody id="rows"></tbody>
  </table>
</body>
</html>
```

`<form novalidate>`：关掉浏览器自带校验（第 18 章），本章要看的是**后端**返回的校验错误。每个输入框后面的 `<span class="error" data-for="字段名">` 用来显示这个字段的错误。

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch27\style.css */
table { border-collapse: collapse; }
th, td { border: 1px solid #ccc; padding: 4px 10px; }
.error { color: #d00; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch27\app.js
const form = document.querySelector('#edit');
const tbody = document.querySelector('#rows');
const message = document.querySelector('#message');
let products = [];
let editingId = null;          // null 表示新增；有值表示正在修改这个 id 的产品

// ---------- 读取列表 ----------
async function load() {
  const response = await fetch('/api/products');
  products = await response.json();
  tbody.replaceChildren(...products.map((p) => {
    const tr = document.createElement('tr');
    tr.dataset.id = p.id;
    for (const text of [p.code, p.name, p.category, p.price]) {
      const td = document.createElement('td');
      td.textContent = text;
      tr.append(td);
    }
    const td = document.createElement('td');
    const editBtn = document.createElement('button');
    editBtn.textContent = '修改';
    editBtn.dataset.action = 'edit';
    const deleteBtn = document.createElement('button');
    deleteBtn.textContent = '删除';
    deleteBtn.dataset.action = 'delete';
    td.append(editBtn, ' ', deleteBtn);
    tr.append(td);
    return tr;
  }));
}

// ---------- 显示后端返回的校验错误 ----------
function showErrors(errors) {
  for (const span of form.querySelectorAll('.error')) {
    // errors 形如 { name: ['名称必填'], price: ['价格必须大于 0'] }；没有这个字段的就清空
    span.textContent = (errors[span.dataset.for] ?? []).join('；');
  }
}

function resetForm() {
  editingId = null;
  form.reset();
  showErrors({});
  document.querySelector('#formTitle').textContent = '新增产品';
}

// ---------- 新增 / 修改：把表单数据以 JSON 放进请求体 ----------
form.addEventListener('submit', async (event) => {
  event.preventDefault();
  const data = Object.fromEntries(new FormData(form));
  // 价格要发数字；没填时发 null，让后端返回“价格必须大于 0”
  const body = { ...data, price: data.price === '' ? null : Number(data.price) };

  const isEdit = editingId !== null;
  const response = await fetch(isEdit ? '/api/products/' + editingId : '/api/products', {
    method: isEdit ? 'PUT' : 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  });

  if (response.status === 400) {
    // 校验失败：响应体是 { title, status, errors: { 字段: [错误] } }
    const problem = await response.json();
    showErrors(problem.errors);
    message.textContent = '请按提示修改';
    return;
  }
  if (!response.ok) {
    message.textContent = '保存失败，状态码 ' + response.status;
    return;
  }

  const saved = await response.json();
  message.textContent = (isEdit ? '已修改：' : '已新增：') + saved.name + '（id ' + saved.id + '）';
  resetForm();
  await load();
});

document.querySelector('#cancel').addEventListener('click', resetForm);

// ---------- 修改、删除按钮：事件委托 ----------
tbody.addEventListener('click', async (event) => {
  const btn = event.target.closest('button[data-action]');
  if (btn === null) {
    return;
  }
  const id = Number(btn.closest('tr').dataset.id);
  const product = products.find((p) => p.id === id);

  if (btn.dataset.action === 'edit') {
    // 把这一行的数据填进表单，进入修改状态
    editingId = id;
    for (const name of ['code', 'name', 'category', 'price']) {
      form.elements[name].value = product[name];
    }
    showErrors({});
    document.querySelector('#formTitle').textContent = '修改产品 ' + product.code;
    return;
  }

  if (!confirm('确定删除 ' + product.name + ' 吗？')) {
    return;
  }
  const response = await fetch('/api/products/' + id, { method: 'DELETE' });
  // 删除成功是 204，没有响应体，不要调用 response.json()
  if (response.status === 204) {
    message.textContent = '已删除：' + product.name;
    await load();
  } else {
    message.textContent = '删除失败，状态码 ' + response.status;
  }
});

load();
```

两个新写法：

| 写法 | 说明 |
|---|---|
| `{ ...data, price: ... }` | 展开：把 `data` 的所有属性复制进新对象，再用后面写的 `price` 覆盖同名属性（第 33 章细讲） |
| `confirm('确定删除……吗？')` | 浏览器自带的确认框（和第 1 章的 `alert` 一样挂在 window 上），点「确定」返回 `true`，点「取消」返回 `false` |

### 🔍 拆解运行结果：新增

重启网站，打开页面，列表 5 条。填写：编码 `H002`、名称 `彩超 F`、分类 `主机`、价格 `268000`，点「保存」。

实测浏览器发出的请求：

| 项 | 值 |
|---|---|
| 方法 | `POST` |
| `Content-Type` | `application/json` |
| 请求体 | `{"code":"H002","name":"彩超 F","category":"主机","price":268000}` |

页面显示 `已新增：彩超 F（id 6）`，表单清空，列表多了第 6 行。id 是后端分配的，前端不发 id。

### 🔍 拆解运行结果：修改

点「探头 A」那一行的「修改」：标题变成 `修改产品 P001`，四个输入框填入 `P001`、`探头 A`、`探头`、`3800`（实测）。把价格改成 3600，点「保存」：这次发的是 `PUT /api/products/1`，实测显示 `已修改：探头 A（id 1）`，列表里探头 A 变成 3600，标题恢复成「新增产品」。

![修改后的列表](images/ch27-02-修改后.png)

同一个表单既能新增又能修改，靠的是 `editingId`：为 `null` 时 POST，有值时 PUT 到对应地址。

### 改坏一处试试

| 改法 | 实测结果 |
|---|---|
| 去掉 `headers`（不带 `Content-Type`） | 后端返回 `415`，没有响应体，页面显示 `保存失败，状态码 415` |
| `body` 写成对象本身，忘了 `JSON.stringify` | 浏览器把对象转成字符串 `[object Object]` 发出去，后端返回 `400`，`Failed to read parameter "ProductInput input" from the request body as JSON.` |

---

## 27.3 显示后端返回的校验错误

### 白话定义

后端返回 400 时，响应体里的 `errors` 是一个对象：`{ 字段名: [错误信息, ...] }`。前端按字段名找到对应的 `<span data-for="字段名">`，把错误信息填进去；没有错误的字段要清空上一次的提示。

### 🔍 拆解运行结果

什么都不填直接点「保存」。实测四个输入框旁边依次出现：`编码必填`、`名称必填`、`分类必填`、`价格必须大于 0`，下方显示 `请按提示修改`。

![后端返回的校验错误](images/ch27-01-校验错误.png)

`showErrors` 里的 `(errors[span.dataset.for] ?? []).join('；')`：有这个字段的错误就用「；」连起来；没有就是空数组，join 得到空字符串，等于清空。这里用到了第 6 章的 `??`。

**前端校验（第 18 章）和后端校验要同时有**：前端校验让用户马上看到提示，后端校验保证数据真的正确（别人可以绕过页面直接调接口）。两边的规则最好一致。

---

## 27.4 DELETE 和 204：没有响应体

### 白话定义

删除成功返回 **204 No Content**，表示「成功了，但没有内容给你」。这时**不能调用 `response.json()`**，因为响应体是空的。

### 🔍 拆解运行结果

点「探头 D」那一行的「删除」，弹出确认框 `确定删除 探头 D 吗？`（实测对话框文字），点「确定」后显示 `已删除：探头 D`，列表少了一行。在确认框点「取消」，实测什么都不会发生，列表不变。

> 确认框的外观是浏览器界面，未实机验证。

### 改坏一处试试

删除成功后去调用 `response.json()`，实测报：

```text
SyntaxError: Failed to execute 'json' on 'Response': Unexpected end of JSON input
```

和第 25 章 404 时的报错一样：空的响应体不能当 JSON 解析。**处理响应前先看状态码**：204 直接当成功处理。

### 什么时候不该直接删

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 删除不可恢复的重要数据 | 误点代价太大 | 先 `confirm`；或者后端做「软删除」（只标记为已删除） |
| 删除后还在页面上留着这一行 | 用户以为没删掉 | 成功后重新加载列表（本章做法），或从数组里删掉再 render |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 后端返回 415 Unsupported Media Type | 没带 `Content-Type: application/json` 请求头（实测） | `headers: { 'Content-Type': 'application/json' }` |
| 后端返回 400，说读不了 JSON | body 没有 `JSON.stringify`，发出去的是 `[object Object]`（实测） | `body: JSON.stringify(对象)` |
| 后端说价格必填，明明填了 | 价格以字符串发送，或空字符串转换失败 | 发送前 `Number(...)`，空的发 `null` |
| 删除成功了，却报 `Unexpected end of JSON input` | 对 204 调用了 `response.json()`（实测） | 先判断状态码，204 不读响应体 |
| 上一次的错误提示一直留着 | 显示错误时没有清空没出错的字段 | 每次都遍历所有提示位置，没有错误的清空 |
| 修改时把 id 也发过去，后端改错了数据 | 以请求体里的 id 为准 | 后端以地址里的 id 为准（本章写法），请求体里的 id 忽略 |

## 🎯 动手练习

新建 `answers\raise.html`，内容如下；再写 `answers\raise.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch27\answers\raise.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 27 章 练习：一键涨价</title>
  <script type="module" src="raise.js"></script>
</head>
<body>
  <h1>一键涨价</h1>
  <ul id="list"></ul>
  <p id="message"></p>
</body>
</html>
```

**练习 1：一键涨价**

列表每一条后面有「涨价 5%」按钮，点击后用 PUT 把这个产品的价格改成原价的 1.05 倍（四舍五入），成功后显示「名称 已涨价到 N 元」并刷新列表。

验收标准：网站刚启动时，点主机 B 的按钮，显示 `主机 B 已涨价到 54600 元`，列表里主机 B 变成 54600。

提示：PUT 要发**完整**的产品数据，其余字段原样带上。

**练习 2：防止连点**

请求期间这个按钮禁用，文字变成「涨价中……」；失败时恢复。

验收标准：点击后、响应回来前，按钮是禁用的，文字为「涨价中……」。

卡住了看文末参考答案。

## 📌 一句话总结

POST / PUT 带 method、Content-Type 和 JSON.stringify 的 body；400 读 errors，204 不读响应体。

## 下一章

产品还要上传图片、说明书 PDF。文件不能用 JSON 发送。第 28 章用 `<input type="file">` 选文件，用 FormData 上传，后端保存到 `wwwroot\uploads`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch27\answers\raise.js
const list = document.querySelector('#list');
const message = document.querySelector('#message');
let products = [];

async function load() {
  const response = await fetch('/api/products');
  products = await response.json();
  list.replaceChildren(...products.map((p) => {
    const li = document.createElement('li');
    li.dataset.id = p.id;
    const btn = document.createElement('button');
    btn.textContent = '涨价 5%';
    li.append(p.name + '：' + p.price + ' 元 ', btn);
    return li;
  }));
}

// 练习 1：PUT 要发完整的产品数据，只改价格，其余字段原样带上
list.addEventListener('click', async (event) => {
  const btn = event.target.closest('button');
  if (btn === null) {
    return;
  }
  const product = products.find((p) => p.id === Number(btn.closest('li').dataset.id));
  // 练习 2：请求期间禁用按钮并提示，防止连点发出多次涨价
  btn.disabled = true;
  btn.textContent = '涨价中……';
  const response = await fetch('/api/products/' + product.id, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ ...product, price: Math.round(product.price * 1.05) }),
  });
  if (!response.ok) {
    message.textContent = '涨价失败，状态码 ' + response.status;
    btn.disabled = false;
    btn.textContent = '涨价 5%';
    return;
  }
  const saved = await response.json();
  message.textContent = saved.name + ' 已涨价到 ' + saved.price + ' 元';
  await load();
});

load();
```

思路：

- 练习 1：后端的 PUT 是「整体替换」，只发价格会让其他字段变成 null、校验失败。`{ ...product, price: 新价格 }` 复制原产品的全部字段再覆盖价格。
- 练习 2：请求前禁用并改文字；成功后 `load()` 重新生成整个列表，按钮自然恢复；失败时要自己恢复。

实测：网站刚启动时点主机 B 的按钮，请求进行中按钮 `disabled` 为 `true`、文字「涨价中……」；完成后显示 `主机 B 已涨价到 54600 元`，列表中主机 B 为 54600。
