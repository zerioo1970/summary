# 第 20 章 定时器

## 这一章解决什么问题

「已保存」提示要 3 秒后自动消失；「获取验证码」按钮点完要倒数 60 秒才能再点；页面右上角的时钟要每秒走一格。这些都要让代码**过一段时间再运行**或者**每隔一段时间运行一次**。这一章讲两个定时器 `setTimeout` 和 `setInterval`，并用「事件循环」解释两个常见的疑问：为什么 `setTimeout(..., 0)` 不是立刻运行，为什么一段算得很久的代码会让整个页面卡住。

## 开始之前

- 上一章你已经会了：用断点和单步执行调试。
- 第 13 章：监听函数是「交给浏览器，等事件发生时再调用」。定时器的回调也是这个思路。
- 本章文件放在 `wwwroot\ch20\`，打开 `http://localhost:5080/ch20/`。

---

## 20.1 setTimeout：过一段时间运行一次

### 白话定义

**`setTimeout(函数, 毫秒数)`**：过这么多毫秒后，运行一次这个函数。它**马上返回**一个数字编号（定时器 ID），不会停在这里等。

**`clearTimeout(编号)`**：时间还没到时，取消这个定时器，函数就不会运行了。传 `null` 或已经运行过的编号也不会报错。

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch20\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 20 章 定时器</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>定时器</h1>
  <p>当前时间：<span id="clock"></span></p>

  <p>
    <button id="save">保存</button>
    <span id="toast" class="toast" hidden>已保存</span>
  </p>
  <p>
    <button id="code">获取验证码</button>
  </p>
  <p>
    <button id="order">看运行顺序</button>
    <button id="busy">让页面忙 2 秒</button>
  </p>
  <ol id="log"></ol>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch20\style.css */
.toast { background: #e6f4ea; color: #137333; padding: 2px 8px; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch20\app.js
const log = document.querySelector('#log');
function record(text) {
  const li = document.createElement('li');
  li.textContent = text;
  log.append(li);
}

// 1. setInterval：每 1000 毫秒运行一次，更新时钟
const clock = document.querySelector('#clock');
function showTime() {
  clock.textContent = new Date().toLocaleTimeString('zh-CN');
}
showTime();
setInterval(showTime, 1000);

// 2. setTimeout：3 秒后自动隐藏提示。再次点击时先取消上一次的定时器
const toast = document.querySelector('#toast');
let toastTimer = null;
document.querySelector('#save').addEventListener('click', () => {
  toast.hidden = false;
  clearTimeout(toastTimer);                 // 没有定时器时传 null 也不会报错
  toastTimer = setTimeout(() => {
    toast.hidden = true;
  }, 3000);
});

// 3. 倒计时：按钮先禁用，避免倒计时期间被再次点击、启动第二个 setInterval
const codeBtn = document.querySelector('#code');
codeBtn.addEventListener('click', () => {
  let seconds = 5;
  codeBtn.disabled = true;
  codeBtn.textContent = seconds + ' 秒后可重新获取';
  const timer = setInterval(() => {
    seconds = seconds - 1;
    if (seconds === 0) {
      clearInterval(timer);                 // 倒计时结束，停掉定时器
      codeBtn.disabled = false;
      codeBtn.textContent = '获取验证码';
    } else {
      codeBtn.textContent = seconds + ' 秒后可重新获取';
    }
  }, 1000);
});

// 4. 运行顺序：setTimeout 0 也要等当前代码全部运行完
document.querySelector('#order').addEventListener('click', () => {
  log.replaceChildren();
  record('A：点击处理开始');
  setTimeout(() => record('C：setTimeout 0 的回调'), 0);
  record('B：点击处理结束');
});

// 5. 一直在运行的代码会让页面卡住：时钟停走，点击也没有反应
document.querySelector('#busy').addEventListener('click', () => {
  const start = Date.now();
  while (Date.now() - start < 2000) {
    // 什么都不做，只是占着不放
  }
  record('忙完了，用时 ' + (Date.now() - start) + ' 毫秒');
});
```

本节看第 2 段。`Date.now()` 是当前时间的毫秒数，第 5 段用它计时。

### 🔍 拆解运行结果

点「保存」，实测「已保存」立刻出现，3 秒后消失。

在 1.5 秒时再点一次「保存」，实测：第一次点击后 3.5 秒，提示**还在**；4.7 秒时才消失。第二次点击时 `clearTimeout` 取消了第一个定时器，重新开始数 3 秒，所以提示一直保持到第二次点击后的 3 秒。

在 Console 里看定时器编号（实测）：`typeof setTimeout(() => {}, 1000)` 是 `'number'`，并且大于 0。

### 改坏一处试试：不取消上一次的定时器

删掉 `clearTimeout(toastTimer);` 这一行，同样在 1.5 秒时再点一次。实测在第 3.2 秒时提示就**消失了**：第一次点击的定时器照常在第 3 秒运行，把第二次显示的提示提前藏掉了。用户看到的是「刚点完保存，提示一闪就没了」。

**重复启动同一个定时器之前，先 clear 掉上一个。**

### 业务场景

操作成功的提示几秒后自动消失；「删除后 5 秒内可撤销」（练习 1）；用户停止输入一会儿再查询（第 22 章）。

### 什么时候不该用 setTimeout

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 等「接口返回」「页面加载完」再做某件事，猜个 1000 毫秒 | 网络慢时 1 秒不够，快时白等 | 等事件或 Promise（第 21、24 章） |
| 需要精确计时（考试倒计时、计费） | 定时器只保证「不早于」指定时间，可能被推迟（见 20.3） | 每次用 `Date.now()` 算出真实经过的时间 |

---

## 20.2 setInterval：每隔一段时间运行一次

### 白话定义

**`setInterval(函数, 毫秒数)`**：每隔这么多毫秒运行一次，一直重复，直到用 **`clearInterval(编号)`** 停止。

### 💻 最小可运行代码

`app.js` 第 1 段（时钟）和第 3 段（倒计时）。

### 🔍 拆解运行结果

时钟：实测间隔 2 秒读两次，分别是 `23:30:56` 和 `23:30:58`（测试时浏览器设为北京时间），每秒走一格。`toLocaleTimeString('zh-CN')` 把时间格式化成中文习惯的「时:分:秒」。

倒计时：点「获取验证码」，实测：

| 时间 | 按钮文字 | 能否点击 |
|---|---|---|
| 点击后立即 | `5 秒后可重新获取` | 不能（disabled） |
| 1 秒后 | `4 秒后可重新获取` | 不能 |
| 5 秒后 | `获取验证码` | 能 |

![倒计时中的按钮](images/ch20-01-倒计时.png)

`seconds` 减到 0 时 `clearInterval(timer)`，定时器停止。本例为了测试方便用 5 秒，实际验证码一般是 60 秒。

### 改坏一处试试：倒计时期间又点了一次

删掉 `codeBtn.disabled = true;`，点「获取验证码」后 0.5 秒再点一次。实测按钮文字每秒变化**两次**：

```text
0.1s 5 秒后可重新获取
0.6s 5 秒后可重新获取
1.1s 4 秒后可重新获取
1.6s 4 秒后可重新获取
……
5.1s 获取验证码
5.6s 获取验证码
```

两个 setInterval 同时在跑，各自倒数。秒数一样时看不出来，但第一个先结束后，第二个还会在 0.5 秒后再改一次按钮；如果两次点击间隔更长，按钮文字就会在两个秒数之间来回跳。**启动 setInterval 前，要么禁用触发它的按钮，要么先 clearInterval 掉旧的。**

### 什么时候不该用 setInterval

定时去后端拉数据时，如果接口偶尔要 3 秒才返回、而间隔是 2 秒，请求会越积越多。改用「这次返回后，再 setTimeout 安排下一次」。

---

## 20.3 事件循环：浏览器一次只做一件事

### 白话定义

页面上的 JS **同一时间只能运行一段代码**。浏览器有一个任务队列，按顺序处理：运行一段脚本、处理一次点击、运行一个到时间的定时器回调、重新绘制页面……**当前这段代码没运行完，后面排队的任务一个也轮不到**。这个「取出一个任务 → 运行完 → 再取下一个」的循环叫**事件循环**（event loop）。

所以：

- `setTimeout(函数, 0)` 的意思是「尽快把这个函数排进队列」，它要等当前代码全部运行完，才轮到它。
- 一段代码运行了 2 秒，这 2 秒里点击不会被处理，定时器不会运行，页面也不会重新绘制。

### 🖼 图解

```mermaid
graph TB
  A["点击「看运行顺序」<br/>点击监听开始运行"] --> B["记录 A"]
  B --> C["setTimeout(C, 0)<br/>把 C 排进队列，不等它"]
  C --> D["记录 B，点击监听运行完"]
  D --> E["事件循环取下一个任务"]
  E --> F["运行 C 的回调"]
```

### 💻 最小可运行代码

`app.js` 第 4、5 段。

### 🔍 拆解运行结果

点「看运行顺序」，实测：

```text
A：点击处理开始
B：点击处理结束
C：setTimeout 0 的回调
```

C 虽然是 0 毫秒，但写在 B 前面也排在 B 后面。

点「让页面忙 2 秒」，实测：

| 观察 | 结果 |
|---|---|
| 记录 | `忙完了，用时 2000 毫秒` |
| 忙的过程中点「保存」 | 这次点击要等约 1.7 秒（忙完之后）才被处理 |
| 时钟 | 这 2 秒停走，忙完后直接跳到新时间 |

再看定时器被推迟（实测）：设一个 `setTimeout(..., 0)`，紧接着让代码忙 500 毫秒，回调实际在约 `499` 毫秒后才运行。定时器的时间只是「最早什么时候可以运行」。

> 时钟停走、按钮点击无反应是页面界面的表现，未逐帧截图验证；点击延迟和定时器延迟的毫秒数已实测。

### 改坏一处试试

把第 5 段的 2000 改成 10000，点按钮后页面 10 秒没有反应，浏览器可能弹出「页面无响应」的提示（⚠️ 提示是否出现、出现的时机未实机验证）。真实代码里不会故意写这种循环，但「一次处理几万行数据」「在循环里同步计算很复杂的东西」会造成同样的效果。

### 业务场景

理解事件循环，就能解释第 22 章的防抖为什么有效、第 24 章的 fetch 为什么要 `await`：耗时的事情（等网络、等时间）都交给浏览器在后台等，等好了再排进队列，JS 本身不停下来干等。

### 什么时候不该用 setTimeout 0

用 `setTimeout(..., 0)` 来「修好」顺序问题（例如「这里改了 DOM 但读不到，加个 setTimeout 0 就好了」），通常是掩盖了真正的原因。先弄清楚代码的执行顺序，再决定怎么改。

---

---

## 20.4 任务和微任务

### 白话定义

20.3 说「浏览器有一个任务队列」，其实还有第二个队列：**微任务队列**（microtask queue）。

| 队列 | 放进去的是什么 | 什么时候运行 |
|---|---|---|
| 任务队列（task） | 定时器回调、用户的点击和输入、网络请求完成后的处理 | 事件循环**每轮取一个** |
| 微任务队列（microtask） | Promise 的 `then` / `catch` 回调、`await` 之后的代码（第 21 章） | 当前这段代码一运行完就**全部清空**，然后才轮到下一个任务和页面绘制 |

所以同样是「等一会儿再运行」，Promise 的回调总是比 `setTimeout(…, 0)` 先运行。

### 🖼 图解

![事件循环：任务队列和微任务队列](images/ch20-02-事件循环.png)

```mermaid
graph TB
  A["运行一个任务<br/>（一段脚本、一次点击）"] --> B["运行完"]
  B --> C["清空微任务队列<br/>then 回调、await 之后的代码"]
  C --> D["需要的话，排版、绘制页面"]
  D --> E["从任务队列取下一个<br/>例如到时间的 setTimeout"]
```

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch20\order.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 20 章 任务和微任务</title>
  <script type="module">
    console.log('1 同步代码开始');

    // 任务：排进任务队列，要等当前代码和所有微任务都运行完
    setTimeout(() => console.log('5 setTimeout 0'), 0);

    // 微任务：排进微任务队列，当前代码一结束就运行
    Promise.resolve().then(() => console.log('3 then 的回调'));

    async function demo() {
      console.log('2 async 函数里，await 之前');
      await null;                                  // 在这里让出，后面的代码作为微任务继续
      console.log('4 async 函数里，await 之后');
    }
    demo();

    console.log('2.5 同步代码结束');
  </script>
</head>
<body>
  <p>按 F12 看 Console 里的输出顺序</p>
</body>
</html>
```

`async`、`await`、`Promise.resolve().then(...)` 第 21 章才正式讲，这里先看它们和 setTimeout 的先后。

### 🔍 拆解运行结果

打开 `http://localhost:5080/ch20/order.html`，实测 Console：

```text
1 同步代码开始
2 async 函数里，await 之前
2.5 同步代码结束
3 then 的回调
4 async 函数里，await 之后
5 setTimeout 0
```

| 输出 | 为什么排在这里 |
|---|---|
| 1、2、2.5 | 同步代码，从上往下运行；调用 `demo()` 时，`await` 之前的部分也是同步运行的 |
| 3、4 | 同步代码结束后，立刻清空微任务队列 |
| 5 | 下一个任务，等微任务全部运行完才轮到它 |

### 什么时候要知道这个顺序

日常写代码只要记住一句话：**`await` 之后的代码不是马上运行的，要等当前这段代码运行完**。微任务的细节一般在排查「为什么这两行的输出顺序和我想的不一样」时才用得上。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 连续点两次保存，第二次的提示很快就消失了 | 第一次的 setTimeout 没取消（实测 3.2 秒就消失） | 启动前 `clearTimeout(上一个编号)` |
| 倒计时的秒数一秒变两次、来回跳 | 重复点击启动了多个 setInterval（实测每秒改两次） | 倒计时期间禁用按钮，或先 clearInterval |
| 倒计时到 0 后继续变成负数 | 没有 clearInterval | 到 0 时停掉定时器 |
| `setTimeout(fn(), 1000)` 立刻就运行了 | 写成了调用 `fn()`，和第 13 章的括号问题一样 | 写 `setTimeout(fn, 1000)` 或 `setTimeout(() => fn(), 1000)` |
| 页面卡住、定时器不准 | 有一段代码运行太久，占住了事件循环（实测 500 毫秒延迟） | 大量计算放后端；或拆成小块分批处理 |

## 🎯 动手练习

新建 `answers\undo.html`，内容如下；再写 `answers\undo.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch20\answers\undo.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 20 章 练习：撤销删除和自动刷新</title>
  <script type="module" src="undo.js"></script>
</head>
<body>
  <h1>待办</h1>
  <ul id="todos">
    <li>核对探头 A 报价 <button class="delete">删除</button></li>
    <li>联系市第一医院 <button class="delete">删除</button></li>
  </ul>
  <p id="undoBar" hidden>已删除 <button id="undo">撤销</button></p>

  <p>
    <label><input id="auto" type="checkbox"> 每 2 秒自动刷新</label>
    已刷新 <span id="times">0</span> 次
  </p>
</body>
</html>
```

**练习 1：撤销删除**

点「删除」：这一条先隐藏（`hidden`），显示「已删除 撤销」；3 秒内点「撤销」，这一条恢复显示；3 秒后没点，这一条真正删除，提示消失。

验收标准：删除第一条后 1 秒点撤销，两条都在、提示消失；删除第二条后等 3 秒多，只剩「核对探头 A 报价」，提示消失。

**练习 2：自动刷新开关**

勾选「每 2 秒自动刷新」后，每 2 秒把计数加 1；取消勾选后停止。

验收标准：勾选后等约 4 秒，显示「已刷新 2 次」；取消勾选再等几秒，仍是 2 次。

卡住了看文末参考答案。

## 📌 一句话总结

setTimeout 延后一次，setInterval 重复执行，用完要 clear；JS 一次只跑一段代码。

## 下一章

定时器用回调函数告诉你「时间到了」。等网络请求时也要这样等，第 21 章讲更好用的写法：Promise 和 async/await，让「等结果」的代码像普通代码一样从上往下写。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch20\answers\undo.js
// 练习 1：点删除先隐藏这一条，3 秒内可以撤销；3 秒后才真正删掉
const undoBar = document.querySelector('#undoBar');
let pending = null;        // 等待删除的那一条 li
let deleteTimer = null;

document.querySelector('#todos').addEventListener('click', (event) => {
  const btn = event.target.closest('.delete');
  if (btn === null) {
    return;
  }
  // 上一条还在等待中：立即删掉它，再处理这一条
  if (pending !== null) {
    clearTimeout(deleteTimer);
    pending.remove();
  }
  pending = btn.closest('li');
  pending.hidden = true;
  undoBar.hidden = false;
  deleteTimer = setTimeout(() => {
    pending.remove();
    pending = null;
    undoBar.hidden = true;
  }, 3000);
});

document.querySelector('#undo').addEventListener('click', () => {
  clearTimeout(deleteTimer);
  pending.hidden = false;
  pending = null;
  undoBar.hidden = true;
});

// 练习 2：勾选时开始每 2 秒刷新一次，取消勾选时停止
const auto = document.querySelector('#auto');
const times = document.querySelector('#times');
let count = 0;
let refreshTimer = null;
auto.addEventListener('change', () => {
  if (auto.checked) {
    refreshTimer = setInterval(() => {
      count = count + 1;
      times.textContent = count;
    }, 2000);
  } else {
    clearInterval(refreshTimer);
  }
});
```

思路：

- 练习 1：删除时不立刻删，而是隐藏并启动 3 秒的 setTimeout；撤销就是 `clearTimeout` 加恢复显示。用 `pending` 记住正在等待的那一条；在等待期间又删了另一条时，先把上一条真正删掉，避免两个定时器互相干扰。删除按钮用了第 16 章的事件委托。
- 练习 2：勾选时 `setInterval`，取消勾选时 `clearInterval`，编号存在 `refreshTimer` 里。

实测：删除第一条后两条 li 都在、第一条 `hidden` 为 `true`、提示显示；1 秒后撤销，第一条恢复、提示隐藏，再过 2.5 秒仍是两条；删除第二条等 3.3 秒后只剩「核对探头 A 报价」、提示隐藏。自动刷新勾选 4.3 秒后显示 2，取消勾选再等 2.5 秒仍是 2。
