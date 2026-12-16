# 第 35 章 location

## 这一章解决什么问题

详情页要知道自己显示哪个产品：地址是 `detail.html?id=2`，代码要从地址里取出 `2`。列表页点一个产品要跳到详情页；没登录的用户要被送到登录页，而且他在登录页按「后退」时，不应该又回到那个会把他踢走的页面。这一章讲 `location`：读取当前网址的每一部分，以及几种跳转方式对浏览器「后退」按钮的不同影响。

## 开始之前

- 第 26 章：URL 的组成、`URLSearchParams`；第 31 章：`api()`；第 34 章：`/api/me` 和登录页。
- 本章文件放在 `wwwroot\ch35\`，打开 `http://localhost:5080/ch35/index.html?keyword=%E6%8E%A2%E5%A4%B4#result`（`%E6%8E%A2%E5%A4%B4` 是「探头」编码后的写法，直接在地址栏输入中文也可以）。

---

## 35.1 读取网址的各个部分

### 白话定义

**`location`**（也就是 `window.location`）代表**当前页面的网址**。它的属性和第 26 章 `URL` 对象的属性一样，可以分别读出网址的每一部分。

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch35\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 35 章 location</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>当前网址的各个部分</h1>
  <table border="1" id="parts"></table>
  <p>
    <button id="assign">assign 跳到详情</button>
    <button id="replace">replace 换成详情</button>
    <button id="hash">改 hash 为 #price</button>
    <button id="reload">重新加载</button>
  </p>
  <p id="log"></p>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch35\app.js
// 1. 读：location 的各个属性
const names = ['href', 'origin', 'protocol', 'host', 'hostname', 'port', 'pathname', 'search', 'hash'];
document.querySelector('#parts').replaceChildren(...names.map((name) => {
  const tr = document.createElement('tr');
  const th = document.createElement('th');
  th.textContent = 'location.' + name;
  const td = document.createElement('td');
  td.textContent = location[name];
  tr.append(th, td);
  return tr;
}));

// 查询字符串里的参数，用第 26 章的 URLSearchParams 读
const params = new URLSearchParams(location.search);
document.querySelector('#log').textContent =
  'keyword 参数：' + params.get('keyword') + '；历史记录条数 history.length = ' + history.length;

// 2. 跳转：assign 在历史记录里新增一条，后退能回来；replace 替换当前这一条，后退回不来
document.querySelector('#assign').addEventListener('click', () => {
  location.assign('detail.html?id=2');
});
document.querySelector('#replace').addEventListener('click', () => {
  location.replace('detail.html?id=2');
});

// 3. 只改 hash 不会重新加载页面，会触发 hashchange 事件
document.querySelector('#hash').addEventListener('click', () => {
  location.hash = 'price';
});
window.addEventListener('hashchange', () => {
  document.querySelector('#log').textContent = 'hash 变成了 ' + location.hash + '，页面没有重新加载';
});

document.querySelector('#reload').addEventListener('click', () => {
  location.reload();
});
```

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch35\detail.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 35 章 详情页</title>
  <script type="module" src="detail.js"></script>
</head>
<body>
  <h1>产品详情</h1>
  <p id="info"></p>
  <p>按浏览器的“后退”按钮，看能不能回到上一页。</p>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch35\detail.js
import { api } from '/js/api.js';

// 从地址里取出 id，再按 id 查询
const id = new URLSearchParams(location.search).get('id');
try {
  const product = await api('/api/products/' + id);
  document.querySelector('#info').textContent = product.name + '：' + product.price + ' 元';
} catch (error) {
  document.querySelector('#info').textContent = error.message;
}
```

### 🔍 拆解运行结果

打开上面那个地址，实测表格：

| 属性 | 值 |
|---|---|
| `location.href` | `http://localhost:5080/ch35/index.html?keyword=%E6%8E%A2%E5%A4%B4#result` |
| `location.origin` | `http://localhost:5080` |
| `location.protocol` | `http:` |
| `location.host` | `localhost:5080` |
| `location.hostname` | `localhost` |
| `location.port` | `5080` |
| `location.pathname` | `/ch35/index.html` |
| `location.search` | `?keyword=%E6%8E%A2%E5%A4%B4` |
| `location.hash` | `#result` |

![网址的各个部分](images/ch35-01-网址的各个部分.png)

下方显示 `keyword 参数：探头`：`new URLSearchParams(location.search)` 解析查询字符串，`get` 时自动解码。

`detail.js` 用同样的方法从 `?id=2` 里取出 id，再请求 `/api/products/2`，这是「一个详情页显示不同产品」的标准写法。

| 部分 | 会发给服务器吗 | 典型用途 |
|---|---|---|
| `pathname` | 会 | 哪个页面 |
| `search` | 会 | 查询条件、要显示哪条数据 |
| `hash` | **不会**（第 26 章） | 页内定位、单页应用的简单路由 |

---

## 35.2 跳转：assign 和 replace

### 白话定义

浏览器为每个标签页保留一份**历史记录**：访问过的页面按顺序排成一列，「后退」「前进」按钮就是在这一列里移动。`history.length` 是这一列的条数。

| 写法 | 作用 | 历史记录 |
|---|---|---|
| `location.assign('地址')` | 跳到新地址 | **新增**一条，按后退能回到当前页 |
| `location.href = '地址'` | 和 assign 一样 | 新增一条 |
| `location.replace('地址')` | 跳到新地址 | **替换**当前这一条，按后退回不到当前页 |
| `location.reload()` | 重新加载当前页 | 不变 |

### 🖼 图解

```mermaid
graph TB
  A1["历史：A → B（当前）<br/>assign('C')"] -.-> B1["历史：A → B → C<br/>后退回到 B"]
  A2["历史：A → B（当前）<br/>replace('C')"] -.-> B2["历史：A → C<br/>后退回到 A"]
```

### 🔍 拆解运行结果

实测：

| 操作 | 地址变成 | 按后退 |
|---|---|---|
| 点「assign 跳到详情」 | `/ch35/detail.html?id=2`，显示 `主机 B：52000 元`，`history.length` 加 1 | 回到 ch35 首页 |
| 先打开 `/ch23/`，再打开 `/ch35/`，点「replace 换成详情」 | `/ch35/detail.html?id=2`，`history.length` 不变 | 回到 **`/ch23/`**，ch35 首页这一条已经被替换掉了 |

### 改坏一处试试：hash 也会产生历史记录

点「改 hash 为 #price」，实测：地址变成 `...#price`，下方显示 `hash 变成了 #price，页面没有重新加载`；页面里事先设的一个 JS 变量还在（说明真的没有重新加载）。

但它**新增了一条历史记录**。实测先改 hash、再点 replace 跳到详情、再按后退，回到的是 `...#result`（改 hash 之前的那一条）。只改 hash 也会让用户需要多按一次后退。

![历史记录列表](images/ch35-02-历史记录列表.png)

点「重新加载」：实测页面重新加载，之前设的 JS 变量没了（`undefined`），地址不变。

### 业务场景

| 场景 | 用哪个 |
|---|---|
| 列表点一项进入详情 | `assign`：用户按后退能回到列表 |
| 没登录被送到登录页 | `replace`：在登录页按后退，不会又回到被踢走的页面（练习 2） |
| 保存成功后跳回列表 | 通常 `replace`：避免按后退又回到已经提交过的编辑页 |
| 切换语言、退出登录后刷新 | `reload` |

### 什么时候不该用 location 跳转

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 只是一个普通的「去某页」链接 | 用户能用右键「在新标签页打开」、能看到目标地址；JS 跳转做不到这些 | 用 `<a href>` |
| 只想改一下网址（例如把查询条件放进去），不想重新加载页面 | location 改 pathname 或 search 都会重新加载 | 用第 36 章的 `history.pushState` / `replaceState` |

---

## 35.3 hash 和 hashchange

### 白话定义

改 `location.hash` 不会重新加载页面，浏览器会：滚动到 id 和 hash 相同的元素（如果有），并在 window 上触发 **`hashchange`** 事件。早期的单页应用用 `#/products`、`#/orders` 这样的 hash 来区分「页面」，现在多用第 36 章的 history API。

### 🔍 拆解运行结果

见 35.2 的「改坏一处试试」：hashchange 监听运行了，页面没有重新加载。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 读 `location.search` 得到一串 `%E6%8E%A2...` | search 是编码后的原文（实测） | 用 `new URLSearchParams(location.search).get('名字')` 读，自动解码 |
| 登录页按后退，又跳回了需要登录的页面，然后又被送回登录页 | 用 assign 跳到登录页，旧页面还在历史记录里 | 用 `location.replace` |
| 改了 hash，用户要多按一次后退 | 改 hash 新增了一条历史记录（实测） | 不需要后退记录时用第 36 章的 `history.replaceState` |
| 跳转地址写成 `detail.html`，在别的文件夹里的页面跳错了地方 | 相对地址相对于当前页面 | 写成以 `/` 开头的完整路径，如 `/ch35/detail.html` |
| 改 `location.search` 后页面重新加载了，输入框里的内容没了 | 改 search 会重新请求页面 | 第 36 章用 history API 改地址不重新加载 |

## 🎯 动手练习

新建 `answers\goto.html`，内容如下；再写 `answers\goto.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch35\answers\goto.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 35 章 练习：查看详情和登录跳转</title>
  <script type="module" src="goto.js"></script>
</head>
<body>
  <h1>产品列表</h1>
  <ul id="list"></ul>
</body>
</html>
```

**练习 1：点名称进详情**

用 `api()` 加载产品列表，每个产品显示成一个按钮，点击后跳到 `/ch35/detail.html?id=产品id`，并且能按后退回到列表。

验收标准：点第二个（主机 B），详情页显示 `主机 B：52000 元`，地址是 `http://localhost:5080/ch35/detail.html?id=2`；按后退回到列表页。

**练习 2：没登录就去登录页**

页面打开时先请求 `/api/me`，返回 401 时换到第 34 章的登录页 `/ch34/`，地址里带上 `returnUrl=当前页面的路径和查询字符串`，并且用户在登录页按后退不会回到本页。

验收标准：没登录时打开本页，地址变成 `http://localhost:5080/ch34/?returnUrl=%2Fch35%2Fanswers%2Fgoto.html`；登录后再打开本页，正常显示列表。

卡住了看文末参考答案。

## 📌 一句话总结

location 读出网址的每一部分；assign 跳转可后退，replace 替换当前记录不能后退。

## 下一章

location 改网址就会重新加载页面。第 36 章的 `history.pushState` 只改地址栏、不重新加载，配合 `popstate` 事件处理后退按钮，这就是单页应用的路由原理。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch35\answers\goto.js
import { api } from '/js/api.js';

// 练习 2：没登录就换到登录页，并把当前地址带过去，登录后可以跳回来
try {
  await api('/api/me');
} catch (error) {
  if (error.status === 401) {
    const params = new URLSearchParams({ returnUrl: location.pathname + location.search });
    // 用 replace：用户在登录页按后退，不会又回到这个会被踢走的页面
    location.replace('/ch34/?' + params);
  }
}

// 练习 1：点产品名称跳到详情页，地址带上 id
const products = await api('/api/products');
const list = document.querySelector('#list');
list.replaceChildren(...products.map((p) => {
  const li = document.createElement('li');
  const btn = document.createElement('button');
  btn.textContent = p.name;
  btn.addEventListener('click', () => {
    location.assign('/ch35/detail.html?id=' + p.id);
  });
  li.append(btn);
  return li;
}));
```

思路：

- 练习 1：详情页通过查询字符串里的 `id` 决定显示什么，跳转用 `assign` 保留后退记录。
- 练习 2：`returnUrl` 用 URLSearchParams 编码（路径里的 `/` 被编码成 `%2F`）；用 `replace` 让本页从历史记录里消失。登录页拿到 returnUrl 后跳回来的部分本练习不要求（第 34 章的登录页没有写这一步）。

实测：未登录时打开本页，地址变为 `http://localhost:5080/ch34/?returnUrl=%2Fch35%2Fanswers%2Fgoto.html`；登录后打开本页，点主机 B 跳到 `http://localhost:5080/ch35/detail.html?id=2`，显示 `主机 B：52000 元`；按后退回到 `/ch35/answers/goto.html`。
