# 第 1 章 HTML、DOM、Web API 各管什么

## 这一章解决什么问题

点一下按钮，页面上的价格从 3800 变成 4180。可是打开 HTML 文件一看，里面写的还是 3800；按一下刷新，价格又变回去了。JS 到底改了什么？这一章把页面背后的三样东西讲清楚：HTML 文件、DOM、Web API。后面 39 章都建立在这三个概念上。

## 开始之前

- 这是第 1 章，不需要任何前置知识（JavaScript 基本语法见下面的说明）。
- 需要的环境：
  - Windows 电脑，装好 **Microsoft Edge** 或 **Google Chrome**（两者都用 Chromium 内核，开发者工具基本相同）。
  - 记事本（Windows 11 自带）。第 2 章再换成 Visual Studio 2026。
- 建一个练习文件夹 `D:\webapi-study\ch01`，本章文件都放在这里。

> **关于 JavaScript 语法**：`let`、`const`、`function`、`if` 这类写法你看一眼就懂，本教程不单独讲。和你熟悉的语言差别较大的语法（如箭头函数、模板字符串、解构），第一次出现时会专门解释。

---

## 1.1 先跑起来：一个会变的页面

### 第 1 步：新建文件

1. 打开记事本。
2. 把下面的代码完整复制进去。

```html
<!-- D:\webapi-study\ch01\hello.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <!-- 告诉浏览器文件是 UTF-8 编码，否则中文可能显示成乱码 -->
  <meta charset="utf-8">
  <title>第 1 章 产品价格</title>
</head>
<body>
  <h1 id="title">产品价格</h1>
  <p id="price">探头 A：3800 元</p>
  <button id="btn">涨价 10%</button>

  <!-- script 放在 body 最后：运行到这里时，上面的元素已经建好了（第 3 章细讲） -->
  <script>
    let price = 3800;

    // 下面两行先照抄：意思是“在页面里找到 id 为 price / btn 的元素”（第 4 章细讲）
    const priceText = document.querySelector('#price');
    const btn = document.querySelector('#btn');

    // 按钮被点击时运行这个函数（第 13 章细讲）
    btn.addEventListener('click', function () {
      price = Math.round(price * 1.1);
      // 只改内存里的 DOM，hello.html 文件本身不会变
      priceText.textContent = '探头 A：' + price + ' 元';
    });
  </script>
</body>
</html>
```

3. 点菜单「文件 → 另存为」，按下表填写后点「保存」：

| 项 | 填什么 | 为什么 |
|---|---|---|
| 文件夹 | `D:\webapi-study\ch01` | 本章练习目录 |
| 文件名 | `hello.html` | 扩展名必须是 `.html`，浏览器才会当成网页打开 |
| 保存类型 | 所有文件 (\*.\*) | 选「文本文档」时记事本可能保存成 `hello.html.txt` |
| 编码 | **UTF-8** | 要和第 6 行 `<meta charset="utf-8">` 一致，否则中文乱码（见 ⚠️ 踩坑警告） |

### 第 2 步：用浏览器打开

在文件资源管理器里双击 `hello.html`，Windows 会用默认浏览器打开它。

**看到什么算做对**：页面显示标题、价格和一个按钮。

![打开 hello.html 后的页面](images/ch01-01-打开页面.png)

### 第 3 步：点按钮

连续点两次「涨价 10%」。实测价格的变化：

| 操作 | 页面显示 |
|---|---|
| 刚打开 | 探头 A：3800 元 |
| 点第 1 次 | 探头 A：4180 元 |
| 点第 2 次 | 探头 A：4598 元 |
| 按 F5 刷新 | 探头 A：3800 元 |

![点两次后价格变成 4598](images/ch01-02-点两次后.png)

### 🔍 拆解：文件没变，页面变了

做两个检查：

1. **看文件**：用记事本重新打开 `hello.html`，第 11 行仍是 `探头 A：3800 元`。
2. **看浏览器拿到的原文**：在页面空白处右键 →「查看网页源代码」（快捷键 `Ctrl+U`），显示的也是 3800。

> ⚠️ 本段的右键菜单和快捷键是 Edge / Chrome 的界面操作，未实机验证；文件内容未变（第 11 行仍是 3800）已用脚本实测。

那页面上显示的 4598 存在哪里？存在 **DOM** 里。下一节讲它。

---

## 1.2 DOM：浏览器根据 HTML 建出来的对象树

### 白话定义

**DOM**（Document Object Model，文档对象模型）是浏览器读完 HTML 文件后，在内存里建出来的一棵**对象树**。HTML 里的每个标签变成一个元素对象，标签之间的文字变成文字对象。**页面上显示的内容来自 DOM，不是直接来自 HTML 文件。**

### 🖼 图解

```mermaid
graph TB
  A["① 浏览器读取 hello.html<br/>（文件里写的是 3800）"] --> B["② 解析 HTML<br/>在内存里建成 DOM 树"]
  B --> C["③ 按 DOM 树画出页面"]
  C --> D["④ 用户点按钮<br/>JS 修改 DOM 里的文字"]
  D --> E["⑤ 浏览器发现 DOM 变了<br/>重新画这一部分"]
  E --> F["⑥ 按 F5 刷新<br/>DOM 丢弃，回到 ①"]
```

下图左边是硬盘上的文件，右边是点了两次以后内存里的 DOM 树：

![hello.html 文件和 DOM 树对照](images/ch01-05-文件和DOM对照.png)

树里有两种节点（node，树上的每个点）：

| 节点 | 图中颜色 | 来自 | 例子 |
|---|---|---|---|
| 元素节点（element） | 红色 | HTML 标签 | `h1`、`p`、`button` |
| 文字节点（text） | 绿色 | 标签之间的文字 | `"探头 A：4598 元"` |

树的最顶端是 `document`，代表整个页面。所以 JS 里找元素都从 `document` 开始写，例如 `document.querySelector('#price')`。

> 图里为了好看省略了一种节点：标签之间的换行和空格也会变成文字节点。第 11 章在元素之间查找时会遇到它们。

### 💻 最小可运行代码：在 Console 里直接看 DOM

浏览器的**开发者工具**（DevTools）能直接查看和修改 DOM。打开 `hello.html`，按 `F12`，切到 **Console**（中文界面叫「控制台」）面板，在 `>` 后面逐行输入，每行按回车：

```js
// 在 hello.html 的 Console 里逐行输入
document.body.children
document.querySelector('#title').textContent
document.querySelector('#price').firstChild.nodeName
```

### 🔍 拆解运行结果

实测结果（已在 Chromium 151 中用脚本执行相同表达式）：

| 输入 | 结果 | 说明 |
|---|---|---|
| `document.body.children` | 依次是 `h1`、`p`、`button`、`script` 4 个元素 | body 下面的子元素，和图中右边一致 |
| `document.querySelector('#title').textContent` | `'产品价格'` | 读出元素里的文字 |
| `document.querySelector('#price').firstChild.nodeName` | `'#text'` | p 元素下面的第一个节点是文字节点 |

> ⚠️ Console 里结果的显示样式（例如 `HTMLCollection(4) [h1#title, p#price, button#btn, script]` 这样的写法、能否展开）是开发者工具界面，未实机验证。

接着切到 **Elements**（中文界面叫「元素」）面板。它显示的是 **DOM 树**，不是 HTML 文件。点一下「涨价 10%」，可以看到 `<p id="price">` 里的文字跟着变了；而 `Ctrl+U` 打开的源代码始终是 3800。

| 看什么 | 显示的是 | 点按钮后会变吗 |
|---|---|---|
| 记事本打开 `hello.html` | 硬盘上的文件 | 不变 |
| 查看网页源代码（`Ctrl+U`） | 浏览器下载到的原文 | 不变 |
| 开发者工具 Elements 面板 | 内存里的 DOM | **会变** |
| 页面本身 | 按 DOM 画出来的结果 | **会变** |

### 改坏一处试试：浏览器会自己改 HTML

DOM 不是 HTML 文件的原样复制。浏览器解析时会按规则补全、修正 HTML。新建 `table.html`：

```html
<!-- D:\webapi-study\ch01\table.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 1 章 浏览器会补全 HTML</title>
</head>
<body>
  <!-- 故意不写 tbody，看浏览器建 DOM 时会不会自己补上 -->
  <table border="1">
    <tr><td>探头 A</td><td>3800</td></tr>
    <tr><td>主机 B</td><td>52000</td></tr>
  </table>
</body>
</html>
```

![table.html 打开后的页面](images/ch01-03-表格页面.png)

文件里没有 `<tbody>`。在 Console 里运行：

```js
// 在 table.html 的 Console 里输入
document.querySelector('table').outerHTML
```

实测结果（`outerHTML` 返回元素自己连同里面的内容，写成 HTML 文字）：

```html
<table border="1">
    <tbody><tr><td>探头 A</td><td>3800</td></tr>
    <tr><td>主机 B</td><td>52000</td></tr>
  </tbody></table>
```

浏览器自己加了 `<tbody>`。这说明 DOM 是浏览器按规则建出来的结果。以后写 `document.querySelector('table > tr')`（找 table 下一级的 tr）会找不到任何元素，因为在 DOM 里 tr 的上一级是 tbody。

### 业务场景

价格申请页面上，用户改了数量，合计金额马上变化；审批页上点「通过」，这一行的状态变成绿色的「已通过」。这些都是 JS 改 DOM，页面不用重新加载。

### 什么时候不该靠改 DOM

DOM 只在当前标签页的内存里。下面这些需求，只改 DOM 做不到：

| 需求 | 只改 DOM 的结果 | 应该怎么做 |
|---|---|---|
| 保存修改后的价格 | 刷新就没了 | 用 fetch 发给后端存进数据库（第 27 章） |
| 记住用户选的每页条数 | 关掉页面就没了 | 存进 localStorage（第 32 章） |
| 让别人打开链接看到同样的查询结果 | 别人看到的是初始页面 | 把条件放进网址（第 37 章） |

---

## 1.3 Web API：浏览器提供给 JS 用的功能

### 白话定义

**Web API**（浏览器编程接口）是浏览器预先做好、让 JavaScript 调用的对象、属性和方法。JS 语言本身只会计算、处理文字和数组；找元素、改页面、发请求、存数据，都要通过 Web API 让浏览器去做。

### 💻 在 hello.html 里分一分

把 `hello.html` 的 script 拆开，看每一部分是谁提供的：

| 代码 | 谁提供 | 作用 |
|---|---|---|
| `let price = 3800;` | JS 语言 | 定义变量 |
| `Math.round(price * 1.1)` | JS 语言 | 乘法和四舍五入 |
| `'探头 A：' + price + ' 元'` | JS 语言 | 拼接文字 |
| `function () { ... }` | JS 语言 | 定义函数 |
| `document.querySelector('#price')` | **Web API**（DOM） | 在页面里找元素 |
| `btn.addEventListener('click', ...)` | **Web API**（事件） | 点击时运行函数 |
| `priceText.textContent = ...` | **Web API**（DOM） | 修改元素文字 |

```mermaid
graph TB
  A["JavaScript 引擎<br/>运行 let、函数、Math、数组"] --> B["调用 Web API<br/>document、addEventListener"]
  B --> C["浏览器去做实际工作<br/>改 DOM、监听点击"]
  C --> D["页面变化"]
```

### 🔍 证明：离开浏览器，Web API 就没有了

同一种 JavaScript 语言，除了浏览器，还能在 Node.js（在电脑上直接运行 JS 的程序）里运行。Node.js 有 JS 语言的全部功能，但没有页面，所以没有 `document`。

如果你电脑上装了 Node.js，可以在 PowerShell 里试（没装可以跳过，看下面的实测结果）：

```powershell
# 在任意目录执行
node -e "console.log(typeof Math, typeof JSON, typeof document, typeof window)"
node -e "document.title"
```

实测输出（Node.js 24.24.0）：

```text
object object undefined undefined
```

```text
ReferenceError: document is not defined
```

`typeof` 返回值的类型名称，`undefined` 表示根本没有这个东西。对比在浏览器 Console 里的结果：

| 表达式 | 浏览器（实测 Chromium 151） | Node.js 24（实测） | 属于 |
|---|---|---|---|
| `typeof Math` | `'object'` | `'object'` | JS 语言 |
| `typeof JSON` | `'object'` | `'object'` | JS 语言 |
| `typeof document` | `'object'` | `'undefined'` | Web API |
| `typeof window` | `'object'` | `'undefined'` | Web API |
| `typeof fetch` | `'function'` | `'function'` | 两边都有（Node.js 后来也实现了 fetch） |
| `typeof setTimeout` | `'function'` | `'function'` | 两边都有 |

`fetch`、`setTimeout` 原本是浏览器的功能，Node.js 后来照着实现了一份。判断标准很简单：**和页面、浏览器窗口有关的（document、localStorage、location），只有浏览器有。**

### 改坏一处试试：方法名拼错

把 `hello.html` 里的

```js
const btn = document.querySelector('#btn');
```

改成（少了一个 c）：

```js
const btn = document.querySeletor('#btn');
```

保存后刷新，点按钮没有反应。按 F12 看 Console，有一行红色报错（实测）：

```text
TypeError: document.querySeletor is not a function
```

意思是：`document` 上没有叫 `querySeletor` 的东西，自然也不能当函数调用。**这一行出错后，script 里后面的代码都不再运行**，所以 `addEventListener` 没执行，按钮也就没反应。

> 浏览器 Console 里的报错前面通常还有 `Uncaught`（没被捕获），后面会显示文件名和行号，点它可以跳到出错的代码。这部分显示样式未实机验证。

Web API 的名字区分大小写、一个字母都不能错。这也是开发时要常开 Console 的原因：页面没反应时，答案通常就在那行红字里。

### 什么时候不该用 Web API

| 场景 | 为什么不该用 | 应该怎么做 |
|---|---|---|
| 判断用户有没有权限、算最终价格 | 浏览器里的 JS 和 DOM 用户都能改（你刚才在 Console 里就能改） | 放在后端判断和计算，前端只负责显示 |
| 想在后端程序里调用 `document`、`localStorage` | 后端没有浏览器，没有这些 API | 用后端自己的类库 |

---

## 1.4 window：浏览器给每个页面准备的全局对象

### 白话定义

**`window`** 是浏览器为每个页面（每个标签页）准备的全局对象，代表这个浏览器窗口。Web API 基本都挂在它上面。直接写 `document`，其实就是 `window.document` 的省略写法。

### 💻 最小可运行代码

在 `hello.html` 的 Console 里逐行输入：

```js
// 在 hello.html 的 Console 里逐行输入
window.document === document
typeof window.alert
window.alert('你好')
'Math' in window
```

### 🔍 拆解运行结果

| 输入 | 结果（实测） | 说明 |
|---|---|---|
| `window.document === document` | `true` | 两种写法拿到的是同一个对象 |
| `typeof window.alert` | `'function'` | `alert` 也是 window 上的方法 |
| `window.alert('你好')` | 弹出对话框 | 和直接写 `alert('你好')` 一样 |
| `'Math' in window` | `true` | JS 语言自带的 `Math` 也挂在 window 上 |

> `window.alert('你好')` 弹出对话框的外观是浏览器界面，未实机验证。

最后一行说明：**window 上既有 Web API，也有 JS 语言自带的东西。** 所以不能用“在不在 window 上”来区分两者，还是用上一节的标准：和页面、浏览器有关的才是 Web API。

```mermaid
graph TB
  W["window（当前标签页的全局对象）"] --> A["Web API<br/>document、alert、fetch<br/>localStorage、location、history"]
  W --> B["JS 语言自带<br/>Math、JSON、Array、Promise"]
  W --> C["你在顶层用 var 定义的变量<br/>（见下面的改坏实验）"]
```

每个标签页有自己的 `window`。两个标签页打开同一个 `hello.html`，一个涨价，另一个不受影响。

### 改坏一处试试：全局变量和 window 撞名

在 script 最外层用 `var` 定义的变量，会变成 window 的属性。window 上本来就有很多属性，撞上了就会出怪事。`window.name` 是浏览器自带的属性（窗口名），值永远是字符串。实测：

```html
<!-- 实验用代码，放在任意页面的 script 里 -->
<script>
  var name = 123;
  console.log(typeof name, name, window.name);   // 实测输出：string 123 123
  var price = 3800;
  console.log(window.price);                     // 实测输出：3800
</script>
<script>
  let total = 5;
  console.log(window.total);                     // 实测输出：undefined
</script>
```

| 写法 | 结果 | 原因 |
|---|---|---|
| `var name = 123` | `typeof name` 是 `'string'` | 赋值给了浏览器自带的 `window.name`，它会把数字转成字符串 |
| `var price = 3800` | `window.price` 是 3800 | 顶层 `var` 变量挂到了 window 上 |
| `let total = 5` | `window.total` 是 `undefined` | `let` / `const` 不会挂到 window 上 |

这就是本教程一律用 `let` 和 `const`、不用 `var` 的原因。

### 改坏一处试试：window 写错

在 `hello.html` 的 `let price = 3800;` 下一行加一句：

```js
windows.alert('hi');
```

刷新后不弹框，按钮也没反应。Console 报错（实测）：

```text
ReferenceError: windows is not defined
```

`ReferenceError` 表示变量根本不存在（多写了一个 s）；前面的 `TypeError` 表示变量存在，但用法不对（拿不是函数的东西当函数调用）。这两种错误后面会经常见到。

### 什么时候不该用 window

| 场景 | 为什么不该用 | 应该怎么做 |
|---|---|---|
| 用 `window.xxx = ...` 在不同函数之间共享数据 | 所有脚本都能改，容易撞名，出错难查 | 用 `let` / `const` 变量；第 3 章的 `type="module"` 会让每个文件的变量互不干扰 |
| 用 window 在两个标签页之间传数据 | 每个标签页的 window 是独立的 | 用 localStorage（第 32 章） |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 在开发者工具 Elements 面板里改了文字或样式，刷新后全没了 | Elements 改的是内存里的 DOM，不是 HTML 文件 | 在面板里试好效果后，回到文件里改同样的地方并保存 |
| 「查看网页源代码」里找不到 JS 生成或修改后的内容 | 源代码显示的是下载到的原文，不是 DOM | 看当前页面结构用 Elements 面板，或在 Console 里用 `outerHTML` |
| 中文全变成 `�` 和看不懂的符号，数字和英文正常（见下图） | 文件按 ANSI（中文 Windows 上是 GBK）保存，但第 6 行写的是 `utf-8`，浏览器按 UTF-8 去读 GBK 的字节 | 记事本「另存为」时编码选 UTF-8，重新保存后刷新 |
| 点按钮没反应，页面也没有任何提示 | JS 报错只显示在 Console 里，不会弹在页面上；出错那一行之后的代码不再运行 | 写页面时一直开着 F12 的 Console，看红字报错 |
| `var name = 123` 之后 `typeof name` 变成 `'string'` | 顶层 `var` 变量挂到 window 上，和浏览器自带的 `window.name` 撞名 | 用 `let` / `const` 定义变量 |

下图是**故意做错**的效果：把 `hello.html` 存成 GBK 编码后打开（实测截图）。标题「产品价格」、按钮「涨价 10%」里的中文都变成了乱码，只有 `A`、`3800`、`10%` 这些英文和数字是对的。你的页面如果长这样，按上表第 3 行重新保存成 UTF-8 即可。

![故意做错：文件存成 GBK 编码时，中文全变成乱码](images/ch01-04-编码不对出现乱码.png)

## 🎯 动手练习

**练习 1：在 Console 里改标题**

打开 `hello.html`，不改文件，只在 Console 里输入一行代码，把页面标题「产品价格」改成「超声产品价格表」。

验收标准：

- 页面上的大标题变成「超声产品价格表」。
- 按 F5 刷新后，标题变回「产品价格」。能说出为什么会变回去。

**练习 2：加一个「恢复原价」按钮**

复制 `hello.html`，另存为 `restore.html`，加一个「恢复原价」按钮。

验收标准：

- 点两次「涨价 10%」显示 4598 元，点「恢复原价」显示 3800 元。
- 恢复之后再点一次「涨价 10%」，显示 **4180** 元（不是 5058 元）。

提示：照着已有按钮的写法照抄就行，注意 `price` 变量。

卡住了看文末参考答案。

## 📌 一句话总结

页面显示的是内存里的 DOM，JS 通过 Web API 修改它，刷新后从文件重建。

## 下一章

每次用记事本改代码、再去浏览器刷新太麻烦。第 2 章用 Visual Studio 2026 建一个 .NET 10 网站来放练习页面，并把开发者工具的 Console、Elements 面板用熟。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

在 Console 里输入：

```js
// 在 hello.html 的 Console 里输入
document.querySelector('#title').textContent = '超声产品价格表'
```

思路：先用 `querySelector` 找到 id 为 `title` 的 h1，再给它的 `textContent` 赋新值。实测改完后标题是「超声产品价格表」，刷新后是「产品价格」。会变回去是因为你只改了内存里的 DOM，刷新时浏览器重新读取 `hello.html`，按文件里的内容重建 DOM。

### 练习 2

```html
<!-- D:\webapi-study\ch01\restore.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 1 章 练习 2：恢复原价</title>
</head>
<body>
  <h1 id="title">产品价格</h1>
  <p id="price">探头 A：3800 元</p>
  <button id="btn">涨价 10%</button>
  <button id="reset">恢复原价</button>

  <script>
    // 原价单独存一份，恢复时才知道回到多少
    const originalPrice = 3800;
    let price = originalPrice;

    const priceText = document.querySelector('#price');
    const btn = document.querySelector('#btn');
    const reset = document.querySelector('#reset');

    btn.addEventListener('click', function () {
      price = Math.round(price * 1.1);
      priceText.textContent = '探头 A：' + price + ' 元';
    });

    reset.addEventListener('click', function () {
      // 变量和页面文字要一起改：只改文字，下次涨价会从旧的 price 接着算
      price = originalPrice;
      priceText.textContent = '探头 A：' + price + ' 元';
    });
  </script>
</body>
</html>
```

思路：页面上显示的数字和 JS 里的 `price` 变量是两份数据，恢复时两份都要改。

实测结果：

| 操作 | 正确写法 | 只改文字、不改 `price` 的写法 |
|---|---|---|
| 点两次涨价 | 4598 元 | 4598 元 |
| 点恢复原价 | 3800 元 | 3800 元 |
| 再点一次涨价 | **4180 元** | **5058 元**（从 4598 接着涨） |

只改文字时，页面显示的 3800 和变量里的 4598 对不上。这种“数据和显示不同步”的问题，第 12 章会用「数据变了就整块重新渲染」的办法解决。
