# 第 18 章 读取表单

## 这一章解决什么问题

特价申请表有产品、申请价、数量、电话、加急、附件、备注七项。像第 17 章那样每一项 `querySelector` 再读 `.value`，要写七遍；还要逐项判断「必填有没有填」「价格是不是大于 0」「手机号格式对不对」。这一章用 `FormData` 一次读出整个表单，用 HTML 属性（`required`、`min`、`pattern`……）让浏览器自动检查，检查不通过时浏览器连 submit 事件都不会触发。

## 开始之前

- 上一章你已经会了：监听 form 的 `submit`，用 `preventDefault` 阻止跳转；form 里的按钮默认是提交按钮。
- 本章文件放在 `wwwroot\ch18\`，打开 `http://localhost:5080/ch18/`。

---

## 18.1 form.elements：按 name 拿到控件

### 白话定义

表单里的输入框、下拉框、复选框都叫**控件**。给控件写上 `name` 属性后，可以用 **`form.elements.名字`** 直接拿到它，不用再写选择器。同名的多个控件（例如一组复选框）拿到的是一个列表。

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch18\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 18 章 读取表单</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>特价申请</h1>

  <form id="apply">
    <p>
      产品：
      <select name="product" required>
        <option value="">请选择</option>
        <option value="P001">探头 A</option>
        <option value="H001">主机 B</option>
      </select>
    </p>
    <p>申请价：<input name="price" type="number" required min="1"> 元</p>
    <p>数量：<input name="qty" type="number" value="1" min="1" max="999"></p>
    <p>联系电话：<input name="phone" pattern="1[3-9][0-9]{9}" placeholder="11 位手机号"></p>
    <p><label><input name="urgent" type="checkbox" value="yes"> 加急</label></p>
    <p>
      附件：
      <label><input name="docs" type="checkbox" value="报价单" checked> 报价单</label>
      <label><input name="docs" type="checkbox" value="合同"> 合同</label>
    </p>
    <p>备注：<textarea name="remark" maxlength="200"></textarea></p>
    <p>经办人：<input name="operator" value="张三" disabled></p>
    <p>
      <button>提交申请</button>
      <button type="reset">重置</button>
    </p>
  </form>

  <pre id="output"></pre>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch18\style.css */
/* :invalid 是浏览器自动加上的状态：内容不满足校验规则的输入框 */
input:invalid, select:invalid { border-color: #d00; }
pre { background: #f6f6f6; padding: 8px; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch18\app.js
const form = document.querySelector('#apply');
const output = document.querySelector('#output');

form.addEventListener('submit', (event) => {
  event.preventDefault();

  // 1. form.elements：按 name 取到某一个控件
  console.log('申请价输入框：', form.elements.price.value);

  // 2. FormData：一次读出整个表单，键是 name，值都是字符串
  const data = new FormData(form);
  console.log('product =', data.get('product'));
  console.log('urgent =', data.get('urgent'));          // 没勾选时是 null
  console.log('docs =', data.getAll('docs'));           // 同名的多个值用 getAll

  // 转成普通对象，方便查看和后面发给后端；同名多值只会留下最后一个
  const values = Object.fromEntries(data);
  output.textContent = JSON.stringify(values, null, 2);
});
```

`<button type="reset">` 是重置按钮：点击后所有控件恢复到 HTML 里写的初始值（第 9 章的 HTML 属性）。

### 🔍 拆解运行结果

选好产品、填申请价 3500 后点「提交申请」，Console 第一行实测是 `申请价输入框： 3500`。

在 Console 里看同名控件（实测）：`form.elements.docs` 有 2 个，类型是 `RadioNodeList`（一个列表）。

| 写法 | 得到 |
|---|---|
| `form.elements.price` | name 为 price 的那个输入框 |
| `form.elements.docs` | name 为 docs 的两个复选框组成的列表 |
| `form.elements['product']` | 和 `.product` 一样；name 里有横线等特殊字符时必须用方括号 |

### 什么时候不该用 form.elements

只需要一两个值时，用 `form.elements.xxx` 很方便；要一次拿全部值，用下一节的 FormData。控件不在 form 里面时，`form.elements` 拿不到，只能 `querySelector`。

---

## 18.2 FormData：一次读出整个表单

### 白话定义

**`new FormData(form)`** 把表单里**所有带 name、没有被禁用的控件**的当前值收集起来，得到一组「name → 值」。值**都是字符串**（上传文件时是文件对象，第 28 章）。

| 方法 | 作用 |
|---|---|
| `data.get('name')` | 取一个值；没有这一项返回 `null` |
| `data.getAll('name')` | 取同名的全部值，返回数组 |
| `data.has('name')` | 有没有这一项 |
| `Object.fromEntries(data)` | 转成普通对象 `{ product: 'P001', price: '3500', ... }` |

### 🖼 图解

```mermaid
graph TB
  A["new FormData(form)"] --> B["逐个查看表单里的控件"]
  B --> C["跳过：没有 name 的<br/>被 disabled 的<br/>没勾选的复选框"]
  B --> D["收集：name = 当前值（字符串）"]
  D --> E["Object.fromEntries<br/>得到普通对象"]
```

### 🔍 拆解运行结果

按下表填写并提交：产品「探头 A」、申请价 3500、数量 2、电话 13800138000、勾「加急」、附件勾「报价单」和「合同」、备注「医院招标价」。实测 Console：

```text
申请价输入框： 3500
product = P001
urgent = yes
docs = ['报价单', '合同']
```

页面下方显示的对象（实测）：

```json
{
  "product": "P001",
  "price": "3500",
  "qty": "2",
  "phone": "13800138000",
  "urgent": "yes",
  "docs": "合同",
  "remark": "医院招标价"
}
```

![提交成功](images/ch18-02-提交成功.png)

逐项看：

| 项 | 结果 | 说明 |
|---|---|---|
| `product` | `'P001'` | 下拉框取选中项的 `value`，不是显示的「探头 A」 |
| `price`、`qty` | `'3500'`、`'2'` | 数字输入框也是字符串（实测 `typeof data.get('qty')` 是 `'string'`），用时要 `Number(...)` |
| `urgent` | `'yes'` | 勾选的复选框取它的 `value` 属性；**没勾选时这一项根本不存在**，`get` 返回 `null` |
| `docs` | 对象里只有 `'合同'` | 同名两个值，`Object.fromEntries` 只留下最后一个；要全部用 `getAll` |
| `operator` | 没有 | 被 `disabled` 的控件不收集（实测 `data.has('operator')` 是 `false`） |

FormData 里实际存的是（实测）：`product=P001 & price=… & qty=2 & phone=13800138000 & urgent=yes & docs=报价单 & docs=合同 & remark=医院招标价`，同名的 docs 是两条。

### 改坏一处试试

把申请价输入框的 `name="price"` 删掉，再提交：结果对象里就没有 `price` 了。**FormData 只认 name**，id 再规范也没用。

### 业务场景

编辑产品、提交申请、填写订单：表单提交时用 FormData 一次拿全，转成对象后用 fetch 发给后端（第 27 章）。

### 什么时候不该直接用 Object.fromEntries

表单里有同名多选（附件、标签）时，`Object.fromEntries` 会丢掉前面的值。对这些项单独用 `getAll`，例如 `values.docs = data.getAll('docs')`。

---

## 18.3 浏览器自带的校验

### 白话定义

在控件上写下面这些 HTML 属性，浏览器会在提交时自动检查。**有一项不通过，浏览器就不触发 submit 事件**，并在第一个不合格的控件旁边弹出提示。

| 属性 | 规则 | 本章例子 |
|---|---|---|
| `required` | 必填 | 产品、申请价 |
| `min` / `max` | 数字的最小 / 最大值 | 申请价 ≥ 1，数量 1～999 |
| `maxlength` | 最多几个字符（输入时就限制） | 备注 ≤ 200 字 |
| `pattern` | 必须匹配这个正则表达式（整段匹配） | 手机号 `1[3-9][0-9]{9}`：1 开头，第二位 3～9，后面 9 位数字 |
| `type="email"` 等 | 必须是邮箱格式等 | （本章未用） |

校验相关的 API：

| 写法 | 作用 |
|---|---|
| `form.checkValidity()` | 所有控件都合格返回 `true`，不弹提示 |
| `控件.reportValidity()` | 检查并弹出提示 |
| `控件.validationMessage` | 当前的错误提示文字 |
| `控件.setCustomValidity('文字')` | 设置自定义错误；设成 `''` 表示没有错误 |
| CSS `:invalid` | 不合格的控件自动匹配，本章用它加红框 |

### 💻 最小可运行代码

就是上面的 index.html，校验全靠 HTML 属性，app.js 里一行校验代码都没写。

### 🔍 拆解运行结果

什么都不填，直接点「提交申请」。实测：Console 没有任何输出（submit 监听没运行），页面下方也没有内容。不合格的控件实测是 `product`（`Please select an item in the list.`）和 `price`（`Please fill out this field.`），它们被 CSS 加上了红框：

![空表单提交](images/ch18-01-空表单提交.png)

逐项改错再提交，实测每一步的提示：

| 填写 | 不合格项 | 提示（实测，英文环境） |
|---|---|---|
| 产品选「探头 A」，申请价填 0 | price | `Value must be greater than or equal to 1.` |
| 申请价改 3500，电话填 12345 | phone | `Please match the requested format.` |
| 电话改 13800138000，数量填 1000 | qty | `Value must be less than or equal to 999.` |
| 数量改 2 | 无 | 提交成功，submit 监听运行 |

> 测试环境的浏览器是英文界面，所以提示是英文。中文版 Edge / Chrome 会显示对应的中文提示，具体文字未实机验证。提示气泡的样子也未实机验证。

`phone` 没写 `required`，所以**空着可以提交**，填了才检查格式。

### 改坏一处试试：novalidate

在 `<form>` 上加 `novalidate` 属性（或在 Console 里运行 `document.querySelector('#apply').noValidate = true`），清空申请价后提交。实测 submit 照常触发，结果对象里 `"price": ""`。`novalidate` 关掉了浏览器校验，有时为了完全用自己的方式提示错误会这样做，但那样所有检查都要自己写。

### 自定义规则：setCustomValidity

浏览器管不到的业务规则（「交货日期不能早于今天」「申请价不能低于成本价」），在 submit 里自己判断，不合格时：

```js
dateInput.setCustomValidity('交货日期不能早于今天');
dateInput.reportValidity();   // 弹出提示
```

用户改了这个输入框之后，要用 `setCustomValidity('')` 清掉，否则它会一直被当成不合格。练习 2 就是这个写法。

### 什么时候不该只靠浏览器校验

浏览器校验只是**方便用户**，挡不住有意绕过的人：F12 删掉 `required` 属性、或者直接调用后端接口，就能提交任何数据。**后端必须再校验一遍**，第 27 章会处理后端返回的校验错误。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| FormData 里少了某一项 | 控件没写 `name`，或者被 `disabled` 了（实测） | 加上 name；只读又要提交的用 `readonly` 代替 `disabled` |
| 复选框没勾时，`data.get('urgent')` 是 null | 没勾选的复选框不提交（实测） | 判断用 `data.has('urgent')`，或 `form.elements.urgent.checked` |
| 多选只拿到了最后一个值 | `Object.fromEntries` 同名只留最后一个（实测只剩「合同」） | 用 `data.getAll('docs')` |
| 数字计算结果不对 | FormData 的值都是字符串（实测） | `Number(data.get('qty'))` |
| 必填没填也提交了 | 表单上有 `novalidate`，或者监听的是按钮 click 而不是 form submit | 去掉 novalidate；监听 submit |
| 自定义错误改正后还是提交不了 | `setCustomValidity` 设置的错误一直留着 | 在输入框的 input 事件里 `setCustomValidity('')` |

## 🎯 动手练习

新建 `answers\order.html`，内容如下；再写 `answers\order.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch18\answers\order.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 18 章 练习：订货单</title>
  <script type="module" src="order.js"></script>
</head>
<body>
  <h1>订货单</h1>
  <form id="order">
    <p>医院：<input name="hospital" required maxlength="30"></p>
    <p>数量：<input name="qty" type="number" required min="1" max="50"></p>
    <p>交货日期：<input name="date" type="date" required></p>
    <p>
      <button>提交</button>
    </p>
  </form>
  <p id="message"></p>
</body>
</html>
```

`type="date"` 是日期选择框，它的 `value` 是 `yyyy-mm-dd` 格式的字符串，例如 `'2026-12-31'`。

**练习 1：读取表单**

提交时用 FormData 读出三项，显示「医院 订 N 台，日期 交货」。

验收标准：什么都不填点「提交」，三项都提示必填，下方不显示任何内容；填「市第一医院」、3、`2099-12-31` 后显示 `市第一医院 订 3 台，2099-12-31 交货`。

**练习 2：交货日期不能早于今天**

交货日期早于今天时，在日期框上提示「交货日期不能早于今天」，不显示结果；改成以后的日期后能正常提交。

验收标准：日期填 `2020-01-01` 提交，日期框的 `validationMessage` 是 `交货日期不能早于今天`；改成 `2099-12-31` 后提交成功。

提示：两个 `yyyy-mm-dd` 格式的字符串可以直接用 `<` 比较大小。今天的日期要按本地时间拼出来。

卡住了看文末参考答案。

## 📌 一句话总结

控件写 name，FormData 一次读全；规则写成 HTML 属性，浏览器校验通过才触发 submit。

## 下一章

代码越来越长，出了问题光靠 `console.log` 一行行打印效率很低。第 19 章用开发者工具的断点让代码停在某一行，一步步执行，随时查看每个变量的值。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch18\answers\order.js
const form = document.querySelector('#order');
const message = document.querySelector('#message');

form.addEventListener('submit', (event) => {
  event.preventDefault();

  // 练习 1：只有浏览器校验全部通过时，submit 事件才会触发，所以这里拿到的都是合格的值
  const data = Object.fromEntries(new FormData(form));
  const qty = Number(data.qty);

  // 练习 2：浏览器管不到的业务规则，自己判断：交货日期不能早于今天
  // 用本地日期拼出 yyyy-mm-dd，和日期输入框的 value 格式相同，可以直接按字符串比较
  const now = new Date();
  const today = now.getFullYear() + '-' + String(now.getMonth() + 1).padStart(2, '0') + '-' + String(now.getDate()).padStart(2, '0');
  const dateInput = form.elements.date;
  if (data.date < today) {
    dateInput.setCustomValidity('交货日期不能早于今天');
    dateInput.reportValidity();
    return;
  }

  message.textContent = data.hospital + ' 订 ' + qty + ' 台，' + data.date + ' 交货';
});

// 用户改了日期，就清掉上次的自定义错误，否则这个输入框会一直处于“无效”状态
form.elements.date.addEventListener('input', () => {
  form.elements.date.setCustomValidity('');
});
```

思路：必填、数量范围交给 HTML 属性；「不能早于今天」是业务规则，在 submit 里自己判断，用 `setCustomValidity` + `reportValidity` 显示成和浏览器校验一样的提示。`new Date()` 是当前时间，`getMonth()` 从 0 开始所以要加 1，`padStart` 补成两位。

**为什么不用 `new Date().toISOString().slice(0, 10)`**：`toISOString` 返回的是 UTC 时间（格林尼治时间），比北京时间晚 8 小时。实测把时间设为北京时间 2026-12-15 早上 6 点，`toISOString().slice(0, 10)` 得到 `'2026-12-14'`，而本地拼出的是 `'2026-12-15'`。每天 0 点到 8 点之间，用它判断「今天」会差一天。

实测：空表单提交时三项都是 `Please fill out this field.`；日期填 `2020-01-01` 提交，`validationMessage` 为 `交货日期不能早于今天`，表单 `checkValidity()` 为 `false`；改成 `2099-12-31` 后显示 `市第一医院 订 3 台，2099-12-31 交货`。
