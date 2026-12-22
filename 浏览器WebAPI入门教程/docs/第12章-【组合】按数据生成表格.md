# 第 12 章 【组合】按数据生成表格

## 这一章解决什么问题

第 1 章练习 2 遇到过：页面上显示的价格和 JS 变量里的价格不同步，恢复原价后再涨价算错了。第 4–11 章是直接改页面上的元素，功能一多，「页面上显示的」和「代码里记着的」就会对不上：删了一行，合计没更新；排了序，编号乱了。这一章换一种组织方式：**数据只放在 JS 数组里，表格完全由数据生成；任何操作都只改数据，然后整块重新生成表格。**

本章是组合章，不引入新的 Web API，用的都是前面学过的 `createElement`、`append`、`replaceChildren`、`textContent`、`dataset`。

## 开始之前

- 上一章你已经会了：`closest`、`children`、兄弟元素。
- 第 10 章的 `createRow`（数据 → 一行元素）、`replaceChildren`（整体替换）。
- 本章文件放在 `wwwroot\ch12\`，打开 `http://localhost:5080/ch12/`。

---

## 12.1 两种做法对比

### 🖼 图解

```mermaid
graph TB
  A1["做法一：直接改页面<br/>点删除 → tr.remove()"] -.-> B1["合计、编号、其他地方<br/>都要记得一起改"]
  A2["做法二：改数据再生成<br/>点删除 → 从数组里删掉"] -.-> B2["调用 render()<br/>表格、合计全部按数据重新生成"]
```

用一张示意图看清楚两种做法：

![数据驱动渲染和直接改页面的对比](images/ch12-03-数据驱动渲染.png)

| 对比 | 直接改页面 | 改数据 + render |
|---|---|---|
| 数据在哪 | 散在页面的各个元素里，要用时从 textContent 读回来 | 只在一个数组里 |
| 删一行 | 删 tr，还要记得改合计、改计数 | 从数组删掉，调 render |
| 排序、筛选 | 要搬动页面上的元素 | 对数组排序、筛选，调 render |
| 出错的可能 | 漏改一处就不同步 | 页面永远等于数据的样子 |

第二种做法里，`render` 是唯一一个改表格的地方。以后学 React、Vue，它们的核心思路也是这样：数据变了，页面跟着重新生成，只是它们会自动算出最少要改哪些元素。

---

## 12.2 完整代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch12\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 12 章 按数据生成表格</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品价格</h1>

  <p>
    名称：<input id="name" value="彩超 E">
    分类：<input id="category" value="主机" size="6">
    价格：<input id="price" type="number" value="260000">
    <button id="add">新增</button>
  </p>
  <p>
    <button id="raise">全部涨价 5%</button>
    <button id="sort">按价格从低到高</button>
  </p>

  <table>
    <thead>
      <tr><th>编码</th><th>名称</th><th>分类</th><th>价格</th><th>操作</th></tr>
    </thead>
    <tbody id="rows"></tbody>
  </table>

  <p id="summary"></p>
</body>
</html>
```

注意 `<tbody id="rows"></tbody>` 是空的，表格内容全部由 JS 生成。

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch12\style.css */
table { border-collapse: collapse; }
th, td { border: 1px solid #ccc; padding: 4px 10px; }
td.num { text-align: right; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch12\app.js

// 1. 数据：页面上显示的一切都来自这个数组。改页面 = 改数组 + 调用 render
const products = [
  { id: 1, code: 'P001', name: '探头 A', category: '探头', price: 3800 },
  { id: 2, code: 'H001', name: '主机 B', category: '主机', price: 52000 },
  { id: 3, code: 'C001', name: '耗材 C', category: '耗材', price: 120 },
];
let nextId = 4;

const tbody = document.querySelector('#rows');
const summary = document.querySelector('#summary');

// 2. 一个产品 → 一行 tr（和第 10 章的 createRow 一样，只是参数换成整个产品对象）
function createRow(product) {
  const tr = document.createElement('tr');
  tr.dataset.id = product.id;

  for (const text of [product.code, product.name, product.category]) {
    const td = document.createElement('td');
    td.textContent = text;
    tr.append(td);
  }

  const priceCell = document.createElement('td');
  priceCell.className = 'num';
  priceCell.textContent = product.price.toLocaleString('zh-CN');
  tr.append(priceCell);

  const deleteBtn = document.createElement('button');
  deleteBtn.textContent = '删除';
  deleteBtn.addEventListener('click', () => {
    // 删的是数据，不是直接删这一行；删完重新生成整个表格
    const index = products.findIndex((p) => p.id === product.id);
    products.splice(index, 1);
    render();
  });
  const actionCell = document.createElement('td');
  actionCell.append(deleteBtn);
  tr.append(actionCell);

  return tr;
}

// 3. render：按当前数据整块重新生成表格和汇总
function render() {
  const rows = products.map((product) => createRow(product));
  tbody.replaceChildren(...rows);

  let total = 0;
  for (const product of products) {
    total = total + product.price;
  }
  summary.textContent = '共 ' + products.length + ' 种，价格合计 ' + total.toLocaleString('zh-CN') + ' 元';
}

document.querySelector('#add').addEventListener('click', () => {
  products.push({
    id: nextId,
    code: 'N' + String(nextId).padStart(3, '0'),
    name: document.querySelector('#name').value,
    category: document.querySelector('#category').value,
    price: Number(document.querySelector('#price').value),
  });
  nextId = nextId + 1;
  render();
});

document.querySelector('#raise').addEventListener('click', () => {
  for (const product of products) {
    product.price = Math.round(product.price * 1.05);
  }
  render();
});

document.querySelector('#sort').addEventListener('click', () => {
  // sort 会直接改变数组的顺序；比较函数返回负数表示 a 排在 b 前面
  products.sort((a, b) => a.price - b.price);
  render();
});

render();
```

### 代码里用到的数组方法

这些是 JS 语言自带的，不是 Web API，但做数据驱动的页面天天要用：

| 写法 | 作用 | 本章用在哪 |
|---|---|---|
| `数组.push(新元素)` | 加到数组末尾 | 新增 |
| `数组.findIndex((p) => 条件)` | 找到第一个符合条件的元素的**下标**，找不到返回 `-1`（实测） | 删除时找到要删的那一个 |
| `数组.splice(下标, 1)` | 从下标处删掉 1 个元素，直接改变原数组 | 删除 |
| `数组.map((p) => ...)` | 每个元素变成另一个值（第 5 章） | 产品 → tr |
| `数组.sort((a, b) => a.price - b.price)` | 按比较函数排序，直接改变原数组 | 排序 |
| `函数(...数组)` | 展开：把数组里的元素逐个当作参数传进去 | `tbody.replaceChildren(...rows)` 等于 `replaceChildren(rows[0], rows[1], ...)` |
| `String(4).padStart(3, '0')` | 左边补 0 补到 3 位，得到 `'004'` | 新编码 N004 |

---

## 12.3 🔍 拆解运行结果

打开页面，表格由 `render()` 生成：

![打开页面](images/ch12-01-打开页面.png)

依次做下面的操作，实测每一步后表格和汇总：

| 操作 | 表格（名称：价格） | 汇总 |
|---|---|---|
| 打开页面 | 探头 A 3,800；主机 B 52,000；耗材 C 120 | 共 3 种，价格合计 55,920 元 |
| 点「新增」 | 多一行 N004 彩超 E 260,000 | 共 4 种，价格合计 315,920 元 |
| 删除主机 B | 探头 A、耗材 C、彩超 E | 共 3 种，价格合计 263,920 元 |
| 全部涨价 5% | 探头 A 3,990；耗材 C 126；彩超 E 273,000 | 共 3 种，价格合计 277,116 元 |
| 按价格排序 | 耗材 C 126；探头 A 3,990；彩超 E 273,000 | 不变 |

![新增、删除、涨价、排序之后](images/ch12-02-新增删除涨价排序后.png)

每个按钮的代码都只做两件事：**改 `products` 数组，调用 `render()`**。合计从来没有单独改过，却一直是对的，因为它每次都是从数据重新算出来的。

### 删除按钮怎么知道删哪一个

`createRow(product)` 里给删除按钮绑定点击事件时，函数里用到了参数 `product`。每一行的按钮记住的是**自己那一行的产品对象**，点击时用 `product.id` 去数组里找到下标再删除。不需要从页面上读文字，也不需要第 11 章的 `closest`。

### 排序的比较函数

`sort((a, b) => a.price - b.price)`：sort 每次拿两个元素 a、b 来比，函数返回负数表示 a 排前面，正数表示 b 排前面。`a.price - b.price` 在 a 便宜时是负数，所以是从低到高。从高到低写 `b.price - a.price`。

不传比较函数时，sort 把元素当成**字符串**比较。实测 `[10, 9, 100].sort()` 得到 `10,100,9`；加上比较函数 `[10, 9, 100].sort((x, y) => x - y)` 才是 `9,10,100`。

---

## 12.4 改坏一处试试

**实验 1：改了数据，忘了 render**。把「全部涨价 5%」里的 `render();` 删掉。实测：

| 操作 | 页面 |
|---|---|
| 点「全部涨价 5%」 | 没有任何变化，仍是 3,800、52,000、120，合计 55,920 |
| 再点「按价格排序」 | 突然显示 126、3,990、54,600，合计 58,716 |

数据其实已经变了，只是页面没有重新生成。等下一次别的操作调用 render，涨价的结果才「冒出来」。**改了数据就要 render**。

**实验 2：直接删页面上的行，不改数据**。把删除按钮的代码换成第 10 章的 `tr.remove();`。实测：

| 操作 | 页面 |
|---|---|
| 删除主机 B | 主机 B 不见了，但汇总仍是「共 3 种，价格合计 55,920 元」 |
| 再点「按价格排序」 | 主机 B 又回来了 |

页面和数据不同步，下一次 render 时按数据重新生成，被删的行就复活了。**一旦采用「数据 + render」，就不要再绕过数据直接改页面。**

---

## 12.5 什么时候不该整块重新生成

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 几千行以上的大表格，频繁变化 | 每次全部重建，页面会卡 | 后端分页，每次只显示一页（第 40 章）；或者只改变化的那一行 |
| 行里有用户正在填写的输入框 | render 会用新建的输入框替换旧的，用户打了一半的内容和光标位置都会丢 | 用户输入时只改数据不 render，或者先把输入框的值存进数据再 render |
| 页面上只有一两处会变 | 为此专门写数据和 render 是过度设计 | 直接改元素（第 7–9 章） |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 点了按钮页面没变化，下一次操作时才一起变 | 改了数据忘了调用 `render()`（实测） | 每个改数据的地方最后都调用 `render()` |
| 删掉的行过一会儿又出现了 | 直接删了页面元素，数组里还在（实测） | 删除改为从数组删，再 render |
| 数字排序结果是 10、100、9 | `sort()` 不传比较函数时按字符串比较（实测） | `sort((a, b) => a.price - b.price)` |
| `replaceChildren(rows)` 后表格变成一串 `[object HTMLTableRowElement],[object ...]` 文字 | 传的是数组本身，被当成字符串放了进去（实测） | 写 `replaceChildren(...rows)` |
| 新增的价格计算时变成拼接 | 存进数据的是输入框的字符串 | 存入数据前就 `Number(...)` 转好 |

## 🎯 动手练习

新建 `answers\filter.html`（内容如下）和 `answers\filter.js`，数据用下面这三条：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch12\answers\filter.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 12 章 练习：筛选和单行涨价</title>
  <link rel="stylesheet" href="../style.css">
  <script type="module" src="filter.js"></script>
</head>
<body>
  <h1>产品价格</h1>
  <p>
    <button id="onlyProbe">只看探头</button>
    <button id="showAll">显示全部</button>
  </p>
  <table>
    <thead>
      <tr><th>名称</th><th>分类</th><th>价格</th><th>操作</th></tr>
    </thead>
    <tbody id="rows"></tbody>
  </table>
  <p id="summary"></p>
</body>
</html>
```

```js
const products = [
  { id: 1, name: '探头 A', category: '探头', price: 3800 },
  { id: 2, name: '主机 B', category: '主机', price: 52000 },
  { id: 3, name: '探头 D', category: '探头', price: 6500 },
];
```

**练习 1：筛选**

点「只看探头」只显示分类为探头的行，点「显示全部」恢复。下方显示 `显示 X / 共 Y 种`。

验收标准：点「只看探头」后只剩探头 A、探头 D 两行，显示 `显示 2 / 共 3 种`；点「显示全部」三行都回来。筛选**不能删除数组里的数据**。

**练习 2：单行涨价**

每行有一个「涨价 10%」按钮，只给这一行的产品涨价。

验收标准：在「只看探头」状态下点探头 D 的「涨价 10%」，价格变成 7,150，仍然只显示探头；再点「显示全部」，主机 B 仍是 52,000，探头 D 是 7,150。

提示：筛选条件也存成一个变量，render 时用 `filter` 选出要显示的产品。

卡住了看文末参考答案。

## 📌 一句话总结

数据只放在数组里，所有操作都是改数组再 render，页面永远和数据一致。

## 下一章

第一部分 DOM 学完了。按钮的 `addEventListener` 已经照抄了十几章，第 13 章正式讲事件：监听函数怎么写、事件对象里有什么、怎么取消监听。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch12\answers\filter.js
const products = [
  { id: 1, name: '探头 A', category: '探头', price: 3800 },
  { id: 2, name: '主机 B', category: '主机', price: 52000 },
  { id: 3, name: '探头 D', category: '探头', price: 6500 },
];

// 筛选条件也是数据：'' 表示全部
let category = '';

const tbody = document.querySelector('#rows');

function createRow(product) {
  const tr = document.createElement('tr');
  for (const text of [product.name, product.category, product.price.toLocaleString('zh-CN')]) {
    const td = document.createElement('td');
    td.textContent = text;
    tr.append(td);
  }

  // 练习 2：单行涨价，改的是这个产品对象本身
  const raiseBtn = document.createElement('button');
  raiseBtn.textContent = '涨价 10%';
  raiseBtn.addEventListener('click', () => {
    product.price = Math.round(product.price * 1.1);
    render();
  });
  const td = document.createElement('td');
  td.append(raiseBtn);
  tr.append(td);
  return tr;
}

function render() {
  // 练习 1：筛选只影响“显示哪些”，不删除数组里的数据
  const visible = category === '' ? products : products.filter((p) => p.category === category);
  tbody.replaceChildren(...visible.map((p) => createRow(p)));
  document.querySelector('#summary').textContent = '显示 ' + visible.length + ' / 共 ' + products.length + ' 种';
}

document.querySelector('#onlyProbe').addEventListener('click', () => {
  category = '探头';
  render();
});
document.querySelector('#showAll').addEventListener('click', () => {
  category = '';
  render();
});

render();
```

思路：筛选条件 `category` 和产品数组一样是「数据」，render 根据两者决定显示什么。`filter` 返回新数组，原来的 `products` 不变，所以「显示全部」时数据都还在。涨价改的是 `product` 对象本身，筛选出来的数组和原数组里放的是同一个对象，所以两边看到的价格一致。

实测：只看探头后显示探头 A、探头 D 和 `显示 2 / 共 3 种`；点探头 D 涨价后为 7,150；显示全部后三行依次为 3,800、52,000、7,150。
