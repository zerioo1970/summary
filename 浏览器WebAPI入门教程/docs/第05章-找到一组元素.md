# 第 5 章 找到一组元素

## 这一章解决什么问题

产品表里所有价格要一起打 9 折，所有名称要列成一行摘要。`querySelector` 只返回第一个，改不到其他行。这一章用 `querySelectorAll` 一次找到全部，再逐个处理；并讲清楚它返回的 NodeList 和数组有什么不同，为什么直接调用 `map` 会报错。

## 开始之前

- 上一章你已经会了：用 CSS 选择器写条件，`querySelector` 返回第一个符合条件的元素，找不到返回 `null`。
- 本章文件放在 `wwwroot\ch05\`，打开 `http://localhost:5080/ch05/`。表格和第 4 章相同。

---

## 5.1 querySelectorAll 和 forEach

### 白话定义

**`document.querySelectorAll(选择器)`** 返回**所有**符合条件的元素，按在页面里出现的顺序放在一个 **NodeList**（节点列表）里。用 `.length` 看个数，用 `[下标]` 取某一个，用 `forEach` 或 `for...of` 逐个处理。一个都没找到时，返回的是**空列表**（长度 0），不是 `null`。

### 🖼 图解

```mermaid
graph TB
  A["querySelectorAll('.price')"] --> B["NodeList（长度 3）<br/>[0] 3800 的 td<br/>[1] 52000 的 td<br/>[2] 120 的 td"]
  B --> C["forEach / for...of<br/>每个元素执行一次"]
  C --> D["每个 td 的文字改成<br/>打折后的价格"]
```

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch05\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 5 章 找到一组元素</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品价格</h1>
  <button id="discount">全部打 9 折</button>

  <table id="products">
    <thead>
      <tr><th>编码</th><th>名称</th><th>分类</th><th>价格</th></tr>
    </thead>
    <tbody>
      <tr data-code="P001"><td>P001</td><td class="name">探头 A</td><td>探头</td><td class="price">3800</td></tr>
      <tr data-code="H001" class="discontinued"><td>H001</td><td class="name">主机 B</td><td>主机</td><td class="price">52000</td></tr>
      <tr data-code="C001"><td>C001</td><td class="name">耗材 C</td><td>耗材</td><td class="price">120</td></tr>
    </tbody>
  </table>

  <p id="summary"></p>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch05\app.js
// querySelectorAll 返回所有符合条件的元素，放在一个 NodeList 里
const priceCells = document.querySelectorAll('.price');
console.log('找到几个：', priceCells.length);
console.log('第一个：', priceCells[0].textContent);

// 用 forEach 逐个处理：函数会被调用 3 次，每次传入一个元素
priceCells.forEach(function (cell) {
  console.log('价格：', cell.textContent);
});

// 点按钮：所有价格打 9 折
const discountBtn = document.querySelector('#discount');
discountBtn.addEventListener('click', function () {
  // 每次点击都重新找，拿到的是页面当前的元素
  const cells = document.querySelectorAll('.price');
  for (const cell of cells) {
    // textContent 是字符串，要先用 Number 转成数字再计算
    const price = Number(cell.textContent);
    cell.textContent = Math.round(price * 0.9);
  }
  showSummary();
});

// NodeList 没有 map、filter，先用 Array.from 转成数组
function showSummary() {
  const names = Array.from(document.querySelectorAll('.name')).map((cell) => cell.textContent);
  document.querySelector('#summary').textContent = '共 ' + names.length + ' 种：' + names.join('、');
}

showSummary();
```

### 🔍 拆解运行结果

打开页面，实测 Console：

```text
找到几个： 3
第一个： 3800
价格： 3800
价格： 52000
价格： 120
```

![打折前的页面](images/ch05-01-打折前.png)

点两次「全部打 9 折」，实测每次点击后的价格：

| 时机 | 探头 A | 主机 B | 耗材 C |
|---|---|---|---|
| 打开页面 | 3800 | 52000 | 120 |
| 点第 1 次 | 3420 | 46800 | 108 |
| 点第 2 次 | 3078 | 42120 | 97 |

![打折两次后](images/ch05-02-打折两次后.png)

两种遍历写法：

| 写法 | 例子 | 说明 |
|---|---|---|
| `forEach(函数)` | `priceCells.forEach(function (cell) { ... })` | 列表里有几个元素，函数就被调用几次，每次把当前元素传进来 |
| `for...of` | `for (const cell of cells) { ... }` | 和普通循环一样写，可以用 `break` 中途停止（`forEach` 不能） |

**为什么在点击时重新找一次？** 第 3 行的 `priceCells` 是页面打开时找到的。本章的表格行不会增减，用它也可以；但从第 10 章开始会增删行，养成「要用时再找」的习惯，拿到的总是页面当前的元素。

### 改坏一处试试

**实验 1：忘了转数字**。在 Console 里输入（实测结果写在后面）：

```js
// 在 ch05 页面的 Console 里输入
document.querySelector('.price').textContent + 1          // '30781'（点了两次打折后，价格是 3078）
Number(document.querySelector('.price').textContent) + 1  // 3079
```

`textContent` 永远是字符串，字符串 `+` 数字是拼接，不是相加。所以计算前要先 `Number(...)` 转成数字。还有两个转换结果要注意（实测）：

| 输入 | 结果 | 说明 |
|---|---|---|
| `Number('3,800')` | `NaN` | 带千分位逗号就转不了。`NaN` 意思是「不是数字」（Not a Number），拿它计算结果还是 `NaN` |
| `Number('')` | `0` | 空字符串转成 0，不会报错，空价格会被当成 0 元 |

**实验 2：找不到元素**。

```js
// 在 ch05 页面的 Console 里输入
document.querySelectorAll('.none').length   // 0
document.querySelector('.none')             // null
```

`querySelectorAll` 找不到时返回空列表，`forEach` 一次也不执行，不会报错。`querySelector` 找不到时返回 `null`。

### 业务场景

报价单上把所有明细行的单价统一上调 5%；审批列表里，把所有「已驳回」的行标成红色（第 8 章学改样式）。

### 什么时候不该用 querySelectorAll

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 页面上只有一个这样的元素 | 返回列表后还要写 `[0]`，多此一举 | 用 `querySelector` |
| 产品有几千行，要在页面上逐个改 | 数据只存在页面文字里，每次都要从 textContent 读回来再转换，代码绕、容易错；改的同时如果还读元素尺寸，会让浏览器反复排版（第 10 章 10.4 实测） | 数据放在数组里，改数据后整块重新生成表格（第 12 章） |

---

## 5.2 NodeList 不是数组

### 白话定义

NodeList 长得像数组（有 `length`、能用下标），但**不是数组**，只有 `forEach` 这几个少数方法，没有 `map`、`filter`。要用数组方法，先用 **`Array.from(列表)`** 转成真正的数组。

### 💻 最小可运行代码

`app.js` 的 `showSummary` 函数：

```js
const names = Array.from(document.querySelectorAll('.name')).map((cell) => cell.textContent);
```

> **JavaScript 语法：箭头函数**
>
> `(cell) => cell.textContent` 是函数的简写，叫**箭头函数**（arrow function），等价于：
>
> ```js
> function (cell) { return cell.textContent; }
> ```
>
> - `=>` 左边是参数，只有一个参数时括号可以省略：`cell => cell.textContent`；本教程统一保留括号。
> - 右边只有一个表达式时，它的值就是返回值，不用写 `return`。
> - 右边要写多行时，用花括号包起来，这时要返回值就必须写 `return`：`(cell) => { const t = cell.textContent; return t; }`。
>
> 从本章开始，传给 `forEach`、`map`、`filter` 的函数都用箭头函数写。

### 🔍 拆解运行结果

页面底部显示：`共 3 种：探头 A、主机 B、耗材 C`。

一步一步看：

| 步骤 | 结果 |
|---|---|
| `document.querySelectorAll('.name')` | NodeList，3 个 td 元素 |
| `Array.from(...)` | 真正的数组，3 个 td 元素 |
| `.map((cell) => cell.textContent)` | 新数组 `['探头 A', '主机 B', '耗材 C']`：`map` 对每个元素调用一次函数，把返回值收集成新数组 |
| `names.join('、')` | 用「、」把数组连成一个字符串 `'探头 A、主机 B、耗材 C'` |

常用的三个数组方法（JS 语言自带，不是 Web API，但和 NodeList 配合天天用）：

| 方法 | 作用 | 例子 |
|---|---|---|
| `map(函数)` | 把每个元素变成另一个值 | 元素 → 元素的文字 |
| `filter(函数)` | 留下函数返回 `true` 的元素 | 只留价格大于 1000 的行 |
| `join(分隔符)` | 连成一个字符串 | `['A', 'B'].join('、')` → `'A、B'` |

### 改坏一处试试

去掉 `Array.from`，直接在 NodeList 上调用 `map`：

```js
// 在 ch05 页面的 Console 里输入
document.querySelectorAll('.price').map((c) => c.textContent)
```

实测报错：

```text
TypeError: document.querySelectorAll(...).map is not a function
```

意思是 NodeList 上没有 `map`。加上 `Array.from(...)` 就好了：实测 `Array.from(document.querySelectorAll('.price')).map((c) => c.textContent)` 返回 `['3078', '42120', '97']`。

另一种写法 `[...document.querySelectorAll('.price')]` 效果相同（`...` 叫展开，第 33 章细讲），读别人代码时会见到。

### 什么时候不该转数组

只是逐个处理、不需要 `map` / `filter` 时，直接用 NodeList 的 `forEach` 或 `for...of`，不用多转一次。

---

## 5.3 静态列表和动态列表

### 白话定义

`querySelectorAll` 返回的 NodeList 是**静态的**（static）：它是找的那一刻的**快照**，之后页面上增删了元素，这个列表不会变。

还有一些老方法，例如 **`getElementsByClassName('price')`**、`getElementsByTagName('tr')`，返回的是**动态的** HTMLCollection（live）：页面一变，它的内容跟着变。

### 💻 最小可运行代码

在 `http://localhost:5080/ch05/` 的 Console 里**一次粘贴**下面整段（用 `Shift+Enter` 换行，或者直接粘贴后按回车）。第 3–5 行是往表格里加一行，`createElement` 第 10 章细讲，这里先照抄：

```js
// 在 ch05 页面的 Console 里粘贴运行
const snapshot = document.querySelectorAll('tbody tr');
const live = document.getElementsByClassName('price');
const tr = document.createElement('tr');
tr.innerHTML = '<td class="price">1</td>';
document.querySelector('tbody').append(tr);
console.log(snapshot.length, document.querySelectorAll('tbody tr').length, live.length);
```

### 🔍 拆解运行结果

实测输出 `3 4 4`：

| 变量 | 长度 | 说明 |
|---|---|---|
| `snapshot`（之前用 querySelectorAll 找的） | 3 | 快照，新加的行不在里面 |
| 重新 `querySelectorAll('tbody tr')` | 4 | 重新找就能找到新行 |
| `live`（getElementsByClassName） | 4 | 动态列表，自动包含了新加的 `.price` |

静态列表的行为最容易预测：拿到什么就是什么。这也是本教程统一用 `querySelectorAll`、并且「要用时再找」的原因。

### 改坏一处试试

动态列表在循环里删除元素时会出问题：每删一个，列表就少一个，下标跟着往前移，结果会**隔一个删一个**。用 `querySelectorAll` 得到的静态列表不会这样。第 10 章学删除元素时会实际演示。

### 什么时候不该用动态列表

几乎所有情况都不需要。只在读老代码时认出 `getElementsByClassName` / `getElementsByTagName` 返回的是动态列表即可。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `querySelectorAll(...).map is not a function` | NodeList 不是数组（实测） | `Array.from(列表).map(...)` |
| 价格 3078 加 1 变成 `'30781'` | `textContent` 是字符串，`+` 变成拼接（实测） | 先 `Number(...)` 再计算 |
| 计算结果是 `NaN` | 文字里有逗号、单位等，`Number('3,800')` 转不了（实测） | 页面上显示的格式和计算用的数据分开存（第 9 章用 `data-` 属性存原始数字） |
| 新加的行没有被处理 | 用的是之前找到的静态列表（实测长度仍是 3） | 处理前重新 `querySelectorAll` |
| `list[5].textContent` 报 `Cannot read properties of undefined` | 下标超出范围，`list[5]` 是 `undefined`（实测） | 先看 `list.length`；下标从 0 开始，最大是 `length - 1` |

## 🎯 动手练习

新建 `answers\rank.html`（表格同本章）和 `answers\rank.js`，完成两件事：

**练习 1：加序号**

每一行的编码前面加上序号。

验收标准：三行的编码列依次显示 `1. P001`、`2. H001`、`3. C001`。

提示：`forEach` 传进去的函数可以有第二个参数，是当前元素的下标（从 0 开始）。找每行第一个单元格可以用 `tbody td:first-child`。

**练习 2：列出高价产品**

在表格下方的 `<p id="expensive">` 里显示价格超过 1000 元的产品名称。

验收标准：显示 `价格超过 1000 元的产品：探头 A、主机 B`。

提示：先找到所有行，转成数组，用 `filter` 留下价格大于 1000 的行，再用 `map` 取名称。

卡住了看文末参考答案。

## 📌 一句话总结

querySelectorAll 找到全部，返回静态 NodeList；要用 map、filter 先 Array.from。

## 下一章

第 3、4、5 章已经多次见到 `null` 和 `Cannot read properties of null`。第 6 章专讲找不到元素时会发生什么、怎么在代码里提前发现并给出清楚的提示。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch05\answers\rank.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 5 章 练习：序号和高价产品</title>
  <script type="module" src="rank.js"></script>
</head>
<body>
  <h1>产品价格</h1>

  <table id="products">
    <thead>
      <tr><th>编码</th><th>名称</th><th>分类</th><th>价格</th></tr>
    </thead>
    <tbody>
      <tr data-code="P001"><td>P001</td><td class="name">探头 A</td><td>探头</td><td class="price">3800</td></tr>
      <tr data-code="H001" class="discontinued"><td>H001</td><td class="name">主机 B</td><td>主机</td><td class="price">52000</td></tr>
      <tr data-code="C001"><td>C001</td><td class="name">耗材 C</td><td>耗材</td><td class="price">120</td></tr>
    </tbody>
  </table>

  <p id="expensive"></p>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch05\answers\rank.js
// 练习 1：每行编码前面加序号。forEach 的第二个参数是下标，从 0 开始
const codeCells = document.querySelectorAll('tbody td:first-child');
codeCells.forEach((cell, index) => {
  cell.textContent = (index + 1) + '. ' + cell.textContent;
});

// 练习 2：找出价格超过 1000 元的产品。先转成数组，才能用 filter 和 map
const rows = Array.from(document.querySelectorAll('tbody tr'));
const names = rows
  .filter((row) => Number(row.querySelector('.price').textContent) > 1000)
  .map((row) => row.querySelector('.name').textContent);
document.querySelector('#expensive').textContent = '价格超过 1000 元的产品：' + names.join('、');
```

思路：

- 练习 1：下标从 0 开始，显示时要 `+ 1`。`(index + 1)` 加括号是为了让人一眼看出先算数字再拼文字；如果写成 `'第' + index + 1`，从左往右先拼成 `'第0'` 再拼 `1`，会得到 `'第01'`。
- 练习 2：按「行」来筛选比按「价格单元格」方便，因为筛完还要取同一行的名称；在行元素上调用 `querySelector`，只在这一行里面找（第 4 章 4.3）。

实测：编码列显示 `1. P001`、`2. H001`、`3. C001`；下方显示 `价格超过 1000 元的产品：探头 A、主机 B`。
