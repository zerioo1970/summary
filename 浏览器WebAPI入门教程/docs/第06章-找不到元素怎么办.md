# 第 6 章 找不到元素怎么办

## 这一章解决什么问题

`Cannot read properties of null` 是写页面脚本时最常见的报错。它出现时，真正的错误往往在前面好几行：某个 `querySelector` 没找到元素，返回了 `null`，到用它的时候才报错。这一章讲怎么从报错找到出错的那一行；怎么让「必须有」的元素一找不到就给出清楚的提示；以及「可有可无」的元素怎么安全地访问。

## 开始之前

- 上一章你已经会了：`querySelector` 找不到返回 `null`；`querySelectorAll` 找不到返回空列表。
- 本章文件放在 `wwwroot\ch06\`，打开 `http://localhost:5080/ch06/`。

---

## 6.1 null 和两种报错

### 白话定义

**`null`** 表示「这里什么都没有」。`querySelector` 找不到元素时就返回它。`null` 不是元素，它没有 `textContent`、`addEventListener` 等任何属性和方法，对它读属性或者写属性都会报 `TypeError`。

### 💻 最小可运行代码

本章页面**故意没有** `id="tip"` 的元素：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch06\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 6 章 找不到元素怎么办</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1 id="title">产品价格</h1>
  <p id="price">探头 A：3800 元</p>
  <button id="btn">涨价 10%</button>
  <!-- 注意：这个页面没有 id="tip" 的提示栏，app.js 要能应付这种情况 -->
</body>
</html>
```

`app.js` 下一节再写。先打开页面，在 Console 里输入：

```js
// 在 ch06 页面的 Console 里逐行输入
document.querySelector('#tip').textContent
document.querySelector('#tip').textContent = '已涨价'
```

### 🔍 拆解运行结果

实测两行分别报错：

```text
TypeError: Cannot read properties of null (reading 'textContent')
TypeError: Cannot set properties of null (setting 'textContent')
```

报错信息要一个词一个词地读：

| 部分 | 意思 |
|---|---|
| `TypeError` | 类型错误：对某个值做了它不支持的操作 |
| `Cannot read properties of null` | 想**读** `null` 的属性 |
| `Cannot set properties of null` | 想**写** `null` 的属性 |
| `(reading 'textContent')` | 想读的属性叫 `textContent` |

所以看到 `(reading 'textContent')`，就去找代码里哪个变量后面跟着 `.textContent`、而这个变量是 `null`。

相似的还有 `Cannot read properties of undefined (reading 'textContent')`（实测 `undefined.textContent`）：`undefined` 表示「还没有值」，常见于数组下标越界（第 5 章）、对象上没有这个键。处理思路相同。

### 从报错找到出错的行

在页面脚本里出错时，Console 的报错右边会显示**文件名:行号**，点它会跳到出错的那一行。实测练习 1 的页面报错时，错误位置是 `bug.js:10`。

> ⚠️ 报错位置（文件名和行号）已实测；在 Console 里点击跳转到代码的操作未实机验证。

**报错的那一行通常不是出错的根源**。行号告诉你「在这里用到了 null」，你要往上找「这个变量是在哪里赋值的、选择器写对了没有」。排查顺序：

1. 看报错行，找出是哪个变量是 `null`。
2. 往上找到这个变量的 `querySelector(...)`，复制选择器。
3. 在 Console 里运行 `document.querySelector('复制的选择器')`，确认是 `null`。
4. 切到 Elements 面板，看页面上这个元素实际的 id、class 是什么，改正选择器。

### 改坏一处试试

把 `bug.js` 里的 `document.querySelector('.stock')` 写成 `'#stock'`，就是练习 1 的题目。

### 什么时候不该“修” null

如果元素本来就应该在页面上，`null` 说明选择器或 HTML 写错了，应该改正它们，而不是在代码里到处加判断把错误藏起来。下面两节分别讲「必须有」和「可有可无」两种情况。

---

## 6.2 必须有的元素：找不到就立刻报错

### 白话定义

页面上一定要有的元素（价格、按钮），找不到就说明页面写错了。与其让代码继续往下走、在别处报一个看不懂的 `Cannot read properties of null`，不如在**找的时候就停下来**，用 **`throw new Error('说明')`** 报一个写清楚原因的错误。`throw` 会让当前脚本立刻停止，错误信息显示在 Console 里。

### 💻 最小可运行代码

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch06\app.js

// 必须存在的元素：找不到就立刻报一个说清楚的错，不要等到后面才莫名其妙地出错
function mustFind(selector) {
  const element = document.querySelector(selector);
  if (element === null) {
    throw new Error('页面上找不到元素：' + selector);
  }
  return element;
}

const priceText = mustFind('#price');
const btn = mustFind('#btn');

// 可有可无的元素：用 ?. 访问，元素不存在时整个表达式得到 undefined，不报错
const tip = document.querySelector('#tip');
console.log('提示栏的文字：', tip?.textContent);

// ?? 在左边是 null 或 undefined 时，改用右边的默认值
console.log('提示栏的文字（带默认值）：', tip?.textContent ?? '（没有提示栏）');

let price = 3800;
btn.addEventListener('click', () => {
  price = Math.round(price * 1.1);
  priceText.textContent = '探头 A：' + price + ' 元';

  // 赋值不能用 ?.，要先判断元素是否存在
  if (tip !== null) {
    tip.textContent = '已涨价';
  }
});
```

本节看前 13 行的 `mustFind`，后面的 `?.` 和 `??` 下一节讲。

> 按钮点击的函数写成了箭头函数 `() => { ... }`，和 `function () { ... }` 在这里效果一样（第 5 章讲过箭头函数）。

### 🔍 拆解运行结果

打开 `http://localhost:5080/ch06/`，点一次按钮，价格变成 `探头 A：4180 元`，Console 没有错误。

故意把 `mustFind('#btn')` 写错成 `mustFind('#button')`，对比加不加 `mustFind` 的报错（实测）：

| 写法 | Console 报错 | 能看出原因吗 |
|---|---|---|
| `document.querySelector('#button')` | `TypeError: Cannot read properties of null (reading 'addEventListener')` | 要自己往上找是哪个变量 |
| `mustFind('#button')` | `Error: 页面上找不到元素：#button` | 一眼就知道哪个选择器错了 |

![报错行和根源](images/ch06-01-报错行和根源.png)

> 一个页面上的脚本也不一定写在 `app.js` 里。`mustFind` 是本章为了说明思路自己写的函数，后面章节需要时会再写一次，不是浏览器提供的 API。

### 改坏一处试试

把 `mustFind` 里的 `if (element === null)` 写成 `if (element = null)`（少了两个等号）。结果：`element` 被**赋值**成 `null`，条件不成立，函数返回 `null`，又回到了 `Cannot read properties of null` 的老问题。判断相等永远用 `===`。

### 业务场景

价格申请页面加载时找「申请金额」输入框，找不到说明页面模板被人改过。立刻报出 `页面上找不到元素：#amount`，测试时一眼就能发现，而不是等用户点「提交」时才出错。

### 什么时候不该用 mustFind

元素本来就可能不存在时（下一节的提示栏），用它会让正常的页面也报错。

---

## 6.3 可有可无的元素：?. 和 ??

### 白话定义

- **可选链 `?.`**（optional chaining）：`a?.b` 的意思是「如果 `a` 是 `null` 或 `undefined`，整个表达式直接得到 `undefined`，不再往下读；否则正常读 `a.b`」。
- **空值合并 `??`**（nullish coalescing）：`a ?? b` 的意思是「如果 `a` 是 `null` 或 `undefined`，就用 `b`；否则用 `a`」。

两个合起来 `tip?.textContent ?? '（没有提示栏）'`：有提示栏就读它的文字，没有就用默认文字。

### 🖼 图解

```mermaid
graph TB
  A["tip?.textContent ?? '（没有提示栏）'"] --> B{"tip 是 null 吗？"}
  B -- 是 --> C["?. 让左边得到 undefined"]
  C --> D["?? 换成右边：'（没有提示栏）'"]
  B -- 不是 --> E["读 tip.textContent<br/>得到 '价格每季度调整一次'"]
```

### 💻 最小可运行代码

就是上面 `app.js` 第 15–20 行。另外建一个**有**提示栏的页面，和 `index.html` 共用同一个 `app.js`（这也是练习 2）：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch06\answers\tip.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 6 章 练习 2：有提示栏的页面</title>
  <!-- 和 index.html 共用同一个 app.js，路径要回到上一级文件夹 -->
  <script type="module" src="../app.js"></script>
</head>
<body>
  <h1 id="title">产品价格</h1>
  <p id="tip">价格每季度调整一次</p>
  <p id="price">探头 A：3800 元</p>
  <button id="btn">涨价 10%</button>
</body>
</html>
```

`src="../app.js"` 中的 `..` 表示上一级文件夹，`answers\tip.html` 的上一级是 `ch06`。

### 🔍 拆解运行结果

同一个 `app.js`，两个页面的实测 Console：

| 页面 | `tip?.textContent` | `tip?.textContent ?? '（没有提示栏）'` | 点按钮后提示栏 |
|---|---|---|---|
| `/ch06/`（没有提示栏） | `undefined` | `（没有提示栏）` | 不存在，跳过，不报错 |
| `/ch06/answers/tip.html`（有提示栏） | `价格每季度调整一次` | `价格每季度调整一次` | 变成「已涨价」 |

**`??` 和 `||` 的区别**。老代码里常用 `||` 给默认值，它在左边是**任何“假值”**（`null`、`undefined`、`''` 空字符串、`0`、`false`）时都换成右边。实测：

| 输入 | 结果 | 说明 |
|---|---|---|
| `'' ?? '无'` | `''` | 空字符串不是 null / undefined，保留 |
| `'' \|\| '无'` | `'无'` | 空字符串被当成假值，换掉了 |

如果提示栏存在但内容是空的，用 `||` 会显示「无」，用 `??` 会保留空字符串。要表达「元素不存在时才用默认值」，用 `??`。

### 改坏一处试试

想用 `?.` 给可能不存在的元素赋值：

```js
// 在 ch06 页面的 Console 里输入
document.querySelector('#tip')?.textContent = '已涨价'
```

实测报语法错误：

```text
SyntaxError: Invalid left-hand side in assignment
```

`?.` 只能用来读，不能放在赋值号左边。要给可能不存在的元素赋值，先用 `if (tip !== null)` 判断，就像 `app.js` 第 28 行那样。

### 业务场景

同一个 `app.js` 用在「价格查询」和「价格审批」两个页面上，审批页多一个「审批意见」栏。查询页上没有这一栏，用 `?.` 读、用 `if` 判断后再写，两个页面都能正常运行。

### 什么时候不该用 ?.

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 元素必须存在（价格、提交按钮） | `?.` 把选择器写错的问题悄悄藏起来，页面不报错也不工作，更难查 | 用 6.2 的 `mustFind` |
| 每个属性后面都加 `?.`，例如 `a?.b?.c?.d` | 看不出哪些真的可能为空，代码难读 | 只在确实可能为空的地方用 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `Cannot read properties of null (reading 'addEventListener')` | 按钮的选择器写错或者脚本运行太早，按钮变量是 null（实测） | 按 6.1 的四步排查；脚本用 `type="module"` |
| `Cannot set properties of null (setting 'textContent')` | 同上，只是这次是赋值（实测） | 同上 |
| 用了 `?.`，页面不报错，但也没有任何效果 | 选择器写错了，`?.` 把 null 悄悄吞掉 | 必须有的元素不要用 `?.`，用 `mustFind` |
| `SyntaxError: Invalid left-hand side in assignment` | `?.` 写在赋值号左边（实测） | 先 `if (元素 !== null)` 再赋值 |
| 内容为空的元素也显示成了默认值 | 用 `\|\|` 给默认值，空字符串被当成假值（实测） | 用 `??` |

## 🎯 动手练习

**练习 1：找出错误**

新建 `answers\bug.html` 和 `answers\bug.js`，内容如下。打开 `http://localhost:5080/ch06/answers/bug.html`，点「卖出 1 台」，按 6.1 的四步找出错误并改正。

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch06\answers\bug.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 6 章 练习 1：找出错误</title>
  <script type="module" src="bug.js"></script>
</head>
<body>
  <h1 id="title">产品价格</h1>
  <p class="price">探头 A：3800 元</p>
  <p class="stock">库存：12 台</p>
  <button id="btn">卖出 1 台</button>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch06\answers\bug.js
// 练习 1：这个文件故意留了一个错误，点按钮时会报错
let stock = 12;

const stockText = document.querySelector('#stock');
const btn = document.querySelector('#btn');

btn.addEventListener('click', () => {
  stock = stock - 1;
  stockText.textContent = '库存：' + stock + ' 台';
});
```

验收标准：

- 能说出报错的原文，以及报错位置是 `bug.js` 的第几行。
- 改正后点一次按钮，页面显示 `库存：11 台`，Console 没有报错。

**练习 2：同一个脚本用在两个页面**

建 6.3 的 `answers\tip.html`（有提示栏），**不改 `app.js`**。

验收标准：

- 打开 `tip.html`，Console 两行都显示 `价格每季度调整一次`。
- 点按钮后提示栏变成「已涨价」，价格变成 4180 元。
- 再打开 `/ch06/`（没有提示栏），点按钮也不报错。

卡住了看文末参考答案。

## 📌 一句话总结

必须有的元素找不到就 throw 报清楚；可有可无的用 ?. 读、if 判断后再写。

## 下一章

`textContent` 已经用了很多次。第 7 章把它和 `innerHTML` 放在一起讲：两者都能改元素内容，用错了会让用户输入的内容变成可以运行的脚本。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

点按钮时 Console 报错（实测）：

```text
TypeError: Cannot set properties of null (setting 'textContent')
```

报错位置 `bug.js:10`，第 10 行是 `stockText.textContent = '库存：' + stock + ' 台';`。往上找到第 5 行 `document.querySelector('#stock')`，在 Console 里运行它得到 `null`；在 Elements 里看到库存段落是 `<p class="stock">`，用的是 class 不是 id。改正：

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch06\answers\bug-fixed.js
// 练习 1 答案：页面上库存段落用的是 class="stock"，不是 id，所以选择器要写 .stock
let stock = 12;

const stockText = document.querySelector('.stock');
const btn = document.querySelector('#btn');

btn.addEventListener('click', () => {
  stock = stock - 1;
  stockText.textContent = '库存：' + stock + ' 台';
});
```

思路：报错行只说明「这里用到了 null」，根源在给变量赋值的那一行。实测改正后点一次显示 `库存：11 台`，无报错。答案文件名为 `bug-fixed.js`，你直接改 `bug.js` 即可。

### 练习 2

`tip.html` 的内容见 6.3。关键是 `src="../app.js"`：`tip.html` 在 `answers` 文件夹里，`app.js` 在上一级。

实测：`tip.html` 的 Console 两行都是 `价格每季度调整一次`；点按钮后提示栏变成「已涨价」、价格 `探头 A：4180 元`；`/ch06/` 点按钮无报错。
