# 第 10 章 创建和删除元素

## 这一章解决什么问题

报价单要能「添加一行」「删除这一行」「清空」，页面上的行数是变化的。第 7 章用 `innerHTML` 拼字符串也能加行，但用户输入的内容有 XSS 风险，而且每加一行都要重建整个列表。这一章用 `createElement` 一个个建出元素，用 `append` 放进页面，用 `remove` 删掉，这是 DOM 操作最正规的写法。

## 开始之前

- 上一章你已经会了：读写 DOM 属性、用 `dataset` 存自定义数据。
- 本章文件放在 `wwwroot\ch10\`，打开 `http://localhost:5080/ch10/`。
- 本章会给新建的按钮绑定点击事件，写法和前几章一样（第 13 章细讲）。

---

## 10.1 createElement：建出一个元素

### 白话定义

**`document.createElement('标签名')`** 建出一个新的、空的元素，例如 `createElement('td')`。建出来后可以像普通元素一样设置 `textContent`、`className`、`dataset`、绑定事件。**但它还不在页面上**，要用下一节的 `append` 等方法放进 DOM 树里，才会显示出来。

### 🖼 图解

```mermaid
graph TB
  A["createElement('tr')<br/>建出空的 tr，不在页面上"] --> B["设置内容：建 3 个 td<br/>textContent 填文字"]
  B --> C["tr.append(td1, td2, td3)<br/>td 放进 tr，仍不在页面上"]
  C --> D["tbody.append(tr)<br/>放进页面，这一行显示出来"]
```

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch10\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 10 章 创建和删除元素</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>报价明细</h1>

  <p>
    名称：<input id="name" value="探头 A">
    单价：<input id="price" type="number" value="3800">
    <button id="add">添加一行</button>
    <button id="clear">清空</button>
  </p>

  <table>
    <thead>
      <tr><th>名称</th><th>单价</th><th>操作</th></tr>
    </thead>
    <tbody id="rows"></tbody>
  </table>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch10\style.css */
table { border-collapse: collapse; margin-top: 8px; }
th, td { border: 1px solid #ccc; padding: 4px 10px; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch10\app.js
const nameInput = document.querySelector('#name');
const priceInput = document.querySelector('#price');
const tbody = document.querySelector('#rows');

// 建一行：<tr><td>名称</td><td>单价</td><td><button>删除</button></td></tr>
function createRow(name, price) {
  const tr = document.createElement('tr');

  const nameCell = document.createElement('td');
  nameCell.textContent = name;          // 用户输入用 textContent 填，不会有 XSS

  const priceCell = document.createElement('td');
  priceCell.textContent = price;

  const deleteBtn = document.createElement('button');
  deleteBtn.textContent = '删除';
  deleteBtn.addEventListener('click', () => {
    tr.remove();                        // 把整行从页面上去掉
  });

  const actionCell = document.createElement('td');
  actionCell.append(deleteBtn);

  tr.append(nameCell, priceCell, actionCell);   // append 可以一次放多个
  return tr;                                    // 此时这一行还不在页面上
}

document.querySelector('#add').addEventListener('click', () => {
  const tr = createRow(nameInput.value, priceInput.value);
  tbody.append(tr);                     // 放进 tbody 的最后，页面上才出现
});

document.querySelector('#clear').addEventListener('click', () => {
  tbody.replaceChildren();              // 不传参数：清空 tbody 里的全部内容
});
```

### 🔍 拆解运行结果

依次添加三行：`探头 A / 3800`、`主机 B / 52000`、`<b>耗材</b> C / 120`。实测页面：

![添加三行](images/ch10-01-添加三行.png)

第三行的名称原样显示了尖括号。实测 tbody 的 HTML 是：

```html
<tr><td>探头 A</td><td>3800</td><td><button>删除</button></td></tr><tr><td>主机 B</td><td>52000</td><td><button>删除</button></td></tr><tr><td>&lt;b&gt;耗材&lt;/b&gt; C</td><td>120</td><td><button>删除</button></td></tr>
```

| 步骤 | 代码 | 说明 |
|---|---|---|
| 建元素 | `document.createElement('tr')` | 参数只写标签名，不带尖括号 |
| 填文字 | `nameCell.textContent = name` | 用户输入走 textContent，第 7 章的 XSS 问题不存在 |
| 绑事件 | `deleteBtn.addEventListener('click', ...)` | 建元素时就能绑，不必等它放进页面 |
| 组装 | `tr.append(nameCell, priceCell, actionCell)` | 子元素按顺序放进 tr |
| 放进页面 | `tbody.append(tr)` | 这一步之后才显示 |

`createRow` 是一个「给数据、返回一行元素」的函数。把建元素的代码集中在一个函数里，加一行、批量生成表格（第 12 章）都调用它。

### 改坏一处试试

| 写法 | 实测结果 |
|---|---|
| 建了元素没有 append：`const td = document.createElement('td'); td.textContent = '新建的';` | `td.isConnected`（是否在页面上）是 `false`，页面上找不到「新建的」 |
| `document.createElement('<tr>')` | `InvalidCharacterError: Failed to execute 'createElement' on 'Document': The tag name provided ('<tr>') is not a valid name.` |

### 业务场景

报价单、订单明细这类「行数由用户决定」的表格；聊天记录、操作日志这类不断追加的列表。

### 什么时候不该用 createElement

结构很大且完全固定、不含外部数据时（例如一段说明文字带几个标签），用 `innerHTML` 写一行就完事，逐个 createElement 太啰嗦。

---

## 10.2 放进页面：append、prepend、before、after

### 白话定义

| 方法 | 放到哪里 |
|---|---|
| `父.append(a, b, ...)` | 父元素里面的**最后** |
| `父.prepend(a, b, ...)` | 父元素里面的**最前** |
| `某元素.before(a)` | 某元素的**前面**（同一层） |
| `某元素.after(a)` | 某元素的**后面**（同一层） |

参数可以是元素，也可以是**字符串**：字符串会作为**纯文字**放进去，和 textContent 一样不解析 HTML。

### 💻 最小可运行代码

在 `http://localhost:5080/ch10/` 先点「清空」，然后在 Console 里粘贴运行：

```js
// 在 ch10 页面的 Console 里粘贴运行
const t = document.querySelector('#rows');
for (const n of ['A', 'B', 'C']) {
  const tr = document.createElement('tr');
  tr.textContent = n;
  t.append(tr);
}
console.log(t.textContent);          // ABC

t.append(t.firstElementChild);       // 把已经在页面上的第一行再 append 一次
console.log(t.children.length, t.textContent);
```

`firstElementChild` 是第一个子元素（第 11 章细讲）。

### 🔍 拆解运行结果

实测第二个 log 输出 `3 BCA`：行数还是 3，第一行 A 跑到了最后。

**append 一个已经在页面上的元素，是“搬家”而不是“复制”**：元素先从原位置拿走，再放到新位置。一个元素在 DOM 树里只能有一个位置。练习 1 的「置顶」就是利用这一点。

接着试 `before` / `after` 和字符串（实测，接着上面的状态 BCA）：

| 代码 | 结果 |
|---|---|
| 建一个内容为 X 的 tr，`t.children[0].after(x)` | `BXCA`：X 放在第一行 B 的后面 |
| 建一个内容为 Y 的 tr，`t.children[0].before(y)` | `YBXCA`：Y 放在 B 的前面 |
| `t.append('<b>粗</b>')` | 最后多了一个文字节点（`#text`），内容就是 `<b>粗</b>` 这几个字符 |

### 什么时候不该在循环里逐个 append

一次要加几百上千行时，建议先把所有行建好，再一次性放进去，代码更清楚，也不会在中途读尺寸时触发反复排版（原理见 10.4）：`tbody.append(...rows)` 或下一节的 `tbody.replaceChildren(...rows)`。`...rows` 是展开写法，把数组里的元素逐个当作参数传进去（第 12 章会用到）。

---

## 10.3 删除和替换：remove、replaceChildren

### 白话定义

- **`元素.remove()`**：把这个元素（连同它里面的所有内容）从页面上去掉。
- **`父.replaceChildren(a, b, ...)`**：把父元素里面的内容**全部换成**参数里的元素；**不传参数就是清空**。

### 💻 最小可运行代码

`app.js` 里的删除按钮用 `tr.remove()`，「清空」按钮用 `tbody.replaceChildren()`。

### 🔍 拆解运行结果

接着 10.1 的三行，点第二行（主机 B）的「删除」，实测剩下 `探头 A`、`<b>耗材</b> C` 两行。点「清空」，实测 `tbody.children.length` 是 `0`。

在 Console 里试 replaceChildren 传参数：

```js
// 在 ch10 页面的 Console 里粘贴运行
const t = document.querySelector('#rows');
const n1 = document.createElement('tr');
n1.textContent = '1';
const n2 = document.createElement('tr');
n2.textContent = '2';
t.replaceChildren(n1, n2);
t.textContent
```

实测结果 `'12'`：原来的内容全部去掉，换成了这两行。

清空一个元素的几种写法：

| 写法 | 说明 |
|---|---|
| `el.replaceChildren()` | 本教程用这个，意思最明确 |
| `el.textContent = ''` | 第 7 章讲过，效果一样 |
| `el.innerHTML = ''` | 效果一样，老代码常见 |

### 改坏一处试试：在动态列表上循环删除

第 5 章说过，用动态列表循环删除会「隔一个删一个」。实际演示：tbody 里有 a、b、c、d 四行，class 都是 `old`。

```js
// 错误写法：getElementsByClassName 返回动态列表
const live = t.getElementsByClassName('old');
for (let i = 0; i < live.length; i++) {
  live[i].remove();
}
```

实测删完还剩 `bd` 两行。过程：

| i | 删之前的列表 | 删掉 | 删之后的列表 |
|---|---|---|---|
| 0 | a b c d | `live[0]` = a | b c d（列表自动变了） |
| 1 | b c d | `live[1]` = c | b d |
| 2 | b d | 循环条件 `2 < 2` 不成立，结束 | b d |

```js
// 正确写法：querySelectorAll 返回静态列表
for (const e of t.querySelectorAll('.old')) {
  e.remove();
}
```

实测四行全部删掉。静态列表在删除过程中不会变。

### 什么时候不该用 remove

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 只是暂时不显示，一会儿还要显示回来 | 删掉后要重新建 | 用 `hidden`（第 8 章） |
| 删除需要保存到后端的数据 | 只删页面上的行，刷新后又回来了 | 先调后端删除接口，成功后再删页面上的行（第 27 章） |

---

---

## 10.4 改了 DOM，浏览器什么时候重新排版

### 白话定义

改了 DOM 以后，浏览器要做两件事才能让你看到变化：

1. **排版**（layout，也叫重排）：计算每个元素的位置和大小。
2. **绘制**（paint）：把结果画到屏幕上。

浏览器不会每改一次就做一遍，而是把修改**攒起来**，等当前这段 JS 运行完（第 20 章的事件循环），再统一排版、绘制一次。但有一个例外：代码里**读取元素的尺寸或位置**（`offsetHeight`、`offsetWidth`、`getBoundingClientRect()` 等）时，浏览器必须马上排版，才能给出正确的数字。

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch10\layout.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 10 章 布局计算</title>
  <script type="module">
    const tbody = document.querySelector('#rows');

    // 往表格里加 2000 行，返回用了多少毫秒；readLayout 为 true 时，每加一行就读一次表格的高度
    function addRows(readLayout) {
      tbody.replaceChildren();
      const start = performance.now();
      for (let i = 0; i < 2000; i++) {
        const tr = document.createElement('tr');
        const td = document.createElement('td');
        td.textContent = '第 ' + i + ' 行';
        tr.append(td);
        tbody.append(tr);
        if (readLayout) {
          // 读尺寸：浏览器必须先把刚才的修改排版好，才能回答高度是多少
          tbody.offsetHeight;
        }
      }
      return Math.round(performance.now() - start);
    }

    console.log('只 append：', addRows(false), '毫秒');
    console.log('每次 append 后读高度：', addRows(true), '毫秒');
  </script>
</head>
<body>
  <table><tbody id="rows"></tbody></table>
</body>
</html>
```

### 🔍 拆解运行结果

打开 `http://localhost:5080/ch10/layout.html`，实测 Console：

```text
只 append： 2 毫秒
每次 append 后读高度： 1675 毫秒
```

> 毫秒数和电脑快慢有关，两次实测分别是 2 / 1675 和 10 / 1705 毫秒左右，差距都在几百倍。

![只 append 和每次 append 后读高度的对比](images/ch10-02-改DOM与重新排版.png)

| 写法 | 排版次数 | 为什么 |
|---|---|---|
| 循环里只 append | 1 次 | 修改攒起来，代码运行完才排版 |
| 每次 append 后读 `offsetHeight` | 2000 次 | 每读一次，浏览器都要先把刚才的修改排好版才能回答 |

### 什么时候要注意

日常操作几十行数据时，两种写法感觉不出差别，不需要刻意优化。要注意的是：**不要在同一个循环里交替「改 DOM」和「读尺寸」**。需要读尺寸时，先把要读的全部读完，再统一修改。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| createElement 建了元素、也设置了内容，页面上看不到 | 没有 append 进页面（实测 `isConnected` 为 `false`） | `父元素.append(新元素)` |
| `createElement('<tr>')` 报 `is not a valid name` | 参数只要标签名（实测） | `createElement('tr')` |
| 想把一行复制到别处，结果原位置的那一行不见了 | append 已在页面上的元素是搬家（实测 ABC 变 BCA） | 要复制用 `元素.cloneNode(true)` 得到副本再 append（实测得到两行）；注意副本不带原来绑定的事件，更常见的做法是用 createRow 再建一行 |
| 循环删除只删了一半 | 在动态列表上边遍历边删（实测剩 bd） | 用 `querySelectorAll` 得到的静态列表 |
| append 一段 HTML 字符串，显示的是尖括号 | append 的字符串当纯文字处理（实测） | 用 createElement 建元素；或内容可信时用 innerHTML |

## 🎯 动手练习

新建 `answers\top.html`，内容如下；再写 `answers\top.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch10\answers\top.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 10 章 练习：置顶和审批意见</title>
  <script type="module" src="top.js"></script>
</head>
<body>
  <h1>待办</h1>
  <ul id="todos">
    <li>核对探头 A 报价 <button class="top">置顶</button></li>
    <li>联系市第一医院 <button class="top">置顶</button></li>
    <li>提交主机 B 申请 <button class="top">置顶</button></li>
  </ul>

  <h2>审批意见</h2>
  <p>
    <input id="comment" size="50" placeholder="输入审批意见">
    <button id="addComment">添加</button>
  </p>
  <div id="list"></div>
</body>
</html>
```

**练习 1：置顶**

点任意一条待办的「置顶」，这一条移到列表最前面。

验收标准：点第三条「提交主机 B 申请」的置顶后，顺序变成「提交主机 B 申请、核对探头 A 报价、联系市第一医院」，总数仍是 3 条。

提示：按钮的上一级元素就是它所在的 `li`，用 `btn.parentElement` 拿到（第 11 章细讲）。

**练习 2：重写第 7 章的审批意见**

点「添加」，在 `#list` 里追加一个 `<p>`，内容是「意见：」加上输入框里的文字。不用 `innerHTML`。

验收标准：依次添加 `同意，<b>请尽快</b>` 和 `<img src="x" onerror="alert(1)">`，页面上两行都原样显示尖括号，不弹框；第一条添加后，第二条添加时第一条不会被重建（只追加）。

卡住了看文末参考答案。

## 📌 一句话总结

createElement 建元素，append 等方法放进页面，remove 删除，replaceChildren 清空或整体替换。

## 下一章

练习 1 用到了 `parentElement`。第 11 章讲怎么在元素之间上下左右地找：从按钮找到它所在的行，从行找到里面的单元格。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch10\answers\top.js
// 练习 1：置顶。prepend 一个已经在页面上的元素，会把它从原位置“搬”到最前面
const todos = document.querySelector('#todos');
for (const btn of document.querySelectorAll('.top')) {
  btn.addEventListener('click', () => {
    const li = btn.parentElement;       // 按钮的上一级就是这一条 li（第 11 章细讲）
    todos.prepend(li);
  });
}

// 练习 2：审批意见只追加新的一行，不再重建整个列表
const comment = document.querySelector('#comment');
const list = document.querySelector('#list');
document.querySelector('#addComment').addEventListener('click', () => {
  const p = document.createElement('p');
  p.append('意见：', comment.value);    // append 传字符串，会作为文字放进去，不解析 HTML
  list.append(p);
  comment.value = '';
});
```

思路：

- 练习 1：`prepend` 已在页面上的元素，是把它搬到最前面，不需要先 remove 再插入。
- 练习 2：`append` 的字符串参数当纯文字处理，所以 `p.append('意见：', comment.value)` 和 textContent 一样安全；每次只 `list.append(p)` 追加一行。

实测：练习 1 点第三条的置顶后顺序为「提交主机 B 申请、核对探头 A 报价、联系市第一医院」；练习 2 的 `#list` 内容为 `<p>意见：同意，&lt;b&gt;请尽快&lt;/b&gt;</p><p>意见：&lt;img src="x" onerror="alert(1)"&gt;</p>`，没有弹框。
