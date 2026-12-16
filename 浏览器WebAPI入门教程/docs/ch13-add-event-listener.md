# 第 13 章 监听事件

## 这一章解决什么问题

前 12 章的按钮都靠照抄 `btn.addEventListener('click', ...)` 工作。可一旦写错一点，例如多写了一对括号、把 `click` 拼错，页面不报错，按钮就是没反应。这一章正式讲事件：浏览器怎样在用户点击时调用你的函数，调用时传给你什么信息，怎样让一个监听只运行一次或者中途取消。

## 开始之前

- 上一章你已经会了：数据放在数组里，改数据再 render。
- 本章文件放在 `wwwroot\ch13\`，打开 `http://localhost:5080/ch13/`。

---

## 13.1 addEventListener：告诉浏览器“发生这件事时调用这个函数”

### 白话定义

**事件**（event）是页面上发生的事情：用户点了按钮、在输入框里打了字、按了回车、页面加载完了。

**`元素.addEventListener('事件类型', 函数)`** 是在这个元素上登记一个**监听函数**（listener，也叫事件处理函数）。你只是把函数**交给浏览器**，自己并不调用它；等这个元素上发生了这种事件，浏览器才去调用它。

- 同一个元素、同一种事件，可以登记**多个**监听函数，发生时按登记的顺序依次运行。
- 事件类型是字符串，拼错了**不报错**，只是永远等不到这个事件。

### 🖼 图解

```mermaid
graph TB
  A["页面加载时运行 app.js<br/>addEventListener('click', 函数)"] --> B["浏览器记下：<br/>这个按钮被点击时调用这个函数"]
  B --> C["app.js 运行结束<br/>函数此时一次都没运行"]
  C --> D["用户点击按钮"]
  D --> E["浏览器创建事件对象<br/>调用登记过的函数，把事件对象传进去"]
```

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch13\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 13 章 监听事件</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>价格申请</h1>
  <p>
    <button id="submit">提交审批</button>
    <button id="stop">停止计数</button>
    <button id="coupon">领取优惠券（只能领一次）</button>
  </p>
  <p id="count">已点击 0 次</p>
  <p id="message"></p>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch13\app.js
const submitBtn = document.querySelector('#submit');
const countText = document.querySelector('#count');
const message = document.querySelector('#message');

// 1. 同一个按钮可以挂多个监听函数，点击时按添加顺序依次运行
submitBtn.addEventListener('click', (event) => {
  // 浏览器调用监听函数时，会传进来一个事件对象，里面是这次事件的信息
  console.log('事件类型：', event.type);
  console.log('点的是：', event.target.textContent);
  console.log('按住了 Ctrl：', event.ctrlKey);
});

// 2. 要取消的监听函数必须有名字，取消时传同一个函数
let count = 0;
function countClick() {
  count = count + 1;
  countText.textContent = '已点击 ' + count + ' 次';
}
submitBtn.addEventListener('click', countClick);

document.querySelector('#stop').addEventListener('click', () => {
  submitBtn.removeEventListener('click', countClick);
  message.textContent = '已停止计数';
});

// 3. once: true —— 运行一次后自动取消
document.querySelector('#coupon').addEventListener('click', () => {
  message.textContent = '领取成功：满 10000 减 500';
  console.log('优惠券已领取');
}, { once: true });
```

### 🔍 拆解运行结果

点一次「提交审批」，实测：Console 输出三行，页面显示 `已点击 1 次`。

```text
事件类型： click
点的是： 提交审批
按住了 Ctrl： false
```

`#submit` 上登记了两个监听函数：第一个打印信息，第二个 `countClick` 计数。一次点击，两个都运行了。

![第 13 章页面](images/ch13-01-页面.png)

### 改坏一处试试：多写了一对括号

把计数那一行改成：

```js
submitBtn.addEventListener('click', countClick());
```

实测：页面**一打开**就显示 `已点击 1 次`；之后点两次「提交审批」，Console 照常打印，计数却一直是 1；没有任何报错。

| 写法 | 意思 |
|---|---|
| `countClick` | 函数本身。交给浏览器，点击时由浏览器调用 |
| `countClick()` | **马上调用**函数，把它的返回值交给浏览器。`countClick` 没有 return，返回值是 `undefined`，等于什么都没登记 |

![函数本身和马上调用](images/ch13-02-函数本身和马上调用.png)

要传参数时，用箭头函数包一层：`btn.addEventListener('click', () => showProduct(17))`。

### 改坏一处试试：onclick 会被覆盖

老代码里常见另一种写法：`btn.onclick = 函数`。在 Console 里比较（实测）：

```js
// 在 ch13 页面的 Console 里粘贴运行
const btn = document.querySelector('#stop');
let a = 0;
let c = 0;
btn.onclick = () => { a = a + 1; };
btn.onclick = () => { a = a + 10; };
btn.addEventListener('click', () => { c = c + 1; });
btn.addEventListener('click', () => { c = c + 10; });
btn.click();      // 用代码模拟点击一次
console.log(a, c);
```

实测输出 `10 11`：`onclick` 是一个属性，第二次赋值把第一个函数**覆盖**了，只运行了 +10；`addEventListener` 两个都运行了。别人的代码、你自己的另一段代码都可能给同一个按钮加监听，用 `addEventListener` 不会互相覆盖。

另外，事件类型拼错不报错（实测 `addEventListener('clik', ...)` 之后 `btn.click()`，函数从未运行，也没有任何报错）。按钮没反应时，先检查事件名。

### 业务场景

「提交」按钮点击时：一段代码负责校验，另一段代码负责记录操作日志，各自 `addEventListener`，互不影响。

### 什么时候不该用 addEventListener

- HTML 标签里写 `onclick="doSave()"` 这种内联写法：它要求 `doSave` 是全局函数，在 `type="module"` 的脚本里定义的函数不是全局的（第 3 章），点击时会报 `ReferenceError: doSave is not defined`（实测）。本教程不用这种写法，统一在 JS 里 `addEventListener`。
- 一张表格里每一行的按钮都单独登记一个监听，行数多了会登记成百上千个函数。第 16 章的「事件委托」只在表格上登记一个。

---

## 13.2 事件对象：这次事件的详细信息

### 白话定义

浏览器调用监听函数时，会传进来**一个参数**，就是**事件对象**（event object），通常命名为 `event`（也常见缩写 `e`）。它记录了这次事件的信息，最常用的几个：

| 属性 | 含义 | 例子 |
|---|---|---|
| `event.type` | 事件类型 | `'click'` |
| `event.target` | 事件发生在哪个元素上（用户实际点到的那个） | 被点击的按钮 |
| `event.ctrlKey` / `shiftKey` / `altKey` | 发生时是否按住了 Ctrl / Shift / Alt | `true` / `false` |
| `event.key` | 按的是哪个键（键盘事件才有，第 14 章） | `'Enter'` |

`event.preventDefault()`、`event.stopPropagation()` 两个方法分别在第 17 章、第 15 章讲。

### 💻 最小可运行代码

`app.js` 第 1 段的监听函数，参数 `(event) => { ... }`。

### 🔍 拆解运行结果

按住 Ctrl 再点「提交审批」，实测 Console 第三行变成 `按住了 Ctrl： true`。

监听函数不需要事件对象时，可以不写参数，例如 `countClick()` 就没有写。浏览器照样会传，只是函数没接收。

### 改坏一处试试

把第 1 段的参数 `(event)` 去掉，写成 `() => { console.log(event.type); ... }`。实测在 Chromium 里**不报错**，照样打印 `click`：浏览器为了兼容老代码，提供了一个全局的 `window.event`，指向当前正在处理的事件。这是历史遗留功能，规范已不推荐使用，在嵌套调用、异步代码里会拿到错误的事件。要用事件对象，就写在参数里。

### 业务场景

列表上普通点击是「查看」，按住 Ctrl 点击是「多选」；按住 Shift 点「提交」是加急提交（练习 1）。

### 什么时候不该用 event.target

元素里面还有子元素时，`event.target` 可能是子元素而不是你登记监听的那个元素（例如点在按钮里的图标上）。第 15 章讲 `target` 和 `currentTarget` 的区别。

---

## 13.3 取消监听：removeEventListener 和 once

### 白话定义

- **`元素.removeEventListener('事件类型', 函数)`**：取消之前登记的监听。**必须传和登记时同一个函数**，所以要取消的函数必须有名字（或存在变量里）。
- **`addEventListener('事件类型', 函数, { once: true })`**：第三个参数是选项，`once: true` 表示运行一次后自动取消。

### 💻 最小可运行代码

`app.js` 第 2、3 段。

### 🔍 拆解运行结果

接着前面的操作（已点击 2 次），点「停止计数」，再点「提交审批」，实测：Console 仍然打印三行（第一个监听还在），计数停在 `已点击 2 次`，下方显示 `已停止计数`。

点两次「领取优惠券」，实测 Console 只出现一次 `优惠券已领取`。

### 改坏一处试试：取消匿名函数

```js
// 在 ch13 页面的 Console 里粘贴运行
const btn = document.querySelector('#stop');
let d = 0;
btn.addEventListener('click', () => { d++; });
btn.removeEventListener('click', () => { d++; });
btn.click();
console.log(d);
```

实测输出 `1`：没取消掉。两个 `() => { d++; }` 写得一模一样，但它们是**两个不同的函数**，浏览器找不到要取消的那一个，什么也不做，也不报错。

![两个长得一样的函数](images/ch13-03-两个长得一样的函数.png)

反过来，同一个函数登记两次（实测 `addEventListener('click', f)` 写两遍，点一次 `f` 只运行 1 次），浏览器会忽略重复的登记。

### 业务场景

「提交」按钮点一次后锁定，防止重复提交：用 `once: true`，或者提交时 `removeEventListener`、提交完成后再加回来（练习 2）。实际项目里更常用 `btn.disabled = true`（第 9 章），用户还能看到按钮变灰。

### 什么时候不该用 removeEventListener

只是想让按钮暂时不能点，用 `disabled` 更直观；removeEventListener 适合「这个功能不再需要」的场景，例如向导走到下一步后，上一步的监听不再需要。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 页面一打开函数就运行了一次，之后点击没反应，也不报错 | 登记时写成了 `countClick()`（实测） | 写 `countClick`，要传参数时用 `() => countClick(17)` |
| 按钮没反应，Console 没有报错 | 事件名拼错，如 `'clik'`（实测不报错） | 检查事件名 |
| 两段代码各自给按钮设置 `onclick`，只有后一个生效 | `onclick` 属性只能存一个函数（实测 10 和 11） | 用 `addEventListener` |
| `removeEventListener` 之后监听还在 | 传的是新写的匿名函数，不是原来那个（实测） | 把监听函数写成有名字的函数，登记和取消用同一个名字 |
| 同一个函数登记两次，以为会运行两次 | 浏览器忽略重复登记（实测只运行 1 次） | 需要运行两次就写两个函数；一般不需要 |

## 🎯 动手练习

新建 `answers\confirm.html`，内容如下；再写 `answers\confirm.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch13\answers\confirm.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 13 章 练习：提交和锁定</title>
  <script type="module" src="confirm.js"></script>
</head>
<body>
  <h1>价格申请</h1>
  <p>
    <button id="submit">提交</button>
    <button id="lock">锁定提交</button>
  </p>
  <p id="message"></p>
</body>
</html>
```

**练习 1：加急提交**

点「提交」显示 `已普通提交`；按住 Shift 点「提交」显示 `已加急提交`。

验收标准：两种点击分别显示对应文字。

**练习 2：锁定提交**

点「锁定提交」：按钮文字变成「解锁提交」，清空提示文字，之后点「提交」没有反应；再点「解锁提交」：按钮文字变回「锁定提交」，「提交」恢复正常。要求用 `removeEventListener` 和 `addEventListener` 实现。

验收标准：锁定后点「提交」，提示文字保持为空；解锁后点「提交」显示 `已普通提交`；可以来回切换多次。

卡住了看文末参考答案。

## 📌 一句话总结

addEventListener 交出函数不调用；事件对象带信息；取消要传同一个函数。

## 下一章

除了 click，页面上还有输入、按键、获得焦点等事件。第 14 章讲日常最常用的几个：`input` 和 `change` 有什么区别，怎样实现「按回车就查询」。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch13\answers\confirm.js
const submitBtn = document.querySelector('#submit');
const lockBtn = document.querySelector('#lock');
const message = document.querySelector('#message');

// 练习 1：Shift + 点击是“加急提交”，普通点击是“普通提交”
function handleSubmit(event) {
  if (event.shiftKey) {
    message.textContent = '已加急提交';
  } else {
    message.textContent = '已普通提交';
  }
}
submitBtn.addEventListener('click', handleSubmit);

// 练习 2：锁定 / 解锁。用变量记住当前状态，锁定时取消监听，解锁时重新添加
let locked = false;
lockBtn.addEventListener('click', () => {
  if (locked) {
    submitBtn.addEventListener('click', handleSubmit);
    lockBtn.textContent = '锁定提交';
  } else {
    submitBtn.removeEventListener('click', handleSubmit);
    lockBtn.textContent = '解锁提交';
    message.textContent = '';
  }
  locked = !locked;
});
```

思路：监听函数 `handleSubmit` 有名字，登记和取消都用它；用 `locked` 变量记住当前是锁定还是解锁。练习 1 用事件对象的 `shiftKey` 判断。

实测：普通点击显示 `已普通提交`，Shift + 点击显示 `已加急提交`；锁定后点「提交」提示为空、按钮文字「解锁提交」；解锁后点「提交」显示 `已普通提交`、按钮文字「锁定提交」。
