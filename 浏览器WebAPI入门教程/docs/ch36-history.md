# 第 36 章 history

## 这一章解决什么问题

上一章用 `location` 改地址，页面每次都会重新加载：重新下载 HTML、JS，重新请求数据，输入框里填的东西也没了。很多系统做成「单页应用」：只有一个 HTML 页面，点菜单时地址栏从 `/products` 变成 `/products/2`，内容跟着变，页面却不重新加载；按后退也能回到上一个「页面」。这一章讲实现它的 `history.pushState` 和 `popstate` 事件，以及单页应用最常见的坑：在 `/products/2` 按 F5 刷新，得到一个 404。

## 开始之前

- 第 35 章：location 的各个部分、历史记录、assign / replace。
- 第 17 章：`preventDefault` 阻止链接跳转；第 31 章：`api()`。
- 本章要**改 `Program.cs`**（加一行），改完重启网站。本章文件放在 `wwwroot\ch36\`，打开 `http://localhost:5080/ch36/`。

---

## 36.1 pushState：只改地址栏，不加载页面

### 白话定义

| 方法 | 作用 |
|---|---|
| `history.pushState(状态, '', 新地址)` | 地址栏变成新地址，**新增**一条历史记录，**页面不重新加载**，也不发任何请求 |
| `history.replaceState(状态, '', 新地址)` | 同上，但是**替换**当前这一条历史记录 |
| `history.back()` / `history.forward()` | 和点浏览器的后退 / 前进按钮一样 |

第 1 个参数「状态」可以是一个对象，跟着这条历史记录保存，回到这一条时能取回来；不需要时传 `null`。第 2 个参数历史上是标题，现在浏览器都忽略，传空字符串。

新地址必须和当前页面**同源**。

### 💻 最小可运行代码

在 `http://localhost:5080/ch36/` 的 Console 里：

```js
history.length
history.pushState(null, '', '/ch36/test')
history.length
location.pathname
```

### 🔍 拆解运行结果

实测：`history.length` 从 6 变成 7（数字取决于这个标签页之前访问过多少页面），地址栏变成 `http://localhost:5080/ch36/test`，`location.pathname` 是 `/ch36/test`，页面内容没有任何变化，Network 面板里也没有新请求。接着 `history.replaceState(null, '', '/ch36/test2')`：地址变成 `/ch36/test2`，`history.length` 仍是 7。

改到别的来源会报错（实测）：

```text
SecurityError: Failed to execute 'pushState' on 'History': A history state object with URL 'http://localhost:5081/x' cannot be created in a document with origin 'http://localhost:5080' ...
```

地址栏变了但页面没变，这就需要我们自己根据地址**渲染**内容。

---

## 36.2 一个最小的单页应用

### 白话定义

**路由**（routing）：根据地址决定显示什么内容。单页应用的做法：

1. 所有「页面」都由同一个 HTML 和同一个 JS 负责。
2. 有一个 `render()` 函数，读 `location.pathname`，按地址生成内容（第 12 章的「数据 → render」，这里数据换成了地址）。
3. 点站内链接时：`preventDefault` 阻止浏览器跳转 → `pushState` 改地址 → `render()`。
4. 用户按后退 / 前进时：浏览器已经把地址改回去了，并触发 **`popstate`** 事件 → `render()`。

### 🖼 图解

```mermaid
graph TB
  A["点链接 /ch36/products/2"] --> B["preventDefault<br/>pushState 改地址栏"]
  B --> C["render()：读 location.pathname<br/>请求 /api/products/2，显示详情"]
  D["用户按后退"] --> E["浏览器把地址改回 /ch36/products<br/>触发 popstate"]
  E --> F["render()：显示产品列表"]
```

和多页面网站对比：

![多页面网站和单页应用的区别](images/ch36-02-多页面和单页应用.png)

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch36\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 36 章 history</title>
  <!-- 地址可能是 /ch36/products/2，相对路径会找错文件夹，所以写以 / 开头的完整路径 -->
  <script type="module" src="/ch36/app.js"></script>
</head>
<body>
  <nav>
    <a href="/ch36/" data-link>首页</a> |
    <a href="/ch36/products" data-link>产品列表</a> |
    <a href="/ch36/about" data-link>关于</a>
  </nav>
  <main id="view"></main>
  <p id="log"></p>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch36\app.js
import { api } from '/js/api.js';

const view = document.querySelector('#view');

function show(...nodes) {
  view.replaceChildren(...nodes);
}
function text(tag, content) {
  const el = document.createElement(tag);
  el.textContent = content;
  return el;
}

// 根据当前地址决定显示什么。这就是“路由”：地址 → 页面内容
async function render() {
  const path = location.pathname;
  document.querySelector('#log').textContent = '当前地址：' + path + '，history.length = ' + history.length;

  if (path === '/ch36/' || path === '/ch36') {
    show(text('h1', '首页'), text('p', '欢迎使用产品价格系统'));
    return;
  }
  if (path === '/ch36/about') {
    show(text('h1', '关于'), text('p', '第 36 章示例'));
    return;
  }
  if (path === '/ch36/products') {
    const products = await api('/api/products');
    const ul = document.createElement('ul');
    for (const p of products) {
      const li = document.createElement('li');
      const a = text('a', p.name);
      a.href = '/ch36/products/' + p.id;
      a.dataset.link = '';
      li.append(a);
      ul.append(li);
    }
    show(text('h1', '产品列表'), ul);
    return;
  }
  // /ch36/products/2：从地址里取出 id
  const match = path.match(/^\/ch36\/products\/(\d+)$/);
  if (match !== null) {
    try {
      const product = await api('/api/products/' + match[1]);
      show(text('h1', product.name), text('p', '价格：' + product.price + ' 元'));
    } catch (error) {
      show(text('h1', '出错了'), text('p', error.message));
    }
    return;
  }
  show(text('h1', '找不到页面'), text('p', path));
}

// 1. 点站内链接：不让浏览器真的跳转，只改地址栏再重新渲染
document.addEventListener('click', (event) => {
  const link = event.target.closest('a[data-link]');
  if (link === null) {
    return;
  }
  event.preventDefault();
  history.pushState(null, '', link.href);     // 新增一条历史记录，地址栏变了，页面不重新加载
  render();
});

// 2. 用户按后退 / 前进：地址已经被浏览器改回去了，我们只需要按新地址重新渲染
window.addEventListener('popstate', () => {
  render();
});

render();
```

| 写法 | 说明 |
|---|---|
| `data-link` | 给站内链接做标记，只有带这个属性的链接才由 JS 接管（委托监听在 document 上，第 16 章） |
| `path.match(/^\/ch36\/products\/(\d+)$/)` | 正则表达式：匹配 `/ch36/products/数字`，括号里的数字放在 `match[1]`（⚠️ 正则不展开讲，照抄即可） |
| `link.href` | DOM 属性，是完整地址（第 9 章） |

### 🔍 拆解运行结果

打开 `http://localhost:5080/ch36/`，依次操作，实测：

| 操作 | 地址 | 显示 |
|---|---|---|
| 打开 | `/ch36/` | 首页：欢迎使用产品价格系统 |
| 点「产品列表」 | `/ch36/products` | 5 个产品名称的链接；Network 里只多了一个 `/api/products` 请求 |
| 点「主机 B」 | `/ch36/products/2` | 主机 B，价格：52000 元 |
| 按后退 | `/ch36/products` | 产品列表 |
| 再按后退 | `/ch36/` | 首页 |
| 按前进 | `/ch36/products` | 产品列表 |
| 地址栏输入 `/ch36/xyz` | `/ch36/xyz` | 找不到页面 |
| 地址栏输入 `/ch36/products/99` | `/ch36/products/99` | 出错了：找不到要操作的数据，可能已被删除 |

![单页应用的详情页](images/ch36-01-详情页.png)

点了三次链接，页面始终没有重新加载：实测事先在页面上设的一个 JS 变量一直都在。

两个细节（实测）：

- `pushState` 本身**不会**触发 popstate，只有后退、前进（包括 `history.back()`）才会。所以点链接时要自己调用 `render()`。
- pushState 时传的状态对象，回到那一条记录时在 `event.state` 和 `history.state` 里：实测 push 了 `{ tab: 'price' }` 和 `{ tab: 'stock' }` 两条后执行 `history.back()`，popstate 里拿到 `{"tab":"price"}`。

---

## 36.3 刷新就 404：后端要配合

### 🔍 问题重现

在 `/ch36/products` 时按 F5 刷新。如果后端没有做任何配置，实测：

```text
Failed to load resource: the server responded with a status of 404 (Not Found)
```

页面是一片空白。

pushState 只是改了地址栏，服务器上根本没有 `wwwroot\ch36\products` 这个文件。刷新、把地址复制给同事、从收藏夹打开时，浏览器都会真的去请求 `/ch36/products`，静态文件找不到就是 404。

### 💻 后端：找不到的地址都返回 index.html

在 `Program.cs` 的 `app.Run();` 前面加一行（完整文件见 `code\ch36\Program.cs`，只比第 34 章多这几行）：

```csharp
// 第 36 章：/ch36/ 下面不像文件名的地址（如 /ch36/products/2），都返回 ch36/index.html，
// 由页面里的 JS 根据地址决定显示什么。
// :nonfile 表示“不带扩展名的路径”，这样 /ch36/app.js 这类真实文件仍由 UseStaticFiles 提供
app.MapFallbackToFile("/ch36/{*path:nonfile}", "ch36/index.html");
```

`{*path}` 匹配 `/ch36/` 后面的任何内容；`:nonfile` 是约束，排除 `app.js`、`style.css` 这种带扩展名的地址。

重启后在 `/ch36/products/2` 刷新，实测：服务器对 `/ch36/products/2` 返回 200（内容是 index.html），然后加载 `app.js`，`render()` 读到地址，显示 `主机 B，价格：52000 元`。

### 改坏一处试试：去掉 :nonfile

写成 `"/ch36/{*path}"`，重启后打开 `/ch36/`。实测页面一片空白，Console：

```text
Failed to load module script: Expected a JavaScript-or-Wasm module script but the server responded with a MIME type of "text/html". Strict MIME type checking is enforced for module scripts per HTML spec.
```

`/ch36/app.js` 也被回退规则接管，返回了 index.html（MIME 类型 `text/html`），浏览器拒绝把 HTML 当成 JS 运行。ASP.NET Core 是先确定由哪个接口处理请求，匹配到接口时，`UseStaticFiles` 就不会再提供静态文件。

### 改坏一处试试：脚本用相对路径

把 index.html 里的 `src="/ch36/app.js"` 改成 `src="app.js"`，然后直接打开 `/ch36/products/2`。实测浏览器请求的是 `/ch36/products/app.js`，404，页面空白。地址变成多层以后，相对路径是相对于 `/ch36/products/` 计算的。**单页应用的 HTML 里，脚本、样式、图片都写以 `/` 开头的路径。**

### 什么时候不该做成单页应用

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 页面之间几乎没有共享的东西，各管各的 | 单页应用要自己处理路由、后退、刷新，增加复杂度 | 普通的多个页面 + 链接 |
| 页面需要被搜索引擎收录 | 内容由 JS 生成，搜索引擎不一定能看到 | 后端直接输出内容 |
| 业务复杂、页面很多 | 自己写路由很快变得难以维护 | 用 React、Vue 等框架的路由库，原理就是本章这些 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 地址栏变了，内容没变 | pushState 不会渲染内容，也不触发 popstate（实测） | pushState 之后自己调用 `render()` |
| 按后退地址变了，内容没变 | 没有监听 popstate | `window.addEventListener('popstate', render)` |
| 在子地址刷新得到 404（实测） | 服务器上没有这个文件 | 后端 `MapFallbackToFile` |
| 加了回退后页面空白，报 MIME type `text/html` | 回退规则把 js 文件也接管了（实测） | 路由模式加 `:nonfile` |
| 刷新子地址后 js、css 都是 404 | 用了相对路径（实测请求了 `/ch36/products/app.js`） | 一律写以 `/` 开头的路径 |
| pushState 报 SecurityError | 新地址和当前页不同源（实测） | 只能改成同源的地址 |

## 🎯 动手练习

新建 `answers\tabs.html`，内容如下；再写 `answers\tabs.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch36\answers\tabs.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 36 章 练习：选项卡记在地址里</title>
  <script type="module" src="tabs.js"></script>
</head>
<body>
  <h1>产品 P001</h1>
  <p>
    <button data-tab="info">基本信息</button>
    <button data-tab="price">价格</button>
    <button data-tab="stock">库存</button>
  </p>
  <div id="panel"></div>
</body>
</html>
```

三个选项卡的内容：`info` →「探头 A，分类：探头」，`price` →「3800 元」，`stock` →「库存 12 台」。

**练习 1：选项卡记在地址里**

点选项卡时，地址变成 `tabs.html?tab=price` 这样（用 pushState，不重新加载），内容跟着变；当前选项卡的按钮禁用。

**练习 2：后退和刷新**

按后退回到上一个选项卡；刷新后停留在当前选项卡。

验收标准：依次点「价格」「库存」，地址依次为 `?tab=price`、`?tab=stock`；按后退回到 `?tab=price`，显示「3800 元」；刷新后仍是「3800 元」。

提示：用第 26 章的 `new URL(location.href)` 和 `url.searchParams.set`。`tabs.html` 是真实存在的文件，查询字符串不同仍是同一个文件，刷新不会 404。

卡住了看文末参考答案。

## 📌 一句话总结

pushState 改地址不加载，popstate 处理后退，render 按地址显示内容，后端配回退防刷新 404。

## 下一章

第 36 章练习把选项卡放进了地址。第 37 章把同样的思路用在查询页上：查询条件放进地址，刷新、复制链接、按后退都能看到同样的查询结果。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch36\answers\tabs.js
const contents = { info: '探头 A，分类：探头', price: '3800 元', stock: '库存 12 台' };

// 当前选项卡记在查询字符串 ?tab=price 里；没有时默认 info
function currentTab() {
  return new URLSearchParams(location.search).get('tab') ?? 'info';
}

function render() {
  const tab = currentTab();
  document.querySelector('#panel').textContent = contents[tab] ?? '没有这个选项卡';
  for (const btn of document.querySelectorAll('[data-tab]')) {
    btn.disabled = btn.dataset.tab === tab;        // 当前选项卡的按钮禁用，表示“已选中”
  }
}

// 练习 1：切换选项卡时用 pushState 改地址，按后退能回到上一个选项卡
document.querySelector('p').addEventListener('click', (event) => {
  const btn = event.target.closest('[data-tab]');
  if (btn === null) {
    return;
  }
  const url = new URL(location.href);
  url.searchParams.set('tab', btn.dataset.tab);
  history.pushState(null, '', url);
  render();
});

// 练习 2：后退、前进时重新渲染
window.addEventListener('popstate', render);

render();
```

思路：「当前选项卡」这个数据不存在变量里，而是存在地址里，`render` 每次从地址读。点击时 pushState 改地址再 render；后退时 popstate 触发 render；刷新时页面重新加载，最后一行 `render()` 从地址读出 `tab`，所以选项卡自然保持。

实测：打开显示「探头 A，分类：探头」；点「价格」后地址 `/ch36/answers/tabs.html?tab=price`、显示「3800 元」；点「库存」后 `?tab=stock`、「库存 12 台」；后退回到 `?tab=price`、「3800 元」；刷新后仍是 `?tab=price`、「3800 元」。
