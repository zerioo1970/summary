# 第 22 章 【组合】搜索框防抖

## 这一章解决什么问题

搜索框做成「边输入边搜索」很方便，但第 14 章讲过，`input` 事件每打一个字就触发一次。用户输入「探头 A」四个字符，就会向后端查 4 次，前 3 次的结果用户根本不需要，白白增加服务器压力。这一章把第 20 章的 `setTimeout` / `clearTimeout` 和第 21 章的 `await` 组合起来：**用户停止输入 300 毫秒后才查询一次**。这种做法叫防抖。

本章是组合章，不引入新的 Web API。

## 开始之前

- 第 14 章：`input` 事件。
- 第 20 章：`setTimeout` 和 `clearTimeout`，「重复启动前先 clear 掉上一个」。
- 第 21 章：`async` / `await`、模拟接口 `fake-api.js`。
- 本章文件放在 `wwwroot\ch22\`，打开 `http://localhost:5080/ch22/`。

---

## 22.1 防抖是什么

### 白话定义

**防抖**（debounce）：一件事被连续触发时，不马上做，而是等它**停下来一段时间**再做一次。每次新的触发，都把等待时间**重新开始算**。

就像电梯关门：有人进来，关门的计时就重新开始；直到没人再进来过了几秒，门才关上。

### 🖼 图解

```mermaid
graph TB
  A["打「探」：清掉旧定时器<br/>设 300 毫秒后查询"] --> B["100 毫秒后打「头」<br/>清掉上一个，重新设 300 毫秒"]
  B --> C["之后不再输入"]
  C --> D["300 毫秒到：查询一次「探头」"]
```

用时间线看「输入 4 个字符只查一次」的过程：

![防抖的时间线](images/ch22-02-防抖时间线.png)

---

## 22.2 完整代码

模拟接口在第 21 章的基础上加了一个调用次数 `callCount`，方便看到底查了几次：

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch22\fake-api.js
// 模拟查询接口：等 300 毫秒返回，并记录一共被调用了几次
const products = [
  { id: 1, name: '探头 A', price: 3800 },
  { id: 2, name: '主机 B', price: 52000 },
  { id: 3, name: '探头 D', price: 6500 },
  { id: 4, name: '耗材 C', price: 120 },
];

export let callCount = 0;

export function queryProducts(keyword) {
  callCount = callCount + 1;
  return new Promise((resolve) => {
    setTimeout(() => {
      resolve(products.filter((p) => p.name.includes(keyword)));
    }, 300);
  });
}
```

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch22\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 22 章 搜索框防抖</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品搜索</h1>
  <p>
    名称：<input id="keyword" placeholder="边输入边搜索" autocomplete="off">
    <span id="status"></span>
  </p>
  <ul id="list"></ul>
  <p>已向接口查询 <b id="count">0</b> 次</p>
</body>
</html>
```

`autocomplete="off"` 让浏览器不要在输入框下面弹出历史输入记录。

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch22\app.js
import { queryProducts, callCount } from './fake-api.js';

const keyword = document.querySelector('#keyword');
const status = document.querySelector('#status');
const list = document.querySelector('#list');

async function search() {
  status.textContent = '查询中……';
  const rows = await queryProducts(keyword.value.trim());
  list.replaceChildren(...rows.map((row) => {
    const li = document.createElement('li');
    li.textContent = row.name + '：' + row.price + ' 元';
    return li;
  }));
  status.textContent = '找到 ' + rows.length + ' 条';
  // callCount 是从模块里 import 进来的，模块里的值变了，这里读到的也跟着变
  document.querySelector('#count').textContent = callCount;
}

// 防抖：每次输入都“重新开始倒计时”，停止输入 300 毫秒后才真正查询
let timer = null;
keyword.addEventListener('input', () => {
  clearTimeout(timer);
  status.textContent = '输入中……';
  timer = setTimeout(search, 300);
});

search();
```

防抖只有监听里的三行：

| 行 | 作用 |
|---|---|
| `clearTimeout(timer)` | 取消上一次还没到时间的查询 |
| `status.textContent = '输入中……'` | 告诉用户「正在等你输完」 |
| `timer = setTimeout(search, 300)` | 重新开始数 300 毫秒 |

只有连续 300 毫秒没有新的输入，最后那个定时器才能活到时间、真正调用 `search`。

最后一行 `search()` 在页面打开时先查一次全部产品（关键字为空，`includes('')` 对任何字符串都成立）。

---

## 22.3 🔍 拆解运行结果

打开页面，实测显示 4 条产品，`已向接口查询 1 次`。

以下每个场景都从这个状态开始，实测：

| 场景 | 过程中 | 结束后的结果 | 查询次数（增加） |
|---|---|---|---|
| 打「探头」，两个字之间隔 100 毫秒 | 显示「输入中……」，列表不变 | 找到 2 条：探头 A、探头 D | +1 |
| 打「主」，停 500 毫秒，再打「机」 | 停顿时已经开始查「主」 | 找到 1 条：主机 B | +2 |

![停止输入后才查询](images/ch22-01-停止输入后.png)

第二个场景说明：**停顿超过 300 毫秒，就算「停下来了」**，所以查了两次。300 毫秒是常用的经验值：比大多数人连续打字的间隔长，又短到用户感觉不到明显延迟。

### 改坏一处试试：不防抖

把监听里的三行换成直接 `search();`，打「探头 A」（4 个字符，字符间隔 100 毫秒）。实测：查询次数从 1 变成 **5**，多了 4 次。最终结果是对的（找到 1 条：探头 A），但中间 3 次都是白查。

### 改坏一处试试：只 setTimeout，不 clearTimeout

只删掉 `clearTimeout(timer);` 这一行，同样打「探头 A」。实测查询次数**也是 +4**。每个字符都设了一个 300 毫秒后查询的定时器，没有人取消它们，只是每次都晚 300 毫秒才查，效果等于没有防抖。**防抖的关键是 clear，不是 setTimeout。**

---

## 22.4 什么时候不该用防抖

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 「查询」按钮、提交按钮 | 用户点一次就是要查一次，延迟只会让人觉得卡 | 直接查；防重复提交用 `disabled`（第 13 章） |
| 数据量很小、只在前端过滤（第 12 章那样） | 过滤几十条数据不到 1 毫秒，不需要省 | 直接在 input 里过滤 |
| 每一次变化都必须处理（例如实时计算金额） | 防抖会跳过中间的值 | 每次都算 |

### 还有一个没解决的问题

防抖减少了查询次数，但没有完全避免「旧结果覆盖新结果」：如果先发出的「主」查询因为网络慢，比后发出的「主机」查询**更晚**返回，列表最后显示的会是「主」的结果。真实网络里这种情况会发生，第 29 章用 `AbortController` 取消旧请求来解决。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 加了 setTimeout，查询次数还是一样多 | 没有 clearTimeout 上一个定时器（实测 +4） | 每次输入先 `clearTimeout(timer)` |
| `timer` 每次都是新的，clear 不掉 | `let timer` 写在了监听函数**里面**，每次输入都是一个新变量 | `let timer` 写在监听函数外面 |
| 输入后一直显示「输入中……」 | 查询失败了，没有改提示（本章模拟接口不会失败） | 按第 21 章加 try / catch |
| 中文输入法打拼音时也在查询 | 拼音过程中也可能触发 input（⚠️ 未实机验证） | 防抖本身能挡掉大部分；需要时在 input 监听里判断 `event.isComposing` |

## 🎯 动手练习

新建 `answers\draft.html`，内容如下；再写 `answers\draft.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch22\answers\draft.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 22 章 练习：自动保存草稿</title>
  <script type="module" src="draft.js"></script>
</head>
<body>
  <h1>申请说明</h1>
  <p><textarea id="content" rows="5" cols="50"></textarea></p>
  <p id="saved">（还没有保存过）</p>
  <p>共保存 <b id="times">0</b> 次</p>
</body>
</html>
```

**练习 1：通用的防抖函数**

写一个 `debounce(fn, ms)` 函数：返回一个新函数，调用新函数时，等 `ms` 毫秒内没有再次调用，才执行一次 `fn`。

**练习 2：自动保存草稿**

用 `debounce` 实现：用户在文本框里停止输入 1 秒后「保存草稿」一次（模拟保存：次数加 1，显示「草稿已保存（N 字，时间）」）。

验收标准：连续打一句话（字间隔小于 1 秒），打字过程中次数一直是 0；停下 1 秒后次数变成 1；再接着打几个字并停下，次数变成 2。

卡住了看文末参考答案。

## 📌 一句话总结

每次触发先 clearTimeout 再 setTimeout，停下来一段时间才真正执行一次。

## 下一章

第三部分结束。第 24 章开始和真正的后端打交道，第 23 章先把后端接口建起来，并用开发者工具的 Network 面板看清一次 HTTP 请求和响应里到底有什么。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch22\answers\draft.js
// 练习 1：通用的防抖函数。传入要执行的函数和等待毫秒数，返回一个“防抖版本”的新函数
function debounce(fn, ms) {
  let timer = null;
  return () => {
    clearTimeout(timer);
    timer = setTimeout(fn, ms);
  };
}

const content = document.querySelector('#content');
const saved = document.querySelector('#saved');
let times = 0;

// 练习 2：模拟保存草稿（这里只记录时间和次数，第 27 章会真正发给后端）
function saveDraft() {
  times = times + 1;
  document.querySelector('#times').textContent = times;
  saved.textContent = '草稿已保存（' + content.value.length + ' 字，' + new Date().toLocaleTimeString('zh-CN') + '）';
}

content.addEventListener('input', debounce(saveDraft, 1000));
```

思路：`debounce` 里的 `timer` 变量定义在外层函数里，返回的新函数每次被调用都用的是**同一个** `timer`（函数会记住它定义时能访问到的变量，这叫闭包），所以能 clear 掉上一次。`addEventListener('input', debounce(saveDraft, 1000))` 这里**要调用** `debounce`，因为要登记的是它返回的那个新函数，和第 13 章「不要加括号」不矛盾：`saveDraft` 本身没有加括号。

实测：打「申请特价原因：医院招标」（字间隔 150 毫秒）过程中次数为 0；停下 1 秒后为 1，显示「草稿已保存（11 字，时间）」；再打「，数量 3 台」停下后为 2，显示 18 字。
