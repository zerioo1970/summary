# 第 3 章 脚本什么时候运行

## 这一章解决什么问题

把第 1 章的脚本从 `<body>` 最后挪到 `<head>` 里，页面马上报错 `Cannot read properties of null`，明明元素就在页面上。原因是脚本运行得太早，元素还没建出来。这一章讲清楚浏览器读 HTML、建 DOM、运行脚本的先后顺序，然后定下全书统一的写法：脚本放进单独的 `.js` 文件，用 `<script type="module">` 加载。

## 开始之前

- 上一章你已经会了：用 VS 2026 运行 `WebApiStudy` 网站，页面放在 `wwwroot` 下；用 Console 看输出、用 Elements 看 DOM。
- 本章文件放在 `wwwroot\ch03\`。可以把 `launchSettings.json` 里的 `launchUrl` 改成 `ch03/`，也可以直接在地址栏输入地址。
- 网站一直开着就行，新建或修改 html、js 文件后保存，在浏览器按 F5 刷新。

---

## 3.1 浏览器边读边建，遇到脚本就停下来运行

### 白话定义

浏览器从上往下**一边读 HTML、一边建 DOM**。读到普通的 `<script>` 时，它会**暂停建 DOM**，先把这段脚本运行完，再接着往下读。所以脚本运行时，只有它**上面**的元素已经在 DOM 里了，下面的还不存在。

### 🖼 图解

```mermaid
graph TB
  A["读到 &lt;head&gt;"] --> B["读到 head 里的 &lt;script&gt;<br/>暂停，运行脚本"]
  B --> C["此时 DOM 里还没有 h1<br/>querySelector 返回 null"]
  C --> D["脚本运行完，继续往下读"]
  D --> E["读到 &lt;body&gt; 和 &lt;h1&gt;<br/>h1 建进 DOM"]
  E --> F["读完整个文件<br/>触发 DOMContentLoaded 事件"]
```

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch03\head.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 3 章 脚本放在 head 里</title>
  <script>
    // 浏览器读到这里就停下来运行脚本，此时下面的 h1 还没建出来
    const title = document.querySelector('#title');
    console.log('找到的元素：', title);
    console.log('标题文字：', title.textContent);
  </script>
</head>
<body>
  <h1 id="title">产品价格</h1>
</body>
</html>
```

打开 `http://localhost:5080/ch03/head.html`，按 F12 看 Console。

### 🔍 拆解运行结果

实测 Console：

```text
找到的元素： null
Uncaught TypeError: Cannot read properties of null (reading 'textContent')
```

| 行 | 发生了什么 |
|---|---|
| `document.querySelector('#title')` | DOM 里还没有 id 为 `title` 的元素，返回 `null`（表示“什么都没有”） |
| `console.log('找到的元素：', title)` | 打印出 `null` |
| `title.textContent` | 对 `null` 读属性，报 `TypeError`，脚本停止 |

页面上的「产品价格」照样显示出来了，因为脚本出错只是这段脚本停止，浏览器会继续读 HTML、建 DOM。这就是“页面看着好好的，Console 里却有红字”的常见原因。

### 💻 看完整的运行顺序

下面这个页面把各种写法放在一起，每段脚本都打印一下「此时能不能找到 h1」：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch03\order.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 3 章 脚本运行顺序</title>
  <script src="order-defer.js" defer></script>
  <script type="module" src="order-module.js"></script>
  <script>
    console.log('① head 里的普通脚本，h1 =', document.querySelector('h1'));

    document.addEventListener('DOMContentLoaded', function () {
      console.log('⑤ DOMContentLoaded：DOM 建好了');
    });
    window.addEventListener('load', function () {
      console.log('⑥ load：图片等资源也加载完了');
    });
  </script>
</head>
<body>
  <h1>产品价格</h1>
  <script>
    console.log('② body 最后的普通脚本，h1 =', document.querySelector('h1'));
  </script>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch03\order-defer.js
console.log('③ defer 脚本，h1 =', document.querySelector('h1'));
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch03\order-module.js
console.log('④ module 脚本，h1 =', document.querySelector('h1'));
```

`<script src="文件名">` 表示从外部文件加载脚本，文件路径相对于当前页面，`order-defer.js` 就是同一个文件夹里的文件。

打开 `http://localhost:5080/ch03/order.html`，实测 Console 输出顺序：

```text
① head 里的普通脚本，h1 = null
② body 最后的普通脚本，h1 = <h1>产品价格</h1>
③ defer 脚本，h1 = <h1>产品价格</h1>
④ module 脚本，h1 = <h1>产品价格</h1>
⑤ DOMContentLoaded：DOM 建好了
⑥ load：图片等资源也加载完了
```

> 顺序和 null 已实测；元素在 Console 里显示成 `<h1>产品价格</h1>`、可以点开，是开发者工具的显示方式，未实机验证。

注意：`defer` 和 `module` 的脚本写在 head 里、写在 ① 前面，却在 ② 后面才运行。下面两节讲原因。

| 事件 | 什么时候触发 |
|---|---|
| `DOMContentLoaded` | HTML 全部读完、DOM 建好、defer 和 module 脚本运行完 |
| `load` | 在此基础上，图片、样式表等资源也全部加载完 |

### 改坏一处试试

把 `head.html` 里的 `<script>` 改成 `<script defer>`，刷新。实测报错和原来一模一样：`defer` 只对用 `src` 加载的外部文件起作用，写在标签里面的内联脚本加了也没用。

### 什么时候不该把脚本放在 head 里

普通脚本（没有 `defer` 也没有 `type="module"`）要操作页面元素时，不能放在 head 里，也不能放在要操作的元素上面。下面两节给出更好的写法。

---

## 3.2 defer：等 DOM 建好再运行

### 白话定义

**`defer`**（推迟）是 `<script src="...">` 的一个属性：浏览器读到它时**先在后台下载文件，不暂停建 DOM**，等整个 HTML 读完、DOM 建好后再运行，并且在 `DOMContentLoaded` 之前运行。

### 💻 最小可运行代码

把 `head.html` 的脚本挪到外部文件，加上 `defer`（这也是练习 1 的答案方向，这里先看效果）：

```html
<script src="head-fixed.js" defer></script>
```

运行顺序见上一节的 ③：DOM 建好以后才运行，所以能找到 h1。

### 🔍 拆解

| 写法 | 下载时是否暂停建 DOM | 什么时候运行 | 能不能找到下面的元素 |
|---|---|---|---|
| `<script>` 写在 head（内联） | 不需要下载，直接运行 | 读到时立刻 | 不能 |
| `<script src="a.js">` 写在 head | 暂停，等下载完 | 下载完立刻 | 不能 |
| `<script src="a.js" defer>` | 不暂停 | DOM 建好后，按书写顺序依次运行 | 能 |
| `<script>` 写在 body 最后 | 不需要下载 | 读到时（此时上面的元素都建好了） | 能 |

第 1 章把脚本放在 body 最后也能用。但脚本一多，HTML 结构就被各种 script 打散了；`defer` 让所有脚本都能统一写在 head 里。

### 什么时候不该用 defer

| 场景 | 原因 |
|---|---|
| 内联脚本 | 不起作用（上一节实测） |
| 脚本必须在页面显示前运行，例如根据保存的设置切换深色主题 | 等 DOM 建好再切换，用户会先看到一闪而过的浅色页面；这种少量脚本放在 head 里不加 defer |

---

## 3.3 type="module"：全书统一的写法

### 白话定义

**`<script type="module">`** 表示把脚本当作**模块**（module）加载。和本章有关的有两个特点：

1. **自动推迟**：效果和 `defer` 一样，DOM 建好后再运行，内联写法也有效。
2. **变量只在自己文件里有效**：模块里定义的变量不会变成全局变量，不同文件的变量不会撞名。第 1 章 `var name` 撞名的问题在这里不会出现。

模块还能用 `import` / `export` 在文件之间共享函数，第 31 章用到时再讲。

从本章开始，全书的页面都按下面的方式写：**HTML 只放结构，脚本放进同一文件夹的 `app.js`，在 head 里用 `<script type="module" src="app.js">` 加载。**

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch03\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 3 章 产品价格</title>
  <!-- type="module"：等 DOM 建好才运行，变量只在这个文件里有效 -->
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1 id="title">产品价格</h1>
  <p id="price">探头 A：3800 元</p>
  <button id="btn">涨价 10%</button>
</body>
</html>
```

在 VS 里右键 `ch03` 文件夹 →「添加」→「新建项」，选「JavaScript 文件」，名称填 `app.js`（⚠️ VS 菜单名称未实机验证）：

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch03\app.js
// 这个文件由 index.html 用 <script type="module"> 加载，运行时 DOM 已经建好
let price = 3800;

const priceText = document.querySelector('#price');
const btn = document.querySelector('#btn');

btn.addEventListener('click', function () {
  price = Math.round(price * 1.1);
  priceText.textContent = '探头 A：' + price + ' 元';
});

console.log('app.js 运行了，按钮是：', btn);
```

### 🔍 拆解运行结果

打开 `http://localhost:5080/ch03/`，实测：

- Console 显示 `app.js 运行了，按钮是： <button id="btn">涨价 10%</button>`，说明脚本虽然在 head 里，运行时按钮已经建好。
- 点一次按钮，价格变成 `探头 A：4180 元`。

再在 Console 里逐行输入下面三个名字，实测结果：

| 输入 | 结果 | 说明 |
|---|---|---|
| `priceText` | `ReferenceError: priceText is not defined` | 模块里的变量在模块外面（包括 Console）访问不到 |
| `btn` | `<button id="btn">…</button>` 按钮元素 | 这不是 app.js 里的变量，见下面的说明 |
| `price` | `<p id="price">…</p>` 段落元素 | 拿到的不是 3800，同样见下面的说明 |

为什么 `btn`、`price` 能拿到元素？浏览器有一个历史遗留的规则：**页面上带 `id` 的元素，会自动成为 window 上的同名属性**。所以 Console 里的 `price` 是 `window.price`，也就是 `<p id="price">`，和 app.js 里的 `let price` 不是一回事。

这条规则只会制造混乱，记住两点就够了：

1. 代码里永远用 `document.querySelector('#id')` 找元素，不要直接写 id 当变量用。
2. 调试模块里的变量，用 `console.log` 打出来，或者用第 19 章的断点；不要指望在 Console 里直接输入变量名。

### 改坏一处试试

**实验 1：文件名写错**。把 `index.html` 里的 `src="app.js"` 改成 `src="apps.js"`。实测 Console：

```text
Failed to load resource: the server responded with a status of 404 (Not Found)
```

页面能显示，但按钮没反应。Console 只告诉你 404，鼠标移到这条消息上能看到完整地址 `http://localhost:5080/ch03/apps.js`（⚠️ 界面操作未实机验证）。

**实验 2：双击打开**。在文件资源管理器里双击 `D:\webapi-study\WebApiStudy\wwwroot\ch03\index.html`，地址变成 `file:///...`。实测 Console：

```text
Access to script at 'file:///D:/webapi-study/WebApiStudy/wwwroot/ch03/app.js' from origin 'null' has been blocked by CORS policy: Cross origin requests are only supported for protocol schemes: chrome, chrome-untrusted, data, http, https.
Failed to load resource: net::ERR_FAILED
```

> 实测时路径是测试机上的路径，Windows 上显示的是你的 D 盘路径。

模块只能通过 `http://` 或 `https://` 加载。这就是第 2 章要建网站的原因之一。CORS 是什么，第 30 章细讲。

### 业务场景

一个价格管理页有查询、编辑、导出几块功能，用模块拆成几个 js 文件，每个文件里都可以有自己的 `render`、`list` 变量，不用担心互相覆盖。

### 什么时候不该用 type="module"

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 页面要双击打开、不经过网站 | 模块在 `file://` 下被拦截（实测） | 用网站打开；确实只能双击打开时，用普通脚本放在 body 最后 |
| 需要在 Console 里直接访问脚本里的变量做演示 | 模块变量访问不到 | 临时 `console.log`，或者用断点 |

---

---

## 3.4 async：下载完就运行，顺序不固定

### 白话定义

`<script src="..." async>` 也是**在后台下载、不暂停建 DOM**，和 defer 的区别是：**下载完就立刻运行**，不等 DOM 建好，也不按书写顺序。

下图把四种写法放在同一条时间线上对比：

![四种脚本写法的时间线](images/ch03-02-脚本加载时间线.png)

### 🔍 实测：同一个页面打开三次

测试页面在 head 里放一个 `async` 脚本，body 里有 2 万行文字，脚本运行时打印 `document.readyState`（`loading` 表示还在建 DOM，`interactive` 表示 DOM 已经建好）。同一个页面打开三次，实测：

| 第几次 | Console 的顺序 | 脚本运行时的 readyState |
|---|---|---|
| 1 | async 脚本运行 → DOMContentLoaded | `loading`（DOM 还没建完） |
| 2 | DOMContentLoaded → async 脚本运行 | `interactive` |
| 3 | DOMContentLoaded → async 脚本运行 | `interactive` |

**同一个页面，每次的顺序都可能不同**，取决于脚本下载得快还是慢。

| 写法 | 运行时机 | 多个脚本之间的顺序 |
|---|---|---|
| 普通 | 读到就运行，暂停建 DOM | 按书写顺序 |
| defer / module | DOM 建好后 | 按书写顺序 |
| async | 下载完立刻 | 谁先下完谁先运行 |

### 什么时候用 async

只适合**和页面元素、和其他脚本都没有关系**的独立脚本，例如网站访问统计。要操作页面元素、或者依赖别的脚本的，用 module 或 defer。读别人的代码时看到 async，要知道它运行时 DOM 可能还没建好。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `Cannot read properties of null (reading 'textContent')`，但元素明明在页面上 | 脚本运行时元素还没建进 DOM（实测） | 用 `type="module"` 或外部文件加 `defer` |
| 给内联 `<script>` 加了 `defer`，还是找不到元素 | `defer` 只对带 `src` 的外部脚本有效（实测） | 挪到外部文件，或改成 `type="module"` |
| 双击打开页面，Console 报 `blocked by CORS policy` | 模块不能从 `file://` 加载（实测） | 通过 `http://localhost:5080/...` 打开 |
| 在 Console 里输入变量名，得到的是一个页面元素 | 带 id 的元素会成为 window 上的同名属性（实测 `price` 得到 `<p id="price">`） | 不要在 Console 里直接读模块变量，用 `console.log` |
| 改了 `app.js` 刷新后没变化 | 文件没保存；或者浏览器用了缓存的旧文件 | 先确认已 `Ctrl+S`；仍不变时按 `Ctrl+F5` 强制刷新（⚠️ 浏览器缓存行为未实机验证） |

## 🎯 动手练习

**练习 1：修好 head.html**

复制 `head.html` 为 `answers\head-fixed.html`，**脚本仍然写在 head 里**，用 `defer` 让它不再报错。

验收标准：打开 `http://localhost:5080/ch03/answers/head-fixed.html`，Console 依次显示「找到的元素」（是 h1 元素，不是 null）和 `标题文字： 产品价格`，没有红色报错。

**练习 2：猜输出顺序**

先不要运行，写下你认为下面页面在 Console 里的输出顺序，再建 `answers\quiz.html` 运行验证：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch03\answers\quiz.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 3 章 练习 2：猜顺序</title>
  <script type="module">
    console.log('A');
  </script>
  <script>
    console.log('B');
    document.addEventListener('DOMContentLoaded', function () {
      console.log('C');
    });
  </script>
</head>
<body>
  <p>打开 Console 看输出顺序</p>
  <script>
    console.log('D');
  </script>
</body>
</html>
```

验收标准：你写下的顺序和实际输出一致，并能说出每一个字母为什么排在那里。

卡住了看文末参考答案。

## 📌 一句话总结

普通脚本读到就运行；defer 和 module 等 DOM 建好再运行，全书用 module。

## 下一章

第 1–3 章的 `querySelector('#price')` 一直是照抄的。第 4 章讲它的完整用法：用 CSS 选择器按 id、class、标签、属性找到页面上的任意元素。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch03\answers\head-fixed.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 3 章 练习 1：修好 head 里的脚本</title>
  <!-- 把脚本移到外部文件并加 defer；只给内联脚本加 defer 不起作用 -->
  <script src="head-fixed.js" defer></script>
</head>
<body>
  <h1 id="title">产品价格</h1>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch03\answers\head-fixed.js
const title = document.querySelector('#title');
console.log('找到的元素：', title);
console.log('标题文字：', title.textContent);
```

思路：`defer` 只对外部文件有效，所以要先把脚本内容挪到 `head-fixed.js`。实测 Console 显示找到 h1 元素和 `标题文字： 产品价格`，无报错。把内联脚本改成 `<script type="module">` 也能通过（实测同样不报错），但题目要求用 `defer`。

### 练习 2

实测输出顺序：

```text
B
D
A
C
```

| 字母 | 原因 |
|---|---|
| B | head 里的普通脚本，读到就运行，排第一 |
| D | body 最后的普通脚本，读到就运行 |
| A | 模块脚本虽然写在最前面，但要等 HTML 全部读完、DOM 建好才运行 |
| C | `DOMContentLoaded` 在模块脚本运行完以后才触发 |
