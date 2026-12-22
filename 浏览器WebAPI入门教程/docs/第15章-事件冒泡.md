# 第 15 章 事件冒泡

## 这一章解决什么问题

编辑按钮里有一个小图标。用户点在图标上，按钮的监听照样运行了，可 `event.target` 却是图标 span；给表格行登记了点击监听，点行里的按钮时，行的监听也运行了。事件并不是只交给被点的那一个元素，而是会在 DOM 树里一层层往外传。这一章讲清事件的传递路线，以及 `target` 和 `currentTarget` 的区别。下一章的「事件委托」就建立在这个机制上。

## 开始之前

- 上一章你已经会了：`input`、`change`、`keydown`、`focus` / `blur`。
- 第 11 章的 DOM 树和 `closest`。
- 本章文件放在 `wwwroot\ch15\`，打开 `http://localhost:5080/ch15/`。

---

## 15.1 冒泡：事件从里往外传

### 白话定义

用户点击一个元素时，浏览器先把事件交给**被点的那个元素**，然后交给它的上级、上级的上级……一直到 `document`。这一路上每个元素登记的同类监听都会运行。这个从里往外传的过程叫**冒泡**（bubbling），就像水底的气泡一层层浮上来。

### 🖼 图解

```mermaid
graph TB
  A["用户点在图标 span 上"] --> B["① span#icon 的监听"]
  B --> C["② button#btn 的监听"]
  C --> D["③ td#cell → ④ tr#row"]
  D --> E["⑤ table#table → ⑥ div#card"]
  E --> F["⑦ document 的监听"]
```

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch15\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 15 章 事件冒泡</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <div id="card" class="card">
    <h1>产品价格</h1>
    <table id="table">
      <tbody>
        <tr id="row">
          <td>探头 A</td>
          <td id="cell">
            <button id="btn"><span id="icon" class="icon">✎</span> 编辑</button>
          </td>
        </tr>
      </tbody>
    </table>
  </div>

  <h2>事件记录</h2>
  <ol id="log"></ol>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch15\style.css */
.card { border: 1px solid #ccc; padding: 8px 16px; width: 360px; }
td { border: 1px solid #ccc; padding: 6px 12px; }
.icon { color: #06c; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch15\app.js
const log = document.querySelector('#log');

// 用元素的 id 做名字，方便在记录里看出是谁
function nameOf(element) {
  return element === document ? 'document' : element.tagName.toLowerCase() + '#' + element.id;
}

function record(event) {
  const li = document.createElement('li');
  li.textContent = '经过 ' + nameOf(event.currentTarget) + '，target 是 ' + nameOf(event.target);
  log.append(li);
}

// 从里到外，每一层都监听 click，看事件依次经过谁
for (const selector of ['#icon', '#btn', '#cell', '#row', '#table', '#card']) {
  document.querySelector(selector).addEventListener('click', record);
}
document.addEventListener('click', record);

// 每次点击前清空记录：capture: true 让它在“往下走”的阶段最先运行
document.addEventListener('click', () => {
  log.replaceChildren();
}, { capture: true });
```

最后一段的 `capture: true` 在 15.3 讲，先知道它的作用是「每次点击前先清空记录」。

### 🔍 拆解运行结果

点按钮里的蓝色图标 ✎，实测记录：

```text
经过 span#icon，target 是 span#icon
经过 button#btn，target 是 span#icon
经过 td#cell，target 是 span#icon
经过 tr#row，target 是 span#icon
经过 table#table，target 是 span#icon
经过 div#card，target 是 span#icon
经过 document，target 是 span#icon
```

![点图标后的事件记录](images/ch15-01-点图标.png)

注意 `tbody` 没有出现，因为本例没有给它登记监听；事件照样经过它，只是那里没有函数要运行。

换个位置点，实测：

| 点哪里 | 记录从哪一层开始 | 共几条 |
|---|---|---|
| 图标 ✎ | span#icon | 7 |
| 按钮上「编辑」两个字 | button#btn | 6 |
| 单元格的空白处 | td#cell | 5 |
| 标题「产品价格」 | div#card（h1 没有 id，显示成 `h1#`） | 2 |

**点到哪个元素，冒泡就从哪个元素开始**，往上经过它所有的上级。

### 改坏一处试试：不是所有事件都冒泡

`focus` 和 `blur` **不冒泡**。在 Console 里给卡片同时登记 `focus` 和 `focusin`，再让按钮获得焦点：

```js
// 在 ch15 页面的 Console 里粘贴运行
const r = [];
const card = document.querySelector('#card');
card.addEventListener('focus', () => r.push('card focus'));
card.addEventListener('focusin', () => r.push('card focusin'));
document.querySelector('#btn').focus();
r
```

实测结果只有 `['card focusin']`。要在上级元素上知道「里面某个输入框获得了焦点」，用会冒泡的 `focusin` / `focusout`。`click`、`input`、`change`、`keydown`、`submit` 都会冒泡。

### 业务场景

表格行有「点击整行查看详情」的功能，行里还有「删除」按钮。点「删除」时事件冒泡到行，会同时触发「查看详情」。第 17 章讲怎么处理这种情况。

### 什么时候不该依赖冒泡

`focus`、`blur` 等不冒泡的事件；以及只关心元素自己、不想被里面的子元素影响的情况（用 15.2 的 `currentTarget` 判断）。

---

## 15.2 target 和 currentTarget

### 白话定义

| 属性 | 是什么 | 在冒泡过程中 |
|---|---|---|
| **`event.target`** | 事件**发生**的元素，也就是用户实际点到的那个 | 一路都**不变** |
| **`event.currentTarget`** | **当前正在运行的这个监听**登记在哪个元素上 | 每到一层就变成那一层 |

### 💻 最小可运行代码

`app.js` 的 `record` 函数同时打印了两者。

### 🔍 拆解运行结果

上面点图标的 7 条记录里，「target 是 span#icon」一直没变，「经过 xxx」（currentTarget）从里到外依次变化。

所以：

- 要知道「我登记监听的那个元素」→ 用 `currentTarget`，或者直接用登记时的变量。
- 要知道「用户到底点到了什么」→ 用 `target`，下一章的事件委托就靠它。

### 改坏一处试试：在按钮监听里用 target

第 13 章的写法 `event.target.textContent` 读按钮文字，点在图标上时读到的是图标的 `✎`，而不是按钮的 `✎ 编辑`。在按钮自己的监听里想拿按钮，用 `event.currentTarget`；要从 target 找到按钮，用第 11 章的 `event.target.closest('button')`。

另一个坑：`currentTarget` **只在监听函数运行期间有值**。实测在监听里用 `setTimeout`（第 20 章）稍后再读 `event.currentTarget`，得到的是 `null`。要在之后用，先存进变量：`const btn = event.currentTarget;`。

### 什么时候不该用 target

登记监听的元素里面有子元素（图标、加粗文字），而你想要的是登记监听的那个元素本身。这时用 `currentTarget`。

---

## 15.3 捕获阶段：先往下走，再往上冒

### 白话定义

完整的事件传递分三段：

1. **捕获阶段**（capture）：从 `document` 往下走到被点的元素。
2. **目标阶段**（target）：到达被点的元素。
3. **冒泡阶段**（bubble）：从被点的元素往上回到 `document`。

`addEventListener` 默认登记在**冒泡阶段**。第三个参数写 `{ capture: true }`，就登记在**捕获阶段**，会比所有冒泡阶段的监听更早运行。

![事件传递的三个阶段](images/ch15-02-事件传递三阶段.png)

### 💻 最小可运行代码

在 Console 里：

```js
// 在 ch15 页面的 Console 里粘贴运行
const r = [];
const btn = document.querySelector('#btn');
const card = document.querySelector('#card');
card.addEventListener('click', (e) => r.push('card 捕获 phase=' + e.eventPhase), { capture: true });
btn.addEventListener('click', (e) => r.push('btn phase=' + e.eventPhase));
card.addEventListener('click', (e) => r.push('card 冒泡 phase=' + e.eventPhase));
document.querySelector('#icon').click();
r
```

`element.click()` 是用代码模拟一次点击，事件照样走完整的传递过程。`event.eventPhase` 是当前阶段：1 捕获，2 目标，3 冒泡。

### 🔍 拆解运行结果

实测：

```text
['card 捕获 phase=1', 'btn phase=3', 'card 冒泡 phase=3']
```

卡片的捕获监听虽然登记得最早、在最外层，却最先运行；然后事件到达图标、往上冒泡经过按钮（此时按钮处在冒泡阶段，所以是 3），最后冒泡到卡片。

`app.js` 里清空记录的监听就是利用这一点：它登记在 document 的捕获阶段，每次点击最先运行，先清空，再由各层的冒泡监听写入新记录。

### 什么时候不该用 capture

日常代码几乎都不需要。只有像本章这样「必须在所有其他监听之前运行」的需求才用，例如全局记录用户的每一次点击。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 点按钮里的图标，`event.target.textContent` 读到的是图标 | target 是实际点到的子元素（实测 span#icon） | 用 `event.currentTarget`，或 `event.target.closest('button')` |
| 点行里的按钮，行的点击监听也运行了 | click 会冒泡到上级（实测 7 层都运行） | 在行的监听里判断 target；或第 17 章的方法 |
| 在 form 上监听 `focus`，里面的输入框获得焦点时没反应 | focus 不冒泡（实测） | 用 `focusin` |
| 在 setTimeout 里读 `event.currentTarget` 得到 null | currentTarget 只在监听运行期间有值（实测） | 先 `const el = event.currentTarget;` 再用变量 |
| 捕获监听比里面的监听先运行，顺序和想的不一样 | `capture: true` 登记在捕获阶段（实测 phase=1 最先） | 不需要时不要加 capture |

## 🎯 动手练习

**练习 1：预测顺序**

在 `http://localhost:5080/ch15/` 点单元格「探头 A」（第一个单元格，它没有 id 也没有监听），先写下事件记录会有几条、分别是什么，再点击验证。

验收标准：你预测的条数和内容与页面一致。

**练习 2：点击整行高亮**

新建下面三个文件，`highlight.js` 自己写：给每个 `tr` 登记一个点击监听，点行里的任何位置（文字、标签 span、按钮），这一行加 `selected` class（其他行去掉），并显示「点到的是 X，选中的行是 Y」。

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch15\answers\highlight.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 15 章 练习：点击行高亮</title>
  <link rel="stylesheet" href="highlight.css">
  <script type="module" src="highlight.js"></script>
</head>
<body>
  <table>
    <tbody>
      <tr><td>探头 A</td><td><span class="tag">在售</span></td><td><button>编辑</button></td></tr>
      <tr><td>主机 B</td><td><span class="tag">停产</span></td><td><button>编辑</button></td></tr>
    </tbody>
  </table>
  <p id="info"></p>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch15\answers\highlight.css */
td { border: 1px solid #ccc; padding: 6px 12px; }
tr.selected { background: #e6f0ff; }
```

验收标准：点主机 B 的「停产」标签，显示 `点到的是 SPAN，选中的行是 主机 B`，第二行高亮；点探头 A 的「编辑」按钮，显示 `点到的是 BUTTON，选中的行是 探头 A`，高亮换到第一行。

提示：`tr.cells[0]` 是这一行的第一个单元格。

卡住了看文末参考答案。

## 📌 一句话总结

事件从被点的元素往上冒泡；target 是点到的，currentTarget 是登记监听的。

## 下一章

既然事件会冒泡到上级，就不必给每一行的按钮都登记监听。第 16 章在表格上只登记一个监听，用 target 判断点的是哪一行的哪个按钮，新加的行也能自动响应。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

点「探头 A」单元格时，target 是这个 td（它没有 id，显示为 `td#`），它自己没有监听，所以记录从 tr 开始，共 4 条：

```text
经过 tr#row，target 是 td#
经过 table#table，target 是 td#
经过 div#card，target 是 td#
经过 document，target 是 td#
```

思路：冒泡从被点的元素开始，没有登记监听的层（这个 td、tbody）不会出现在记录里，但事件照样经过它们。

### 练习 2

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch15\answers\highlight.js
const info = document.querySelector('#info');

for (const row of document.querySelectorAll('tbody tr')) {
  row.addEventListener('click', (event) => {
    // currentTarget 永远是登记监听的这一行；target 是实际点到的元素（td、span 或 button）
    for (const r of document.querySelectorAll('tbody tr')) {
      r.classList.remove('selected');
    }
    event.currentTarget.classList.add('selected');
    info.textContent = '点到的是 ' + event.target.tagName + '，选中的行是 ' + event.currentTarget.cells[0].textContent;
  });
}
```

思路：不管点到行里的哪个子元素，事件都会冒泡到 tr；用 `currentTarget` 拿到 tr 本身，用 `target` 看实际点到的元素。

实测：点「停产」显示 `点到的是 SPAN，选中的行是 主机 B`，第二行 class 为 `selected`；点探头 A 的按钮显示 `点到的是 BUTTON，选中的行是 探头 A`，高亮移到第一行；点探头 A 的文字单元格显示 `点到的是 TD，选中的行是 探头 A`。
