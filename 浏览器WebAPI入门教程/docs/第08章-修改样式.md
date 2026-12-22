# 第 8 章 修改样式

## 这一章解决什么问题

价格超过预算的行要标红；停产产品要能一键隐藏、再一键显示；用户觉得字太小，要能放大。这些都是用 JS 改元素的外观。改外观有两条路：给元素加减 class，让 CSS 文件里写好的样式生效；或者直接改元素的 style。这一章讲两种写法，以及「显示和隐藏」这个最常见的需求该怎么写。

## 开始之前

- 上一章你已经会了：`textContent` 改文字，`innerHTML` 只用于自己写死的 HTML。
- 本章第一次用到外部 CSS 文件：`<link rel="stylesheet" href="style.css">` 写在 head 里，加载同一文件夹的 `style.css`。CSS 的写法是「选择器 { 属性: 值; }」，选择器就是第 4 章学的那套。
- 本章文件放在 `wwwroot\ch08\`，打开 `http://localhost:5080/ch08/`。

---

## 8.1 classList：加减 class

### 白话定义

**`element.classList`** 是元素的 class 列表，用它的方法加减 class。样式写在 CSS 文件里，JS 只负责决定**这个元素现在有没有这个 class**。

| 方法 | 作用 |
|---|---|
| `add('a')` | 加上 a（已经有了就什么也不做） |
| `remove('a')` | 去掉 a（本来没有也不报错） |
| `toggle('a')` | 有就去掉，没有就加上 |
| `toggle('a', 条件)` | 条件为 `true` 时加上，`false` 时去掉 |
| `contains('a')` | 有没有 a，返回 `true` / `false` |

### 🖼 图解

```mermaid
graph TB
  A["style.css 里写好<br/>.over-budget { color: #d00; }"] --> B["JS：row.classList.add('over-budget')"]
  B --> C["这一行的 class 变成<br/>over-budget"]
  C --> D["浏览器发现选择器匹配上了<br/>这一行变成红色"]
```

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch08\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 8 章 修改样式</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品价格</h1>

  <p class="toolbar">
    预算：<input id="budget" type="number" value="5000">
    <button id="mark">标出超预算</button>
    <button id="toggleOld">隐藏 / 显示停产产品</button>
    <button id="bigger">字号放大</button>
  </p>

  <table id="products">
    <thead>
      <tr><th>编码</th><th>名称</th><th>分类</th><th>价格</th></tr>
    </thead>
    <tbody>
      <tr data-code="P001"><td>P001</td><td class="name">探头 A</td><td>探头</td><td class="price">3800</td></tr>
      <tr data-code="H001" class="discontinued"><td>H001</td><td class="name">主机 B</td><td>主机</td><td class="price">52000</td></tr>
      <tr data-code="C001"><td>C001</td><td class="name">耗材 C</td><td>耗材</td><td class="price">120</td></tr>
      <tr data-code="P002"><td>P002</td><td class="name">探头 D</td><td>探头</td><td class="price">6500</td></tr>
    </tbody>
  </table>

  <p id="tip" class="tip" hidden>停产产品已隐藏</p>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch08\style.css */
table { border-collapse: collapse; }
th, td { border: 1px solid #ccc; padding: 4px 10px; }

/* 停产：灰色 + 删除线 */
.discontinued { color: #999; text-decoration: line-through; }

/* 超预算：红色加粗 */
.over-budget { color: #d00; font-weight: bold; }

.tip { color: #a60; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch08\app.js
const budgetInput = document.querySelector('#budget');
const tip = document.querySelector('#tip');

// 1. classList：给超预算的行加上 over-budget，没超的去掉
document.querySelector('#mark').addEventListener('click', () => {
  const budget = Number(budgetInput.value);
  for (const row of document.querySelectorAll('tbody tr')) {
    const price = Number(row.querySelector('.price').textContent);
    // toggle 的第二个参数为 true 时加上，为 false 时去掉
    row.classList.toggle('over-budget', price > budget);
  }
});

// 2. hidden：隐藏 / 显示停产的行和提示文字
document.querySelector('#toggleOld').addEventListener('click', () => {
  for (const row of document.querySelectorAll('tr.discontinued')) {
    row.hidden = !row.hidden;
  }
  tip.hidden = !tip.hidden;
});

// 3. style：直接改行内样式，属性名用驼峰写法，数值要带单位
let size = 16;
document.querySelector('#bigger').addEventListener('click', () => {
  size = size + 2;
  document.body.style.fontSize = size + 'px';
});
```

本节看第 1 段；第 2、3 段分别在 8.3、8.2 讲。

### 🔍 拆解运行结果

打开页面，主机 B 是灰色带删除线（HTML 里写了 `class="discontinued"`）：

![打开页面](images/ch08-01-打开页面.png)

预算保持 5000，点「标出超预算」。实测每一行的 class：

| 行 | 价格 | 点击后的 class |
|---|---|---|
| 探头 A | 3800 | （空） |
| 主机 B | 52000 | `discontinued over-budget` |
| 耗材 C | 120 | （空） |
| 探头 D | 6500 | `over-budget` |

![标出超预算](images/ch08-02-标出超预算.png)

几个要点：

- 主机 B 原来的 `discontinued` 还在，`classList.add` / `toggle` 只动指定的那一个 class。
- 主机 B 同时有两个 class，两条 CSS 都写了 `color`，显示成红色。CSS 规则是：**条件同样具体时，写在后面的生效**，`.over-budget` 写在 `.discontinued` 后面，所以红色赢了；删除线来自 `.discontinued`，没有被覆盖，所以还在。
- 把预算改成 10000 再点一次，实测探头 D 的 `over-budget` 被去掉了，主机 B 的还在。`toggle('over-budget', 条件)` 一行代码就同时处理了「该加」和「该去掉」两种情况。

### 改坏一处试试

| 写法 | 实测结果 | 问题 |
|---|---|---|
| `row.className = 'selected'`（主机 B） | class 变成只有 `selected`，原来的 `discontinued` 没了 | `className` 是整个 class 字符串，赋值会覆盖全部 |
| `h1.classList.add('a b')` | `InvalidCharacterError: ... The token provided ('a b') contains HTML space characters, which are not valid in tokens.` | 一次加两个要分开写：`add('a', 'b')`（实测得到 `a b`） |
| `h1.classList.add('.c')` | class 变成 `.c`，`querySelector('h1.c')` 找不到 | classList 的参数是 class 名，不带点；带点是选择器的写法 |

### 业务场景

审批列表里「已驳回」的行标红、「已通过」的行标绿；表单校验不通过的输入框加红框；当前选中的行高亮。样式由美工写在 CSS 里，JS 只加减 class。

### 什么时候不该用 classList

样式的值是**算出来的、事先没法写进 CSS 的**，例如进度条宽度 37%、按数据决定的颜色。这时用 8.2 的 style。

---

## 8.2 style：直接改行内样式

### 白话定义

**`element.style`** 对应元素的 `style="..."` 属性（**行内样式**）。给 `element.style.属性名` 赋值，就是往这个元素的 `style` 属性里写一条样式。

- 属性名用**驼峰写法**：CSS 里的 `font-size` 写成 `fontSize`，`background-color` 写成 `backgroundColor`。
- 值是字符串，长度**要带单位**：`'20px'`，不能只写 `20`。
- 赋空字符串 `''` 就是去掉这一条。

### 💻 最小可运行代码

`app.js` 第 3 段。点两次「字号放大」。

### 🔍 拆解运行结果

实测点两次后：`document.body.style.fontSize` 是 `'20px'`，`body` 元素的 `style` 属性变成 `font-size: 20px;`，整页文字变大。在 Elements 面板里能看到 `<body style="font-size: 20px;">`。

style 的几个规则，在 Console 里逐个验证（实测）：

| 输入 | 结果 | 说明 |
|---|---|---|
| `h1.style.fontSize = '30'` 后读 `h1.style.fontSize` | `''` | 没写单位，浏览器认为无效，**直接忽略，不报错** |
| `h1.style.fontSize = '30px'` 后读 | `'30px'` | 带单位才生效 |
| `h1.style['background-color'] = 'yellow'` 后读 `h1.style.backgroundColor` | `'yellow'` | 用方括号时可以写带横线的原名 |
| `h1.style.backgroundColor = ''` | style 属性里只剩 `font-size: 30px;` | 赋空字符串去掉这一条 |

（`h1` 指 `document.querySelector('h1')`，下同。）

### 改坏一处试试：style 读不到 CSS 文件里的样式

主机 B 是灰色的，在 Console 里读：

```js
// 在 ch08 页面的 Console 里输入（刷新页面后）
document.querySelector('.discontinued').style.color
getComputedStyle(document.querySelector('.discontinued')).color
```

实测第一行是 `''`（空），第二行是 `'rgb(153, 153, 153)'`。

`element.style` 只管行内样式，**读不到 CSS 文件里写的样式**。要知道元素最终显示成什么样，用 **`getComputedStyle(元素)`**，它返回浏览器综合所有 CSS 算出来的最终样式（只能读，不能改）。颜色会统一换算成 `rgb(...)` 格式，`#999` 就是 `rgb(153, 153, 153)`。

### 什么时候不该用 style

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 固定的几种状态（停产、超预算、选中） | 样式散落在 JS 里，美工改不到；行内样式优先级很高，CSS 文件里的规则压不过它 | 写成 class，用 classList |
| 一次改好几条样式 | 一行一行赋值很啰嗦 | 一个 class 包含所有样式 |

---

## 8.3 显示和隐藏：hidden

### 白话定义

**`hidden`** 是 HTML 自带的属性，元素有了它就不显示（效果等于 CSS 的 `display: none`，元素不占位置）。在 JS 里用 `element.hidden = true` 隐藏、`= false` 显示。

### 💻 最小可运行代码

`app.js` 第 2 段：

```js
row.hidden = !row.hidden;
```

`!` 是取反：`true` 变 `false`，`false` 变 `true`。所以每点一次，就在隐藏和显示之间切换一次。

### 🔍 拆解运行结果

点一次「隐藏 / 显示停产产品」，主机 B 那一行消失，下面的「停产产品已隐藏」出现：

![隐藏停产产品](images/ch08-03-隐藏停产.png)

实测此时主机 B 的 `<tr>` 多了 `hidden` 属性，`getComputedStyle(row).display` 是 `'none'`；提示文字的 `hidden` 变成 `false`。再点一次，两者恢复。

隐藏和显示的三种写法：

| 写法 | 例子 | 说明 |
|---|---|---|
| `hidden` 属性 | `el.hidden = true` | 最简单，不用写 CSS，**本教程统一用它** |
| class | `el.classList.add('is-hidden')`，CSS 写 `.is-hidden { display: none; }` | 需要配合动画等复杂样式时用 |
| style | `el.style.display = 'none'` | 能用，但恢复显示时要写 `''`，写成 `'block'` 会让表格行变形 |

### 改坏一处试试：hidden 被 CSS 覆盖

在 Console 里给提示文字加一条 CSS（先刷新页面，此时提示文字是隐藏的）：

```js
// 在 ch08 页面的 Console 里粘贴运行
const s = document.createElement('style');
s.textContent = '.tip { display: block; }';
document.head.append(s);
const tipText = document.querySelector('#tip');
console.log(tipText.hidden, getComputedStyle(tipText).display);
```

实测输出 `true block`：`hidden` 仍然是 `true`，提示文字却显示出来了。

`hidden` 的效果来自浏览器内置的一条很弱的样式，只要你的 CSS 给这个元素写了 `display`（`block`、`flex` 等），就会把它压过去。遇到「`hidden = true` 了还是显示」，先去 CSS 里找这个元素的 `display`。解决办法是在 CSS 里加一条：

```css
[hidden] { display: none !important; }
```

`!important` 让这条规则优先于其他普通规则。

### 什么时候不该用 hidden

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 隐藏用户不该看到的数据（成本价、其他客户的信息） | 隐藏的元素还在 DOM 里，F12 一看就有，`textContent` 也读得到（第 7 章） | 这些数据根本不要发到页面上，由后端控制 |
| 只想让元素看不见但保留位置 | `hidden` 不占位置，下面的内容会跳上来 | CSS 的 `visibility: hidden` |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 加了一个 class，原来的 class 全没了 | 用了 `className = 'x'`，覆盖了整个 class 字符串（实测） | 用 `classList.add('x')` |
| 改了 style 但页面没变化 | 数值没带单位，`'30'` 被忽略（实测） | 写 `'30px'` |
| `element.style.color` 读出来是空的，元素明明是灰色 | style 只读行内样式（实测） | 用 `getComputedStyle(element).color` |
| `hidden = true` 了元素还显示着 | CSS 里给它写了 `display`，覆盖了 hidden（实测） | CSS 加 `[hidden] { display: none !important; }` |
| 两个 class 都设置了颜色，显示的不是想要的那个 | CSS 里写在后面的规则生效（实测主机 B 显示红色） | 调整 CSS 规则的先后顺序 |

## 🎯 动手练习

新建 `answers\stock.html`、`answers\stock.css`，内容如下；再写 `answers\stock.js` 完成两个练习：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch08\answers\stock.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 8 章 练习：库存预警</title>
  <link rel="stylesheet" href="stock.css">
  <script type="module" src="stock.js"></script>
</head>
<body>
  <h1>库存</h1>
  <p>
    <button id="check">检查库存</button>
    <button id="onlyLow">只看库存不足</button>
  </p>
  <table>
    <thead>
      <tr><th>名称</th><th>库存</th></tr>
    </thead>
    <tbody>
      <tr><td>探头 A</td><td class="stock">12</td></tr>
      <tr><td>主机 B</td><td class="stock">2</td></tr>
      <tr><td>耗材 C</td><td class="stock">0</td></tr>
    </tbody>
  </table>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch08\answers\stock.css */
th, td { border: 1px solid #ccc; padding: 4px 10px; }
.low { background: #fff3cd; }
.empty { background: #f8d7da; }
```

**练习 1：库存预警**

点「检查库存」：库存为 0 的行加 class `empty`，1～4 的行加 class `low`，5 及以上的行两个都不加。

验收标准：点击后三行的 class 依次是（空）、`low`、`empty`；主机 B 背景浅黄，耗材 C 背景浅红。

**练习 2：只看库存不足**

先点「检查库存」，再点「只看库存不足」：没有 `low` 也没有 `empty` 的行隐藏；再点一次，全部显示。

验收标准：第一次点击后只剩主机 B、耗材 C 两行；第二次点击后三行都在。

卡住了看文末参考答案。

## 📌 一句话总结

固定状态用 classList 加减 class，算出来的值才用 style，显示隐藏用 hidden。

## 下一章

本章的 `<tr data-code="H001">`、输入框的 `value` 都是元素的属性。第 9 章讲 HTML 属性和 DOM 属性的区别：为什么用户在输入框里改了内容，`getAttribute('value')` 读出来还是旧的。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch08\answers\stock.js
// 练习 1：库存 0 加 empty，1～4 加 low，5 及以上两个都不加
document.querySelector('#check').addEventListener('click', () => {
  for (const row of document.querySelectorAll('tbody tr')) {
    const stock = Number(row.querySelector('.stock').textContent);
    row.classList.toggle('empty', stock === 0);
    row.classList.toggle('low', stock > 0 && stock < 5);
  }
});

// 练习 2：只看库存不足。没有 low 也没有 empty 的行隐藏；再点一次全部显示
let onlyLow = false;
document.querySelector('#onlyLow').addEventListener('click', () => {
  onlyLow = !onlyLow;
  for (const row of document.querySelectorAll('tbody tr')) {
    const isLow = row.classList.contains('low') || row.classList.contains('empty');
    row.hidden = onlyLow && !isLow;
  }
});
```

思路：

- 练习 1：每个 class 用一次带条件的 `toggle`，不用写 if / else，再点一次「检查库存」也不会重复加。`&&` 是「并且」。
- 练习 2：用变量 `onlyLow` 记住当前是不是「只看不足」模式。`row.hidden = onlyLow && !isLow` 的意思是：在「只看不足」模式下，并且这一行不是库存不足，才隐藏；退出模式时 `onlyLow` 为 `false`，所有行的 `hidden` 都是 `false`。

实测：练习 1 三行 class 依次为 `''`、`low`、`empty`；练习 2 第一次点击后 hidden 依次为 `true`、`false`、`false`，第二次全部为 `false`。
