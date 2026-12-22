# 第 11 章 在元素之间查找

## 这一章解决什么问题

审批顺序表的每一行都有「上移」「下移」按钮。点了按钮，代码要知道：这个按钮在哪一行？这一行的前一行是谁？行里的审批人叫什么？这些元素都没有 id，也不能写死成「第 2 行」。这一章讲从一个已知元素出发，往上找上级、往下找子元素、往左右找同一层的兄弟，这是写表格操作最常用的本事。

## 开始之前

- 上一章你已经会了：`createElement`、`append`、`before` / `after`、`remove`。
- 本章文件放在 `wwwroot\ch11\`，打开 `http://localhost:5080/ch11/`。

---

## 11.1 上级和子元素：parentElement、children

### 白话定义

DOM 是一棵树（第 1 章），每个元素都有上级和下级：

| 属性 | 得到什么 |
|---|---|
| `el.parentElement` | 上一级元素（父元素） |
| `el.children` | 下一层的所有**元素**（不含文字节点），按顺序排列 |
| `el.firstElementChild` / `el.lastElementChild` | 下一层的第一个 / 最后一个元素 |

另外还有一组不带 `Element` 的老属性：`childNodes`、`firstChild`、`nextSibling` 等，它们会把**文字节点**也算进去，包括标签之间的换行和空格。

### 🖼 图解

```mermaid
graph TB
  A["tbody#rows"] --> B["tr（张经理）"]
  B --> C["td.name / td / td"]
  C --> D["最后一个 td 里：<br/>button.up、button.down"]
  D --> E["button.up 里：<br/>span.icon（↑）和文字「上移」"]
```

从 `button.up` 出发：`parentElement` 是 td，再 `parentElement` 是 tr。

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch11\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 11 章 在元素之间查找</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>审批顺序</h1>

  <table>
    <thead>
      <tr><th>审批人</th><th>部门</th><th>操作</th></tr>
    </thead>
    <tbody id="rows">
      <tr>
        <td class="name">张经理</td>
        <td>销售部</td>
        <td>
          <button class="up"><span class="icon">↑</span> 上移</button>
          <button class="down"><span class="icon">↓</span> 下移</button>
        </td>
      </tr>
      <tr>
        <td class="name">李总监</td>
        <td>财务部</td>
        <td>
          <button class="up"><span class="icon">↑</span> 上移</button>
          <button class="down"><span class="icon">↓</span> 下移</button>
        </td>
      </tr>
      <tr>
        <td class="name">王总</td>
        <td>总经办</td>
        <td>
          <button class="up"><span class="icon">↑</span> 上移</button>
          <button class="down"><span class="icon">↓</span> 下移</button>
        </td>
      </tr>
    </tbody>
  </table>

  <p id="order"></p>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch11\style.css */
table { border-collapse: collapse; }
th, td { border: 1px solid #ccc; padding: 4px 10px; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch11\app.js
const tbody = document.querySelector('#rows');

// 显示当前顺序：tbody.children 是 tbody 下一层的所有元素（3 个 tr）
function showOrder() {
  const names = Array.from(tbody.children).map((row) => row.querySelector('.name').textContent);
  document.querySelector('#order').textContent = '当前顺序：' + names.join(' → ');
}

for (const btn of document.querySelectorAll('.up')) {
  btn.addEventListener('click', () => {
    // 从按钮往上找到它所在的行，不管中间隔了几层
    const row = btn.closest('tr');
    // 同一层里，排在这一行前面的那个元素；已经是第一行时是 null
    const prev = row.previousElementSibling;
    if (prev !== null) {
      prev.before(row);
    }
    showOrder();
  });
}

for (const btn of document.querySelectorAll('.down')) {
  btn.addEventListener('click', () => {
    const row = btn.closest('tr');
    const next = row.nextElementSibling;
    if (next !== null) {
      next.after(row);
    }
    showOrder();
  });
}

showOrder();
```

### 🔍 拆解运行结果

打开页面，下方显示（实测）：`当前顺序：张经理 → 李总监 → 王总`。`showOrder` 用 `tbody.children` 拿到 3 行，再在每行里找 `.name`。

刷新页面，在 Console 里试（实测）：

| 输入 | 结果 |
|---|---|
| `document.querySelector('.up').parentElement.tagName` | `'TD'` |
| `document.querySelector('.up').parentElement.parentElement.tagName` | `'TR'` |
| `document.querySelector('#rows').children.length` | `3` |
| `document.querySelector('#rows').childNodes.length` | `7` |
| `document.querySelector('#rows').firstChild.nodeName` | `'#text'`，内容是换行加 6 个空格 |
| `document.querySelector('#rows').firstElementChild.nodeName` | `'TR'` |

`childNodes` 是 7 个：实测依次为 `#text, TR, #text, TR, #text, TR, #text`。HTML 里每个 `<tr>` 前后的换行和缩进，都变成了文字节点（第 1 章提到过）。**找元素时用带 `Element` 的那一组**（`children`、`firstElementChild`、`nextElementSibling`），就不会被这些空白节点干扰。

![childNodes 和 children](images/ch11-03-childNodes和children.png)

### 改坏一处试试

用 `parentElement.parentElement` 从按钮找行，能用，但很脆弱：哪天美工在按钮外面包一层 `<div class="actions">`，就变成找到 td 了，代码不报错但结果全错。下一节的 `closest` 解决这个问题。

### 什么时候不该用 parentElement 链

要往上跨两层以上时，不要写 `parentElement.parentElement...`，用 `closest`。只往上一层、且结构确定时（第 10 章练习里按钮的上一级就是 li），`parentElement` 简单直接。

---

## 11.2 closest：往上找最近的符合条件的元素

### 白话定义

**`el.closest(选择器)`** 从元素**自己**开始往上逐级找，返回**第一个**符合选择器的元素；一直找到页面顶端都没有，返回 `null`。和 `querySelector` 方向相反：`querySelector` 往下找，`closest` 往上找。

### 💻 最小可运行代码

`app.js` 里的 `btn.closest('tr')`。

### 🔍 拆解运行结果

点第三行（王总）的「上移」，实测变成 `张经理 → 王总 → 李总监`；再点此时第一行（张经理）的「上移」，实测顺序不变，因为第一行的 `previousElementSibling` 是 `null`，代码跳过了移动。

再在 Console 里试（刷新页面后，实测）：

| 输入 | 结果 | 说明 |
|---|---|---|
| `document.querySelector('.up').closest('tr').querySelector('.name').textContent` | `'张经理'` | 先往上找到行，再往下找名称，这个组合最常用 |
| `document.querySelector('.up .icon').closest('tr') === document.querySelector('.up').closest('tr')` | `true` | 从图标 span 出发，也找到同一行 |
| `document.querySelector('.up').closest('button') === document.querySelector('.up')` | `true` | **包括自己**：自己符合条件就返回自己 |
| `document.querySelector('.up').closest('.none')` | `null` | 往上都找不到 |

### 改坏一处试试：点在图标上

上移按钮里有一个 `<span class="icon">↑</span>`。如果用户正好点在箭头上，第 15 章会讲到，事件的「目标」是 span 而不是 button。`span.parentElement` 是按钮（实测 class 是 `up`），`span.parentElement.parentElement` 才是 td，层数又变了。

而 `closest('tr')` 不管从 span 还是从 button 出发，都找到同一行。实测点王总那一行（此时在第三行）的箭头图标，同样正确上移。**从任何位置找所在的行，统一写 `closest('tr')`。**

### 业务场景

表格每行的「编辑」「删除」「查看」按钮：`btn.closest('tr')` 找到行，再从行的 `dataset.id` 知道是哪条数据。第 16 章的事件委托就建立在这个写法上。

### 什么时候不该用 closest

要找的元素不在当前元素的上级链上（例如从表格行找页面顶部的搜索框），`closest` 找不到，直接用 `document.querySelector`。

---

## 11.3 同一层的兄弟：previousElementSibling、nextElementSibling

### 白话定义

同一个父元素下面、排在一起的元素互为**兄弟**（sibling）。

| 属性 | 得到什么 |
|---|---|
| `el.previousElementSibling` | 前一个兄弟元素，没有就是 `null` |
| `el.nextElementSibling` | 后一个兄弟元素，没有就是 `null` |

### 💻 最小可运行代码

`app.js` 的上移、下移：

```js
const prev = row.previousElementSibling;
if (prev !== null) {
  prev.before(row);      // 把这一行搬到前一行的前面
}
```

下移同理：`next.after(row)`，把这一行搬到后一行的后面。用的是第 10 章「已在页面上的元素会被搬家」的规则。

### 🔍 拆解运行结果

接着上面的状态（`张经理 → 王总 → 李总监`），点张经理的「下移」，实测变成 `王总 → 张经理 → 李总监`。

![调整顺序后](images/ch11-01-调整顺序后.png)

刷新页面后在 Console 里试（实测）：

| 输入 | 结果 |
|---|---|
| `document.querySelector('#rows').firstElementChild.previousElementSibling` | `null`（第一行前面没有兄弟元素） |
| `document.querySelector('#rows').firstElementChild.nextElementSibling.querySelector('.name').textContent` | `'李总监'` |
| `document.querySelector('#rows').firstElementChild.nextSibling.nodeName` | `'#text'`（不带 Element 的版本拿到的是换行空白） |

![从按钮出发的几个方向](images/ch11-02-从按钮出发的几个方向.png)

上图把本章三节的属性画在同一棵树上。

### 改坏一处试试

把 `app.js` 里的 `if (prev !== null)` 判断去掉，点第一行的「上移」：`prev` 是 `null`，`null.before(row)` 会报 `Cannot read properties of null (reading 'before')`。边界情况（第一行上移、最后一行下移）一定要判断。

### 什么时候不该用兄弟属性

要找的元素隔得较远（例如第五行），一个个 `nextElementSibling` 往后数很容易出错。用父元素的 `children[下标]`，或者给目标元素加 class / data 属性直接找。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `firstChild.textContent` 得到一串空白 | `firstChild` 拿到了换行和缩进形成的文字节点（实测） | 用 `firstElementChild` |
| `childNodes.length` 比看到的元素多 | 文字节点也算在内（实测 7 和 3） | 用 `children` |
| 加了一层包装 div 后，`parentElement.parentElement` 找错了元素 | 层数变了 | 用 `closest('tr')` |
| 第一行点「上移」报 `Cannot read properties of null (reading 'before')` | 第一行没有前一个兄弟，`previousElementSibling` 是 null | 先判断 `!== null` |
| 删完所有行后，`tbody.childNodes.length` 不是 0 | 行之间的空白文字节点还在（练习 2 实测） | 判断有没有行用 `children.length` |

## 🎯 动手练习

新建 `answers\view.html`，内容如下；再写 `answers\view.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch11\answers\view.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 11 章 练习：查看和删除</title>
  <script type="module" src="view.js"></script>
</head>
<body>
  <h1>产品价格</h1>
  <table>
    <tbody id="rows">
      <tr>
        <td class="name">探头 A</td>
        <td class="price">3800</td>
        <td><button class="view">查看</button> <button class="delete"><span>×</span> 删除</button></td>
      </tr>
      <tr>
        <td class="name">主机 B</td>
        <td class="price">52000</td>
        <td><button class="view">查看</button> <button class="delete"><span>×</span> 删除</button></td>
      </tr>
    </tbody>
  </table>
  <p id="info"></p>
</body>
</html>
```

**练习 1：查看**

点某一行的「查看」，在 `#info` 里显示这一行的名称和价格。

验收标准：点主机 B 的「查看」，显示 `你选择了：主机 B，价格 52000 元`。

**练习 2：删除和空表提示**

点「删除」删掉这一行；两行都删完后，表格里出现一行「暂无数据」。

验收标准：点击「删除」里的 `×` 图标也能删除；删除两次后表格只剩「暂无数据」一行。

卡住了看文末参考答案。

## 📌 一句话总结

往上找用 closest，往下找用 querySelector 或 children，同层找用 ElementSibling。

## 下一章

第 4–11 章都是在改「已经写在 HTML 里的元素」。第 12 章把这些合起来：数据放在 JS 数组里，表格完全由数据生成，数据变了就整块重新生成。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch11\answers\view.js
const tbody = document.querySelector('#rows');
const info = document.querySelector('#info');

// 练习 1：查看。先用 closest 找到行，再在行里面找名称和价格
for (const btn of document.querySelectorAll('.view')) {
  btn.addEventListener('click', () => {
    const row = btn.closest('tr');
    const name = row.querySelector('.name').textContent;
    const price = row.querySelector('.price').textContent;
    info.textContent = '你选择了：' + name + '，价格 ' + price + ' 元';
  });
}

// 练习 2：删除。行删完后显示“暂无数据”
for (const btn of document.querySelectorAll('.delete')) {
  btn.addEventListener('click', () => {
    btn.closest('tr').remove();
    if (tbody.children.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.textContent = '暂无数据';
      tr.append(td);
      tbody.append(tr);
    }
  });
}
```

思路：「先 closest 往上找到行，再 querySelector 往下找单元格」是表格操作的固定套路。判断表格是否为空用 `children.length`，不能用 `childNodes.length`（实测删完后 tbody 里仍留着空白文字节点）。

实测：点主机 B 的「查看」显示 `你选择了：主机 B，价格 52000 元`；点第一行删除按钮里的 `×` 删掉了探头 A；再删一行后 tbody 里出现 `<tr><td>暂无数据</td></tr>`。
