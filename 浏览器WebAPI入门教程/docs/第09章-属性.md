# 第 9 章 属性

## 这一章解决什么问题

用户把输入框里的价格从 3800 改成 4200，代码里用 `getAttribute('value')` 读出来还是 3800；给按钮 `setAttribute('disabled', 'false')` 想解除禁用，按钮却还是灰的；表格里显示的是 `52,000`，拿来计算变成了 `NaN`。这些问题都来自同一个概念：元素有两套「属性」，HTML 里写的那套和 DOM 对象上的那套。这一章把它们分清楚，并讲怎样用 `data-` 属性在元素上存数据。

## 开始之前

- 上一章你已经会了：用 `classList` 加减 class，用 `hidden` 显示和隐藏。
- 本章文件放在 `wwwroot\ch09\`，打开 `http://localhost:5080/ch09/`。

---

## 9.1 HTML 属性和 DOM 属性

### 白话定义

同一个「属性」，在浏览器里其实存了两份：

- **HTML 属性**（attribute）：写在标签上的 `名字="值"`，例如 `href="detail.html?code=P001"`。用 **`getAttribute('名字')`** 读、**`setAttribute('名字', '值')`** 写，值永远是**字符串**，就是 HTML 里写的原样文字。
- **DOM 属性**（property）：元素对象上的属性，例如 `link.href`、`input.value`、`button.disabled`。值可以是字符串、数字、`true` / `false`，是浏览器**处理过的、当前的**值。

浏览器建 DOM 时，用 HTML 属性给 DOM 属性设初始值。之后两者可能不一样。

### 🖼 图解

```mermaid
graph TB
  A["HTML：&lt;input value='3800'&gt;"] --> B["HTML 属性 value = '3800'<br/>（初始值，用户输入不会改它）"]
  A --> C["DOM 属性 value = '3800'<br/>（当前值）"]
  C --> D["用户把输入框改成 4200"]
  D --> E["DOM 属性 value = '4200'<br/>HTML 属性仍是 '3800'"]
```

用输入框的 value 举例，两份属性的关系：

![HTML 属性和 DOM 属性](images/ch09-02-两份属性.png)

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch09\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 9 章 属性</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>修改产品</h1>

  <p>
    <a id="detail" href="detail.html?code=P001">查看探头 A 的详情</a>
  </p>
  <p>
    价格：<input id="price" type="number" value="3800">
    <label><input id="onSale" type="checkbox" checked> 在售</label>
  </p>
  <p>
    <button id="save" data-code="P001" data-product-id="17">保存</button>
    <button id="read">读取属性</button>
  </p>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch09\app.js
const link = document.querySelector('#detail');
const priceInput = document.querySelector('#price');
const onSale = document.querySelector('#onSale');
const saveBtn = document.querySelector('#save');

document.querySelector('#read').addEventListener('click', () => {
  // 1. 同一个 href：HTML 属性是原样的文字，DOM 属性是算好的完整地址
  console.log('HTML 属性 href：', link.getAttribute('href'));
  console.log('DOM 属性 href：', link.href);

  // 2. value：HTML 属性是页面打开时的初始值，DOM 属性是输入框现在的值
  console.log('HTML 属性 value：', priceInput.getAttribute('value'));
  console.log('DOM 属性 value：', priceInput.value);

  // checked 也一样
  console.log('HTML 属性 checked：', onSale.getAttribute('checked'));
  console.log('DOM 属性 checked：', onSale.checked);

  // 3. dataset：读 data- 开头的自定义属性，名字去掉 data-，横线后面的字母变大写
  console.log('dataset.code：', saveBtn.dataset.code);
  console.log('dataset.productId：', saveBtn.dataset.productId, typeof saveBtn.dataset.productId);
});
```

### 🔍 拆解运行结果

打开页面直接点「读取属性」，实测 Console 前两行：

```text
HTML 属性 href： detail.html?code=P001
DOM 属性 href： http://localhost:5080/ch09/detail.html?code=P001
```

HTML 里写的是相对地址，DOM 属性 `link.href` 是浏览器按当前页面地址算好的完整地址。要拿去发请求或者跳转，用 DOM 属性；要知道 HTML 里原来写了什么，用 `getAttribute`。

常见属性两边的对照：

| HTML 属性 | DOM 属性 | 区别 |
|---|---|---|
| `id="save"` | `el.id` → `'save'` | 一样（实测） |
| `href="detail.html?..."` | `a.href` → 完整地址 | DOM 属性是算好的完整地址（实测） |
| `value="3800"` | `input.value` | HTML 属性是初始值，DOM 属性是当前值（9.2） |
| `checked` | `input.checked` → `true` / `false` | 同上 |
| `disabled` | `button.disabled` → `true` / `false` | HTML 属性「有没有」决定是否禁用（见下面的改坏实验） |
| `class="a b"` | `el.className` → `'a b'`；`el.classList` | 名字不一样，因为 `class` 在 JS 里是保留字 |

### 改坏一处试试：setAttribute('disabled', 'false')

在 Console 里输入（`btn` 指 `document.querySelector('#save')`）：

```js
// 在 ch09 页面的 Console 里输入
const btn = document.querySelector('#save');
btn.setAttribute('disabled', 'false');
btn.disabled
```

实测结果是 `true`，按钮被禁用了。

`disabled`、`checked`、`hidden`、`required` 这类属性在 HTML 里只看**有没有**，不看值写的是什么。`disabled="false"` 也是「有 disabled」，所以照样禁用。

正确的做法是用 DOM 属性赋布尔值：`btn.disabled = false`。实测之后 `btn.disabled` 是 `false`，`btn.hasAttribute('disabled')` 也是 `false`，浏览器自动把 HTML 属性去掉了。用 HTML 属性的写法则是 `btn.removeAttribute('disabled')`。

### 什么时候用 getAttribute / setAttribute

| 场景 | 用哪个 |
|---|---|
| 日常读写 `value`、`checked`、`disabled`、`href`、`id` | DOM 属性 |
| 要读 HTML 里写的原样文字（相对地址、初始值） | `getAttribute` |
| 设置没有对应 DOM 属性的属性，例如 `aria-label`（屏幕阅读器用的说明） | `setAttribute` |

---

## 9.2 value 和 checked：当前值在 DOM 属性里

### 白话定义

对输入框来说：

- **`input.value`**（DOM 属性）是输入框**现在**显示的文字。用户输入、JS 赋值都会改它。
- **`input.getAttribute('value')`**（HTML 属性）是页面里写的**初始值**，用户输入不会改它。DOM 上另有一个 `input.defaultValue` 和它一样。

复选框的 `checked` 同理：`checkbox.checked` 是现在有没有勾，HTML 属性 `checked` 是一开始有没有勾。

### 💻 最小可运行代码

同一个页面，把价格改成 4200、点一下「在售」取消勾选，再点「读取属性」。

### 🔍 拆解运行结果

实测 Console 的中间四行：

```text
HTML 属性 value： 3800
DOM 属性 value： 4200
HTML 属性 checked：
DOM 属性 checked： false
```

![修改后的页面](images/ch09-01-修改后.png)

| 读法 | 打开页面时 | 改成 4200、取消勾选后 |
|---|---|---|
| `priceInput.getAttribute('value')` | `'3800'` | `'3800'` |
| `priceInput.value` | `'3800'` | `'4200'` |
| `onSale.getAttribute('checked')` | `''`（空字符串，表示「有这个属性」） | `''` |
| `onSale.checked` | `true` | `false` |

**读取用户输入，永远用 DOM 属性 `value` / `checked`。**

还有两点（实测）：

| 写法 | 结果 | 说明 |
|---|---|---|
| `typeof priceInput.value` | `'string'` | 即使是 `type="number"` 的输入框，`value` 也是字符串，计算前要 `Number(...)` |
| `priceInput.valueAsNumber` | `6000`（当时的值） | 数字输入框专用，直接得到数字；输入框为空时是 `NaN` |

### 改坏一处试试：用 setAttribute 改输入框的值

用户已经把价格改成了 4200，现在用代码设置新价格：

```js
// 在 ch09 页面的 Console 里输入（先在输入框里手动改成 4200）
const input = document.querySelector('#price');
input.setAttribute('value', '5000');
input.value
```

实测 `input.value` 仍是 `'4200'`，输入框里显示的也还是 4200。HTML 属性只是「初始值」，用户动过输入框以后，改初始值不会影响当前值。

改成 `input.value = '6000'`，实测输入框立刻显示 6000，而 `getAttribute('value')` 仍是 `'5000'`。

### 什么时候不该用 value 的 HTML 属性

几乎没有需要用到的时候。只有「重置表单到初始值」这类需求，才会去读 `defaultValue`。

---

## 9.3 dataset：在元素上存自己的数据

### 白话定义

**`data-` 属性**是 HTML 允许你自己起名的属性，名字以 `data-` 开头，例如 `data-code="P001"`、`data-product-id="17"`。在 JS 里通过 **`element.dataset`** 读写：

- 去掉 `data-` 前缀：`data-code` → `dataset.code`。
- 名字里的横线去掉，横线后面的字母变大写：`data-product-id` → `dataset.productId`。
- 值**永远是字符串**。

### 💻 最小可运行代码

`app.js` 最后两行。

### 🔍 拆解运行结果

实测：

```text
dataset.code： P001
dataset.productId： 17 string
```

`17` 是字符串，要当数字用时同样要 `Number(...)`。

写入也可以（实测）：

| 写法 | HTML 上的变化 |
|---|---|
| `btn.dataset.status = 'saved'` | 多了 `data-status="saved"` |
| `btn.dataset.lastSaveTime = '10:30'` | 多了 `data-last-save-time="10:30"`（大写字母变成横线 + 小写） |
| 读不存在的 `btn.dataset.none` | `undefined` |
| 对比：`btn.getAttribute('title')`（不存在） | `null` |

### 业务场景：显示格式和计算用的数据分开

价格显示成 `52,000` 这样带千分位逗号，用户看得清楚；但第 5 章实测 `Number('52,000')` 是 `NaN`。办法是把**原始数字存在 `data-price` 里**，显示和计算各用各的：

```html
<td class="price" data-price="52000">52,000</td>
```

- 计算：`Number(cell.dataset.price)`
- 显示：`数字.toLocaleString('zh-CN')`，实测 `(52000).toLocaleString('zh-CN')` 是 `'52,000'`。

这就是练习 1。表格每一行的「编辑」「删除」按钮上放 `data-id="17"`，点击时知道操作哪一条数据，第 16 章会大量用到。

### 改坏一处试试：HTML 里写了大写字母

HTML 属性名不区分大小写，浏览器会统一转成小写。实测 `<span data-productId="9">` 建进 DOM 后变成了 `data-productid="9"`，`dataset.productId` 是 `undefined`，`dataset.productid` 才是 `'9'`。**HTML 里的 data- 属性名一律用小写加横线**。

### 什么时候不该用 dataset

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 存大量数据或整个对象 | 只能存字符串，要来回转换，也让 HTML 变得很大 | 数据放在 JS 的数组里，元素上只存一个 id，用 id 去数组里找（第 12 章） |
| 存密码、成本价等敏感信息 | data- 属性在 Elements 面板里一眼就能看到 | 不要发到页面上 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 用户改了输入框，`getAttribute('value')` 读出来还是旧值 | HTML 属性是初始值（实测 3800） | 用 `input.value` |
| `setAttribute('disabled', 'false')` 后按钮还是禁用 | 布尔属性只看有没有，不看值（实测 `disabled` 为 `true`） | `btn.disabled = false` 或 `removeAttribute('disabled')` |
| 用 `setAttribute('value', ...)` 改了值，输入框没变 | 用户动过输入框后，HTML 属性不再影响当前值（实测仍是 4200） | `input.value = ...` |
| `type="number"` 的输入框，`value + 1` 变成拼接 | `value` 永远是字符串（实测） | `Number(input.value)` 或 `input.valueAsNumber` |
| `dataset.productId` 是 undefined | HTML 里写成了 `data-productId`，被转成小写（实测） | HTML 里写 `data-product-id` |

## 🎯 动手练习

新建 `answers\discount.html`，内容如下；再写 `answers\discount.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch09\answers\discount.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 9 章 练习：价格显示和锁定</title>
  <script type="module" src="discount.js"></script>
</head>
<body>
  <h1>产品价格</h1>
  <p>
    <button id="discount">全部打 9 折</button>
  </p>
  <table>
    <tbody>
      <!-- 显示用带逗号的格式，原始数字放在 data-price 里 -->
      <tr><td>探头 A</td><td class="price" data-price="3800">3,800</td></tr>
      <tr><td>主机 B</td><td class="price" data-price="52000">52,000</td></tr>
      <tr><td>彩超 D</td><td class="price" data-price="1260000">1,260,000</td></tr>
    </tbody>
  </table>

  <p>
    备注：<input id="remark" value="含税价">
    <button id="lock">锁定</button>
  </p>
</body>
</html>
```

**练习 1：打折后保持千分位格式**

点「全部打 9 折」，用 `data-price` 计算（四舍五入到整数），同时更新 `data-price` 和显示的文字。

验收标准：点一次后三行显示 `3,420`、`46,800`、`1,134,000`；再点一次显示 `3,078`、`42,120`、`1,020,600`。

**练习 2：锁定输入框**

点「锁定」：备注输入框变成禁用，按钮文字变成「解锁」；再点：恢复可输入，按钮文字变回「锁定」。

验收标准：锁定后输入框不能输入；能来回切换多次。

卡住了看文末参考答案。

## 📌 一句话总结

读写当前状态用 DOM 属性；getAttribute 拿 HTML 原文；自定义数据放 data- 属性。

## 下一章

到目前为止都是改已有的元素。第 10 章用 `createElement` 从无到有建出新元素放进页面，以及把元素删掉。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch09\answers\discount.js
// 练习 1：计算用 data-price 里的原始数字，显示用 toLocaleString 加上千分位逗号
document.querySelector('#discount').addEventListener('click', () => {
  for (const cell of document.querySelectorAll('.price')) {
    const price = Math.round(Number(cell.dataset.price) * 0.9);
    // dataset 的值都是字符串，写进去的数字也会被转成字符串
    cell.dataset.price = price;
    cell.textContent = price.toLocaleString('zh-CN');
  }
});

// 练习 2：用 DOM 属性 disabled 锁定 / 解锁输入框
const remark = document.querySelector('#remark');
const lockBtn = document.querySelector('#lock');
lockBtn.addEventListener('click', () => {
  remark.disabled = !remark.disabled;
  lockBtn.textContent = remark.disabled ? '解锁' : '锁定';
});
```

思路：

- 练习 1：显示的文字只负责好看，所有计算都基于 `data-price`；算完要把新值写回 `data-price`，下一次打折才会在新价格上算。
- 练习 2：`disabled` 用 DOM 属性赋 `true` / `false`。`条件 ? A : B` 是条件表达式：条件成立取 A，否则取 B。

实测：练习 1 第一次点击后显示 `3,420`、`46,800`、`1,134,000`，第二次 `3,078`、`42,120`、`1,020,600`；练习 2 锁定后 `remark.disabled` 为 `true`、按钮文字「解锁」，HTML 上出现了 `disabled` 属性，再点恢复。
