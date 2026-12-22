# 第 32 章 localStorage 和 sessionStorage

## 这一章解决什么问题

用户把列表设成每页 50 条、打开了深色模式，刷新一下全都变回默认值；写了一半的申请原因，不小心按了 F5 就没了。第 1 章说过，页面上的一切都在内存里，刷新就重建。要让这些设置「记住」，需要把数据存到浏览器里。这一章讲浏览器自带的两个小仓库：`localStorage`（一直保留）和 `sessionStorage`（只在这个标签页里保留），以及它们「只能存字符串」带来的坑。

## 开始之前

- 第 14 章：`change`、`input` 事件；第 8 章：`classList.toggle`。
- 第 30 章：来源（协议 + 主机名 + 端口）。网站仍同时监听 5080 和 5081。
- 本章文件放在 `wwwroot\ch32\`，打开 `http://localhost:5080/ch32/`。

---

## 32.1 localStorage：按名字存取字符串

### 白话定义

**`localStorage`** 是浏览器为**每个来源**准备的一个键值仓库，存进去的内容**关掉页面、关掉浏览器后仍然保留**，直到代码删除它或用户清除浏览器数据。

| 方法 | 作用 |
|---|---|
| `localStorage.setItem('名字', 值)` | 存。同名的覆盖 |
| `localStorage.getItem('名字')` | 取。**没有时返回 `null`** |
| `localStorage.removeItem('名字')` | 删一项 |
| `localStorage.clear()` | 删掉这个来源存的**全部**内容 |
| `localStorage.length` | 存了几项 |

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch32\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 32 章 localStorage 和 sessionStorage</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>我的设置</h1>
  <p>
    每页显示：
    <select id="pageSize">
      <option value="10">10 条</option>
      <option value="20">20 条</option>
      <option value="50">50 条</option>
    </select>
  </p>
  <p><label><input id="dark" type="checkbox"> 深色模式</label></p>
  <p><button id="clear">恢复默认设置</button></p>
  <p id="visits"></p>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch32\style.css */
body.dark { background: #222; color: #eee; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch32\app.js
const pageSize = document.querySelector('#pageSize');
const dark = document.querySelector('#dark');

// 1. 读：没存过时 getItem 返回 null，用 ?? 给默认值
pageSize.value = localStorage.getItem('pageSize') ?? '10';
// 存进去的是字符串 'true' / 'false'，读出来要和字符串比较
dark.checked = localStorage.getItem('dark') === 'true';
document.body.classList.toggle('dark', dark.checked);

// 2. 写：用户一改就存
pageSize.addEventListener('change', () => {
  localStorage.setItem('pageSize', pageSize.value);
});
dark.addEventListener('change', () => {
  localStorage.setItem('dark', dark.checked);      // 布尔值会被转成字符串 'true' / 'false'
  document.body.classList.toggle('dark', dark.checked);
});

// 3. 删：removeItem 删一项；clear 会删掉这个网站存的全部内容
document.querySelector('#clear').addEventListener('click', () => {
  localStorage.removeItem('pageSize');
  localStorage.removeItem('dark');
  location.reload();                               // 重新加载页面（第 35 章）
});

// 4. 两种存储的区别：sessionStorage 只在这个标签页里有效
const total = Number(localStorage.getItem('visits') ?? '0') + 1;
localStorage.setItem('visits', total);
const thisTab = Number(sessionStorage.getItem('visits') ?? '0') + 1;
sessionStorage.setItem('visits', thisTab);
document.querySelector('#visits').textContent = '一共打开过 ' + total + ' 次，这个标签页里打开过 ' + thisTab + ' 次';
```

### 🔍 拆解运行结果

第一次打开，实测：每页 `10 条`，深色模式没勾，下方 `一共打开过 1 次，这个标签页里打开过 1 次`。

改成 50 条、勾上深色模式。实测此时 `localStorage.getItem('pageSize')` 是 `'50'`，`getItem('dark')` 是 `'true'`（**字符串**），共存了 3 项（pageSize、dark、visits）。

按 F5 刷新，实测：仍是 50 条、深色模式，`一共打开过 2 次，这个标签页里打开过 2 次`。

![刷新后设置还在](images/ch32-01-刷新后设置还在.png)

点「恢复默认设置」：删掉两项后重新加载页面，实测恢复成 10 条、浅色；`visits` 没删，还在（实测为 `'4'`）。

在开发者工具里查看：**Application**（中文界面叫「应用」）面板 → 左侧 Storage → Local storage → `http://localhost:5080`，能看到所有的键和值，也可以直接修改、删除（⚠️ 界面未实机验证）。

> 「关掉浏览器再打开仍然保留」是浏览器的正常行为，测试环境每次都会新开浏览器，这一点未实机验证；同一个浏览器里刷新、新开标签页保留数据已实测。

### 业务场景

列表的每页条数、表格显示哪些列、上次选择的仓库、深色模式、「不再提示」的公告（练习 1）。共同点：**只和这台电脑上的这个用户有关、丢了也不要紧**的设置。

### 什么时候不该用 localStorage

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 业务数据（订单、价格） | 只在这台电脑的这个浏览器里，换电脑就没了；用户清缓存就丢 | 存后端数据库 |
| 密码、登录令牌等敏感信息 | 同一个来源的任何 JS 都能读到，一旦有 XSS 漏洞（第 7 章）就会被偷走 | 登录凭证由后端放在 HttpOnly cookie 里（第 34 章） |
| 大量数据（几 MB 以上） | 容量有限，且读写会卡住页面 | 后端；或者附录 A 的 IndexedDB |

---

## 32.2 只能存字符串

### 白话定义

localStorage 里**只能存字符串**。存数字、布尔值、对象时，浏览器先把它转成字符串再存；读出来永远是字符串。

### 🔍 拆解运行结果

在 Console 里存各种值再读出来（实测）：

| 存 | 读出来 | 问题 |
|---|---|---|
| `setItem('n', 20)` | `'20'`（typeof 是 `'string'`） | 拿来计算要 `Number(...)` |
| `setItem('f', false)` | `'false'` | 非空字符串在 if 里算「真」：实测 `if (getItem('f'))` 走进了「真」的分支 |
| `setItem('o', { a: 1 })` | `'[object Object]'` | 对象内容全丢了 |
| `setItem('arr', [1, 2])` | `'1,2'` | 变成了逗号连接的字符串 |
| `setItem('u', undefined)` | `'undefined'` | 变成了这 9 个字母 |
| `getItem('nothing')`（没存过） | `null` | 要给默认值 |

所以 `app.js` 里读深色模式写的是 `=== 'true'`，读次数写的是 `Number(getItem(...) ?? '0')`。存对象要先转成 JSON 字符串，第 33 章专门讲。

### 改坏一处试试

把 `dark.checked = localStorage.getItem('dark') === 'true';` 改成 `dark.checked = localStorage.getItem('dark');`。勾上深色再取消、刷新：存的是 `'false'`，赋给 checked 时被当成「真」，复选框又勾上了。

另外，`localStorage.x = 1` 这种点号写法也能存（实测读出 `'1'`），但它会和 `length`、`getItem` 这些方法名混在一起，不要用，统一用 `setItem` / `getItem`。

---

## 32.3 存在哪里：按来源隔离，sessionStorage 按标签页

### 白话定义

- **按来源隔离**：localStorage 是**每个来源一份**。`http://localhost:5080` 和 `http://localhost:5081` 是两个来源（第 30 章），互相看不到对方存的东西。
- **`sessionStorage`**：用法和 localStorage 完全相同，区别是它**只在当前标签页里有效**：刷新页面还在，关掉这个标签页就没了；新开一个标签页是全新的一份。
- **容量**：每个来源大约 5 MB，超出时 setItem 抛出错误。

### 🔍 拆解运行结果

接着前面的状态（50 条、深色，打开过 2 次），实测：

| 操作 | 每页 | 下方显示 |
|---|---|---|
| 同一个浏览器**新开标签页**打开 `http://localhost:5080/ch32/` | 50 条（localStorage 共享） | `一共打开过 3 次，这个标签页里打开过 1 次`（sessionStorage 是新的） |
| 打开 `http://localhost:5081/ch32/` | 10 条 | `一共打开过 1 次，这个标签页里打开过 1 次`（另一个来源，全新） |
| 另一个浏览器（或无痕窗口）打开 5080 | — | `一共打开过 1 次……`（测试时用一个全新的浏览器环境模拟） |

![localStorage 和 sessionStorage 的范围](images/ch32-02-存储的范围.png)

| 对比 | localStorage | sessionStorage |
|---|---|---|
| 刷新页面 | 保留 | 保留 |
| 新开标签页 | 共享 | 新的一份 |
| 关掉标签页 / 浏览器 | 保留 | 清除 |
| 换来源（端口、域名不同） | 隔离 | 隔离 |

容量（实测）：存一个 4 MB 的字符串成功；存 6 MB 的报：

```text
QuotaExceededError: Failed to execute 'setItem' on 'Storage': Setting the value of 'big' exceeded the quota.
```

### 什么时候不该用 sessionStorage

需要在多个标签页之间共享的设置（每页条数）用 localStorage；sessionStorage 适合「这一次操作」相关的临时数据，例如填了一半的表单（练习 2）、多步向导走到了哪一步。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 存的 `false` 读出来当成了真 | 读出来是字符串 `'false'`，非空字符串为真（实测） | 和字符串比较：`=== 'true'` |
| 次数变成 `'11'`、`'111'` | 读出来的 `'1'` 加 1 是拼接 | `Number(getItem(...)) + 1` |
| 存对象后读出 `[object Object]` | 对象被转成了字符串（实测） | 存前 `JSON.stringify`（第 33 章） |
| 换了端口（或 localhost 换成 127.0.0.1）设置就没了 | 按来源隔离（实测 5081 是空的） | 统一用同一个地址访问 |
| 开新标签页，填了一半的表单不见了 | 用的是 sessionStorage，每个标签页一份（实测） | 需要跨标签页就用 localStorage |
| `QuotaExceededError` | 超出容量（实测 6 MB 失败） | 不要存大数据；用 try / catch 包住 setItem |

## 🎯 动手练习

新建 `answers\notice.html`，内容如下；再写 `answers\notice.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch32\answers\notice.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 32 章 练习：公告和草稿</title>
  <script type="module" src="notice.js"></script>
</head>
<body>
  <div id="notice" hidden>
    系统将于周六 22:00 维护。
    <button id="close">知道了，不再显示</button>
  </div>
  <h1>价格申请</h1>
  <p><textarea id="reason" rows="4" cols="40" placeholder="申请原因"></textarea></p>
  <p><button id="submit">提交</button></p>
  <p id="message"></p>
</body>
</html>
```

**练习 1：「不再显示」的公告**

公告默认是隐藏的（`hidden`）。没点过「知道了，不再显示」时显示它；点过以后，刷新、重新打开都不再显示。

验收标准：第一次打开能看到公告；点按钮后刷新，公告不再出现。

**练习 2：草稿不丢**

申请原因边输入边保存到 sessionStorage，刷新页面后自动填回；点「提交」后清除草稿。

验收标准：输入「医院招标价」后刷新，内容还在；新开一个标签页打开同一页面，文本框是空的；点「提交」后刷新，文本框是空的。

卡住了看文末参考答案。

## 📌 一句话总结

localStorage 一直保留、sessionStorage 只在本标签页；按来源隔离，只能存字符串。

## 下一章

本章只存了简单的字符串和数字。要存「上次的查询条件」这样一个对象，就要先转成 JSON；读的时候还要防备数据被改坏、格式是旧版本。第 33 章讲怎样安全地存取对象。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch32\answers\notice.js
// 练习 1：公告点过“不再显示”后，以后打开都不显示
const notice = document.querySelector('#notice');
notice.hidden = localStorage.getItem('noticeClosed') === '1';
document.querySelector('#close').addEventListener('click', () => {
  localStorage.setItem('noticeClosed', '1');
  notice.hidden = true;
});

// 练习 2：申请原因边写边存到 sessionStorage，刷新页面不丢；提交后清除
const reason = document.querySelector('#reason');
reason.value = sessionStorage.getItem('draftReason') ?? '';
reason.addEventListener('input', () => {
  sessionStorage.setItem('draftReason', reason.value);
});
document.querySelector('#submit').addEventListener('click', () => {
  sessionStorage.removeItem('draftReason');
  reason.value = '';
  document.querySelector('#message').textContent = '已提交';
});
```

思路：

- 练习 1：「点过」是一个要一直记住的状态，用 localStorage；存 `'1'`，读的时候和 `'1'` 比较。
- 练习 2：草稿只和这次填写有关，用 sessionStorage；`input` 事件每改一次就存一次，页面打开时读回来，没有时用 `??` 给空字符串。

实测：第一次打开公告 `hidden` 为 `false`，点按钮后刷新为 `true`；输入「医院招标价」后刷新，文本框仍是这几个字；新开标签页文本框为空；提交后刷新文本框为空。
