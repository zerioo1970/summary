# 第 29 章 取消请求和超时

## 这一章解决什么问题

用户先点了「查『探』」，这个查询要 1.5 秒；还没回来，他又点了「查『探头 D』」，0.3 秒就回来了，页面正确地显示了 1 条。可是 1.2 秒后，先发的那个慢查询也回来了，把页面覆盖成了「探」的 2 条结果，用户看到的和他最后点的对不上。另一种情况：接口卡住了，页面一直显示「正在查……」，用户不知道要等多久。这一章用 `AbortController` 取消不再需要的请求，用 `AbortSignal.timeout` 给请求设一个最长等待时间。

## 开始之前

- 第 22 章最后提到的「旧结果覆盖新结果」问题，本章解决。
- 第 21 章：try / catch；第 25 章：fetch 的错误。
- 本章要**改 `Program.cs`**，加一个可以指定延迟的查询接口。改完重启网站。
- 本章文件放在 `wwwroot\ch29\`，打开 `http://localhost:5080/ch29/`。

---

## 29.1 准备：一个可以故意变慢的接口

在 `app.Run();` 之前加一个接口（完整的 Program.cs 见 `code\ch29\Program.cs`，只比第 28 章多下面这几行）：

```csharp
// GET /api/search?keyword=主&delay=1500：故意等 delay 毫秒再返回，用来模拟慢接口
app.MapGet("/api/search", async (string? keyword, int? delay) =>
{
    await Task.Delay(delay ?? 0);
    return products.Where(p => string.IsNullOrEmpty(keyword) || p.Name.Contains(keyword));
});
```

`Task.Delay(1500)` 让这个请求等 1.5 秒再返回。

---

## 29.2 问题重现：旧结果覆盖新结果

### 🖼 图解

```mermaid
graph TB
  A["0 秒：点「探」<br/>请求 A 发出，要 1.5 秒"] --> B["0.2 秒：点「探头 D」<br/>请求 B 发出，要 0.3 秒"]
  B --> C["0.5 秒：B 先回来<br/>显示 1 条（正确）"]
  C --> D["1.5 秒：A 才回来<br/>覆盖成 2 条（错误）"]
```

![竞态和取消旧请求的时间线](images/ch29-02-竞态时间线.png)

这种「谁后回来谁说了算」的问题叫**竞态**（race condition）。网络快慢不可预测，防抖（第 22 章）只能减少它，不能杜绝它。

---

## 29.3 AbortController：取消请求

### 白话定义

**`AbortController`** 是一个「取消器」：

- `new AbortController()` 创建一个；它带着一个 **`signal`**（信号）。
- 把 `signal` 传给 fetch：`fetch(地址, { signal: controller.signal })`。
- 调用 **`controller.abort()`**，这个请求立刻中止，`await fetch(...)` 抛出一个名为 **`AbortError`** 的错误。

一个控制器只能用一次，取消之后要 new 一个新的。

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch29\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 29 章 取消请求和超时</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>取消请求和超时</h1>
  <p>
    <button data-keyword="探" data-delay="1500">查「探」（慢，1.5 秒）</button>
    <button data-keyword="探头 D" data-delay="300">查「探头 D」（快，0.3 秒）</button>
    <button data-keyword="主机" data-delay="5000">查「主机」（很慢，5 秒）</button>
    <button id="cancel">取消</button>
  </p>
  <p id="status"></p>
  <ul id="list"></ul>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch29\app.js
const status = document.querySelector('#status');
const list = document.querySelector('#list');

// 记住“当前这次查询”的控制器，发新查询前用它取消旧的
let controller = null;

async function search(keyword, delay) {
  // 1. 取消上一次还没完成的查询
  controller?.abort();
  controller = new AbortController();

  // 2. 两个信号合在一起：用户取消，或者超过 3 秒，任何一个发生都会中止请求
  const signal = AbortSignal.any([controller.signal, AbortSignal.timeout(3000)]);

  status.textContent = '正在查「' + keyword + '」……';
  const params = new URLSearchParams({ keyword: keyword, delay: delay });
  try {
    const response = await fetch('/api/search?' + params, { signal: signal });
    const rows = await response.json();
    list.replaceChildren(...rows.map((row) => {
      const li = document.createElement('li');
      li.textContent = row.name;
      return li;
    }));
    status.textContent = '「' + keyword + '」的结果：' + rows.length + ' 条';
  } catch (error) {
    // 3. 按错误的名字区分：被取消的不用提示；超时要告诉用户
    if (error.name === 'AbortError') {
      console.log('已取消「' + keyword + '」：', error.message);
    } else if (error.name === 'TimeoutError') {
      status.textContent = '「' + keyword + '」查询超时，请稍后重试';
    } else {
      status.textContent = '查询失败：' + error.message;
    }
  }
}

document.querySelector('p').addEventListener('click', (event) => {
  const btn = event.target.closest('button[data-keyword]');
  if (btn !== null) {
    search(btn.dataset.keyword, btn.dataset.delay);
  }
});

document.querySelector('#cancel').addEventListener('click', () => {
  controller?.abort();
  status.textContent = '已取消';
});
```

本节看第 1、3 段。`controller?.abort()` 用了第 6 章的 `?.`：第一次查询时 `controller` 还是 `null`，跳过。

### 🔍 拆解运行结果

先点「查『探』」，0.2 秒内再点「查『探头 D』」，实测：

| 时间 | 页面 | Console |
|---|---|---|
| 第二次点击时 | `正在查「探头 D」……` | `已取消「探」： signal is aborted without reason` |
| 约 0.5 秒 | `「探头 D」的结果：1 条`，列表「探头 D」 | |
| 1.5 秒以后 | **不变**，仍是「探头 D」的结果 | |

![取消旧请求后，结果正确](images/ch29-01-取消旧请求后.png)

第二次查询开始时取消了第一次，第一次的 `await fetch` 抛出 AbortError，进了 catch 的第一个分支，只打印日志、不改页面。

在 Network 面板里，被取消的请求状态显示为「(canceled)」（⚠️ 界面未实机验证）。取消只是浏览器**不再等**这个响应；请求如果已经到了服务器，服务器那边照样会处理完（本例里服务器仍会等满 1.5 秒）。所以取消适合「查询」这类只读请求；已经发出的保存请求，取消并不能撤销保存。

### 改坏一处试试：不取消

把第 1 段的 `controller?.abort();` 删掉，同样快速点两个按钮。实测：

| 时间 | 页面 |
|---|---|
| 约 0.5 秒 | `「探头 D」的结果：1 条` |
| 1.5 秒以后 | `「探」的结果：2 条`，列表「探头 A、探头 D」 |

问题重现了。

### 手动取消

先点「查『主机』（很慢，5 秒）」，再点「取消」。实测页面显示 `已取消`，Console 打印 `已取消「主机」： signal is aborted without reason`。

---

## 29.4 AbortSignal.timeout：超时

### 白话定义

**`AbortSignal.timeout(毫秒)`** 直接得到一个「到时间自动中止」的信号，传给 fetch 后，超过这个时间还没完成，请求就中止，抛出名为 **`TimeoutError`** 的错误。

要同时支持「用户取消」和「超时」两种情况，用 **`AbortSignal.any([信号1, 信号2])`** 把它们合成一个：任何一个触发都会中止。这就是 `app.js` 第 2 段的写法。

### 🔍 拆解运行结果

点「查『主机』（很慢，5 秒）」，什么也不做。实测 3 秒后页面显示 `「主机」查询超时，请稍后重试`。

几种中止的错误对比（在 Console 里实测）：

| 情况 | `error.name` | `error.message` |
|---|---|---|
| `controller.abort()` | `AbortError` | `signal is aborted without reason` |
| `AbortSignal.timeout(200)` 超时 | `TimeoutError` | `signal timed out` |
| 用一个已经 abort 过的 signal 发请求 | `AbortError` | 同第一行，请求根本不会发出 |
| `controller.abort('用户离开页面')`（传了原因） | 抛出的就是这个字符串本身 | `'用户离开页面'` |

所以 catch 里**按 `error.name` 区分**：AbortError 是「我们自己取消的」，通常不用提示用户；TimeoutError 要告诉用户超时了；其他的是第 25 章的网络错误等。

### 什么时候不该设超时

| 场景 | 原因 |
|---|---|
| 上传大文件、导出大量数据 | 本来就要很久，固定的短超时会让它永远失败；要么不设，要么按文件大小算一个宽松的时间，并提供「取消」按钮（练习） |
| 保存、提交 | 超时后前端放弃等待，但后端可能已经保存成功了，用户再点一次就会重复保存。保存类操作超时后要提示「结果未知，请刷新确认」 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 快速切换条件后，显示的是之前的结果 | 旧请求比新请求晚回来（实测） | 发新请求前 `abort()` 旧的 |
| 取消请求后页面显示「查询失败：signal is aborted without reason」 | catch 里没有区分 AbortError | `if (error.name === 'AbortError')` 时不提示 |
| 第二次查询一发出就失败，报 AbortError | 复用了已经 abort 过的控制器（实测请求不会发出） | 每次请求 `new AbortController()` |
| 请求一直卡着，页面一直「正在查……」 | 没有超时 | `AbortSignal.timeout(毫秒)` |
| 取消了保存请求，数据却还是保存了 | 取消只是浏览器不再等，服务器可能已经处理 | 保存类请求不要靠取消来「撤销」 |

## 🎯 动手练习

新建 `answers\stop.html`，内容如下；再写 `answers\stop.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch29\answers\stop.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 29 章 练习：可取消的导出</title>
  <script type="module" src="stop.js"></script>
</head>
<body>
  <h1>导出数据（模拟要 4 秒）</h1>
  <p>
    <button id="start">开始导出</button>
    <button id="stop" disabled>停止</button>
  </p>
  <p id="status"></p>
</body>
</html>
```

用 `/api/search?delay=4000` 模拟一个要 4 秒的导出。

**练习 1：停止导出**

点「开始导出」开始请求，期间「停止」按钮可用；点「停止」中止请求，显示「已停止导出」；不点则 4 秒后显示「导出完成，共 N 条」。

**练习 2：按钮状态**

导出期间「开始导出」禁用、「停止」可用；结束后（不管完成、停止还是失败）反过来。

验收标准：开始后 `开始导出` 禁用、`停止` 可用；点停止后显示「已停止导出」，按钮状态恢复；再开始并等 4 秒以上，显示 `导出完成，共 5 条`。

卡住了看文末参考答案。

## 📌 一句话总结

fetch 传 signal，新请求前 abort 旧的，用 AbortSignal.timeout 设超时，catch 里按 error.name 区分。

## 下一章

到现在页面和接口都在同一个网站（5080 端口）。如果页面放在 5081 端口，去调 5080 的接口，浏览器会拦截。第 30 章讲跨域：浏览器为什么要拦、拦的是什么，以及后端怎样放行。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch29\answers\stop.js
const startBtn = document.querySelector('#start');
const stopBtn = document.querySelector('#stop');
const status = document.querySelector('#status');
let controller = null;

startBtn.addEventListener('click', async () => {
  controller = new AbortController();
  startBtn.disabled = true;
  stopBtn.disabled = false;
  status.textContent = '导出中……';
  try {
    const response = await fetch('/api/search?delay=4000', { signal: controller.signal });
    const rows = await response.json();
    status.textContent = '导出完成，共 ' + rows.length + ' 条';
  } catch (error) {
    // 练习 1：用户点了停止
    status.textContent = error.name === 'AbortError' ? '已停止导出' : '导出失败：' + error.message;
  } finally {
    // 练习 2：不管完成、停止还是失败，按钮都恢复
    startBtn.disabled = false;
    stopBtn.disabled = true;
  }
});

stopBtn.addEventListener('click', () => {
  controller.abort();
});
```

思路：控制器存在外层变量里，「停止」按钮的监听调用它的 `abort()`；`await fetch` 抛出 AbortError，在 catch 里显示「已停止导出」。按钮恢复写在 finally 里，三种结局都会执行。

实测：开始后 `开始导出` 为禁用、`停止` 可用，显示「导出中……」；点停止后显示「已停止导出」，`开始导出` 可用、`停止` 禁用；再开始等 4.4 秒后显示 `导出完成，共 5 条`。
