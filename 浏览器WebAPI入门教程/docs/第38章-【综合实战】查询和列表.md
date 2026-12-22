# 第 38 章 【综合实战】查询和列表

## 这一章解决什么问题

前 37 章每章讲一个点，代码都是为了说明这个点而写的小例子。实际工作中的页面要把这些同时做对：条件变了要查询、边输入边查不能查太多次、网络慢时让用户知道在加载、出错时能重试、旧请求不能覆盖新结果、刷新和分享链接都要保持查询条件、后端返回的名称里有尖括号也不能出事。第 38–40 章做一个完整的「产品价格管理」页，本章先做**查询和列表**。

本章是综合章，不引入新的 Web API，每个功能后面都标出了它来自哪一章。

## 开始之前

- 需要前面所有章的知识，尤其是第 12、17、22、25、29、31、37 章。
- 共用模块 `wwwroot\js\api.js`（第 31 章）。`Program.cs` 沿用第 36 章，不用改。
- 本章文件放在 `wwwroot\ch38\`，打开 `http://localhost:5080/ch38/`。

---

## 38.1 页面要做到的事

| 需求 | 做法 | 来自 |
|---|---|---|
| 名称边输入边查询，但不要每个字都查 | input + 防抖 300 毫秒，replaceState | 第 22、37 章 |
| 切换分类马上查询；点「查询」按钮或按回车也能查 | select 的 change、form 的 submit，pushState | 第 14、17、37 章 |
| 刷新、分享链接、后退时保持条件 | 条件放在网址里，popstate 重新查 | 第 36、37 章 |
| 加载中要有提示，而且能看出现在显示的是旧数据 | 状态文字 + 表格变淡（class） | 第 8 章 |
| 出错时提示原因并能重试 | api() 的 error.message + 重试按钮 | 第 25、31 章 |
| 快速切换条件时，旧结果不能覆盖新结果 | 新查询前 abort 旧的 | 第 29 章 |
| 没有结果时要告诉用户 | 空表格显示一行提示 | 第 10 章 |
| 后端数据里有 HTML 也不能被执行 | 一律 textContent | 第 7 章 |

### 🖼 图解

```mermaid
graph TB
  A["三种入口：<br/>输入名称（防抖）/ 改分类 / 点查询"] --> B["updateUrl：表单 → 网址<br/>pushState 或 replaceState"]
  C["打开页面 / 刷新 / 后退前进"] --> D["fillFormFromUrl：网址 → 表单"]
  B --> E["load()：取消旧请求<br/>表格变淡，显示加载中"]
  D --> E
  E --> F["api('/api/products' + location.search)"]
  F --> G["成功：renderRows<br/>失败：显示错误和重试"]
```

---

## 38.2 完整代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch38\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>产品价格管理</title>
  <link rel="stylesheet" href="/ch38/style.css">
  <script type="module" src="/ch38/app.js"></script>
</head>
<body>
  <h1>产品价格管理</h1>

  <form id="search" class="toolbar">
    <input name="keyword" placeholder="名称（边输入边查询）" autocomplete="off">
    <select name="category">
      <option value="">全部分类</option>
      <option value="探头">探头</option>
      <option value="主机">主机</option>
      <option value="耗材">耗材</option>
      <option value="附件">附件</option>
    </select>
    <input name="minPrice" type="number" min="0" placeholder="最低价">
    <button>查询</button>
    <button type="button" id="clear">清空条件</button>
  </form>

  <p id="status" class="status"></p>
  <p id="error" class="error" hidden>
    <span id="errorText"></span>
    <button type="button" id="retry">重试</button>
  </p>

  <table>
    <thead>
      <tr><th>编码</th><th>名称</th><th>分类</th><th class="num">价格</th></tr>
    </thead>
    <tbody id="rows"></tbody>
  </table>
</body>
</html>
```

`<link>` 和 `<script>` 都写以 `/` 开头的路径（第 36 章）。

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch38\style.css */
body { font-family: sans-serif; margin: 16px 24px; }
.toolbar { display: flex; gap: 8px; flex-wrap: wrap; }
table { border-collapse: collapse; margin-top: 8px; min-width: 520px; }
th, td { border: 1px solid #ccc; padding: 4px 10px; }
th { background: #f3f5f8; }
.num { text-align: right; }
.status { color: #555; }
.error { color: #c00; }
/* 加载中：表格变淡，让用户知道当前显示的是旧数据 */
table.loading { opacity: 0.4; }
td.empty { text-align: center; color: #888; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch38\app.js
import { api } from '/js/api.js';

const form = document.querySelector('#search');
const table = document.querySelector('table');
const tbody = document.querySelector('#rows');
const status = document.querySelector('#status');
const errorBox = document.querySelector('#error');
const names = ['keyword', 'category', 'minPrice'];

// ---------- 网址 ↔ 表单（第 37 章） ----------
function fillFormFromUrl() {
  const params = new URLSearchParams(location.search);
  for (const name of names) {
    form.elements[name].value = params.get(name) ?? '';
  }
}

function urlFromForm() {
  const params = new URLSearchParams();
  for (const name of names) {
    const value = form.elements[name].value.trim();
    if (value !== '') {
      params.set(name, value);
    }
  }
  const query = params.toString();
  return location.pathname + (query === '' ? '' : '?' + query);
}

function updateUrl(mode) {
  const url = urlFromForm();
  if (url === location.pathname + location.search) {
    return;
  }
  history[mode === 'push' ? 'pushState' : 'replaceState'](null, '', url);
  load();
}

// ---------- 渲染（第 10、12 章） ----------
function createRow(product) {
  const tr = document.createElement('tr');
  tr.dataset.id = product.id;
  for (const text of [product.code, product.name, product.category]) {
    const td = document.createElement('td');
    td.textContent = text;            // 后端数据一律用 textContent（第 7 章）
    tr.append(td);
  }
  const price = document.createElement('td');
  price.className = 'num';
  price.textContent = product.price.toLocaleString('zh-CN');
  tr.append(price);
  return tr;
}

function renderRows(products) {
  if (products.length === 0) {
    const tr = document.createElement('tr');
    const td = document.createElement('td');
    td.colSpan = 4;
    td.className = 'empty';
    td.textContent = '没有符合条件的产品';
    tr.append(td);
    tbody.replaceChildren(tr);
    return;
  }
  tbody.replaceChildren(...products.map(createRow));
}

// ---------- 加载（第 24、25、29、31 章） ----------
let controller = null;
async function load() {
  controller?.abort();                       // 新的查询开始，旧的不要了
  controller = new AbortController();
  table.classList.add('loading');
  errorBox.hidden = true;
  status.textContent = '加载中……';
  try {
    const products = await api('/api/products' + location.search, { signal: controller.signal });
    renderRows(products);
    status.textContent = '共 ' + products.length + ' 种产品';
  } catch (error) {
    if (error.name === 'AbortError') {
      return;                                // 被新查询取代了，什么都不做
    }
    status.textContent = '';
    document.querySelector('#errorText').textContent = '加载失败：' + error.message;
    errorBox.hidden = false;
  } finally {
    // 被取消时新的查询还在进行，不要去掉 loading
    if (!controller.signal.aborted) {
      table.classList.remove('loading');
    }
  }
}

// ---------- 事件（第 14、17、22、36 章） ----------
form.addEventListener('submit', (event) => {
  event.preventDefault();
  updateUrl('push');
});
form.elements.category.addEventListener('change', () => updateUrl('push'));

let timer = null;
form.elements.keyword.addEventListener('input', () => {
  clearTimeout(timer);
  timer = setTimeout(() => updateUrl('replace'), 300);
});

document.querySelector('#clear').addEventListener('click', () => {
  form.reset();
  updateUrl('push');
});
document.querySelector('#retry').addEventListener('click', load);

window.addEventListener('popstate', () => {
  fillFormFromUrl();
  load();
});

fillFormFromUrl();
load();
```

代码分成四块，每一块对应前面的章节：

| 代码块 | 作用 |
|---|---|
| 网址 ↔ 表单 | 和第 37 章相同，`history[...]` 是用方括号按名字调用 pushState 或 replaceState |
| 渲染 | `createRow` 生成一行；`renderRows` 处理「没有结果」的情况，`td.colSpan = 4` 让提示占满整行 |
| 加载 | 取消旧请求 → 加 loading → 请求 → 渲染或显示错误 → 去掉 loading |
| 事件 | 四个入口：submit、分类 change、名称 input（防抖）、清空；外加重试和 popstate |

`finally` 里的判断：如果这次请求是被新请求取消的，新请求还在进行中，表格应该保持「加载中」的样子，所以只在没有被取消时才去掉 loading。

---

## 38.3 🔍 拆解运行结果

打开页面，实测：`共 5 种产品`，表格 5 行。

![打开页面](images/ch38-01-打开页面.png)

依次操作，实测：

| 操作 | 地址 | 结果 |
|---|---|---|
| 分类选「探头」（不用点查询） | `/ch38/?category=探头` | 共 2 种：探头 A、探头 D |
| 名称框输入 `D`，刚输入完 | 不变 | 不变（防抖等待中） |
| 300 毫秒后 | `/ch38/?keyword=D&category=探头` | 共 1 种：探头 D |
| 名称改成「彩超」 | `...?keyword=彩超&category=探头` | 共 0 种，表格显示「没有符合条件的产品」 |
| 点「清空条件」 | `/ch38/` | 共 5 种 |
| 按后退 | `...?keyword=彩超&category=探头` | 回到上一次的条件和结果 |

![没有结果](images/ch38-02-没有结果.png)

下面三种情况用测试工具模拟网络问题（拦截请求，让它变慢或返回错误），实测：

| 模拟 | 页面表现 |
|---|---|
| 请求要 0.8 秒才返回，此时分类改成「主机」 | 立刻显示 `加载中……`，表格变淡（仍是旧的 5 行）；0.8 秒后显示 `共 1 种产品`、主机 B，表格恢复 |
| 接口返回 500 | 显示 `加载失败：服务器出错了，请稍后重试` 和「重试」按钮，表格保留上一次的内容 |
| 恢复正常后点「重试」 | `共 1 种产品`，错误提示消失 |
| 「探头」的请求要 1 秒，「附件」的很快；先选探头、0.1 秒后选附件 | 最终显示「附件」的结果（穿刺架 #2），没有被晚到的「探头」覆盖 |

![加载中](images/ch38-03-加载中.png)

![加载失败](images/ch38-04-加载失败.png)

最后测试 XSS（第 7 章）：用接口新增一个名称为 `<img src=x onerror=alert(1)>` 的产品，刷新页面。实测没有弹框，这一格的 innerHTML 是 `&lt;img src=x onerror=alert(1)&gt;`，尖括号原样显示。

> 新增的这条测试数据重启网站后就会消失（数据在内存里）。

---

## 38.4 什么时候不该照搬本章的写法

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 产品有几万条 | 一次查回全部会很慢 | 后端分页，第 40 章做 |
| 条件很多（十几个） | 网址很长，代码里逐个列出名字很啰嗦 | 只把常用条件放进网址；条件名列表放进一个数组统一处理（本章 `names` 的做法） |
| 页面越来越大，一个 app.js 几百行 | 难找、难改 | 按功能拆成几个模块，用 import 组合（第 31 章） |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 点「清空条件」报 `TypeError: form.reset is not a function` | 按钮 `id="reset"` 放在 form 里，`form.reset` 被这个按钮遮住了（实测） | 表单里的控件不要用 `reset`、`submit` 等表单方法名做 id 或 name，本章改成了 `id="clear"` |
| 慢网络下点了查询没有任何反应，用户连点好几次 | 没有加载中的提示 | 加载时显示状态、表格变淡 |
| 出错后只能刷新整个页面 | 没有重试入口 | 显示错误原因和「重试」按钮 |
| 快速切换条件后显示的是之前的结果 | 没有取消旧请求 | 每次 load 前 abort |
| 加载中的样子一闪就没了，接着又是加载中 | 旧请求被取消时也去掉了 loading | finally 里判断 `signal.aborted` |
| 没有结果时只看到一个空表头 | 没有处理空数组 | 显示「没有符合条件的产品」 |

## 🎯 动手练习

**练习 1：高亮关键字**

新建 `answers\highlight.js`，导出一个函数 `highlight(text, keyword)`：返回一个 span 元素，里面是 text，其中第一次出现 keyword 的部分包在 `<mark>` 里（`<mark>` 是 HTML 自带的高亮标签）。不能用 innerHTML。

**练习 2：平均价**

在同一个文件里再导出 `summarize(products)`，返回 `共 N 种，平均价 X 元`（四舍五入，千分位格式）。

然后复制 `index.html`、`app.js` 到 `answers\` 下，改成：名称列用 `highlight` 显示、状态栏用 `summarize`。

验收标准：打开 `http://localhost:5080/ch38/answers/index.html?keyword=探头`，状态栏显示 `共 2 种，平均价 5,150 元`；第一行名称格的 innerHTML 是 `<span><mark>探头</mark> A</span>`。

卡住了看文末参考答案。

## 📌 一句话总结

查询页 = 网址存条件 + 防抖 + 取消旧请求 + 加载中 + 错误重试 + 空结果提示 + textContent。

## 下一章

列表能查了，接下来要能维护。第 39 章在这个页面上加新增、修改、删除：表单校验、后端错误逐项显示、删除前确认、保存后刷新列表。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch38\answers\highlight.js
// 练习 1：把名称里和关键字相同的部分包进 <mark>，不用 innerHTML（第 7 章）
export function highlight(text, keyword) {
  const span = document.createElement('span');
  const index = keyword === '' ? -1 : text.indexOf(keyword);
  if (index < 0) {
    span.textContent = text;
    return span;
  }
  const mark = document.createElement('mark');
  mark.textContent = text.slice(index, index + keyword.length);
  span.append(text.slice(0, index), mark, text.slice(index + keyword.length));
  return span;
}

// 练习 2：价格合计和平均价，用于显示在状态栏
export function summarize(products) {
  let total = 0;
  for (const p of products) {
    total = total + p.price;
  }
  const average = products.length === 0 ? 0 : Math.round(total / products.length);
  return '共 ' + products.length + ' 种，平均价 ' + average.toLocaleString('zh-CN') + ' 元';
}
```

页面和脚本（`answers\index.html` 与 `index.html` 只差脚本路径和标题；`answers\app.js` 在 `app.js` 的基础上改了 3 处，都用「练习」注释标出）：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch38\answers\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>产品价格管理（练习答案）</title>
  <link rel="stylesheet" href="/ch38/style.css">
  <script type="module" src="/ch38/answers/app.js"></script>
</head>
<body>
  <h1>产品价格管理</h1>

  <form id="search" class="toolbar">
    <input name="keyword" placeholder="名称（边输入边查询）" autocomplete="off">
    <select name="category">
      <option value="">全部分类</option>
      <option value="探头">探头</option>
      <option value="主机">主机</option>
      <option value="耗材">耗材</option>
      <option value="附件">附件</option>
    </select>
    <input name="minPrice" type="number" min="0" placeholder="最低价">
    <button>查询</button>
    <button type="button" id="clear">清空条件</button>
  </form>

  <p id="status" class="status"></p>
  <p id="error" class="error" hidden>
    <span id="errorText"></span>
    <button type="button" id="retry">重试</button>
  </p>

  <table>
    <thead>
      <tr><th>编码</th><th>名称</th><th>分类</th><th class="num">价格</th></tr>
    </thead>
    <tbody id="rows"></tbody>
  </table>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch38\answers\app.js
// 练习答案：在 ch38/app.js 的基础上改了 3 处，都用“练习”注释标出
import { api } from '/js/api.js';
import { highlight, summarize } from './highlight.js';    // 练习：导入两个函数

const form = document.querySelector('#search');
const table = document.querySelector('table');
const tbody = document.querySelector('#rows');
const status = document.querySelector('#status');
const errorBox = document.querySelector('#error');
const names = ['keyword', 'category', 'minPrice'];

// ---------- 网址 ↔ 表单（第 37 章） ----------
function fillFormFromUrl() {
  const params = new URLSearchParams(location.search);
  for (const name of names) {
    form.elements[name].value = params.get(name) ?? '';
  }
}

function urlFromForm() {
  const params = new URLSearchParams();
  for (const name of names) {
    const value = form.elements[name].value.trim();
    if (value !== '') {
      params.set(name, value);
    }
  }
  const query = params.toString();
  return location.pathname + (query === '' ? '' : '?' + query);
}

function updateUrl(mode) {
  const url = urlFromForm();
  if (url === location.pathname + location.search) {
    return;
  }
  history[mode === 'push' ? 'pushState' : 'replaceState'](null, '', url);
  load();
}

// ---------- 渲染（第 10、12 章） ----------
function createRow(product) {
  const tr = document.createElement('tr');
  tr.dataset.id = product.id;
  for (const text of [product.code, product.name, product.category]) {
    const td = document.createElement('td');
    td.textContent = text;            // 后端数据一律用 textContent（第 7 章）
    tr.append(td);
  }
  // 练习 1：名称列换成带高亮的版本
  const keyword = new URLSearchParams(location.search).get('keyword') ?? '';
  tr.children[1].replaceChildren(highlight(product.name, keyword));
  const price = document.createElement('td');
  price.className = 'num';
  price.textContent = product.price.toLocaleString('zh-CN');
  tr.append(price);
  return tr;
}

function renderRows(products) {
  if (products.length === 0) {
    const tr = document.createElement('tr');
    const td = document.createElement('td');
    td.colSpan = 4;
    td.className = 'empty';
    td.textContent = '没有符合条件的产品';
    tr.append(td);
    tbody.replaceChildren(tr);
    return;
  }
  tbody.replaceChildren(...products.map(createRow));
}

// ---------- 加载（第 24、25、29、31 章） ----------
let controller = null;
async function load() {
  controller?.abort();                       // 新的查询开始，旧的不要了
  controller = new AbortController();
  table.classList.add('loading');
  errorBox.hidden = true;
  status.textContent = '加载中……';
  try {
    const products = await api('/api/products' + location.search, { signal: controller.signal });
    renderRows(products);
    status.textContent = summarize(products);              // 练习 2
  } catch (error) {
    if (error.name === 'AbortError') {
      return;                                // 被新查询取代了，什么都不做
    }
    status.textContent = '';
    document.querySelector('#errorText').textContent = '加载失败：' + error.message;
    errorBox.hidden = false;
  } finally {
    // 被取消时新的查询还在进行，不要去掉 loading
    if (!controller.signal.aborted) {
      table.classList.remove('loading');
    }
  }
}

// ---------- 事件（第 14、17、22、36 章） ----------
form.addEventListener('submit', (event) => {
  event.preventDefault();
  updateUrl('push');
});
form.elements.category.addEventListener('change', () => updateUrl('push'));

let timer = null;
form.elements.keyword.addEventListener('input', () => {
  clearTimeout(timer);
  timer = setTimeout(() => updateUrl('replace'), 300);
});

document.querySelector('#clear').addEventListener('click', () => {
  form.reset();
  updateUrl('push');
});
document.querySelector('#retry').addEventListener('click', load);

window.addEventListener('popstate', () => {
  fillFormFromUrl();
  load();
});

fillFormFromUrl();
load();
```

思路：

- 练习 1：`indexOf` 找到关键字的位置，用 `slice` 把名称切成「前面、关键字、后面」三段；中间那段放进 `<mark>` 元素，三段用 `append` 依次放进 span（字符串参数当纯文字处理，第 10 章）。全程没有拼 HTML，名称里有尖括号也安全。
- 练习 2：遍历求和再除以个数；0 个时直接返回 0，避免除以 0 得到 `NaN`。

实测：状态栏 `共 2 种，平均价 5,150 元`（(3800 + 6500) ÷ 2 = 5150）；第一行名称格 `<span><mark>探头</mark> A</span>`。

![练习：高亮关键字](images/ch38-05-练习高亮.png)
