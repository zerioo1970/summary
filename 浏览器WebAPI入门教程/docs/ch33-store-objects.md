# 第 33 章 存对象

## 这一章解决什么问题

查询页要「记住上次的查询条件」：名称、分类、最低价、是否只看便宜的，一共四项。上一章说过 localStorage 只能存字符串，直接存对象会变成 `[object Object]`。这一章用 JSON 把对象转成字符串再存，读出来再转回对象。更重要的是**读的时候要防备意外**：数据可能被用户在开发者工具里改坏了，可能是旧版本页面存的、缺了新加的字段。读取出错时页面不能白屏，要退回默认值继续工作。

## 开始之前

- 第 32 章：`setItem`、`getItem`，只能存字符串，按来源隔离。
- 第 23 章：JSON 的格式；第 27 章：`JSON.stringify` 和 `{ ...data }`。
- 第 31 章：`wwwroot\js\api.js`。本章再写一个共用模块 `wwwroot\js\storage.js`。
- 本章文件放在 `wwwroot\ch33\`，打开 `http://localhost:5080/ch33/`。

---

## 33.1 JSON.stringify 和 JSON.parse

### 白话定义

| 方法 | 作用 |
|---|---|
| `JSON.stringify(值)` | JS 的对象、数组、数字等 → JSON 字符串 |
| `JSON.parse(字符串)` | JSON 字符串 → JS 的值；字符串不是合法 JSON 时**抛出 SyntaxError** |

存：`localStorage.setItem(键, JSON.stringify(对象))`；取：`JSON.parse(localStorage.getItem(键))`。

### 🔍 JSON 能表示什么、不能表示什么

在 Console 里运行（实测）：

```js
JSON.stringify({ name: '探头 A', price: 3800, onSale: true, tags: ['新品'], note: undefined, at: new Date(Date.UTC(2026, 11, 15, 8, 0, 0)), bad: NaN })
```

结果：

```text
{"name":"探头 A","price":3800,"onSale":true,"tags":["新品"],"at":"2026-12-15T08:00:00.000Z","bad":null}
```

| 原来的值 | 转成 JSON 后 | 再 parse 回来 |
|---|---|---|
| 字符串、数字、`true` / `false`、数组、对象 | 原样保留 | 原样 |
| `undefined`（`note`） | **整个属性不见了** | 实测 `'note' in 结果` 为 `false` |
| `Date` 日期对象（`at`） | 变成字符串 `"2026-12-15T08:00:00.000Z"` | 是**字符串**，不是日期，要用就 `new Date(字符串)` |
| `NaN`（`bad`） | `null` | `null` |

![存进去和取出来](images/ch33-02-存进去和取出来.png)

所以要存进 localStorage 的对象，尽量只放字符串、数字、布尔值和数组。

另外 `JSON.stringify(对象, null, 2)` 会分行缩进，方便阅读（第 18 章用过）。

---

## 33.2 安全地读取：storage.js

### 白话定义

`JSON.parse` 遇到坏数据会抛错，如果不处理，脚本就停在那里，整个页面都不工作。读取设置时要考虑四种情况：

| 情况 | 例子 | 处理 |
|---|---|---|
| 没存过 | `getItem` 返回 `null` | 用默认值 |
| 不是合法 JSON | 用户在开发者工具里改成了 `{keyword:探头` | try / catch，用默认值 |
| 是合法 JSON 但不是对象 | `123`、`null` | 判断类型，用默认值 |
| 是对象但缺字段 | 旧版本只存了 `keyword`，新版本多了 `onlyCheap` | 默认值和存的值**合并** |

### 💻 最小可运行代码

在 `wwwroot\js` 下新建 `storage.js`：

```js
// D:\webapi-study\WebApiStudy\wwwroot\js\storage.js
// 在 localStorage 里存取对象。读的时候任何问题（没存过、被改坏、少了字段）都回退到默认值，绝不报错

// 存：对象 → JSON 字符串
export function saveJson(key, value) {
  try {
    localStorage.setItem(key, JSON.stringify(value));
  } catch (error) {
    // 容量满了等情况：设置存不下不影响页面使用，记一条日志就行
    console.warn('保存失败：', key, error.message);
  }
}

// 取：JSON 字符串 → 对象，并用默认值补齐缺少的字段
export function loadJson(key, defaults) {
  const text = localStorage.getItem(key);
  if (text === null) {
    return { ...defaults };                 // 从来没存过
  }
  try {
    const saved = JSON.parse(text);
    // 存的不是对象（被手动改成了数字、数组等），当成没存过
    if (typeof saved !== 'object' || saved === null || Array.isArray(saved)) {
      return { ...defaults };
    }
    // 先放默认值，再用存的值覆盖：旧版本存的数据缺了新字段，也会有默认值
    return { ...defaults, ...saved };
  } catch (error) {
    console.warn('读取失败，使用默认值：', key, error.message);
    return { ...defaults };
  }
}
```

**展开合并** `{ ...defaults, ...saved }`：先把 defaults 的所有属性放进新对象，再放 saved 的，**同名的后面覆盖前面**。实测：

| 写法 | 结果 |
|---|---|
| `{ ...{ a: 1, b: 2 }, ...{ b: 20, c: 30 } }` | `{"a":1,"b":20,"c":30}` |
| 反过来 `{ ...{ b: 20, c: 30 }, ...{ a: 1, b: 2 } }` | `{"b":2,"c":30,"a":1}`：顺序反了，b 被默认值覆盖 |

所以默认值一定写在前面。

![loadJson 的几种情况](images/ch33-03-loadJson的四种情况.png)

`return { ...defaults }` 而不是 `return defaults`：返回一个**副本**，调用者修改它时不会改掉默认值本身。注意展开只复制一层：实测对象里嵌套的对象（`{ x: { y: 1 } }`）展开后，改副本的 `x.y` 原对象也跟着变了。本章的设置都只有一层，不受影响。

---

## 33.3 记住上次的查询条件

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch33\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 33 章 存对象</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品查询（记住上次的条件）</h1>
  <form id="search">
    名称：<input name="keyword">
    分类：
    <select name="category">
      <option value="">全部</option>
      <option value="探头">探头</option>
      <option value="主机">主机</option>
    </select>
    最低价：<input name="minPrice" type="number" size="8">
    <label><input name="onlyCheap" type="checkbox"> 只看 1 万以下</label>
    <button>查询</button>
  </form>
  <p>已保存的条件：<code id="saved"></code></p>
  <ul id="list"></ul>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch33\app.js
import { api } from '/js/api.js';
import { saveJson, loadJson } from '/js/storage.js';

const KEY = 'ch33.query';            // 键名带上页面前缀，避免和别的页面撞名
const defaults = { keyword: '', category: '', minPrice: '', onlyCheap: false };
const form = document.querySelector('#search');

// 对象 → 表单
function fillForm(query) {
  form.elements.keyword.value = query.keyword;
  form.elements.category.value = query.category;
  form.elements.minPrice.value = query.minPrice;
  form.elements.onlyCheap.checked = query.onlyCheap;
}

// 表单 → 对象
function readForm() {
  return {
    keyword: form.elements.keyword.value.trim(),
    category: form.elements.category.value,
    minPrice: form.elements.minPrice.value,
    onlyCheap: form.elements.onlyCheap.checked,
  };
}

async function search(query) {
  const params = new URLSearchParams();
  for (const name of ['keyword', 'category', 'minPrice']) {
    if (query[name] !== '') {
      params.set(name, query[name]);
    }
  }
  const products = await api('/api/products?' + params);
  const rows = query.onlyCheap ? products.filter((p) => p.price < 10000) : products;
  document.querySelector('#list').replaceChildren(...rows.map((p) => {
    const li = document.createElement('li');
    li.textContent = p.name + '：' + p.price + ' 元';
    return li;
  }));
}

form.addEventListener('submit', async (event) => {
  event.preventDefault();
  const query = readForm();
  saveJson(KEY, query);
  document.querySelector('#saved').textContent = localStorage.getItem(KEY);
  await search(query);
});

// 页面打开：读出上次的条件，填回表单并查询
const last = loadJson(KEY, defaults);
fillForm(last);
document.querySelector('#saved').textContent = localStorage.getItem(KEY) ?? '（没有）';
search(last);
```

`import` 可以写多行，从两个模块分别导入；`import { saveJson, loadJson }` 一次导入两个函数。

### 🔍 拆解运行结果

第一次打开，实测：已保存的条件显示 `（没有）`，列出全部 5 个产品。

名称填「探头」、勾上「只看 1 万以下」，点「查询」。实测：

```text
已保存的条件：{"keyword":"探头","category":"","minPrice":"","onlyCheap":true}
```

列表是「探头 A：3800 元；探头 D：6500 元」。按 F5 刷新，名称仍是「探头」、复选框仍勾着，列表相同：

![刷新后条件还在](images/ch33-01-刷新后条件还在.png)

### 改坏一处试试：把存的数据改坏

在 Console 里用 `localStorage.setItem('ch33.query', 值)` 改掉存的内容，再刷新。实测：

| 改成 | Console | 表单 | 列表 |
|---|---|---|---|
| `{keyword:探头`（不是合法 JSON） | 警告 `读取失败，使用默认值： ch33.query Expected property name or '}' in JSON at position 1 (line 1 column 2)` | 全空 | 全部 5 个 |
| `123` | 无 | 全空 | 全部 5 个 |
| `null` | 无 | 全空 | 全部 5 个 |
| `{"keyword":"主机"}`（旧版本，缺字段） | 无 | 名称「主机」，其他为默认值 | 主机 B |

每种情况页面都照常工作。如果直接写 `JSON.parse(localStorage.getItem(KEY))` 不做处理：坏 JSON 时脚本报错停止；`null` 时得到 `null`，读 `.keyword` 报 `Cannot read properties of null`；旧版本数据时 `onlyCheap` 是 `undefined`，赋给 `checked` 虽然不报错，但别的字段可能就会出问题。

**从 localStorage 读出的东西，要当成「可能是任何东西」来对待**，就像对待用户的输入一样。

### 业务场景

查询条件、表格列的显示设置（练习）、表格列宽、最近使用过的产品列表。

### 什么时候不该存进 localStorage

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 换一台电脑也要保留的设置 | localStorage 只在本机本浏览器 | 存到后端的用户设置表 |
| 页面结构大改、旧数据已经完全不适用 | 合并默认值也救不回来 | 换一个新的键名（例如 `ch33.query.v2`），旧的忽略或删除 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 读出来是 `[object Object]` | 存之前没有 `JSON.stringify` | `setItem(键, JSON.stringify(对象))` |
| 页面打开就报 `SyntaxError ... is not valid JSON`，整页不工作 | 存的数据被改坏了，parse 没有 try / catch（实测） | 用 `loadJson`，出错退回默认值 |
| `JSON.parse(undefined)` 报 `"undefined" is not valid JSON` | 传进去的不是字符串（实测） | 先判断 getItem 是否为 null |
| 新版本加了字段，老用户打开后这个字段是 undefined | 旧数据里没有这个字段 | `{ ...defaults, ...saved }` 合并（实测补上了） |
| 存的日期读回来不能调用 `getFullYear()` | JSON 把日期变成了字符串（实测） | `new Date(读出的字符串)` |
| 不同页面的设置互相覆盖 | 用了同一个键名，如 `query` | 键名加页面前缀，如 `ch33.query` |

## 🎯 动手练习

新建 `answers\columns.html`，内容如下；再写 `answers\columns.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch33\answers\columns.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 33 章 练习：记住显示哪些列</title>
  <script type="module" src="columns.js"></script>
</head>
<body>
  <h1>选择要显示的列</h1>
  <p id="checks"></p>
  <table border="1">
    <thead><tr id="head"></tr></thead>
    <tbody><tr id="row"></tr></tbody>
  </table>
</body>
</html>
```

四列是：编码 `code`、名称 `name`、分类 `category`、价格 `price`，示例数据 `{ code: 'P001', name: '探头 A', category: '探头', price: 3800 }`。

**练习 1：选择显示哪些列**

为四列各生成一个复选框（默认全勾），勾选状态决定表格显示哪些列。

**练习 2：记住选择**

用 `storage.js` 的 `saveJson` / `loadJson` 把每一列的勾选状态存成一个对象，刷新后保持。

验收标准：打开时表头是 `编码,名称,分类,价格`；取消「分类」和「编码」后表头是 `名称,价格`，localStorage 里存的是 `{"code":false,"name":true,"category":false,"price":true}`；刷新后表头仍是 `名称,价格`。

卡住了看文末参考答案。

## 📌 一句话总结

对象 JSON.stringify 后再存；读取时 try/catch、检查类型、和默认值合并，出错就用默认值。

## 下一章

localStorage 只在浏览器里，后端看不到。登录状态这类后端需要知道的信息存在哪？第 34 章讲 cookie：它会随每个请求自动发给后端，而且可以设置成 JS 读不到。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch33\answers\columns.js
import { saveJson, loadJson } from '/js/storage.js';

const KEY = 'ch33.columns';
const all = [
  { name: 'code', title: '编码' },
  { name: 'name', title: '名称' },
  { name: 'category', title: '分类' },
  { name: 'price', title: '价格' },
];
const sample = { code: 'P001', name: '探头 A', category: '探头', price: 3800 };

// 练习 1：设置是一个对象，每一列显示还是隐藏
const settings = loadJson(KEY, { code: true, name: true, category: true, price: true });

function render() {
  const visible = all.filter((c) => settings[c.name]);
  document.querySelector('#head').replaceChildren(...visible.map((c) => {
    const th = document.createElement('th');
    th.textContent = c.title;
    return th;
  }));
  document.querySelector('#row').replaceChildren(...visible.map((c) => {
    const td = document.createElement('td');
    td.textContent = sample[c.name];
    return td;
  }));
}

const checks = document.querySelector('#checks');
for (const c of all) {
  const label = document.createElement('label');
  const box = document.createElement('input');
  box.type = 'checkbox';
  box.checked = settings[c.name];
  box.addEventListener('change', () => {
    settings[c.name] = box.checked;
    saveJson(KEY, settings);
    render();
  });
  label.append(box, c.title, ' ');
  checks.append(label);
}
render();
```

思路：设置是 `{ 列名: 是否显示 }` 的对象，`loadJson` 读出（没有时全为 true）；每个复选框改变时更新对象、`saveJson` 存起来、`render` 重新生成表头和数据行（第 12 章的思路）。

实测：打开时表头 `编码,名称,分类,价格`；取消「分类」和「编码」后为 `名称,价格`，存的是 `{"code":false,"name":true,"category":false,"price":true}`；刷新后仍为 `名称,价格`。
