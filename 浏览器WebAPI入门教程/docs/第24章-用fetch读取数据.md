# 第 24 章 用 fetch 读取数据

## 这一章解决什么问题

上一章在浏览器地址栏里打开 `/api/products` 能看到 JSON，但用户要看的是一张表格。页面要在**不跳转**的情况下，自己向后端要数据、拿到后渲染成表格。浏览器为此提供的 Web API 就是 **`fetch`**。这一章用它读取产品列表，并讲清楚为什么 fetch 要 `await` 两次。

## 开始之前

- 第 21 章：`async` / `await`；第 23 章：`/api/products` 接口、状态码、JSON。
- 第 12 章：数据 → `createRow` → `replaceChildren`。
- `Program.cs` 沿用第 23 章，不用改。本章文件放在 `wwwroot\ch24\`，打开 `http://localhost:5080/ch24/`。

---

## 24.1 fetch：发出请求，拿到 Response

### 白话定义

**`fetch(地址)`** 向这个地址发一个 GET 请求，**返回一个 Promise**。请求的响应头回来后，这个 Promise 成功，值是一个 **Response**（响应）对象。

Response 上最常用的属性：

| 属性 | 含义 | 例子（实测） |
|---|---|---|
| `response.status` | 状态码 | `200` |
| `response.ok` | 状态码在 200～299 之间时为 `true` | `true` |
| `response.statusText` | 状态文字 | `'OK'` |
| `response.headers.get('名称')` | 读一个响应头 | `'application/json; charset=utf-8'` |
| `response.url` | 最终请求的完整地址 | `'http://localhost:5080/api/products'` |

### 🖼 图解

```mermaid
graph TB
  A["await fetch('/api/products')"] --> B["浏览器在后台发请求<br/>JS 不停下来"]
  B --> C["响应头到达<br/>得到 Response：status、ok、headers"]
  C --> D["await response.json()"]
  D --> E["响应体下载完<br/>按 JSON 解析成数组"]
  E --> F["渲染表格"]
```

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch24\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 24 章 用 fetch 读取数据</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品价格（来自后端）</h1>
  <p id="status"></p>
  <table>
    <thead>
      <tr><th>编码</th><th>名称</th><th>分类</th><th>价格</th></tr>
    </thead>
    <tbody id="rows"></tbody>
  </table>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch24\style.css */
table { border-collapse: collapse; }
th, td { border: 1px solid #ccc; padding: 4px 10px; }
td.num { text-align: right; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch24\app.js
const status = document.querySelector('#status');
const tbody = document.querySelector('#rows');

function createRow(product) {
  const tr = document.createElement('tr');
  for (const text of [product.code, product.name, product.category]) {
    const td = document.createElement('td');
    td.textContent = text;
    tr.append(td);
  }
  const priceCell = document.createElement('td');
  priceCell.className = 'num';
  priceCell.textContent = product.price.toLocaleString('zh-CN');
  tr.append(priceCell);
  return tr;
}

async function loadProducts() {
  status.textContent = '加载中……';

  // 第 1 次 await：等响应头回来，拿到 Response 对象（这时响应体可能还没下载完）
  const response = await fetch('/api/products');
  console.log('状态码：', response.status, response.ok);
  console.log('Content-Type：', response.headers.get('Content-Type'));

  // 第 2 次 await：等响应体下载完，并按 JSON 解析成 JS 的数组
  const products = await response.json();
  console.log('拿到的数据：', products);

  tbody.replaceChildren(...products.map((p) => createRow(p)));
  status.textContent = '共 ' + products.length + ' 种产品';
}

loadProducts();
```

### 🔍 拆解运行结果

打开页面，表格显示 4 种产品，上方 `共 4 种产品`：

![加载完成](images/ch24-01-加载完成.png)

实测 Console：

```text
状态码： 200 true
Content-Type： application/json; charset=utf-8
拿到的数据： (4) [{…}, {…}, {…}, {…}]
```

> 第三行在开发者工具里显示成可以展开的数组，具体样式未实机验证；测试环境输出为 `[Object, Object, Object, Object]`。

在 Network 面板里点 **Fetch/XHR** 筛选，能看到这次请求：`products`，状态 200，类型 `fetch`（⚠️ 界面未实机验证；实测浏览器依次请求了 `/ch24/`、`style.css`、`app.js`、`/api/products`）。

页面 HTML 里表格是空的，数据是页面加载后由 JS 请求、生成的。这和第 12 章的「数据 + render」是同一个思路，只是数据从写死的数组换成了后端接口。

---

## 24.2 为什么要 await 两次

### 白话定义

HTTP 响应分两段到达：先是**状态码和响应头**，再是**响应体**。数据量大时响应体可能要下载好一会儿。所以 fetch 也分两步：

| 步骤 | 返回 | 等的是什么 |
|---|---|---|
| `await fetch(地址)` | Response | 响应头 |
| `await response.json()` | 解析后的数据 | 响应体下载完并解析 |

![fetch 的两次 await](images/ch24-02-fetch两步.png)

`response.json()` 也返回 Promise（实测 `String(response.json())` 是 `'[object Promise]'`）。读响应体的其他方法：

| 方法 | 结果 |
|---|---|
| `response.json()` | 按 JSON 解析成对象 / 数组 |
| `response.text()` | 原样的文字（实测得到 `'{"id":2,"code":"H001",...}'`） |
| `response.blob()` | 二进制数据（下载文件时用） |

### 改坏一处试试：漏掉其中一个 await

| 改法 | 实测 Console | 页面 |
|---|---|---|
| `const response = fetch('/api/products');`（漏第 1 个） | `状态码： undefined undefined`，然后 `TypeError: Cannot read properties of undefined (reading 'get')` | 停在「加载中……」 |
| `const products = response.json();`（漏第 2 个） | `拿到的数据： Promise`，然后 `TypeError: products.map is not a function` | 停在「加载中……」 |

两种报错都指向「拿到的是 Promise，不是想要的东西」，回头检查 await。

### 改坏一处试试：响应体只能读一次

```js
// 在 ch24 页面的 Console 里粘贴运行
const res = await fetch('/api/products/2');
await res.json();
await res.json();
```

实测第二次报：`TypeError: Failed to execute 'json' on 'Response': body stream already read`。响应体是一段流，读完就没了。需要多次使用就存进变量。

---

## 24.3 地址要以 / 开头

### 白话定义

fetch 的地址和 `<a href>`、`<script src>` 一样，**不以 `/` 开头时是相对于当前页面所在的文件夹**。在 `/ch24/` 页面里：

| 写法 | 实际请求 |
|---|---|
| `fetch('/api/products')` | `http://localhost:5080/api/products` ✔ |
| `fetch('api/products')` | `http://localhost:5080/ch24/api/products` ✘ |

### 改坏一处试试

把 `app.js` 里的地址改成 `'api/products'`（去掉开头的 `/`）。实测 Console：

```text
Failed to load resource: the server responded with a status of 404 (Not Found)
状态码： 404 false
Content-Type： null
Uncaught SyntaxError: Failed to execute 'json' on 'Response': Unexpected end of JSON input
```

（最后一行实测为 `SyntaxError: Failed to execute 'json' on 'Response': Unexpected end of JSON input`，`Uncaught` 是开发者工具加的前缀。）

请求的是 `/ch24/api/products`，404；404 的响应体是空的，`json()` 去解析空字符串就报了「JSON 意外结束」。**fetch 拿到 404 并不会报错**，报错的是后面的 `json()`。第 25 章专门处理这类问题。

### 业务场景

页面打开时加载下拉框选项、加载列表；点「刷新」重新加载；点某一行时加载详情。

### 什么时候不该用 fetch 读数据

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 数据是固定的、页面里写死就行（例如性别选项） | 多一次请求没有意义 | 直接写在 HTML 或 JS 里 |
| 要跳转到另一个页面 | fetch 只拿数据，不会跳转 | 用链接或 `location.href`（第 35 章） |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `Cannot read properties of undefined (reading 'get')` / `.ok` 是 undefined | `fetch` 前漏了 await（实测） | `await fetch(...)` |
| `products.map is not a function` | `response.json()` 前漏了 await（实测） | `await response.json()` |
| 请求了 `/ch24/api/products`，404 | 地址没有以 `/` 开头（实测） | 写 `'/api/products'` |
| `Unexpected end of JSON input` | 响应体是空的（404 等）还去 `json()`（实测） | 先判断 `response.ok`（第 25 章） |
| `body stream already read` | 同一个 Response 读了两次（实测） | 读一次，存进变量 |

## 🎯 动手练习

新建 `answers\detail.html`，内容如下；再写 `answers\detail.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch24\answers\detail.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 24 章 练习：产品详情和刷新</title>
  <script type="module" src="detail.js"></script>
</head>
<body>
  <h1>产品详情</h1>
  <p>
    产品 id：<input id="id" type="number" value="2">
    <button id="show">查看</button>
  </p>
  <p id="detail"></p>

  <h2>全部产品</h2>
  <p><button id="refresh">刷新</button> <span id="time"></span></p>
  <ul id="list"></ul>
</body>
</html>
```

**练习 1：查看详情**

点「查看」，请求 `/api/products/输入的id`，显示「编码 名称（分类）：价格 元」。

验收标准：id 为 2 时显示 `H001 主机 B（主机）：52000 元`。（id 不存在的情况第 25 章处理，这里不用管。）

**练习 2：刷新列表**

页面打开时加载全部产品到列表；点「刷新」重新加载，请求期间按钮禁用，完成后显示「刷新于 时间」。

验收标准：打开页面就有 4 条；点「刷新」后时间更新。

卡住了看文末参考答案。

## 📌 一句话总结

await fetch 拿到 Response，再 await response.json() 拿到数据；地址以 / 开头。

## 下一章

本章的代码假设一切顺利。网站没开、地址写错、服务器出错时会怎样？第 25 章讲 fetch 的两类错误，以及怎样都给用户一个清楚的提示。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch24\answers\detail.js
// 练习 1：按 id 请求一个产品。地址里的 id 用字符串拼接
document.querySelector('#show').addEventListener('click', async () => {
  const id = document.querySelector('#id').value;
  const response = await fetch('/api/products/' + id);
  const product = await response.json();
  document.querySelector('#detail').textContent =
    product.code + ' ' + product.name + '（' + product.category + '）：' + product.price + ' 元';
});

// 练习 2：刷新列表。请求期间禁用按钮，完成后显示刷新时间
const refreshBtn = document.querySelector('#refresh');
async function refresh() {
  refreshBtn.disabled = true;
  const response = await fetch('/api/products');
  const products = await response.json();
  document.querySelector('#list').replaceChildren(...products.map((p) => {
    const li = document.createElement('li');
    li.textContent = p.name + '：' + p.price + ' 元';
    return li;
  }));
  document.querySelector('#time').textContent = '刷新于 ' + new Date().toLocaleTimeString('zh-CN');
  refreshBtn.disabled = false;
}
refreshBtn.addEventListener('click', refresh);
refresh();
```

思路：两个练习都是「await fetch → await json → 渲染」三步。练习 2 把加载写成函数，页面打开时调用一次，点按钮时再调用。注意 `addEventListener('click', refresh)` 不加括号（第 13 章）。

实测：练习 1 显示 `H001 主机 B（主机）：52000 元`；练习 2 打开后列表 4 条，显示「刷新于 时间」。
