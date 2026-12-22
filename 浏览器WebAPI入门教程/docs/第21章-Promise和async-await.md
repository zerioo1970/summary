# 第 21 章 Promise 和 async/await

## 这一章解决什么问题

查询接口要等几百毫秒才返回结果。第 20 章讲过，JS 不能停下来干等，否则整个页面会卡住；可是「先发请求，等结果回来，再把结果显示到表格里」这种顺序，又该怎么写？这一章讲 JS 表达「将来才会有的结果」的方式 **Promise**，以及让这种代码可以从上往下顺着写的 **async / await**。第 24 章的 `fetch` 返回的就是 Promise，这一章是为它打基础。

## 开始之前

- 上一章你已经会了：`setTimeout`；JS 一次只运行一段代码，耗时的等待交给浏览器在后台做。
- 本章用一个**模拟接口**（`fake-api.js`，用 setTimeout 等 800 毫秒再给结果），不需要后端。第 24 章换成真正的接口。
- 本章文件放在 `wwwroot\ch21\`，打开 `http://localhost:5080/ch21/`。

---

## 21.1 Promise：一张“将来给你结果”的凭条

### 白话定义

**Promise**（承诺）是一个对象，代表一个**现在还没有、将来才会有的结果**。就像去取证窗口办事，先拿到一张回执单，事情办好了凭它取结果。

一个 Promise 有三种状态：

| 状态 | 含义 |
|---|---|
| pending（等待中） | 刚创建，结果还没出来 |
| fulfilled（已成功） | 有结果了，带着一个值 |
| rejected（已失败） | 出错了，带着一个错误 |

状态只会从 pending 变成另外两种之一，变了就不再变。

拿到 Promise 后，用 **`.then(函数)`** 登记「成功时做什么」，用 **`.catch(函数)`** 登记「失败时做什么」。和事件监听一样，是**登记**，不是马上运行。

### 🖼 图解

```mermaid
graph TB
  A["调用 queryProducts('主机')"] --> B["立刻返回一个 Promise<br/>状态：pending"]
  B --> C["代码继续往下运行<br/>不等结果"]
  C --> D["800 毫秒后 resolve(结果)<br/>状态变成 fulfilled"]
  D --> E["事件循环运行 then 里登记的函数<br/>拿到结果"]
```

### 💻 最小可运行代码

模拟接口：

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch21\fake-api.js
// 模拟一个要等 800 毫秒才返回结果的查询接口。第 24 章会换成真正的后端接口
const products = [
  { id: 1, name: '探头 A', price: 3800 },
  { id: 2, name: '主机 B', price: 52000 },
  { id: 3, name: '探头 D', price: 6500 },
];

// 返回一个 Promise：800 毫秒后，要么成功给出结果，要么失败给出错误
export function queryProducts(keyword) {
  return new Promise((resolve, reject) => {
    setTimeout(() => {
      if (keyword === '出错') {
        reject(new Error('服务器开小差了，请稍后再试'));
      } else {
        resolve(products.filter((p) => p.name.includes(keyword)));
      }
    }, 800);
  });
}
```

| 写法 | 作用 |
|---|---|
| `new Promise((resolve, reject) => { ... })` | 创建 Promise。浏览器立即运行里面的函数，并传进两个函数：`resolve(值)` 表示成功，`reject(错误)` 表示失败 |
| `export function` | 让这个函数可以被别的模块文件 `import`（第 31 章细讲） |
| `name.includes(keyword)` | 字符串里是否包含 keyword，JS 语言自带 |

日常开发中你很少自己 `new Promise`，`fetch` 等 Web API 会直接返回 Promise 给你。这里自己写一个，是为了看清它是怎么工作的。

页面和脚本：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch21\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 21 章 Promise 和 async/await</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品查询（模拟接口）</h1>
  <form id="search">
    名称：<input id="keyword" value="探头">
    <button>查询</button>
  </form>
  <p>提示：输入「出错」可以模拟接口失败。</p>
  <p id="status"></p>
  <ul id="list"></ul>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch21\app.js
// import：从另一个模块文件里拿到它 export 出来的函数（第 31 章细讲）
import { queryProducts } from './fake-api.js';

const form = document.querySelector('#search');
const keyword = document.querySelector('#keyword');
const status = document.querySelector('#status');
const list = document.querySelector('#list');

// 1. 用 then / catch 拿结果：先登记“成功了做什么、失败了做什么”
const promise = queryProducts('主机');
console.log('刚调用完，拿到的是：', promise);
promise
  .then((rows) => console.log('then 拿到结果：', rows.length, '条'))
  .catch((error) => console.log('catch 拿到错误：', error.message));
console.log('这一行比 then 里的先运行');

// 2. 用 async / await：等结果的代码可以从上往下写
form.addEventListener('submit', async (event) => {
  event.preventDefault();
  status.textContent = '查询中……';
  list.replaceChildren();

  try {
    // await：在这里等 Promise 有结果，拿到成功的值；失败时跳到 catch
    const rows = await queryProducts(keyword.value);
    status.textContent = '找到 ' + rows.length + ' 条';
    for (const row of rows) {
      const li = document.createElement('li');
      li.textContent = row.name + '：' + row.price + ' 元';
      list.append(li);
    }
  } catch (error) {
    status.textContent = '查询失败：' + error.message;
  }
});
```

本节看第 1 段。

### 🔍 拆解运行结果

打开页面，实测 Console 依次输出：

```text
刚调用完，拿到的是： Promise
这一行比 then 里的先运行
then 拿到结果： 1 条
```

> 在开发者工具的 Console 里，第一行会显示成 `Promise {<pending>}`，可以展开查看状态，这个显示样式未实机验证。

- 调用 `queryProducts` 立刻返回，拿到的是 Promise 对象，不是结果。
- 第三行代码先于 then 里的函数运行：then 只是登记，800 毫秒后结果出来才运行。即使 Promise 一开始就是成功的，then 的回调也要等当前代码运行完，作为**微任务**才运行（第 20 章 20.4）。
- `then` 和 `catch` 可以接着写，叫**链式调用**。

### 什么时候不该用 then 写长流程

步骤一多，`then(...).then(...).then(...)` 嵌套起来很难读，中间某一步要用到前一步的结果时更麻烦。下一节的 `await` 能把同样的流程写成普通的从上往下的代码。读别人的老代码时会经常看到 then，要认识它。

---

## 21.2 async / await：像普通代码一样等结果

### 白话定义

- **`await Promise`**：等这个 Promise 有结果。成功时，整个表达式的值就是成功的值；失败时，抛出错误（像 `throw` 一样）。
- **`async`**：写在函数前面，表示这是一个**异步函数**，里面才能用 `await`。异步函数本身也返回一个 Promise。

关键点：**`await` 只是让「这个函数」停在这里等，不会让整个页面停住**。等待期间，浏览器照样处理别的点击、运行别的定时器、刷新页面；结果出来后，事件循环再回到这个函数接着往下运行。

![Promise 的三种状态和 await 的过程](images/ch21-02-Promise状态.png)

### 💻 最小可运行代码

`app.js` 第 2 段。监听函数写成了 `async (event) => { ... }`。

### 🔍 拆解运行结果

点「查询」（名称是「探头」），实测：

| 时间 | 页面 |
|---|---|
| 刚点完 | `查询中……` |
| 约 0.8 秒后 | `找到 2 条`，下面列出 `探头 A：3800 元`、`探头 D：6500 元` |

![查询结果](images/ch21-01-查询结果.png)

改成「彩超」查询，实测 `找到 0 条`。

`const rows = await queryProducts(keyword.value);` 这一行的含义是：发起查询，**等**结果回来，把结果放进 `rows`，再往下走。读起来和同步代码一样，这就是 await 的价值。

另外，在 `type="module"` 的脚本**最外层**也可以直接写 `await`（不需要 async 函数）。实测一个模块里写 `const rows = await queryProducts('探头');`，打印出 `顶层 await 拿到 2 条`。

### 改坏一处试试：忘了 await

把 `const rows = await queryProducts(keyword.value);` 的 `await` 去掉，加一行 `console.log(rows);`。实测点「查询」后：

- Console 打印 `Promise`：`rows` 是 Promise 对象，不是数组。
- 页面显示 `查询失败：rows is not iterable`：`for (const row of rows)` 不能遍历 Promise，报错后跳进了 catch。

**拿到的值显示成 Promise、或者 `.length` 是 undefined，第一个要查的就是有没有漏写 await。**

### 改坏一处试试：在普通函数里写 await

把监听函数前面的 `async` 去掉。实测打开页面就报：

```text
SyntaxError: Unexpected reserved word
```

整个 app.js 都没有运行（连第 1 段也没有）。报错位置指向 `await` 那一行。**用了 await 的函数，前面必须加 async。**

### 什么时候不该用 await

几个互不依赖的请求（例如同时查产品列表和分类列表），一个个 await 会变成「查完一个再查下一个」，总时间是两者之和。这种情况可以用 `Promise.all([请求1, 请求2])` 同时等（⚠️ 本教程不展开，用到时查 MDN）。

---

## 21.3 try / catch：处理失败

### 白话定义

`await` 的 Promise 失败时，会像 `throw` 一样抛出错误。用 **`try { ... } catch (error) { ... }`** 包住：`try` 里任何一行出错，就跳到 `catch`，`error` 是那个错误对象，`error.message` 是错误文字。还可以加 **`finally { ... }`**：不管成功失败，最后都会运行，常用来恢复按钮状态。

### 💻 最小可运行代码

`app.js` 第 2 段的 try / catch。

### 🔍 拆解运行结果

输入「出错」后查询，实测约 0.8 秒后显示：`查询失败：服务器开小差了，请稍后再试`。这句话来自 `fake-api.js` 里 `reject(new Error('...'))` 的参数。

### 改坏一处试试：失败了却没人处理

建一个只有两行的模块，不写 catch：

```js
import { queryProducts } from './fake-api.js';
queryProducts('出错').then((rows) => console.log(rows));
```

实测 0.8 秒后 Console 出现红色报错 `Error: 服务器开小差了，请稍后再试`。开发者工具里这类错误前面会标 `Uncaught (in promise)`，意思是「一个失败的 Promise 没有人处理」（⚠️ 前缀的显示未实机验证）。用户在页面上什么也看不到，只觉得「点了没反应」。

**每个 await 都要放在 try / catch 里，失败时给用户一个看得见的提示。**

### 业务场景

查询、保存、删除，任何和后端交互的操作都可能失败：网络断了、服务器出错、数据被别人改了。用户必须能看到「失败了、为什么失败」，而不是一直显示「查询中……」。

### 什么时候不该吞掉错误

`catch (error) { }` 里什么都不写，错误就悄无声息地消失了，比不写 catch 更难排查。catch 里至少要给用户提示，或 `console.error(error)`。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 拿到的值打印出来是 `Promise`，`.length` 是 undefined | 漏写了 await（实测） | 加上 `await` |
| `rows is not iterable` | 同上，对 Promise 用了 for...of（实测） | 加上 `await` |
| 整个脚本不运行，报 `Unexpected reserved word` | 在没有 async 的函数里用了 await（实测） | 函数前加 `async` |
| Console 红字 `Uncaught (in promise)`，页面没反应 | Promise 失败了但没有 catch（实测报错） | 用 try / catch 包住 await |
| 一直显示「查询中……」 | 失败时没有改提示文字 | catch 里写失败提示；或在 finally 里统一收尾 |

## 🎯 动手练习

新建 `answers\steps.html`，内容如下；再写 `answers\steps.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch21\answers\steps.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 21 章 练习：审批流程</title>
  <script type="module" src="steps.js"></script>
</head>
<body>
  <h1>审批流程（模拟）</h1>
  <p>
    <button id="run">开始审批</button>
    <label><input id="reject" type="checkbox"> 让财务驳回</label>
  </p>
  <ol id="log"></ol>
</body>
</html>
```

**练习 1：wait 函数**

写一个 `wait(ms)` 函数，返回一个 Promise，`ms` 毫秒后成功。再写一个 `approve(name, rejectIt)`：等 500 毫秒，`rejectIt` 为 `false` 时成功并给出「XX通过」，为 `true` 时失败，错误文字是「XX驳回」。

**练习 2：按顺序审批**

点「开始审批」：记录「提交申请」，等 300 毫秒，然后依次等经理、财务、总经理审批，每一步把结果记到列表里，全部通过后记录「审批完成」。任何一步失败，记录「审批终止：原因」，后面的步骤不再进行。审批过程中按钮禁用，结束后（不管成功失败）恢复。

验收标准：

- 不勾选「让财务驳回」：依次出现「提交申请、经理通过、财务通过、总经理通过、审批完成」。
- 勾选后：依次出现「提交申请、经理通过、审批终止：财务驳回」，没有总经理那一步。
- 审批进行中按钮是禁用的，结束后可以再点。

卡住了看文末参考答案。

## 📌 一句话总结

Promise 代表将来的结果；在 async 函数里 await 它，用 try/catch 处理失败。

## 下一章

用户在搜索框里每打一个字就查一次，打 5 个字发 5 次查询。第 22 章把定时器和本章的 await 组合起来：用户停止输入 300 毫秒后才查询。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch21\answers\steps.js
const log = document.querySelector('#log');
function record(text) {
  const li = document.createElement('li');
  li.textContent = text;
  log.append(li);
}

// 练习 1：wait(ms) 返回一个 Promise，ms 毫秒后成功
function wait(ms) {
  return new Promise((resolve) => {
    setTimeout(resolve, ms);
  });
}

// 某个审批人审批：等 500 毫秒；rejectIt 为 true 时失败
function approve(name, rejectIt) {
  return new Promise((resolve, reject) => {
    setTimeout(() => {
      if (rejectIt) {
        reject(new Error(name + '驳回'));
      } else {
        resolve(name + '通过');
      }
    }, 500);
  });
}

// 练习 2：按顺序等三个审批，任何一步失败就停止并显示原因
document.querySelector('#run').addEventListener('click', async () => {
  log.replaceChildren();
  const btn = document.querySelector('#run');
  btn.disabled = true;
  try {
    record('提交申请');
    await wait(300);
    record(await approve('经理', false));
    record(await approve('财务', document.querySelector('#reject').checked));
    record(await approve('总经理', false));
    record('审批完成');
  } catch (error) {
    record('审批终止：' + error.message);
  } finally {
    // finally：不管成功还是失败，最后都会运行
    btn.disabled = false;
  }
});
```

思路：`wait` 把 setTimeout 包成 Promise，`setTimeout(resolve, ms)` 就是「ms 毫秒后调用 resolve」。审批流程里每一步 `await`，上一步完成才进行下一步；财务一旦 reject，`await` 抛出错误，直接跳到 catch，后面的总经理不会运行。按钮的恢复写在 finally 里，两种结果都会执行。

实测：不勾选时列表为「提交申请、经理通过、财务通过、总经理通过、审批完成」，进行中按钮 `disabled` 为 `true`，结束后为 `false`；勾选后为「提交申请、经理通过、审批终止：财务驳回」，按钮恢复。
