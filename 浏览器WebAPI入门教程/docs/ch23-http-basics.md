# 第 23 章 HTTP 请求和响应

## 这一章解决什么问题

前面的产品数据都写死在 JS 数组里，真实系统的数据在后端数据库，页面要向后端「要」。页面和后端之间说的是 **HTTP** 这门「语言」：页面发一个**请求**，后端回一个**响应**。下一章用 `fetch` 发请求之前，先把这门语言看清楚：请求里有什么、响应里有什么、状态码 200 和 404 分别是什么意思、JSON 长什么样。本章还会在 `Program.cs` 里写出全书第一个后端接口。

## 开始之前

- 第 2 章：`WebApiStudy` 网站，`Program.cs` 里只有 `UseDefaultFiles` 和 `UseStaticFiles`。
- 第 21 章：Promise 和 await（下一章用）。
- 本章要**改 `Program.cs`**，改完要停掉网站再 `Ctrl+F5` 重新运行（第 2 章讲过：C# 代码改了要重新编译）。
- 本章页面放在 `wwwroot\ch23\`，打开 `http://localhost:5080/ch23/`。

---

## 23.1 写第一个接口

### 白话定义

**接口**（API，这里指 Web API 接口）是后端提供的一个网址，访问它得到的不是网页，而是**数据**。本教程的接口都以 `/api/` 开头，和 `wwwroot` 里的页面区分开。

ASP.NET Core 的 **Minimal API** 写法：`app.MapGet("地址", 处理函数)` 表示「收到这个地址的 GET 请求时，调用这个函数，把返回值发回去」。

### 💻 最小可运行代码

把 `Program.cs` **整个替换**成：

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

app.Run();

// 产品：record 是只读的数据类型，属性名在 JSON 里会变成小写开头（id、code、name……）
record Product(int Id, string Code, string Name, string Category, decimal Price);
```

| 代码 | 作用 |
|---|---|
| `new List<Product> { ... }` | 内存里的 4 条产品数据，代替数据库。网站重启就恢复原样，正好方便反复练习 |
| `app.MapGet("/api/products", () => products)` | 返回整个列表，框架自动转成 JSON |
| `"/api/products/{id:int}"` | 地址里的 `{id}` 是参数，`:int` 表示必须是整数；处理函数的参数 `int id` 自动拿到它 |
| `Results.Ok(product)` / `Results.NotFound()` | 返回 200 和数据 / 返回 404 |
| `record Product(...)` | 定义产品类型。必须写在文件最后（所有顶层语句之后） |

再建一个页面，放三个链接：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch23\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 23 章 HTTP 请求和响应</title>
</head>
<body>
  <h1>产品接口</h1>
  <p>按 F12 打开 Network 面板，再点下面的链接：</p>
  <ul>
    <li><a href="/api/products">/api/products（全部产品）</a></li>
    <li><a href="/api/products/2">/api/products/2（id 为 2 的产品）</a></li>
    <li><a href="/api/products/99">/api/products/99（不存在的产品）</a></li>
  </ul>
</body>
</html>
```

停掉网站，`Ctrl+F5` 重新运行，打开 `http://localhost:5080/ch23/`，点第一个链接。

### 🔍 拆解运行结果

浏览器显示一大串文字（实测）：

```json
[{"id":1,"code":"P001","name":"探头 A","category":"探头","price":3800},{"id":2,"code":"H001","name":"主机 B","category":"主机","price":52000},{"id":3,"code":"C001","name":"耗材 C","category":"耗材","price":120},{"id":4,"code":"P002","name":"探头 D","category":"探头","price":6500}]
```

![在浏览器里直接打开接口](images/ch23-01-浏览器打开接口.png)

> Chrome / Edge 打开 JSON 时，页面顶部可能有一个「美观输出」（Pretty-print）的勾选框，勾上后会分行缩进显示（⚠️ 未实机验证）。

这就是接口返回的数据。C# 里的 `Id`、`Code` 变成了小写开头的 `id`、`code`，这是 ASP.NET Core 的默认做法，因为 JS 习惯用小写开头的属性名。

---

## 23.2 一次 HTTP 请求由什么组成

### 白话定义

浏览器（或任何程序）访问一个网址时，发出的**请求**（request）是一段文字，包含：

| 部分 | 含义 | 例子 |
|---|---|---|
| **方法**（method） | 要做什么 | `GET` 读取、`POST` 新增、`PUT` 修改、`DELETE` 删除（第 27 章） |
| **地址**（URL） | 对谁做 | `/api/products/2` |
| **请求头**（headers） | 附加信息，每行一个「名称: 值」 | `Accept: */*`（我能接受什么格式） |
| **请求体**（body） | 要发给后端的数据，GET 没有 | 新增产品时的 JSON（第 27 章） |

![HTTP 请求和响应的原文](images/ch23-02-请求和响应.png)

### 💻 用命令行看原始请求

Windows 自带 `curl.exe` 命令。在 PowerShell 里（任意目录）运行：

```powershell
curl.exe -v http://localhost:5080/api/products/2
```

> 在 Windows PowerShell 里要写 `curl.exe`：只写 `curl` 时，PowerShell 5.1 会把它当成自带的 `Invoke-WebRequest` 命令，参数完全不同。

### 🔍 拆解运行结果

实测输出中，以 `>` 开头的是**发出去的请求**，以 `<` 开头的是**收到的响应头**（省略了连接信息）：

```text
> GET /api/products/2 HTTP/1.1
> Host: localhost:5080
> User-Agent: curl/8.21.0
> Accept: */*
>
< HTTP/1.1 200 OK
< Content-Type: application/json; charset=utf-8
< Date: Tue, 15 Dec 2026 15:37:19 GMT
< Server: Kestrel
< Transfer-Encoding: chunked
<
{"id":2,"code":"H001","name":"主机 B","category":"主机","price":52000}
```

> 实测环境是 Linux 上的 curl 8.21.0；Windows 自带的 curl.exe 版本号不同，内容格式相同。PowerShell 窗口里中文是否正常显示取决于控制台编码（⚠️ 未实机验证）。

请求就是前 4 行：第一行是「方法 地址 协议版本」，后面是请求头，然后一个空行表示结束（GET 没有请求体）。

浏览器发的请求头更多。实测点链接时浏览器发出的部分请求头：

| 请求头 | 值（实测，节选） | 含义 |
|---|---|---|
| `host` | `localhost:5080` | 要访问的网站 |
| `accept` | `text/html,application/xhtml+xml,...` | 浏览器希望拿到网页 |
| `referer` | `http://localhost:5080/ch23/` | 从哪个页面点过来的 |
| `user-agent` | `Mozilla/5.0 ... HeadlessChrome/151...` | 浏览器类型和版本 |

---

## 23.3 HTTP 响应由什么组成

### 白话定义

后端回复的**响应**（response）包含：

| 部分 | 含义 | 例子 |
|---|---|---|
| **状态码**（status code） | 处理结果，三位数字 | `200 OK` |
| **响应头** | 附加信息 | `Content-Type: application/json; charset=utf-8`（内容是 JSON，UTF-8 编码） |
| **响应体** | 返回的数据 | JSON 文字 |

状态码按第一位数字分类：

| 类别 | 含义 | 常见的 |
|---|---|---|
| 2xx | 成功 | 200 OK、201 Created（新增成功）、204 No Content（成功，没有内容） |
| 3xx | 换个地址 | 301（第 2 章 `/ch02` 跳到 `/ch02/`）、304（内容没变，用缓存） |
| 4xx | **请求方的问题** | 400 请求数据不对、401 没登录、403 没权限、404 找不到、405 方法不允许 |
| 5xx | **服务器的问题** | 500 服务器内部出错 |

### 💻 用 curl.exe -i 看各种状态码

`-i` 表示把响应头也显示出来：

```powershell
curl.exe -i http://localhost:5080/api/products/99
curl.exe -i -X POST http://localhost:5080/api/products
```

### 🔍 拆解运行结果

实测四个地址的响应：

| 请求 | 状态 | 响应头（节选） | 响应体 |
|---|---|---|---|
| `GET /api/products` | `200 OK` | `Content-Type: application/json; charset=utf-8` | 4 个产品的数组 |
| `GET /api/products/2` | `200 OK` | 同上 | 一个产品对象 |
| `GET /api/products/99` | `404 Not Found` | `Content-Length: 0` | 空的 |
| `GET /api/products/abc` | `404 Not Found` | `Content-Length: 0` | 空的，`abc` 不是整数，`{id:int}` 不匹配 |
| `POST /api/products` | `405 Method Not Allowed` | `Allow: GET` | 空的，这个地址目前只允许 GET |

`Content-Length: 0` 表示响应体长度为 0。第 25 章会讲：用 fetch 拿到 404 时，不会自动报错，要自己判断状态码。

### 在 Network 面板里看

> ⚠️ 下面是开发者工具界面操作，未实机验证；请求头、响应头、状态码的内容已实测。

1. 打开 `http://localhost:5080/ch23/`，按 F12，切到 **Network**（中文界面叫「网络」）面板。
2. 点页面上的第三个链接（`/api/products/99`）。
3. 列表里出现一行 `99`，状态列显示 `404`。点这一行，右边出现详情：
   - **Headers**（标头）：上半部分是 General（请求地址、方法、状态码），下面是 Response Headers 和 Request Headers。
   - **Response**（响应）：响应体原文。
   - **Preview**（预览）：如果是 JSON，按树形结构显示。
4. 面板顶部有一排筛选按钮，点 **Fetch/XHR** 只看 JS 发出的请求（第 24 章起用得最多）。

---

## 23.4 JSON：前后端交换数据的格式

### 白话定义

**JSON**（JavaScript Object Notation）是一种用文字表示数据的格式，写法和 JS 的对象、数组几乎一样：

| JSON | 说明 |
|---|---|
| `{"id":2,"name":"主机 B"}` | 对象：键必须用**双引号**括起来 |
| `[{...},{...}]` | 数组 |
| `"主机 B"` | 字符串只能用双引号 |
| `52000`、`true`、`null` | 数字、布尔值、空值 |

JSON 本身**只是一段文字**。JS 里用 `JSON.parse(文字)` 把它变成对象，用 `JSON.stringify(对象)` 把对象变成 JSON 文字（第 18 章已经用过 stringify，第 33 章细讲）。下一章 fetch 返回的 `response.json()` 就是读出响应体再 parse。

### 改坏一处试试

在 Console 里：

```js
// 在任意页面的 Console 里输入
JSON.parse("{'id': 2}")
```

实测报错：

```text
SyntaxError: Expected property name or '}' in JSON at position 1 (line 1 column 2)
```

JSON 里不能用单引号。最后多一个逗号也不行：实测 `JSON.parse('{"id": 2,}')` 报 `Expected double-quoted property name in JSON at position 9 (line 1 column 10)`。手写 JSON 时最常见的错误就是这两个。

### 什么时候不该用 JSON

上传文件（第 28 章用 FormData）；下载 Excel、图片这类二进制文件。JSON 只适合结构化的文字和数字数据。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 改了 Program.cs，访问 `/api/products` 还是 404 | C# 代码没有重新编译运行 | 关掉网站控制台窗口，`Ctrl+F5` |
| 编译报错 `CS8803: Top-level statements must precede namespace and type declarations.` | `record Product(...)` 写在了其他语句前面（实测） | 把 record 放到文件最后 |
| PowerShell 里 `curl -i` 报参数错误 | Windows PowerShell 5.1 的 `curl` 是 Invoke-WebRequest 的别名 | 写 `curl.exe` |
| `/api/products/abc` 返回 404 而不是 400 | `{id:int}` 约束不匹配，相当于这个地址不存在（实测） | 这是预期行为 |
| JSON 里的属性名是小写开头，和 C# 的大写不一样 | ASP.NET Core 默认用 camelCase（实测 `id`、`code`） | JS 里按小写开头的名字读 |

## 🎯 动手练习

**练习 1：读懂响应**

在 PowerShell 里运行 `curl.exe -i http://localhost:5080/api/products/3`。

验收标准：能说出状态码、`Content-Type` 的值，以及响应体里产品的名称和价格。

**练习 2：加一个接口**

在 `Program.cs` 里加一个接口 `GET /api/categories`，返回所有产品的分类，去掉重复（结果应为 `["探头","主机","耗材"]`）。

验收标准：浏览器打开 `http://localhost:5080/api/categories` 显示 `["探头","主机","耗材"]`；`curl.exe -i` 显示 200 和 `application/json`。

提示：C# 的 LINQ 写法 `products.Select(p => p.Category).Distinct()`。

卡住了看文末参考答案。

## 📌 一句话总结

请求是方法+地址+头+体，响应是状态码+头+体；前后端用 JSON 交换数据。

## 下一章

浏览器地址栏能看到 JSON，但页面要把它变成表格。第 24 章在页面里用 `fetch` 请求 `/api/products`，把结果渲染出来。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

实测（时间那一行每次不同）：

```text
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8
Date: Tue, 15 Dec 2026 15:37:08 GMT
Server: Kestrel
Transfer-Encoding: chunked

{"id":3,"code":"C001","name":"耗材 C","category":"耗材","price":120}
```

状态码 200，`Content-Type` 是 `application/json; charset=utf-8`，产品是耗材 C，价格 120。

### 练习 2

在 `Program.cs` 的 `app.Run();` 之前加：

```csharp
// 加在 Program.cs 的 app.Run(); 之前
app.MapGet("/api/categories", () => products.Select(p => p.Category).Distinct());
```

思路：`Select` 取出每个产品的分类，`Distinct` 去重，返回值由框架转成 JSON 数组。改完要重启网站。

实测（在本章 Program.cs 中加入此行后）：浏览器显示 `["探头","主机","耗材"]`，状态 200，`Content-Type: application/json; charset=utf-8`。
