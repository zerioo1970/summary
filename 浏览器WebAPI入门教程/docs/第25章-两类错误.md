# 第 25 章 两类错误

## 这一章解决什么问题

上一章的代码遇到问题时，页面就一直停在「加载中……」：查一个不存在的产品，Console 里报 `Unexpected end of JSON input`；服务器出错，报 `Unexpected token 'S' ... is not valid JSON`；网站没开，报 `Failed to fetch`。用户看到的只是「没反应」。这一章把出错分成两类讲清楚：**根本没连上**和**连上了但后端说不行**。fetch 对这两类的处理方式完全不同，然后写一个 `getJson` 函数，把两类都变成用户看得懂的提示。

## 开始之前

- 第 24 章：`await fetch` → `response.ok` → `await response.json()`。
- 第 21 章：`try` / `catch`、`throw new Error(...)`。
- 本章要**改 `Program.cs`**（加一个会出错的接口），改完重启网站。本章文件放在 `wwwroot\ch25\`，打开 `http://localhost:5080/ch25/`。

---

## 25.1 准备：一个会出错的接口

在 `Program.cs` 的 `app.Run();` 之前加一个接口，完整文件如下：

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
```

重启后在 PowerShell 里运行 `curl.exe -i http://localhost:5080/api/error`，实测（节选）：

```text
HTTP/1.1 500 Internal Server Error
Content-Type: text/plain; charset=utf-8

System.InvalidOperationException: 模拟服务器内部错误
   at Program.<>c.<<Main>$>b__0_2() in D:\webapi-study\WebApiStudy\Program.cs:line 30
   ...
```

> 实测时路径是测试机上的路径。开发环境（`ASPNETCORE_ENVIRONMENT=Development`）下，ASP.NET Core 把异常的详细信息作为**纯文字**返回，方便调试；正式环境不会返回这些细节。

注意：500 的响应体是**纯文字**，不是 JSON。

---

## 25.2 两类错误

### 白话定义

| 类别 | 什么情况 | fetch 的表现 |
|---|---|---|
| **网络错误** | 根本没拿到响应：网站没开、端口写错、断网、被浏览器拦截（第 30 章的跨域） | `await fetch(...)` **抛出错误**，`TypeError: Failed to fetch` |
| **HTTP 错误** | 拿到了响应，但状态码是 4xx / 5xx | fetch **正常返回** Response，`response.ok` 为 `false`，**不抛错** |

后一种是新手最容易误解的：**fetch 只要拿到了响应就算成功**，404、500 也是「成功地拿到了一个说不行的响应」。要自己检查 `response.ok`。

### 🖼 图解

```mermaid
graph TB
  A["await fetch(地址)"] --> B{"拿到响应了吗？"}
  B -- 没有 --> C["抛出 TypeError: Failed to fetch<br/>→ catch 里提示：网络连接失败"]
  B -- 拿到了 --> D{"response.ok？"}
  D -- false --> E["自己 throw<br/>→ 提示：请求失败，状态码 404 / 500"]
  D -- true --> F["await response.json()<br/>显示数据"]
```

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch25\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 25 章 两类错误</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>fetch 的错误</h1>
  <p>
    <button data-url="/api/products/2">正常：产品 2</button>
    <button data-url="/api/products/99">404：产品 99</button>
    <button data-url="/api/error">500：服务器出错</button>
    <button data-url="http://localhost:5999/api/products">网络失败：连不上</button>
  </p>
  <p id="message"></p>
</body>
</html>
```

最后一个按钮请求 5999 端口，那里没有网站，用来模拟「连不上」。

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch25\style.css */
.error { color: #d00; }
.ok { color: #137333; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch25\app.js
const message = document.querySelector('#message');

// 请求一个返回 JSON 的接口。两类错误都变成一个带中文说明的 Error 抛出去
async function getJson(url) {
  let response;
  try {
    // 第一类：网络错误。根本没拿到响应（网站没开、地址错、断网），fetch 的 Promise 失败
    response = await fetch(url);
  } catch (error) {
    console.error('网络错误原文：', error.name, error.message);
    throw new Error('网络连接失败，请检查网络或稍后再试');
  }

  // 第二类：HTTP 错误。拿到了响应，但状态码不是 2xx。fetch 不会自动报错，要自己判断
  if (!response.ok) {
    throw new Error('请求失败，状态码 ' + response.status);
  }

  return response.json();
}

document.querySelector('p').addEventListener('click', async (event) => {
  const btn = event.target.closest('button[data-url]');
  if (btn === null) {
    return;
  }
  message.className = '';
  message.textContent = '请求中……';
  try {
    const product = await getJson(btn.dataset.url);
    message.className = 'ok';
    message.textContent = '成功：' + product.name + '，' + product.price + ' 元';
  } catch (error) {
    message.className = 'error';
    message.textContent = error.message;
  }
});
```

`document.querySelector('p')` 是页面上第一个 p，也就是放按钮的那一段，四个按钮用第 16 章的事件委托处理。

### 🔍 拆解运行结果

依次点四个按钮，实测：

| 按钮 | 页面提示 | Console |
|---|---|---|
| 正常：产品 2 | `成功：主机 B，52000 元` | 无 |
| 404：产品 99 | `请求失败，状态码 404` | `Failed to load resource: the server responded with a status of 404 (Not Found)` |
| 500：服务器出错 | `请求失败，状态码 500` | `Failed to load resource: the server responded with a status of 500 (Internal Server Error)` |
| 网络失败：连不上 | `网络连接失败，请检查网络或稍后再试` | `Failed to load resource: net::ERR_CONNECTION_REFUSED`、`网络错误原文： TypeError Failed to fetch` |

![500 错误的提示](images/ch25-01-500错误.png)

Console 里的 `Failed to load resource` 是浏览器自动打印的，代码里 catch 住了也照样会显示，不用管它。

`getJson` 的结构就是图解里的两个判断。调用它的地方只需要一个 try / catch，所有错误都以 `error.message` 的形式拿到。

---

## 25.3 改坏一处试试：不判断 response.ok

把 `getJson` 里 `if (!response.ok) { ... }` 三行删掉，再点 404 和 500。实测页面提示：

| 按钮 | 提示 |
|---|---|
| 404 | `Failed to execute 'json' on 'Response': Unexpected end of JSON input` |
| 500 | `Unexpected token 'S', "System.Inv"... is not valid JSON` |

两条都不是真正的原因，而是「拿错误响应去解析 JSON」的副作用：

- 404 的响应体是空的，解析空字符串 → 「JSON 意外结束」。
- 500 的响应体是纯文字 `System.InvalidOperationException...`，第一个字符是 `S` → 「意外的字符 'S'」。

同理，请求到了一个 HTML 页面（地址写错、被重定向到登录页）时，实测报 `Unexpected token '<', "<!-- D:\we"... is not valid JSON`，因为 HTML 以 `<` 开头。

![错误响应拿去解析 JSON](images/ch25-02-错误响应拿去解析JSON.png)

**看到 `Unexpected token '<'` 或 `Unexpected end of JSON input`，先去 Network 面板看这个请求的状态码和响应内容**，十有八九不是 JSON 的问题，而是请求本身失败了。

---

## 25.4 什么时候不该把所有错误都说成一样

本章的 `getJson` 把所有 HTTP 错误都说成「请求失败，状态码 N」。实际页面里常要区分：

| 状态码 | 用户该看到什么 |
|---|---|
| 400 | 你填的内容有问题，具体哪一项（第 27 章读后端返回的校验错误） |
| 401 | 登录已过期，请重新登录 |
| 403 | 你没有权限做这个操作 |
| 404 | 找不到，可能已被别人删除 |
| 5xx | 服务器出错，请稍后重试 |

练习 1 就是按状态码给出不同提示。第 31 章会把这些整理进统一的 `api()` 函数。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 404 / 500 时 catch 没进来，页面显示 undefined 或停住 | fetch 遇到 HTTP 错误不会抛错 | 判断 `response.ok`，不是 2xx 就自己 throw |
| `Unexpected end of JSON input` | 响应体为空（404 等）还去解析（实测） | 先判断 `response.ok` |
| `Unexpected token '<' ... is not valid JSON` | 拿到的是 HTML 页面（实测） | 检查地址；先判断 `response.ok` |
| `Unexpected token 'S' ... is not valid JSON` | 500 返回的是纯文字异常信息（实测） | 先判断 `response.ok` |
| `TypeError: Failed to fetch` | 网络错误：网站没开、端口错（实测 `ERR_CONNECTION_REFUSED`） | 确认网站在运行；给用户提示「网络连接失败」 |

## 🎯 动手练习

新建 `answers\retry.html`，内容如下；再写 `answers\retry.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch25\answers\retry.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 25 章 练习：区分错误并重试</title>
  <script type="module" src="retry.js"></script>
</head>
<body>
  <h1>产品详情</h1>
  <p>
    产品 id：<input id="id" type="number" value="99">
    <button id="show">查看</button>
  </p>
  <p id="message"></p>
  <p><button id="retry" hidden>重试</button></p>
</body>
</html>
```

**练习 1：按状态码提示**

点「查看」请求 `/api/products/id`：404 显示「找不到这个产品，可能已被删除」；500 及以上显示「服务器出错了，请稍后重试」；成功显示「名称：价格 元」。

验收标准：id 99 显示 404 的提示；id 3 显示 `耗材 C：120 元`。

**练习 2：重试按钮**

网络错误和 5xx 错误时显示「重试」按钮，点它重新请求；成功或 404 时隐藏它。

验收标准：先停掉网站（关闭控制台窗口），点「查看」显示「网络连接失败」和「重试」按钮；重新启动网站后点「重试」，显示产品信息，「重试」按钮消失。

卡住了看文末参考答案。

## 📌 一句话总结

网络错误 fetch 会抛错，HTTP 错误不会；判断 response.ok，两类都给用户提示。

## 下一章

查询条件不只一个 id：名称、分类、价格范围都要拼进地址里，中文和 `&` 这样的字符怎么办？第 26 章用 `URLSearchParams` 拼查询条件，后端按条件筛选。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch25\answers\retry.js
const message = document.querySelector('#message');
const retryBtn = document.querySelector('#retry');

// 练习 1：按状态码给出不同的提示
function describe(status) {
  if (status === 404) {
    return '找不到这个产品，可能已被删除';
  }
  if (status >= 500) {
    return '服务器出错了，请稍后重试';
  }
  return '请求失败，状态码 ' + status;
}

async function show() {
  retryBtn.hidden = true;
  message.textContent = '请求中……';
  const id = document.querySelector('#id').value;
  let response;
  try {
    response = await fetch('/api/products/' + id);
  } catch {
    // 练习 2：网络错误时显示“重试”按钮
    message.textContent = '网络连接失败';
    retryBtn.hidden = false;
    return;
  }
  if (!response.ok) {
    message.textContent = describe(response.status);
    // 服务器出错也可能是暂时的，同样允许重试
    retryBtn.hidden = response.status < 500;
    return;
  }
  const product = await response.json();
  message.textContent = product.name + '：' + product.price + ' 元';
}

document.querySelector('#show').addEventListener('click', show);
retryBtn.addEventListener('click', show);
```

思路：网络错误在 fetch 的 catch 里处理，HTTP 错误在 `!response.ok` 里处理，两处都决定要不要显示「重试」。`catch { }` 不写 `(error)` 也可以，表示不需要错误对象。「重试」直接再调用一次 `show`。

实测：id 99 显示「找不到这个产品，可能已被删除」，重试按钮隐藏；id 3 显示 `耗材 C：120 元`。用测试工具拦截请求模拟断网：显示「网络连接失败」，重试按钮出现；恢复后点重试显示 `主机 B：52000 元`（当时 id 为 2），按钮隐藏；模拟返回 503 时显示「服务器出错了，请稍后重试」，重试按钮出现。（「停掉网站」这一步本身未实机操作，效果与拦截请求相同。）
