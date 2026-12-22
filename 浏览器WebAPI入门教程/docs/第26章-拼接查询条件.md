# 第 26 章 拼接查询条件

## 这一章解决什么问题

查询产品要带上名称、分类、最低价三个条件，最直接的写法是拼字符串：`'/api/products?keyword=' + keyword + '&category=' + category`。可是用户在名称里输入 `#2`，后端收到的名称却是空的；输入 `探头&category=主机`，条件被篡改成了另一个分类。网址里 `#`、`&`、`=`、空格、中文都有特殊含义或需要编码。这一章用浏览器提供的 `URLSearchParams` 和 `URL` 拼地址，所有字符都自动编码正确；后端按这些条件筛选。

## 开始之前

- 第 18 章：FormData 读表单；第 24、25 章：fetch 和错误处理。
- 本章要**改 `Program.cs`**：列表接口支持查询条件，并多加一条名字里带 `#` 的产品。改完重启网站。
- 本章文件放在 `wwwroot\ch26\`，打开 `http://localhost:5080/ch26/`。

---

## 26.1 后端：按查询字符串筛选

### 白话定义

**查询字符串**（query string）是网址里 `?` 后面的部分，由若干个 `名称=值` 组成，用 `&` 隔开，例如 `?category=探头&minPrice=5000`。

Minimal API 里，处理函数的参数如果和查询字符串里的名称相同，框架会**自动把值传进来**；地址里没有这一项时参数是 `null`。

### 💻 最小可运行代码

`Program.cs` 完整内容（和第 25 章相比：多了第 5 条产品；列表接口改成按条件筛选）：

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

app.Run();

// 产品：record 是只读的数据类型，属性名在 JSON 里会变成小写开头（id、code、name……）
record Product(int Id, string Code, string Name, string Category, decimal Price);
```

`string?`、`decimal?` 后面的问号表示「可以为 null」，也就是这个条件可以不传。

### 🔍 拆解运行结果

重启后实测（PowerShell 里中文要编码，所以用编码后的地址）：

| 请求 | 结果 |
|---|---|
| `curl.exe "http://localhost:5080/api/products?category=%E6%8E%A2%E5%A4%B4&minPrice=5000"` | `[{"id":4,"code":"P002","name":"探头 D","category":"探头","price":6500}]` |
| `curl.exe -i "http://localhost:5080/api/products?minPrice=abc"` | `400`：`abc` 转不成 decimal，框架直接返回「请求不对」 |

`%E6%8E%A2%E5%A4%B4` 就是「探头」编码后的样子，下一节讲。

---

## 26.2 为什么不能直接拼字符串

### 白话定义

网址里有些字符有特殊含义：

| 字符 | 在网址里的含义 |
|---|---|
| `?` | 查询字符串开始 |
| `&` | 分隔两个参数 |
| `=` | 分隔名称和值 |
| `#` | 后面是页内锚点，**不发给服务器** |
| 空格、中文 | 不能直接出现，要编码 |

**编码**（URL 编码，也叫百分号编码）就是把这些字符换成 `%` 加两位十六进制数，例如 `#` → `%23`，「探」→ `%E6%8E%A2`。服务器收到后会自动解码回来。

为什么「探」一个字变成了三组？过程分两步：

1. 先把字符转成 **UTF-8 字节**。英文字母、数字、`#` 这类字符是 1 个字节，常用汉字是 3 个字节。
2. 每个字节写成 `%` 加两位十六进制数。

在 Console 里用 `new TextEncoder().encode('探')` 可以看到字节，实测：

| 字符 | UTF-8 字节（十六进制） | 编码后 |
|---|---|---|
| `探` | `E6 8E A2` | `%E6%8E%A2` |
| `#` | `23` | `%23` |
| 空格 | `20` | `%20`（查询字符串里也可以写成 `+`） |
| `A` | `41` | `A`（字母数字本来就安全，不编码） |

![探头 A 编码成网址的过程](images/ch26-02-网址编码.png)


### 💻 改坏一处试试

在 `http://localhost:5080/ch26/` 的 Console 里：

```js
// 在 ch26 页面的 Console 里粘贴运行
const k1 = '#2';
const r1 = await fetch('/api/products?keyword=' + k1);
console.log(r1.url, (await r1.json()).length);

const k2 = '探头&category=主机';
const r2 = await fetch('/api/products?keyword=' + k2);
console.log(r2.url, (await r2.json()).length);
```

### 🔍 拆解运行结果

实测：

| 关键字 | 实际请求的地址 | 返回 |
|---|---|---|
| `#2` | `http://localhost:5080/api/products?keyword=` | 5 条（全部）：`#2` 被当成了锚点，没有发出去 |
| `探头&category=主机` | `...?keyword=探头&category=主机`（编码后） | 0 条：变成了两个条件「名称含探头」**且**「分类是主机」 |

第二种情况在真实系统里就是安全问题：用户通过输入框改写了你的查询条件。

---

## 26.3 URLSearchParams：自动编码的查询字符串

### 白话定义

**`URLSearchParams`** 是浏览器提供的「查询字符串」对象。往里面放名称和值，`toString()` 时自动编码；也能反过来解析一个查询字符串。

| 写法 | 作用 |
|---|---|
| `new URLSearchParams()` | 空的 |
| `new URLSearchParams({ keyword: 'a', category: 'b' })` | 用对象创建 |
| `params.set('名称', '值')` | 设置（同名的覆盖） |
| `params.append('名称', '值')` | 追加（同名的可以有多个） |
| `params.get('名称')` / `getAll` / `has` | 读取 |
| `params.toString()` | 得到编码好的 `名称=值&名称=值` |

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch26\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 26 章 拼接查询条件</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品查询</h1>
  <form id="search">
    名称：<input name="keyword">
    分类：
    <select name="category">
      <option value="">全部</option>
      <option value="探头">探头</option>
      <option value="主机">主机</option>
      <option value="附件">附件</option>
    </select>
    最低价：<input name="minPrice" type="number" size="8">
    <button>查询</button>
  </form>
  <p>请求地址：<code id="url"></code></p>
  <table>
    <tbody id="rows"></tbody>
  </table>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch26\style.css */
table { border-collapse: collapse; margin-top: 8px; }
td { border: 1px solid #ccc; padding: 4px 10px; }
code { background: #f3f3f3; padding: 2px 4px; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch26\app.js
const form = document.querySelector('#search');
const tbody = document.querySelector('#rows');

form.addEventListener('submit', async (event) => {
  event.preventDefault();
  const data = new FormData(form);

  // 1. URLSearchParams：键值对 → 查询字符串，特殊字符自动编码
  const params = new URLSearchParams();
  for (const [name, value] of data) {
    // 空的条件不放进地址，后端拿到的就是 null，表示不筛选
    if (value.trim() !== '') {
      params.set(name, value.trim());
    }
  }

  // 2. URL：把地址和查询字符串组合起来
  const url = new URL('/api/products', location.origin);
  url.search = params.toString();
  document.querySelector('#url').textContent = url.pathname + url.search;

  const response = await fetch(url);
  const products = await response.json();
  tbody.replaceChildren(...products.map((p) => {
    const tr = document.createElement('tr');
    for (const text of [p.code, p.name, p.category, p.price]) {
      const td = document.createElement('td');
      td.textContent = text;
      tr.append(td);
    }
    return tr;
  }));
});

// 打开页面时先查一次全部
form.requestSubmit();
```

| 新写法 | 说明 |
|---|---|
| `for (const [name, value] of data)` | 遍历 FormData，每一项是 `[名称, 值]` 两个元素的数组，`[name, value]` 把它们分别放进两个变量（这种写法叫解构） |
| `form.requestSubmit()` | 用代码提交表单，和用户点「查询」一样会触发 submit 事件和浏览器校验 |
| `fetch(url)` | fetch 的参数可以直接是 URL 对象 |

本例为了简单，省略了第 25 章的错误处理。

### 🔍 拆解运行结果

打开页面，实测请求地址显示 `/api/products`，列出 5 条产品。

名称「探头」、分类「探头」、最低价 5000，点「查询」。实测：

```text
请求地址：/api/products?keyword=%E6%8E%A2%E5%A4%B4&category=%E6%8E%A2%E5%A4%B4&minPrice=5000
```

只剩「探头 D」一行。

![按条件查询](images/ch26-01-按条件查询.png)

只填名称 `#2`、其他清空，实测请求地址是 `/api/products?keyword=%232`，查到「穿刺架 #2」：`#` 被编码成了 `%23`。

在 Console 里看 URLSearchParams 怎么编码（实测）：

| 输入 | 结果 |
|---|---|
| `new URLSearchParams({ keyword: '#2 探头&主机', category: '' }).toString()` | `keyword=%232+%E6%8E%A2%E5%A4%B4%26%E4%B8%BB%E6%9C%BA&category=` |
| 接着 `append('tag', 'a')`、`append('tag', 'b')` 后 `getAll('tag')` | `['a', 'b']` |
| `get('keyword')` | `'#2 探头&主机'`（读出来时自动解码） |
| `new URLSearchParams('keyword=a+b').get('keyword')` | `'a b'`：查询字符串里 `+` 表示空格 |
| `encodeURIComponent('#2 探头&主机')` | `%232%20%E6%8E%A2%E5%A4%B4%26%E4%B8%BB%E6%9C%BA`：老写法，只编码一个值，空格编码成 `%20` |

注意第一行 `category=`：值为空字符串也会出现在地址里，后端收到的是空字符串而不是 null。所以 `app.js` 里先判断，空的条件不放进去。

### 什么时候不该用查询字符串

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 密码、身份证号等敏感数据 | 网址会出现在浏览器历史、服务器日志里 | 放在 POST 的请求体里（第 27 章） |
| 新增、修改的数据 | GET 是「读取」，不应该改数据；而且网址长度有限制 | 用 POST / PUT 的请求体 |

---

## 26.4 URL：拆开和组合网址

### 白话定义

**`new URL(地址, 基准地址)`** 把网址解析成一个对象，可以单独读写各个部分。地址是相对地址（`/api/products`）时，必须给第二个参数作为基准，通常用 `location.origin`（当前网站的 `http://localhost:5080`）。

| 属性 | 例子（实测 `new URL('/api/products?keyword=探头', location.origin)`） |
|---|---|
| `href` | `'http://localhost:5080/api/products?keyword=%E6%8E%A2%E5%A4%B4'` |
| `origin` | `'http://localhost:5080'` |
| `pathname` | `'/api/products'` |
| `search` | `'?keyword=%E6%8E%A2%E5%A4%B4'` |
| `searchParams` | 一个 URLSearchParams，`url.searchParams.get('keyword')` 得到 `'探头'` |

### 改坏一处试试

```js
// 在 Console 里输入
new URL('/api/products')
```

实测报 `TypeError: Failed to construct 'URL': Invalid URL`：相对地址没有基准，不知道是哪个网站。`new URL('detail.html', 'http://localhost:5080/ch26/')` 实测得到 `http://localhost:5080/ch26/detail.html`。

### 业务场景

查询页的条件、分页的页码、排序字段都拼进查询字符串；导出 Excel 的链接带上同样的条件（练习 2）；第 37 章把查询条件放进页面自己的地址里。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 名称里有 `#` 时，后端收到的关键字是空的 | `#` 后面是锚点，不会发给服务器（实测） | 用 URLSearchParams 拼 |
| 用户输入改写了其他查询条件 | 输入里的 `&`、`=` 被当成分隔符（实测） | 用 URLSearchParams 拼 |
| 后端收到 `category=` 空字符串，筛选结果为 0 条 | URLSearchParams 会保留空值（实测） | 空的条件不 set；或后端用 `IsNullOrEmpty` 判断 |
| `minPrice=abc` 时接口返回 400 | 转不成 decimal，框架拒绝（实测） | 前端用 `type="number"`；提交前检查 |
| `new URL('/api/...')` 报 `Invalid URL` | 相对地址缺基准（实测） | `new URL('/api/...', location.origin)` |

## 🎯 动手练习

新建 `answers\link.html`，内容如下；再写 `answers\link.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch26\answers\link.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 26 章 练习：分类链接和导出地址</title>
  <script type="module" src="link.js"></script>
</head>
<body>
  <h1>按分类查看</h1>
  <p id="categories"></p>
  <ul id="list"></ul>
  <p>导出地址：<code id="export"></code></p>
</body>
</html>
```

**练习 1：分类按钮**

用 JS 生成「探头」「主机」「附件」三个按钮，点哪个就用 URLSearchParams 拼出 `category` 条件查询，结果显示在列表里。

验收标准：点「附件」，列表只有 `穿刺架 #2：260 元`。

**练习 2：导出地址**

点分类按钮时，同时显示一个导出地址：`/api/export`，带上 `category` 和 `format=xlsx` 两个参数，显示完整地址（导出接口不用真的写）。

验收标准：点「附件」后显示 `http://localhost:5080/api/export?category=%E9%99%84%E4%BB%B6&format=xlsx`。

卡住了看文末参考答案。

## 📌 一句话总结

查询条件用 URLSearchParams 拼，地址用 URL 组合，特殊字符和中文自动编码。

## 下一章

读数据会了，接下来写数据。第 27 章用 POST 新增、PUT 修改、DELETE 删除产品，把数据以 JSON 放在请求体里发给后端，并显示后端返回的校验错误。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch26\answers\link.js
// 练习 1：每个分类一个按钮，点击时用 URLSearchParams 拼出 category 条件查询
const categories = ['探头', '主机', '附件'];
const list = document.querySelector('#list');

async function load(category) {
  const params = new URLSearchParams({ category: category });
  const response = await fetch('/api/products?' + params);
  const products = await response.json();
  list.replaceChildren(...products.map((p) => {
    const li = document.createElement('li');
    li.textContent = p.name + '：' + p.price + ' 元';
    return li;
  }));

  // 练习 2：同样的条件再加上 format=xlsx，显示成一个完整地址
  const url = new URL('/api/export', location.origin);
  url.searchParams.set('category', category);
  url.searchParams.set('format', 'xlsx');
  document.querySelector('#export').textContent = url.href;
}

const box = document.querySelector('#categories');
for (const name of categories) {
  const btn = document.createElement('button');
  btn.textContent = name;
  btn.addEventListener('click', () => load(name));
  box.append(btn, ' ');
}
```

思路：

- 练习 1：`'/api/products?' + params` 里，`params` 和字符串相加时会自动调用 `toString()`，得到编码好的查询字符串。按钮的监听用 `() => load(name)` 包一层，才能把分类名传进去（第 13 章）。
- 练习 2：`url.searchParams.set(...)` 直接修改 URL 对象里的查询字符串，`url.href` 是完整地址。

实测：点「附件」后列表为 `穿刺架 #2：260 元`，导出地址为 `http://localhost:5080/api/export?category=%E9%99%84%E4%BB%B6&format=xlsx`。
