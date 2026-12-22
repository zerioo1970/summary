# 第 19 章 断点调试

## 这一章解决什么问题

报价单的货款 55800 元、运费 200 元，页面却显示「应付 55800200 元」。代码只有十几行，没有报错，Console 里一片干净。用 `console.log` 排查，要猜在哪里加、加几行、看完再删掉。这一章用开发者工具的**断点**：让代码停在某一行，一行一行往下执行，每一步都能看到所有变量的当前值，问题出在哪一步一眼就能看出来。

## 开始之前

- 上一章你已经会了：用 FormData 读表单、浏览器自带校验。
- 第 2 章：按 F12 打开开发者工具，Console 和 Elements 面板。
- 本章文件放在 `wwwroot\ch19\`，打开 `http://localhost:5080/ch19/`。

> ⚠️ 本章的面板名称、按钮位置、快捷键是 Edge / Chrome 开发者工具的界面，未实机验证。**每一步暂停时各变量的值**已用 Chrome 调试协议（DevTools Protocol，开发者工具背后用的就是它）在同一个浏览器内核里实测。

---

## 19.1 准备：一个算错的报价单

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch19\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 19 章 断点调试</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>报价单</h1>
  <table>
    <tbody id="rows">
      <tr data-price="52000"><td>主机 B</td><td><input class="qty" type="number" value="1"></td></tr>
      <tr data-price="3800"><td>探头 A</td><td><input class="qty" type="number" value="1"></td></tr>
    </tbody>
  </table>
  <p>运费：<input id="shipping" type="number" value="200"> 元</p>
  <p><button id="calc">计算应付金额</button></p>
  <p id="result"></p>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch19\app.js
// 这个文件故意留了一个错误：应付金额算出来不对。本章用断点找到它
function sumGoods() {
  let total = 0;
  for (const row of document.querySelectorAll('#rows tr')) {
    const price = Number(row.dataset.price);
    const qty = Number(row.querySelector('.qty').value);
    total = total + price * qty;
  }
  return total;
}

document.querySelector('#calc').addEventListener('click', () => {
  const goods = sumGoods();
  const shipping = document.querySelector('#shipping').value;
  const pay = goods + shipping;
  document.querySelector('#result').textContent = '货款 ' + goods + ' 元，应付 ' + pay + ' 元';
});
```

点「计算应付金额」，实测显示：`货款 55800 元，应付 55800200 元`。把探头 A 的数量改成 2 再算，实测 `货款 59600 元，应付 59600200 元`。货款是对的，应付不对。下面用断点找原因（你可能已经看出来了，但请照着步骤做一遍，学的是方法）。

---

## 19.2 断点：让代码停在某一行

### 白话定义

**断点**（breakpoint）是你在某一行代码上做的标记。代码运行到这一行**之前**会暂停，整个页面都停住，等你查看和操作。

设断点有两种方法：

| 方法 | 做法 | 适合 |
|---|---|---|
| 在开发者工具里点行号 | Sources 面板打开 js 文件，点某一行左边的行号 | 日常调试，不用改代码 |
| 在代码里写 `debugger;` | 运行到这一句时，如果开发者工具开着就暂停 | 文件很难找到，或想让同事一打开就停在这里 |

### 🖼 图解

```mermaid
graph TB
  A["在第 15 行设断点"] --> B["点「计算应付金额」"]
  B --> C["代码运行到第 15 行前暂停<br/>页面停住"]
  C --> D["查看变量：goods = 55800"]
  D --> E["单步执行，一行一行往下走<br/>每走一步看一次变量"]
  E --> F["按「继续」恢复运行"]
```

### 💻 动手操作

1. 打开 `http://localhost:5080/ch19/`，按 F12。
2. 切到 **Sources**（中文界面叫「源代码」）面板。
3. 按 `Ctrl+P`，输入 `app.js`，回车，打开这个文件。左边的文件树里也能找到：`localhost:5080` → `ch19` → `app.js`。
4. 点第 15 行（`const shipping = ...`）左边的行号 `15`，行号变成蓝色标记，断点设好了。
5. 回到页面，点「计算应付金额」。

### 🔍 拆解运行结果

代码停在第 15 行，这一行被高亮。页面顶部通常会出现一条「已在调试程序中暂停」的提示，此时页面点不动。

暂停时右边的 **Scope**（作用域）窗格列出当前能访问的变量，实测此时的值：

| 变量 | 值 | 说明 |
|---|---|---|
| `goods` | `55800` | 第 14 行已经执行完，货款是对的 |
| `shipping` | 还没有值 | 第 15 行**还没执行**，断点停在这一行之前 |
| `pay` | 还没有值 | 同上 |

### 什么时候不该用 debugger 语句

`debugger;` 写进代码后很容易忘了删，提交上线后，用户打开开发者工具时页面会突然停住。日常优先用点行号的方式；用了 `debugger;` 调试完立刻删掉。开发者工具没打开时 `debugger;` 不起作用（实测代码照常往下运行）。

---

## 19.3 单步执行

### 白话定义

暂停以后，可以控制代码一步一步往下走：

| 按钮 | 快捷键 | 作用 |
|---|---|---|
| 继续（Resume） | `F8` | 恢复运行，直到下一个断点 |
| 单步跳过（Step over） | `F10` | 执行当前这一行，停在下一行；这一行里调用的函数整个执行完，不进去 |
| 单步进入（Step into） | `F11` | 如果当前行调用了函数，进入函数内部的第一行 |
| 单步跳出（Step out） | `Shift+F11` | 把当前函数剩下的部分执行完，回到调用它的地方 |

这几个按钮在 Sources 面板右上方，暂停时才能点。

### 💻 动手操作

接着上一节，停在第 15 行时按两次 `F10`。

### 🔍 拆解运行结果

每按一次，实测停下的位置和变量：

| 停在 | `goods` | `shipping` | `pay` |
|---|---|---|---|
| 第 15 行（断点） | `55800` | — | — |
| 按 F10，第 16 行 | `55800` | `"200"` | — |
| 再按 F10，第 17 行 | `55800` | `"200"` | `"55800200"` |

找到了：`shipping` 的值是 `"200"`，**带引号，是字符串**；`pay` 也成了字符串 `"55800200"`。数字 `55800` 加字符串 `"200"`，变成了字符串拼接（第 5 章讲过 `+` 的这个规则）。原因是第 15 行直接用了输入框的 `.value`，没有 `Number(...)`。

Scope 窗格里，字符串带引号显示，数字不带引号，这是区分两者最快的办法。

![单步执行时的变量](images/ch19-02-单步执行时的变量.png)

### 改坏一处试试：单步进入

在第 14 行 `const goods = sumGoods();` 设断点，点按钮停下后按 `F11`，会进入 `sumGoods` 函数内部；按 `F10` 则直接执行完 `sumGoods`，停到第 15 行。要看函数里面发生了什么用 F11，相信函数没问题时用 F10。

### 什么时候不该一步一步走

循环跑几百次时，一步步按 F10 太慢。用下一节的条件断点，只在你关心的那一轮停下来。

---

## 19.4 查看变量

### 白话定义

暂停时有几种方式看变量：

| 方式 | 做法 |
|---|---|
| Scope 窗格 | 列出当前函数里的所有变量（Local）、外层的变量（Closure）、全局变量（Global） |
| 鼠标悬停 | 把鼠标移到代码里的变量名上，弹出它的值 |
| Console | 暂停时 Console 运行在**当前暂停的位置**，可以输入任意表达式，例如 `typeof shipping`、`goods + Number(shipping)` |
| Watch（监视） | 添加一个表达式，每走一步自动重新计算 |

### 💻 动手操作

停在第 17 行时，切到 Console 输入：

```js
// 在暂停状态下的 Console 里输入
goods + Number(shipping)
```

### 🔍 拆解运行结果

实测在第 15 行暂停时，`typeof goods` 是 `'number'`；在第 17 行时 `goods + Number(shipping)` 的结果是 `56000`，这就是正确答案。在暂停的 Console 里可以先试出修改方案，确认对了再去改代码。

第 3 章说过，模块里的变量在 Console 里访问不到；**暂停的时候可以**，因为此时 Console 就运行在那个函数里面。

### 条件断点：只在某一轮停下

在 `sumGoods` 循环里的第 8 行（`total = total + price * qty;`）设普通断点，点按钮后每一轮都会停一次。实测两轮停下时的变量：

| 第几轮 | `price` | `qty` | `total`（这一行执行前） |
|---|---|---|---|
| 1 | `52000` | `1` | `0` |
| 2 | `3800` | `1` | `52000` |

右键第 8 行的行号 →「添加条件断点」（Add conditional breakpoint），输入 `qty > 1`。把探头 A 的数量改成 3 再点按钮，实测只停了一次：`price` 是 `3800`、`qty` 是 `3`、`total` 是 `52000`。

### 还有几个常用的功能

| 功能 | 在哪里 | 用途 |
|---|---|---|
| 事件监听断点（Event Listener Breakpoints） | Sources 面板右侧，勾选 Mouse → click | 不知道点击的代码在哪个文件时，勾上后点一下页面，自动停在点击监听的第一行 |
| 日志点（Logpoint） | 右键行号 →「添加日志点」 | 运行到这行时在 Console 打印一个表达式，不暂停，也不用改代码 |
| 取消断点 | 再点一次蓝色行号；或 Breakpoints 窗格里取消勾选 | 调试完记得清掉 |

> ⚠️ 上表都是开发者工具界面功能，未实机验证。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 设了断点，点按钮后没有停 | 断点设在了不会执行到的行（空行、注释），或者改了文件后断点位置偏了 | 设在有代码的行；改完文件刷新页面后重新确认断点位置 |
| 停在某一行时，这一行算出来的变量还没有值 | 断点停在这一行**执行之前**（实测 shipping 还没赋值） | 按一次 F10 再看 |
| 页面整个点不动，像卡死了 | 正在断点处暂停 | 按 F8 继续，或者关掉开发者工具 |
| 上线后用户打开 F12 时页面突然停住 | 代码里留了 `debugger;` | 调试完删掉 |
| 循环里的断点要按几十次 F8 | 普通断点每一轮都停 | 用条件断点（实测只停在 qty > 1 的那一轮） |

## 🎯 动手练习

**练习 1：用断点找出第二轮的 total**

在 `http://localhost:5080/ch19/` 把主机 B 的数量改成 2、探头 A 改成 1，在 `sumGoods` 里 `return total;` 这一行设断点，点按钮。

验收标准：能说出停下时 `total` 的值，并用 Console 验证它等于 `52000 * 2 + 3800 * 1`。

**练习 2：修好报价单**

新建 `answers\fixed.html`（和 index.html 相同，只是加载 `app-fixed.js`）和 `answers\app-fixed.js`，修掉本章找到的错误。

验收标准：数量都为 1、运费 200 时，显示 `货款 55800 元，应付 56000 元`。

卡住了看文末参考答案。

## 📌 一句话总结

在可疑的行设断点，F10 一步步走，看 Scope 里每个变量的值和类型。

## 下一章

第三部分讲时间：延迟一段时间再做、每隔一段时间做一次。第 20 章讲 `setTimeout`、`setInterval`，以及为什么设成 0 毫秒也不会立刻执行。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

停在 `return total;` 时 `total` 是 `107800`。在暂停的 Console 里输入 `52000 * 2 + 3800 * 1`，结果也是 `107800`。

思路：断点停在 return 之前，此时循环已经全部跑完，`total` 就是最终的货款。

### 练习 2

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch19\answers\fixed.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 19 章 练习 2：修好的报价单</title>
  <script type="module" src="app-fixed.js"></script>
</head>
<body>
  <h1>报价单</h1>
  <table>
    <tbody id="rows">
      <tr data-price="52000"><td>主机 B</td><td><input class="qty" type="number" value="1"></td></tr>
      <tr data-price="3800"><td>探头 A</td><td><input class="qty" type="number" value="1"></td></tr>
    </tbody>
  </table>
  <p>运费：<input id="shipping" type="number" value="200"> 元</p>
  <p><button id="calc">计算应付金额</button></p>
  <p id="result"></p>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch19\answers\app-fixed.js
// 练习 2 答案：运费从输入框读出来是字符串，要先转成数字
function sumGoods() {
  let total = 0;
  for (const row of document.querySelectorAll('#rows tr')) {
    const price = Number(row.dataset.price);
    const qty = Number(row.querySelector('.qty').value);
    total = total + price * qty;
  }
  return total;
}

document.querySelector('#calc').addEventListener('click', () => {
  const goods = sumGoods();
  const shipping = Number(document.querySelector('#shipping').value);
  const pay = goods + shipping;
  document.querySelector('#result').textContent = '货款 ' + goods + ' 元，应付 ' + pay + ' 元';
});
```

思路：断点显示 `shipping` 是字符串 `"200"`，给它加上 `Number(...)` 即可。实测显示 `货款 55800 元，应付 56000 元`。
