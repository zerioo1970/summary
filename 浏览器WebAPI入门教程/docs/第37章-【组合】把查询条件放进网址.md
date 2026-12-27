# 第 37 章 【组合】把查询条件放进网址

## 这一章解决什么问题

查询页选好了「分类：探头、最低价 5000」，按 F5 刷新，条件全没了；想把这个查询结果发给同事，复制过去的链接打开是空的查询页；查了几次以后想按「后退」回到上一次的结果，却直接退出了这个页面。第 33 章用 localStorage 记住条件，只解决了「刷新」，解决不了「分享」和「后退」。这一章把查询条件放进**网址的查询字符串**：网址就是查询条件，三个问题一起解决。

本章是组合章，不引入新的 Web API。

## 开始之前

- 第 26 章：`URLSearchParams`；第 35 章：`location.search`；第 36 章：`pushState`、`replaceState`、`popstate`。
- 第 22 章：防抖；第 29 章：取消旧请求；第 31 章：`api()`。
- 本章文件放在 `wwwroot\ch37\`，打开 `http://localhost:5080/ch37/`。

---

## 37.1 思路：网址是唯一的数据来源

### 🖼 图解

```mermaid
graph TB
  A["用户点「查询」"] --> B["表单 → 查询字符串<br/>pushState 写进网址"]
  B --> C["load()：按 location.search 请求接口"]
  D["打开页面 / 刷新 / 别人打开分享的链接"] --> E["网址 → 填回表单<br/>load()"]
  F["按后退 / 前进"] --> E
```

三个入口（点查询、打开页面、后退前进）都归结为「**按网址查询**」。查询条件不额外存在变量里，网址里有什么就查什么，不会出现「页面显示的条件」和「实际查询的条件」对不上。

| 时机 | 改网址的方式 | 原因 |
|---|---|---|
| 点「查询」 | `pushState` | 每次查询是一条历史记录，按后退能回到上一次 |
| 名称框边输入边查 | `replaceState` | 打 5 个字不应该产生 5 条历史记录 |
| 条件和当前网址一样 | 不改 | 避免重复的历史记录 |

---

## 37.2 完整代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch37\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 37 章 把查询条件放进网址</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品查询</h1>
  <form id="search">
    名称：<input name="keyword" autocomplete="off">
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
  <p id="status"></p>
  <ul id="list"></ul>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch37\app.js
import { api } from '/js/api.js';

const form = document.querySelector('#search');
const status = document.querySelector('#status');
const list = document.querySelector('#list');
const names = ['keyword', 'category', 'minPrice'];

// 网址 → 表单：打开页面、后退前进时用
function fillFormFromUrl() {
  const params = new URLSearchParams(location.search);
  for (const name of names) {
    form.elements[name].value = params.get(name) ?? '';
  }
}

// 表单 → 查询字符串：空的条件不放进去
function paramsFromForm() {
  const params = new URLSearchParams();
  for (const name of names) {
    const value = form.elements[name].value.trim();
    if (value !== '') {
      params.set(name, value);
    }
  }
  return params;
}

// 按网址里的条件查询。查询条件只从网址读，网址是唯一的“数据来源”
let controller = null;
async function load() {
  controller?.abort();
  controller = new AbortController();
  status.textContent = '查询中……';
  try {
    const products = await api('/api/products' + location.search, { signal: controller.signal });
    list.replaceChildren(...products.map((p) => {
      const li = document.createElement('li');
      li.textContent = p.name + '：' + p.price + ' 元';
      return li;
    }));
    status.textContent = '共 ' + products.length + ' 条';
  } catch (error) {
    if (error.name !== 'AbortError') {
      status.textContent = error.message;
    }
  }
}

// 改网址：点“查询”时 push（可以后退回上一次查询），边输入边查时 replace（不产生一大串历史记录）
function updateUrl(mode) {
  const query = paramsFromForm().toString();
  const url = location.pathname + (query === '' ? '' : '?' + query);
  if (url === location.pathname + location.search) {
    return;                                          // 条件没变，不重复记录
  }
  if (mode === 'push') {
    history.pushState(null, '', url);
  } else {
    history.replaceState(null, '', url);
  }
  load();
}

form.addEventListener('submit', (event) => {
  event.preventDefault();
  updateUrl('push');
});

// 名称框边输入边查询：防抖 300 毫秒（第 22 章）
let timer = null;
form.elements.keyword.addEventListener('input', () => {
  clearTimeout(timer);
  timer = setTimeout(() => updateUrl('replace'), 300);
});

// 后退 / 前进：网址变回去了，表单和结果跟着变回去
window.addEventListener('popstate', () => {
  fillFormFromUrl();
  load();
});

fillFormFromUrl();
load();
```

`api('/api/products' + location.search)`：页面网址的查询字符串原样转给接口，因为两边的参数名一样（keyword、category、minPrice）。

---

## 37.3 🔍 拆解运行结果

依次操作，实测（地址栏里的中文为方便阅读显示成解码后的样子）：

| 操作 | 地址 | 表单 | 结果 | history.length |
|---|---|---|---|---|
| 打开 | `/ch37/` | 全空 | 共 5 条 | 2 |
| 分类选「探头」，点查询 | `/ch37/?category=探头` | 分类=探头 | 共 2 条：探头 A、探头 D | 3 |
| 最低价填 5000，点查询 | `/ch37/?category=探头&minPrice=5000` | 分类=探头，最低价=5000 | 共 1 条：探头 D | 4 |
| 条件不变再点查询 | 不变 | 不变 | 不变 | **4**（没有重复记录） |
| 按后退 | `/ch37/?category=探头` | 最低价被清空 | 共 2 条 | 4 |
| 再按后退 | `/ch37/` | 全空 | 共 5 条 | 4 |
| 按前进 | `/ch37/?category=探头` | 分类=探头 | 共 2 条 | 4 |
| 按 F5 刷新 | 不变 | 分类=探头 | 共 2 条 | 4 |
| 名称框输入「探头 A」 | `/ch37/?keyword=探头+A&category=探头` | 名称=探头 A | 共 1 条 | **4**（replaceState，不加记录） |

> history.length 的起始数字取决于这个标签页之前访问过多少页面，测试环境从 2 开始。

![条件在网址里](images/ch37-01-条件在网址里.png)

![历史记录怎样变化](images/ch37-02-历史记录怎样变化.png)

最后把地址复制下来，在一个全新的浏览器环境里打开，实测显示 `共 1 条`，表单也填好了。**分享链接 = 分享查询条件**。

注意后退时表单里的「最低价」被清空了：`fillFormFromUrl` 对网址里没有的条件填空字符串。如果只填网址里有的、不清空其他的，后退后表单就会残留上一次的值，和结果对不上。

---

## 37.4 什么时候不该把状态放进网址

| 状态 | 放进网址吗 | 原因 |
|---|---|---|
| 查询条件、页码、排序方式、选中的选项卡 | 放 | 别人打开链接应该看到同样的内容 |
| 每页显示几条、深色模式 | 不放，用 localStorage（第 32、33 章） | 是个人偏好，不应该随链接传给别人 |
| 表单里正在编辑、还没保存的内容 | 不放，用 sessionStorage（第 32 章） | 内容可能很长，而且不该出现在浏览器历史里 |
| 登录令牌、身份证号 | **绝对不放** | 网址会被记进浏览器历史、服务器日志，复制链接就泄露了 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 刷新后结果是对的，表单却是空的 | 只按网址查询，没有把网址里的条件填回表单 | 打开页面和 popstate 时都调用 `fillFormFromUrl` |
| 按后退，地址变了，结果没变 | 没有监听 popstate | popstate 里填表单并重新查询 |
| 后退后表单里还留着上一次的值 | 填表单时只填了网址里有的项 | 网址里没有的项填空字符串 |
| 边输入边查，按一次后退要退好多次 | 每次输入都 pushState | 输入时用 replaceState，点查询时才 pushState |
| 连点两次查询，历史里出现两条一样的记录 | 没有判断条件是否变化（本章实测已避免） | 新网址和当前网址相同时不改 |

## 🎯 动手练习

新建 `answers\paging.html`，内容如下；再写 `answers\paging.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch37\answers\paging.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 37 章 练习：页码放进网址</title>
  <script type="module" src="paging.js"></script>
</head>
<body>
  <h1>产品（每页 2 条）</h1>
  <ul id="list"></ul>
  <p>
    <button id="prev">上一页</button>
    第 <span id="page"></span> / <span id="pages"></span> 页
    <button id="next">下一页</button>
  </p>
</body>
</html>
```

用 `api('/api/products')` 一次取回全部 5 个产品，在前端每页显示 2 条。

**练习 1：页码在网址里**

当前页码放在 `?page=N`；点「上一页」「下一页」用 pushState 改页码；第 1 页时「上一页」禁用，最后一页时「下一页」禁用。网址里的页码不合法（不是数字、超出范围）时显示第 1 页。

**练习 2：后退和刷新**

按后退回到上一页，刷新后停在当前页。

验收标准：打开显示「探头 A、主机 B」，第 1/3 页；点两次下一页到 `?page=3`，显示「穿刺架 #2」；后退到 `?page=2`，显示「耗材 C、探头 D」；刷新后不变；打开 `?page=abc` 或 `?page=9` 都显示第 1 页。

卡住了看文末参考答案。

## 📌 一句话总结

查询条件放进网址：点查询 pushState，输入时 replaceState，打开和后退时按网址填表单再查询。

## 下一章

第六部分结束。第七部分把全书的内容合起来，做一个完整的产品价格管理页。第 38 章先做查询和列表：条件、防抖、网址同步、加载中和错误提示。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch37\answers\paging.js
import { api } from '/js/api.js';

const pageSize = 2;
const products = await api('/api/products');      // 数据量小，一次全取回来在前端分页
const pages = Math.ceil(products.length / pageSize);

// 练习 1：页码从网址读；不合法（不是数字、超出范围）时当成第 1 页
function currentPage() {
  const page = Number(new URLSearchParams(location.search).get('page'));
  return Number.isInteger(page) && page >= 1 && page <= pages ? page : 1;
}

function render() {
  const page = currentPage();
  const rows = products.slice((page - 1) * pageSize, page * pageSize);
  document.querySelector('#list').replaceChildren(...rows.map((p) => {
    const li = document.createElement('li');
    li.textContent = p.name;
    return li;
  }));
  document.querySelector('#page').textContent = page;
  document.querySelector('#pages').textContent = pages;
  document.querySelector('#prev').disabled = page === 1;
  document.querySelector('#next').disabled = page === pages;
}

function go(page) {
  history.pushState(null, '', '?page=' + page);
  render();
}

document.querySelector('#prev').addEventListener('click', () => go(currentPage() - 1));
document.querySelector('#next').addEventListener('click', () => go(currentPage() + 1));
// 练习 2：后退前进时重新渲染
window.addEventListener('popstate', render);
render();
```

思路：页码只从网址读（`currentPage`），`render` 根据它取出这一页的数据。`slice(开始, 结束)` 取出数组的一段（不含结束位置）：第 2 页是下标 2、3。`Math.ceil` 向上取整，5 条每页 2 条是 3 页。`Number('abc')` 是 `NaN`，`Number.isInteger(NaN)` 为 `false`，所以不合法的页码会回到第 1 页。

实测：打开为「探头 A、主机 B」、第 1 页、上一页禁用；`?page=2` 为「耗材 C、探头 D」；`?page=3` 为「穿刺架 #2」、下一页禁用；后退回到 `?page=2`；刷新不变；`?page=abc` 和 `?page=9` 都显示「探头 A、主机 B」、第 1 页。
