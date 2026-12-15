# 第 16 章 事件委托

## 这一章解决什么问题

第 12 章的表格，每次 render 都要给每一行的每个按钮各登记一个监听：100 行、每行 2 个按钮，就是 200 个监听函数，render 一次全部重新登记一遍。如果某处新建了行却忘了登记，那一行的按钮就点不动。这一章利用上一章的冒泡：**只在表格（tbody）上登记一个监听**，按钮的点击冒泡上来后，在这里判断点的是哪一行的哪个按钮。这种写法叫事件委托，是表格、列表类页面的标准写法。

## 开始之前

- 上一章你已经会了：事件从被点的元素往上冒泡；`event.target` 是实际点到的元素。
- 第 11 章的 `closest`，第 9 章的 `dataset`，第 12 章的「数据 + render」。
- 本章文件放在 `wwwroot\ch16\`，打开 `http://localhost:5080/ch16/`。

---

## 16.1 把监听登记在上级容器上

### 白话定义

**事件委托**（event delegation）：不给每个子元素登记监听，而是在它们共同的**上级容器**上登记一个。子元素上发生的事件冒泡到容器，容器的监听用 `event.target.closest(选择器)` 找出是哪个子元素触发的，再做相应处理。

### 🖼 图解

```mermaid
graph TB
  A["用户点第 2 行的「删除」"] --> B["click 从 button 冒泡到 tbody"]
  B --> C["tbody 的监听运行<br/>event.target.closest('button[data-action]')"]
  C --> D["找到按钮：data-action = delete<br/>btn.closest('tr').dataset.id = 2"]
  D --> E["从数组里删掉 id 为 2 的产品<br/>render()"]
```

下图是本节代码的结构：

![事件委托的结构](images/ch16-02-事件委托.png)

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch16\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 16 章 事件委托</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品价格</h1>
  <p>
    名称：<input id="name" value="彩超 E">
    价格：<input id="price" type="number" value="260000">
    <button id="add">新增</button>
  </p>

  <table>
    <thead>
      <tr><th>名称</th><th>价格</th><th>操作</th></tr>
    </thead>
    <tbody id="rows"></tbody>
  </table>
  <p id="message"></p>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch16\style.css */
table { border-collapse: collapse; }
th, td { border: 1px solid #ccc; padding: 4px 10px; }
td.num { text-align: right; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch16\app.js
const products = [
  { id: 1, name: '探头 A', price: 3800 },
  { id: 2, name: '主机 B', price: 52000 },
  { id: 3, name: '耗材 C', price: 120 },
];
let nextId = 4;

const tbody = document.querySelector('#rows');
const message = document.querySelector('#message');

// 建按钮：data-action 写明这个按钮要做什么，监听函数里靠它区分
function createButton(text, action) {
  const btn = document.createElement('button');
  btn.textContent = text;
  btn.dataset.action = action;
  return btn;
}

// 建行时只放数据和按钮，不再给按钮登记监听
function createRow(product) {
  const tr = document.createElement('tr');
  tr.dataset.id = product.id;

  const nameCell = document.createElement('td');
  nameCell.textContent = product.name;
  const priceCell = document.createElement('td');
  priceCell.className = 'num';
  priceCell.textContent = product.price.toLocaleString('zh-CN');
  const actionCell = document.createElement('td');
  actionCell.append(createButton('涨价 10%', 'raise'), ' ', createButton('删除', 'delete'));

  tr.append(nameCell, priceCell, actionCell);
  return tr;
}

function render() {
  tbody.replaceChildren(...products.map((p) => createRow(p)));
}

// 整个表格只登记这一个监听：点击从按钮冒泡到 tbody，在这里统一处理
tbody.addEventListener('click', (event) => {
  // 1. 从实际点到的元素往上找带 data-action 的按钮；点在空白处时找不到，直接返回
  const btn = event.target.closest('button[data-action]');
  if (btn === null) {
    return;
  }

  // 2. 从按钮找到所在的行，再用行上的 data-id 找到数据。dataset 是字符串，要转成数字
  const id = Number(btn.closest('tr').dataset.id);
  const product = products.find((p) => p.id === id);

  // 3. 按 data-action 分别处理
  if (btn.dataset.action === 'raise') {
    product.price = Math.round(product.price * 1.1);
    message.textContent = product.name + ' 涨价到 ' + product.price;
  } else if (btn.dataset.action === 'delete') {
    products.splice(products.indexOf(product), 1);
    message.textContent = '已删除 ' + product.name;
  }
  render();
});

document.querySelector('#add').addEventListener('click', () => {
  products.push({
    id: nextId,
    name: document.querySelector('#name').value,
    price: Number(document.querySelector('#price').value),
  });
  nextId = nextId + 1;
  render();
});

render();
```

新用到的两个数组方法：`products.find((p) => 条件)` 返回第一个符合条件的**元素本身**（找不到返回 `undefined`）；`products.indexOf(product)` 返回这个元素的下标。

### 🔍 拆解运行结果

依次操作，实测：

| 操作 | 表格（名称 价格） | 提示 |
|---|---|---|
| 点探头 A 的「涨价 10%」 | 探头 A 4,180；主机 B 52,000；耗材 C 120 | 探头 A 涨价到 4180 |
| 点「新增」 | 多一行彩超 E 260,000 | （不变） |
| 点**新增的**彩超 E 的「涨价 10%」 | 彩超 E 286,000 | 彩超 E 涨价到 286000 |
| 点主机 B 的「删除」 | 剩探头 A、耗材 C、彩超 E | 已删除 主机 B |
| 点耗材 C 的名称（不是按钮） | 不变 | 不变 |

![几次操作之后](images/ch16-01-操作后.png)

- **新增的行不用额外登记监听就能用**：监听在 tbody 上，tbody 一直在，不管里面的行怎么变。
- 页面上 6 个按钮，只有 tbody 上 1 个点击监听（加上「新增」按钮自己的 1 个）。
- 点名称时，`closest('button[data-action]')` 找不到按钮，返回 `null`，监听直接 return。

### 改坏一处试试：不判断 null

把 `if (btn === null) { return; }` 删掉，点某一行的名称。实测报错：

```text
TypeError: Cannot read properties of null (reading 'closest')
```

委托的监听会收到容器里**所有**的点击，点空白、点文字都会进来。第一步永远是「找不到目标就 return」。

### 业务场景

产品列表、订单明细、审批记录：只要是「数据生成的列表 + 每行有操作按钮」，都用事件委托。

### 什么时候不该用事件委托

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 页面上只有一两个固定的按钮 | 委托多了一层判断，没有好处 | 直接给按钮登记 |
| 事件不冒泡（`focus`、`blur`） | 冒泡不到容器 | 用 `focusin` / `focusout`，或者直接登记 |

---

## 16.2 用 data-action 和 data-id 区分“做什么”和“对谁做”

### 白话定义

委托的监听要回答两个问题：

| 问题 | 怎么回答 | 本章写法 |
|---|---|---|
| 点的是哪种按钮，要做什么？ | 按钮上放 `data-action` | `btn.dataset.action` 是 `'raise'` 或 `'delete'` |
| 对哪一条数据做？ | 行上放 `data-id`，用 id 去数组里找 | `Number(btn.closest('tr').dataset.id)` |

用 `data-action` 而不是按钮文字判断，是因为文字可能会改（「删除」改成「移除」）、可能会翻译成英文，`data-action` 只给代码看，不会变。

### 💻 最小可运行代码

就是监听函数里的第 2、3 步。

### 🔍 拆解运行结果

点探头 A 的「涨价 10%」时：`event.target` 是按钮 → `closest('button[data-action]')` 是按钮自己（第 11 章：closest 包括自己）→ `dataset.action` 是 `'raise'` → `closest('tr').dataset.id` 是 `'1'` → `Number` 后是 `1` → `find` 找到探头 A 对象。

### 改坏一处试试：id 忘了转数字

把 `const id = Number(btn.closest('tr').dataset.id);` 改成不加 `Number`，点「涨价 10%」。实测报错：

```text
TypeError: Cannot read properties of undefined (reading 'price')
```

`dataset.id` 是字符串 `'1'`，数组里的 id 是数字 `1`，`'1' === 1` 不成立，`find` 什么都没找到，返回 `undefined`，读 `.price` 就报错了。第 9 章说过：**dataset 永远是字符串**。

### 什么时候不该用 data-id

数据没有唯一编号时（例如临时添加、还没保存的行），用 id 找不到。要么前端先分配一个临时 id（本章的 `nextId`），要么改用下标，但下标在删除、排序后会变，要格外小心。

---

## 16.3 按钮里有子元素也不怕

### 白话定义

按钮里放了图标 `<button><span>×</span> 删除</button>`，用户点在 span 上，`event.target` 是 span。委托时用 **`event.target.closest('button')`**，从 span 往上找到按钮；不要直接判断 `event.target.dataset.action`。

### 💻 最小可运行代码

练习的待办清单里，`×` 按钮和文字 span 都在 li 里面：

```js
const li = event.target.closest('li');
if (event.target.closest('[data-action="delete"]') !== null) {
  // 点在删除按钮（或它里面的东西）上
} else {
  // 点在这一条的其他地方
}
```

### 🔍 拆解

| 写法 | 点在按钮本身 | 点在按钮里的 span |
|---|---|---|
| `event.target.dataset.action` | `'delete'` | `undefined`（span 上没有 data-action） |
| `event.target.closest('[data-action]').dataset.action` | `'delete'` | `'delete'` |

所以委托的第一步永远是 `closest`，不直接用 target。

### 什么时候不该用宽泛的 closest

容器本身在某个也带 `data-action` 的元素里面时，`closest('[data-action]')` 可能一路找到容器**外面**去。这时再加一个判断：`tbody.contains(btn)`（btn 是不是在 tbody 里面）。本教程的页面结构简单，不会遇到。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 点表格空白处报 `Cannot read properties of null (reading 'closest')` | 没有判断 `closest` 返回 null（实测） | 先 `if (btn === null) return;` |
| 点按钮报 `Cannot read properties of undefined (reading 'price')` | `dataset.id` 是字符串，`find` 用 `===` 和数字比没找到（实测） | `Number(dataset.id)` |
| 点在按钮里的图标上没反应 | 用 `event.target.dataset.action` 判断，target 是图标 | 用 `event.target.closest('[data-action]')` |
| 新加的行按钮没反应（非委托写法） | 新行的按钮没有登记监听 | 用事件委托，监听登记在不会被替换的容器上 |
| 委托监听登记在 tr 上，render 之后失效 | tr 被 render 替换掉了，监听跟着丢了 | 登记在 render 不会替换的容器（tbody）上 |

## 🎯 动手练习

新建下面三个文件中的 html 和 css，`todo.js` 自己写。数据用：

```js
const todos = [
  { id: 1, text: '核对探头 A 报价', done: false },
  { id: 2, text: '联系市第一医院', done: true },
];
```

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch16\answers\todo.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 16 章 练习：待办清单</title>
  <link rel="stylesheet" href="todo.css">
  <script type="module" src="todo.js"></script>
</head>
<body>
  <h1>待办</h1>
  <p>
    <input id="text" placeholder="输入待办">
    <button id="add">添加</button>
  </p>
  <ul id="todos"></ul>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch16\answers\todo.css */
li { cursor: pointer; padding: 2px 0; }
li.done .text { text-decoration: line-through; color: #999; }
```

每一条 li 的结构是：`<li data-id="1"><span class="text">文字</span> <button data-action="delete">×</button></li>`，已完成的 li 加 class `done`。

**练习 1：点击切换完成状态**

点一条待办的文字，在「完成」和「未完成」之间切换。只能在 `#todos` 上登记一个点击监听。

验收标准：点「核对探头 A 报价」后它变成灰色删除线；新添加的待办也能点击切换。

**练习 2：点 × 删除**

点 × 删除这一条（同一个监听里处理）。

验收标准：点「联系市第一医院」的 ×，它被删除，其他条不受影响；点 × 时不会同时切换完成状态。

卡住了看文末参考答案。

## 📌 一句话总结

监听登记在容器上，closest 找到按钮，data-action 定做什么，data-id 定对谁做。

## 下一章

点表单里的「查询」按钮，页面刷新了，地址栏多了一串 `?keyword=...`；点行里的「删除」，行的「查看详情」也被触发了。第 17 章讲怎样阻止浏览器的默认行为，以及阻止冒泡的副作用。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch16\answers\todo.js
const todos = [
  { id: 1, text: '核对探头 A 报价', done: false },
  { id: 2, text: '联系市第一医院', done: true },
];
let nextId = 3;
const list = document.querySelector('#todos');

function render() {
  const items = todos.map((todo) => {
    const li = document.createElement('li');
    li.dataset.id = todo.id;
    li.classList.toggle('done', todo.done);

    const text = document.createElement('span');
    text.className = 'text';
    text.textContent = todo.text;

    const del = document.createElement('button');
    del.textContent = '×';
    del.dataset.action = 'delete';

    li.append(text, ' ', del);
    return li;
  });
  list.replaceChildren(...items);
}

// 一个监听处理两件事：点 × 删除，点这一条的其他地方切换完成状态
list.addEventListener('click', (event) => {
  const li = event.target.closest('li');
  if (li === null) {
    return;
  }
  const todo = todos.find((t) => t.id === Number(li.dataset.id));

  if (event.target.closest('[data-action="delete"]') !== null) {
    todos.splice(todos.indexOf(todo), 1);
  } else {
    todo.done = !todo.done;
  }
  render();
});

document.querySelector('#add').addEventListener('click', () => {
  const input = document.querySelector('#text');
  if (input.value.trim() === '') {
    return;
  }
  todos.push({ id: nextId, text: input.value.trim(), done: false });
  nextId = nextId + 1;
  input.value = '';
  render();
});

render();
```

思路：一个监听先用 `closest('li')` 确定是哪一条（对谁做），再用 `closest('[data-action="delete"]')` 判断是不是点在 × 上（做什么）。删除和切换在 if / else 的两个分支里，所以点 × 不会同时切换。

实测：初始「联系市第一医院」为完成状态；点「核对探头 A 报价」后变成完成；添加「提交主机 B 申请」后点它也能切换；点「联系市第一医院」的 × 后剩下 id 为 1 和 3 的两条，完成状态不变。
