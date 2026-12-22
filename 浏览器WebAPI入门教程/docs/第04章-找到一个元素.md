# 第 4 章 找到一个元素

## 这一章解决什么问题

要改页面上的某个价格、读某个输入框，第一步都是**在 DOM 里找到这个元素**。前几章一直照抄 `document.querySelector('#price')`，可页面上的元素不会都有 id：表格里第三行的价格单元格、停产产品的名称、工具栏里的按钮，要怎么找？这一章讲 `querySelector` 和它用的 CSS 选择器，学完能精确找到页面上任意一个元素。

## 开始之前

- 上一章你已经会了：脚本用 `<script type="module" src="app.js">` 放在 head 里加载，运行时 DOM 已经建好。
- 本章文件放在 `wwwroot\ch04\`，打开 `http://localhost:5080/ch04/`。

---

## 4.1 CSS 选择器：描述“要找哪个元素”的写法

### 白话定义

**`document.querySelector(选择器)`** 在整个页面里找**第一个**符合条件的元素，找不到返回 `null`。

**选择器**（selector）是一段描述条件的文字，例如 `#title` 表示「id 是 title 的元素」。它和写 CSS 样式时用的是同一套写法，所以叫 CSS 选择器。

### 💻 最小可运行代码

先准备一个本章、第 5 章、第 6 章都要用的产品页面：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch04\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 4 章 找到一个元素</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1 id="title">产品价格</h1>

  <div class="toolbar">
    <input id="keyword" name="keyword" placeholder="输入产品名称">
    <button id="search" class="btn primary">查询</button>
  </div>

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

  <p class="note">价格单位：元</p>
</body>
</html>
```

几个属性的含义：

| 属性 | 例子 | 作用 |
|---|---|---|
| `id` | `id="title"` | 元素的唯一编号，一个页面里不能重复 |
| `class` | `class="btn primary"` | 分类标签，多个元素可以用同一个；一个元素可以有多个，用空格隔开（这个按钮同时有 `btn` 和 `primary`） |
| `data-xxx` | `data-code="P001"` | 自己定义的属性，用来在元素上存数据，第 9 章细讲 |

`app.js` 用各种选择器找元素，把找到的元素的文字打印出来：

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch04\app.js
// 每一行用一种选择器找元素，打印出找到的元素的文字

// 按 id 找：# 后面写 id
console.log('#title →', document.querySelector('#title').textContent);

// 按 class 找：. 后面写 class；有多个时只返回第一个
console.log('.price →', document.querySelector('.price').textContent);

// 按标签名找：直接写标签名
console.log('th →', document.querySelector('th').textContent);

// 按属性找：[属性名="值"]
console.log('[data-code="C001"] →', document.querySelector('[data-code="C001"]').textContent);

// 同时满足两个条件：中间不加空格
console.log('tr.discontinued →', document.querySelector('tr.discontinued').textContent);

// 在某个元素里面找：中间加空格（后代选择器）
console.log('.discontinued .price →', document.querySelector('.discontinued .price').textContent);

// 只找下一层：>（子选择器）
console.log('.toolbar > button →', document.querySelector('.toolbar > button').textContent);

// 先找到表格，再在表格里面找
const table = document.querySelector('#products');
console.log('table 里的第一个 td →', table.querySelector('td').textContent);

// 只按 id 找时，也可以用 getElementById，注意参数不带 #
console.log('getElementById →', document.getElementById('title').textContent);
```

### 🔍 拆解运行结果

页面效果：

![第 4 章产品页面](images/ch04-01-页面.png)

实测 Console 输出：

```text
#title → 产品价格
.price → 3800
th → 编码
[data-code="C001"] → C001耗材 C耗材120
tr.discontinued → H001主机 B主机52000
.discontinued .price → 52000
.toolbar > button → 查询
table 里的第一个 td → P001
getElementById → 产品价格
```

`textContent` 返回元素里**所有文字连在一起**，所以找到整行 `tr` 时，四个单元格的文字被拼成了 `C001耗材 C耗材120`。第 7 章细讲 `textContent`。

把用到的写法整理成表，这几种组合起来能覆盖日常 95% 的需要：

| 写法 | 含义 | 例子 | 找到 |
|---|---|---|---|
| `#id` | id 等于 | `#title` | 标题 h1 |
| `.class` | 有这个 class | `.price` | 第一个价格单元格 3800 |
| `标签` | 标签名 | `th` | 第一个表头「编码」 |
| `[属性="值"]` | 属性等于 | `[data-code="C001"]` | 耗材 C 这一行 |
| `[属性]` | 有这个属性就行 | `[placeholder]` | 输入框 |
| `AB`（连写） | 同时满足 A 和 B | `tr.discontinued`、`.btn.primary` | 停产的那一行；同时有两个 class 的按钮 |
| `A B`（空格） | A **里面**的 B，不管隔了几层 | `.discontinued .price` | 停产行里的价格 52000 |
| `A > B` | A 的**下一层**是 B | `.toolbar > button` | 工具栏里直接放着的按钮 |
| `A, B`（逗号） | A 或者 B | `#keyword, #search` | 先出现的那个（输入框） |

![选择器怎样匹配](images/ch04-02-选择器怎样匹配.png)

上图把几种写法放到同一棵元素树上：浏览器从上往下逐个元素检查，看它满不满足选择器的条件，`querySelector` 返回遇到的第一个。

再在 Console 里试几个，实测结果：

| 输入 | 结果 |
|---|---|
| `document.querySelector('tr[data-code="C001"] .price').textContent` | `'120'` |
| `document.querySelector('#products td:nth-child(2)').textContent` | `'探头 A'`（`:nth-child(2)` 表示是上级的第 2 个子元素） |
| `document.querySelector('input[name="keyword"]').placeholder` | `'输入产品名称'` |
| `document.querySelector('title')` | `<title>第 4 章 找到一个元素</title>`：按标签名找到的是 head 里的 title，不是 id 为 title 的 h1 |

### 改坏一处试试

几个常见写错，实测结果：

| 写法 | 结果 | 错在哪 |
|---|---|---|
| `document.querySelector('price')` | `null` | 少了 `.`，变成找标签名叫 `price` 的元素 |
| `document.querySelector('.btn .primary')` | `null` | 多了空格，变成找 `.btn` **里面**的 `.primary` |
| `document.querySelector('table > tr')` | `null` | 第 1 章讲过，浏览器自动补了 tbody，tr 的上一层是 tbody |
| `document.querySelector('.')` | `SyntaxError: Failed to execute 'querySelector' on 'Document': '.' is not a valid selector.` | 选择器本身写错，直接报错，不是返回 null |
| `document.querySelector('#1001')` | 同上，`'#1001' is not a valid selector.` | `#` 后面的 id 不能以数字开头 |

前三种不报错，只返回 `null`，代码往下用到它时才报 `Cannot read properties of null`。第 6 章专门讲怎么处理。

### 业务场景

价格列表里，要把停产产品的价格标灰：`document.querySelector('.discontinued .price')`。审批页面上，要找到当前单据的「通过」按钮：`document.querySelector('.approval .btn.primary')`。

### 什么时候不该用复杂的选择器

| 写法 | 问题 | 更好的做法 |
|---|---|---|
| `body > div:nth-child(3) > table > tbody > tr:nth-child(2) > td:nth-child(4)` | 页面结构一改（多加一个 div），选择器就失效 | 给要操作的元素加 id 或 class，例如 `.discontinued .price` |
| 用样式用的 class 找元素，例如 `.text-red` | 美工改了样式名，脚本跟着坏 | 脚本要用的元素，用含义清楚的 id、class 或 `data-` 属性 |

---

## 4.2 querySelector 只返回第一个

### 白话定义

页面上有 3 个 `.price`，`querySelector('.price')` 只返回**排在最前面**的那个（按 HTML 里出现的顺序）。要找全部，用第 5 章的 `querySelectorAll`。

### 💻 最小可运行代码

在 `http://localhost:5080/ch04/` 的 Console 里输入：

```js
// 在 ch04 页面的 Console 里输入
document.querySelector('.price').textContent
document.querySelector('tbody tr:last-child .price').textContent
```

### 🔍 拆解运行结果

| 输入 | 结果（实测） |
|---|---|
| `document.querySelector('.price').textContent` | `'3800'`，是第一行探头 A 的价格 |
| `document.querySelector('tbody tr:last-child .price').textContent` | `'120'`，最后一行耗材 C 的价格（`:last-child` 表示是上级的最后一个子元素） |

想要第几个，就把条件写到选择器里。只写 `.price` 却期望拿到「耗材 C 的价格」，是新手常犯的错误。

### 什么时候不该用 querySelector

要对所有行做同样的事（例如所有价格打 9 折）时，用 `querySelector` 只会改到第一行。用第 5 章的 `querySelectorAll`。

---

## 4.3 在某个元素里面找，以及 getElementById

### 白话定义

- `querySelector` 不只 `document` 有，**每个元素都有**。`table.querySelector('td')` 只在 table 里面找。
- **`document.getElementById('id')`** 是专门按 id 找元素的老方法，参数**不带 `#`**。只有 `document` 有这个方法，元素上没有。

### 💻 最小可运行代码

`app.js` 最后几行已经用到了：

```js
const table = document.querySelector('#products');
console.log('table 里的第一个 td →', table.querySelector('td').textContent);
console.log('getElementById →', document.getElementById('title').textContent);
```

### 🔍 拆解运行结果

实测输出 `table 里的第一个 td → P001` 和 `getElementById → 产品价格`。

在元素里面找有两个好处：

| 好处 | 例子 |
|---|---|
| 范围小，不会找到别处去 | 页面上有「查询条件」和「编辑表单」两块，都有 `.name` 输入框。先找到编辑表单 `form`，再 `form.querySelector('.name')` |
| 选择器短 | 已经拿到某一行 `row`，`row.querySelector('.price')` 就是这一行的价格 |

`getElementById` 和 `querySelector('#id')` 的区别：

| 对比 | `getElementById('title')` | `querySelector('#title')` |
|---|---|---|
| 参数 | 只写 id，不带 `#` | 完整选择器 |
| 能不能写其他条件 | 不能 | 能 |
| 谁有这个方法 | 只有 `document` | `document` 和每个元素 |

本教程统一用 `querySelector`，一种写法管所有情况。读别人的代码时会经常见到 `getElementById`，知道它是什么就行。

### 改坏一处试试

在 Console 里输入：

```js
// 在 ch04 页面的 Console 里输入
document.getElementById('#title')
```

实测结果是 `null`：`getElementById` 把 `#title` 整个当成 id 去找，页面上没有 id 叫 `#title` 的元素。这是从 `querySelector` 改成 `getElementById` 时最容易犯的错。

### 什么时候不该在元素里面找

要找的元素和当前元素没有包含关系时（例如从表格行去找页面顶部的查询按钮），直接用 `document.querySelector`。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `querySelector('price')` 返回 null | 漏了 `.` 或 `#`，变成按标签名找（实测） | 按 class 找写 `.price`，按 id 找写 `#price` |
| `querySelector('.btn .primary')` 返回 null，按钮明明有这两个 class | 中间多了空格，意思变成「里面的」（实测） | 同一个元素的多个条件连着写：`.btn.primary` |
| `getElementById('#title')` 返回 null | `getElementById` 的参数不带 `#`（实测） | 写 `getElementById('title')` 或 `querySelector('#title')` |
| 报 `'#1001' is not a valid selector` | id 以数字开头，不能直接写在选择器里（实测） | id 改成字母开头，例如 `p1001`；或者用属性选择器 `[id="1001"]` |
| 只改到了第一行 | `querySelector` 只返回第一个 | 写更具体的选择器，或者用第 5 章的 `querySelectorAll` |

## 🎯 动手练习

**练习 1：在 Console 里找耗材 C 的价格**

在 `http://localhost:5080/ch04/` 的 Console 里，用**一条** `querySelector` 拿到耗材 C（编码 C001）的价格文字。

验收标准：Console 显示 `'120'`。不能用 `:last-child`、`:nth-child`（行的顺序以后可能会变）。

**练习 2：标出停产产品**

复制 `index.html` 为 `answers\discontinued.html`（只保留标题和表格），新建 `answers\discontinued.js`，在停产产品的名称后面加上「（停产）」。

验收标准：页面上第二行的名称显示为「主机 B（停产）」，其他两行不变。

提示：读出原来的文字、拼上「（停产）」、再写回去。

卡住了看文末参考答案。

## 📌 一句话总结

querySelector 用 CSS 选择器找第一个符合条件的元素，找不到返回 null。

## 下一章

querySelector 只返回第一个。要把所有价格一起打折、给每一行都加上序号，第 5 章用 querySelectorAll 一次找到一组元素。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```js
// 在 ch04 页面的 Console 里输入
document.querySelector('tr[data-code="C001"] .price').textContent
```

思路：先用属性选择器 `tr[data-code="C001"]` 锁定耗材 C 这一行，再用空格表示「这一行里面的」`.price`。按编码找比按位置找可靠，行的顺序变了也不受影响。实测结果 `'120'`。

### 练习 2

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch04\answers\discontinued.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 4 章 练习 2：标出停产产品</title>
  <script type="module" src="discontinued.js"></script>
</head>
<body>
  <h1 id="title">产品价格</h1>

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
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch04\answers\discontinued.js
// 停产行的 class 是 discontinued，名称单元格的 class 是 name，两个条件之间加空格表示“里面的”
const nameCell = document.querySelector('.discontinued .name');
nameCell.textContent = nameCell.textContent + '（停产）';
```

思路：`.discontinued .name` 找到停产行里的名称单元格；先读出 `textContent`，拼上文字再赋值回去。实测第二行显示「主机 B（停产）」。
