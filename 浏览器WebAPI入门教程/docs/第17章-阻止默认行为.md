# 第 17 章 阻止默认行为

## 这一章解决什么问题

把查询条件放进 `<form>` 里，点「查询」后页面闪了一下，查询结果没出来，输入框也被清空了，地址栏却多了 `?keyword=...`。点「查询说明」链接，页面跳到了一个 404。这些都是浏览器的**默认行为**：表单默认会提交并跳转，链接默认会跳转。这一章讲怎样用 `preventDefault` 阻止它们，改由你的 JS 处理；以及另一个常被误用的方法 `stopPropagation`，它为什么经常带来新的问题。

## 开始之前

- 上一章你已经会了：事件委托，`closest` 找按钮，`data-action` / `data-id`。
- 第 15 章：事件会冒泡。
- 本章文件放在 `wwwroot\ch17\`，打开 `http://localhost:5080/ch17/`。

---

## 17.1 浏览器的默认行为

### 白话定义

有些事件发生后，浏览器自己会做一件事，叫**默认行为**（default action）：

| 事件 | 默认行为 |
|---|---|
| 表单的 `submit` | 把表单里各个输入框的 `name=值` 拼起来，跳转（或提交）到 form 的 `action` 地址；没写 action 就是当前页面 |
| 链接 `<a href>` 的 `click` | 跳转到 href 的地址 |
| 复选框的 `click` | 切换勾选状态 |
| 输入框里的 `keydown` | 把按下的字符输入进去 |

先运行你的监听函数，**然后**浏览器再做默认行为。

### 🖼 图解

```mermaid
graph TB
  A["用户点「查询」或在输入框按回车"] --> B["form 触发 submit 事件"]
  B --> C["你的 submit 监听运行"]
  C --> D{"监听里调用了<br/>event.preventDefault() 吗？"}
  D -- 没有 --> E["浏览器拼出 ?keyword=...<br/>跳转到新地址，页面重新加载"]
  D -- 调用了 --> F["不跳转，页面保持原样<br/>由你的代码显示结果"]
```

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch17\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 17 章 阻止默认行为</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品查询</h1>

  <form id="search">
    名称：<input id="keyword" name="keyword">
    分类：
    <select id="category" name="category">
      <option value="">全部</option>
      <option value="探头">探头</option>
      <option value="主机">主机</option>
    </select>
    <button>查询</button>
    <button type="button" id="clear">清空条件</button>
  </form>
  <p id="result">（还没有查询）</p>
  <p><a id="help" href="help.html">查询说明</a></p>

  <p>
    <button id="more">更多操作 ▾</button>
    <span id="menu" class="menu" hidden>导出 Excel ｜ 打印</span>
  </p>

  <table>
    <tbody id="rows">
      <tr data-name="探头 A"><td>探头 A</td><td>3800</td><td><button class="delete">删除</button></td></tr>
      <tr data-name="主机 B"><td>主机 B</td><td>52000</td><td><button class="delete">删除</button></td></tr>
    </tbody>
  </table>
  <p id="detail"></p>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch17\style.css */
td { border: 1px solid #ccc; padding: 4px 10px; }
tr { cursor: pointer; }
.menu { border: 1px solid #999; padding: 2px 8px; background: #f8f8f8; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch17\app.js
const form = document.querySelector('#search');
const keyword = document.querySelector('#keyword');
const category = document.querySelector('#category');
const result = document.querySelector('#result');

// 1. 表单提交：点“查询”按钮、在输入框里按回车，都会触发 form 的 submit 事件
form.addEventListener('submit', (event) => {
  // 阻止浏览器的默认做法（带着条件跳转到新地址），改由我们自己处理
  event.preventDefault();
  result.textContent = '查询：名称=' + keyword.value + '，分类=' + (category.value || '全部');
});

// type="button" 的按钮不会提交表单
document.querySelector('#clear').addEventListener('click', () => {
  keyword.value = '';
  category.value = '';
});

// 2. 链接：阻止跳转，在当前页显示说明
document.querySelector('#help').addEventListener('click', (event) => {
  event.preventDefault();
  result.textContent = '查询说明：名称支持模糊匹配，分类不选表示全部';
});

// 3. 点行看详情；点行里的删除按钮只删除，不看详情
const detail = document.querySelector('#detail');
for (const row of document.querySelectorAll('#rows tr')) {
  row.addEventListener('click', (event) => {
    // 点在按钮上的点击也会冒泡到行，这里自己排除掉，而不是在按钮上阻止冒泡
    if (event.target.closest('button') !== null) {
      return;
    }
    detail.textContent = '详情：' + row.dataset.name;
  });
}
for (const btn of document.querySelectorAll('.delete')) {
  btn.addEventListener('click', () => {
    const row = btn.closest('tr');
    detail.textContent = '已删除 ' + row.dataset.name;
    row.remove();
  });
}

// 4. “更多操作”菜单：点按钮打开，点页面上其他任何地方关闭
const menu = document.querySelector('#menu');
document.querySelector('#more').addEventListener('click', () => {
  menu.hidden = !menu.hidden;
});
document.addEventListener('click', (event) => {
  if (event.target.closest('#more, #menu') !== null) {
    return;
  }
  menu.hidden = true;
});
```

### 🔍 先看不阻止会怎样

把第 1 段里的 `event.preventDefault();` 这一行删掉，名称填「探头」、分类选「探头」，点「查询」。实测：

| 现象 | 实测结果 |
|---|---|
| 地址栏 | 变成 `http://localhost:5080/ch17/?keyword=探头&category=探头`（实际发送的是编码后的 `keyword=%E6%8E%A2%E5%A4%B4`，第 26 章讲） |
| 网络请求 | 浏览器重新请求了页面、`style.css`、`app.js` |
| 结果文字 | 仍是「（还没有查询）」：监听确实运行了，但页面随即重新加载，改过的内容都没了 |
| 输入框 | 空的，也是因为页面重新加载 |

表单里的 `name="keyword"`、`name="category"` 决定了地址里的参数名。这是网页最早期的工作方式：页面把条件交给服务器，服务器返回一个新页面。现在我们用 JS 自己查数据、自己显示，就要阻止这个默认行为。

---

## 17.2 preventDefault：阻止默认行为

### 白话定义

在监听函数里调用 **`event.preventDefault()`**，浏览器就不做这次事件的默认行为。监听本身照常运行，冒泡照常进行。

### 🔍 拆解运行结果

恢复 `event.preventDefault();`，实测：

| 操作 | 地址栏 | 结果文字 |
|---|---|---|
| 名称「探头」、分类「探头」，点「查询」 | 不变 | `查询：名称=探头，分类=探头` |
| 名称改成「主机 B」，在输入框里按回车 | 不变 | `查询：名称=主机 B，分类=探头` |
| 点「清空条件」 | 不变 | 两个条件被清空，结果文字不变 |
| 点「查询说明」链接 | 不变，没有跳转 | `查询说明：名称支持模糊匹配，分类不选表示全部` |

**在输入框里按回车也触发了 submit**。这是 form 的好处：鼠标点按钮和键盘按回车走同一段代码，不用像第 14 章那样自己监听 keydown。所以查询条件、编辑表单，都应该放在 `<form>` 里，监听 form 的 `submit`，**不要监听查询按钮的 click**。

### 改坏一处试试：form 里的按钮默认是提交按钮

`<form>` 里的 `<button>` 不写 `type` 时，默认就是 `type="submit"`。把「清空条件」按钮的 `type="button"` 删掉，填好名称后点它。实测：条件被清空了，结果文字变成 `查询：名称=，分类=全部`。

点「清空条件」先运行它自己的 click 监听（清空），然后作为提交按钮触发了 submit，又执行了一次查询。**form 里不是用来提交的按钮，一律写 `type="button"`**。

再试链接：去掉「查询说明」监听里的 `event.preventDefault()`，实测点击后跳到了 `http://localhost:5080/ch17/help.html`，Console 报 `Failed to load resource: the server responded with a status of 404 (Not Found)`。

### 业务场景

| 场景 | 做法 |
|---|---|
| 查询表单 | submit 里 preventDefault，用 fetch 查数据（第 24 章） |
| 编辑表单 | submit 里 preventDefault，校验后用 fetch 保存（第 27 章） |
| 「删除」链接需要先确认 | click 里 preventDefault，用户确认后再处理 |

### 什么时候不该用 preventDefault

| 场景 | 原因 |
|---|---|
| 链接本来就是要跳转到另一个页面 | 不要拦，浏览器的跳转、新标签页打开（Ctrl+点击）、复制链接都依赖它 |
| 「需要跳转」却用 `<a href="#">` 加 preventDefault 当按钮 | 语义不对，用 `<button type="button">` |

---

## 17.3 stopPropagation：阻止冒泡，以及它的副作用

### 白话定义

**`event.stopPropagation()`** 让事件**停止往上冒泡**，上级元素的监听不再收到这次事件。它和 `preventDefault` 是两回事：

| 方法 | 阻止什么 | 不影响什么 |
|---|---|---|
| `preventDefault()` | 浏览器的默认行为（跳转、提交） | 冒泡照常 |
| `stopPropagation()` | 事件继续往上冒泡 | 默认行为照常 |

![两个方法各拦住什么](images/ch17-02-两个方法各拦住什么.png)

### 💻 遇到的问题

表格行点击显示详情，行里的「删除」按钮点击删除。如果两个监听都不做处理（把第 3 段行监听里的 `if` 判断删掉），点「删除」。实测详情显示的是 `详情：探头 A`：删除按钮先写了「已删除 探头 A」，点击冒泡到行，行的监听又把它覆盖成了「详情」。

### 改坏一处试试：用 stopPropagation 解决

很多人的第一反应是在删除按钮里加 `event.stopPropagation()`：

```js
btn.addEventListener('click', (event) => {
  event.stopPropagation();
  const row = btn.closest('tr');
  detail.textContent = '已删除 ' + row.dataset.name;
  row.remove();
});
```

先点「更多操作」打开菜单，再点「删除」。实测：详情显示 `已删除 探头 A`，问题解决了；但是**菜单没有关闭**。

第 4 段的「点其他地方关闭菜单」监听登记在 `document` 上，靠的是所有点击都会冒泡到 document。删除按钮把冒泡停掉了，document 就收不到这次点击。页面上任何依赖冒泡的功能（菜单关闭、第 16 章的事件委托、统计点击次数）都会在这里失灵，而且是在**别处**失灵，很难查。

### 正确做法：在上级的监听里自己排除

本章 `app.js` 第 3 段的写法：不阻止冒泡，在行的监听里判断「点的是不是按钮」，是就 return：

```js
if (event.target.closest('button') !== null) {
  return;
}
```

实测：先打开菜单再点「删除」，详情显示 `已删除 主机 B`，菜单也正常关闭了。

### 什么时候才用 stopPropagation

几乎不用。确实需要时（例如第三方组件内部），要清楚页面上有哪些上级监听会因此收不到事件。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 点「查询」页面闪一下，结果没出来，输入框被清空，地址栏多了参数 | 表单默认提交并重新加载页面（实测） | submit 监听里 `event.preventDefault()` |
| 点「清空」「取消」按钮也触发了查询 | form 里的 button 默认是提交按钮（实测） | 写 `type="button"` |
| 监听了「查询」按钮的 click，按回车时也跳转了 | 回车触发的是 form 的 submit，不是按钮的 click | 监听 form 的 `submit` |
| 点了链接跳到 404 页 | 链接默认跳转（实测） | click 里 `event.preventDefault()`；或者它本来就不该是链接，改成 button |
| 加了 stopPropagation 之后，「点空白关闭菜单」失灵了 | document 收不到被停掉的点击（实测菜单没关） | 去掉 stopPropagation，在上级监听里用 `closest` 判断后 return |

## 🎯 动手练习

新建 `answers\login.html`，内容如下；再写 `answers\login.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch17\answers\login.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 17 章 练习：登录表单</title>
  <script type="module" src="login.js"></script>
</head>
<body>
  <h1>登录</h1>
  <form id="login">
    <p>工号：<input id="user"></p>
    <p>密码：<input id="password" type="password"></p>
    <p>
      <button>登录</button>
      <button type="button" id="show">显示密码</button>
    </p>
  </form>
  <p id="message"></p>
  <p><a id="forgot" href="forgot.html">忘记密码</a></p>
</body>
</html>
```

**练习 1：登录表单**

- 点「登录」或在密码框按回车：不跳转；工号或密码为空时显示「请填写工号和密码」，否则显示「正在登录：工号」（工号去掉首尾空格）。
- 点「显示密码」：密码框在「显示明文」和「隐藏」之间切换，不触发登录。

验收标准：什么都不填点「登录」，显示「请填写工号和密码」；工号填 ` 10086 `（前后有空格）、密码填 `abc`，在密码框按回车，显示 `正在登录：10086`；点「显示密码」后密码框显示 `abc`，地址栏始终不变。

提示：密码框的 `type` 属性改成 `'text'` 就显示明文。

**练习 2：忘记密码**

点「忘记密码」链接不跳转，显示「请联系信息部：分机 8001」。

验收标准：点击后地址栏不变，下方显示联系方式。

卡住了看文末参考答案。

## 📌 一句话总结

表单提交和链接跳转用 preventDefault 阻止；不要用 stopPropagation，在上级监听里判断排除。

## 下一章

本章表单里的值是一个个 `querySelector` 再读 `.value` 拿到的，表单一大就很啰嗦。第 18 章用 `FormData` 一次读出整个表单，并用浏览器自带的校验检查必填项和格式。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch17\answers\login.js
const form = document.querySelector('#login');
const user = document.querySelector('#user');
const password = document.querySelector('#password');
const message = document.querySelector('#message');

// 练习 1：点按钮和按回车都走 submit，在这里统一处理，并阻止页面跳转
form.addEventListener('submit', (event) => {
  event.preventDefault();
  if (user.value.trim() === '' || password.value === '') {
    message.textContent = '请填写工号和密码';
    return;
  }
  message.textContent = '正在登录：' + user.value.trim();
});

// “显示密码”是 type="button"，不会提交表单
document.querySelector('#show').addEventListener('click', () => {
  password.type = password.type === 'password' ? 'text' : 'password';
});

// 练习 2：忘记密码不跳转，显示联系方式
document.querySelector('#forgot').addEventListener('click', (event) => {
  event.preventDefault();
  message.textContent = '请联系信息部：分机 8001';
});
```

思路：登录逻辑只写在 form 的 submit 里，按钮点击和回车都会走到这里；「显示密码」写了 `type="button"`，不会触发提交。链接的 click 里 preventDefault 阻止跳转。

实测：空表单点「登录」显示「请填写工号和密码」；填 ` 10086 ` 和 `abc` 后在密码框按回车显示 `正在登录：10086`；点「显示密码」后 `password.type` 为 `'text'`；点「忘记密码」后地址仍是 `http://localhost:5080/ch17/answers/login.html`，显示 `请联系信息部：分机 8001`。
