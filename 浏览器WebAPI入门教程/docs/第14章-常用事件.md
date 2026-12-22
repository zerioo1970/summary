# 第 14 章 常用事件

## 这一章解决什么问题

查询页上：用户在名称框里每打一个字，提示文字就要跟着变；分类下拉框换了选项，马上按新分类筛选；按回车就查询，按 Esc 清空；离开报价输入框时检查填得对不对。这些分别对应不同的事件。用错了事件，就会出现「改完没反应」「打一个字查一次」「用中文输入法选字时按回车却触发了查询」等问题。这一章讲日常最常用的几个事件，以及它们**什么时候触发**。

## 开始之前

- 上一章你已经会了：`addEventListener`、事件对象、`removeEventListener`、`once`。
- 本章文件放在 `wwwroot\ch14\`，打开 `http://localhost:5080/ch14/`。
- `click`（点击）前面已经用了很多次，本章不再重复。

---

## 14.1 input 和 change：内容变了

### 白话定义

| 事件 | 什么时候触发 |
|---|---|
| **`input`** | 输入框、文本框里的内容**每变一次**就触发：打一个字、删一个字、粘贴一段 |
| **`change`** | 用户**改完**才触发。文本框：内容变了并且失去焦点（或按回车）时触发一次；下拉框、复选框、单选框：选中项一变就立刻触发 |

两者都只在**用户操作**时触发。用代码给 `value` 赋值，不会触发任何一个。

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch14\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 14 章 常用事件</title>
  <link rel="stylesheet" href="style.css">
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品查询</h1>

  <p>
    名称：<input id="keyword" placeholder="输入后按回车查询">
    分类：
    <select id="category">
      <option value="">全部</option>
      <option value="探头">探头</option>
      <option value="主机">主机</option>
    </select>
    <label><input id="onSale" type="checkbox"> 只看在售</label>
  </p>
  <p>
    报价：<input id="price" type="number" placeholder="大于 0">
    <span id="priceError" class="error"></span>
  </p>

  <h2>事件记录</h2>
  <ol id="log"></ol>
</body>
</html>
```

```css
/* D:\webapi-study\WebApiStudy\wwwroot\ch14\style.css */
.error { color: #d00; }
.editing { background: #fffbe6; outline: 2px solid #f0b400; }
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch14\app.js
const keyword = document.querySelector('#keyword');
const category = document.querySelector('#category');
const onSale = document.querySelector('#onSale');
const price = document.querySelector('#price');
const priceError = document.querySelector('#priceError');
const log = document.querySelector('#log');

// 把发生的事件记到页面上，方便观察顺序
function record(text) {
  const li = document.createElement('li');
  li.textContent = text;
  log.append(li);
}

// 1. input：内容每变一次就触发；change：改完才触发
keyword.addEventListener('input', () => record('名称 input：' + keyword.value));
keyword.addEventListener('change', () => record('名称 change：' + keyword.value));
category.addEventListener('change', () => record('分类 change：' + (category.value || '全部')));
onSale.addEventListener('change', () => record('只看在售 change：' + onSale.checked));

// 2. keydown：按下键盘时触发，event.key 是按下的键
keyword.addEventListener('keydown', (event) => {
  // 中文输入法正在选字时按回车，是确认输入的文字，不是要查询
  if (event.isComposing) {
    return;
  }
  if (event.key === 'Enter') {
    record('按了回车，查询：' + keyword.value);
  } else if (event.key === 'Escape') {
    keyword.value = '';
    record('按了 Esc，已清空');
  }
});

// 3. focus / blur：获得焦点 / 失去焦点
price.addEventListener('focus', () => {
  price.classList.add('editing');
  priceError.textContent = '';
});
price.addEventListener('blur', () => {
  price.classList.remove('editing');
  // 离开输入框时检查：空着不提示，填了就必须大于 0
  if (price.value !== '' && Number(price.value) <= 0) {
    priceError.textContent = '报价必须大于 0';
  }
});
```

下拉框 `<select>` 的 `value` 是当前选中的 `<option>` 的 `value` 属性；复选框用 `checked` 判断有没有勾（第 9 章）。

### 🔍 拆解运行结果

本节看第 1 段。在名称框里逐个字打「探头」（用拼音输入法时，是选好字后文字进入输入框的那一刻），页面「事件记录」实测依次出现：

| 操作 | 记录 |
|---|---|
| 打出「探」 | `名称 input：探` |
| 打出「头」 | `名称 input：探头` |
| 按回车 | `按了回车，查询：探头`、`名称 change：探头` |
| 按 Tab 离开 | （没有新记录） |
| 分类选「主机」 | `分类 change：主机` |
| 勾选「只看在售」 | `只看在售 change：true` |

- `input` 每个字触发一次；`change` 只在按回车时触发了一次。离开时没有再触发，因为按回车时已经「提交」过这次修改，之后内容没再变。
- 下拉框和复选框一选就触发 `change`。

![input 和 change 的时间线](images/ch14-02-input和change时间线.png)

> 用代码模拟输入时，一次填入整段文字只触发一次 `input`（实测）。真实键盘输入是一个字一次。用中文输入法拼音过程中的 input 次数未实机验证。

### 改坏一处试试：代码改 value 不触发事件

在 Console 里：

```js
// 在 ch14 页面的 Console 里输入
document.querySelector('#keyword').value = '代码改的'
```

实测「事件记录」里没有新的一条。同样，Esc 清空用的是 `keyword.value = ''`，实测之后按 Tab 离开也没有触发 `change`。

所以：如果「内容变了」之后要做的事写在 input / change 监听里，而你又用代码改了 value，要**自己调用一次那段处理函数**，不能指望事件自动触发。

### 业务场景

| 需求 | 用哪个事件 |
|---|---|
| 字数统计、输入时实时提示 | `input` |
| 输入时实时查询（要配合第 22 章的防抖） | `input` |
| 选了分类就重新查询 | 下拉框的 `change` |
| 勾选「同意条款」后才能提交 | 复选框的 `change` |
| 改完金额后重新计算合计 | 文本框的 `change` |

### 什么时候不该用 input

每次 input 都发请求查后端：用户打 10 个字就发 10 次请求。要么改成回车查询，要么用第 22 章的防抖。

---

## 14.2 keydown：按下键盘

### 白话定义

**`keydown`** 在按下键盘上的键时触发（按住不放会连续触发）。用 **`event.key`** 判断按的是哪个键。

在名称框里依次按下面的键，实测 `event.key` 的值：

| 按的键 | `event.key` |
|---|---|
| a | `'a'` |
| Shift+A | 先是 `'Shift'`，再是 `'A'` |
| 回车 | `'Enter'` |
| Esc | `'Escape'` |
| 退格 | `'Backspace'` |
| ↓ | `'ArrowDown'` |
| 空格 | `' '`（一个空格字符） |
| Tab | `'Tab'` |

另外还有 `keyup`（松开键时触发），日常很少用。

### 💻 最小可运行代码

`app.js` 第 2 段。

### 🔍 拆解运行结果

在名称框里打「探头」后按回车，实测记录 `按了回车，查询：探头`；再点回名称框按 Esc，实测输入框被清空，记录 `按了 Esc，已清空`。

### 改坏一处试试：中文输入法的回车

用拼音输入法打「tantou」，候选框出来后按回车。这个回车的意思是「把拼音原样上屏」或「确认选字」，用户并不想查询。

浏览器在输入法选字过程中，给 keydown 事件的 **`event.isComposing`** 设为 `true`。`app.js` 开头的 `if (event.isComposing) { return; }` 就是让这种回车直接跳过。把这三行删掉，用中文输入法选字时按回车，就会多出一次「按了回车，查询：……」。

> ⚠️ 测试环境没有中文输入法，本小节的现象未实机验证；`isComposing` 是浏览器标准属性，Edge / Chrome 均支持。

### 业务场景

查询框按回车查询；弹出层按 Esc 关闭；表格里按 ↑ ↓ 切换选中行。

### 什么时候不该用 keydown

**提交表单不用自己监听回车**。把输入框和按钮放进 `<form>`，浏览器在输入框里按回车时会自动提交表单（第 17 章），这样鼠标点按钮和按回车走的是同一段代码。本章用 keydown 是为了讲清楚这个事件本身。

---

## 14.3 focus 和 blur：进入和离开输入框

### 白话定义

- **`focus`**：元素**获得焦点**时触发。焦点就是「当前键盘输入会进到哪个元素」，点击输入框、按 Tab 切换到它，它就获得了焦点。
- **`blur`**：元素**失去焦点**时触发：点了别的地方、按 Tab 切走。

### 💻 最小可运行代码

`app.js` 第 3 段：进入报价框时加 `editing` 样式并清掉错误提示；离开时去掉样式并检查数值。

### 🔍 拆解运行结果

点报价框，实测 class 变成 `editing`（浅黄背景、橙色边框）。输入 `-5`：

![报价框获得焦点，输入 -5](images/ch14-01-事件记录.png)

点页面空白处离开，实测样式去掉、右边出现 `报价必须大于 0`。再点回报价框，提示被清空。改成 3800 后离开，不再提示。

「离开时检查」比「每打一个字就检查」友好：用户输入 `-` 准备打 `-5` 时，不会马上看到错误提示。

### 改坏一处试试

把检查写在 `input` 事件里，用户打第一个字符 `0` 时（想打 `0.5`）就会看到「报价必须大于 0」。校验时机要看场景：格式类的（必须大于 0）放在 blur；字数限制这类不会误伤的可以放在 input。

### 什么时候不该用 blur 做校验

blur 只是提示用户，不能代替提交时的校验：用户可能根本没点进过某个输入框就直接提交了。提交前必须再整体检查一遍（第 18 章用浏览器自带的表单校验）。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 文本框监听了 change，打字时没反应 | 文本框的 change 要改完（回车或离开）才触发（实测） | 需要实时反应用 `input` |
| 用代码给 value 赋值后，input / change 的处理没运行 | 代码改值不触发事件（实测） | 赋值后自己调用处理函数 |
| 用中文输入法选字按回车，触发了查询 | 选字时的回车也会触发 keydown | 先判断 `event.isComposing` |
| `event.key === 'enter'` 永远不成立 | 键名区分大小写，是 `'Enter'`（实测） | 照表写：`'Enter'`、`'Escape'`、`'ArrowDown'` |
| 判断空格写成 `event.key === 'Space'` | 空格键的 key 是一个空格字符 `' '`（实测） | 写 `event.key === ' '` |

## 🎯 动手练习

新建 `answers\todo.html`，内容如下；再写 `answers\todo.js`：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch14\answers\todo.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 14 章 练习：备注字数和回车添加</title>
  <script type="module" src="todo.js"></script>
</head>
<body>
  <h1>申请备注</h1>
  <p>
    <textarea id="remark" rows="3" cols="40" maxlength="50"></textarea>
  </p>
  <p id="remain">还能输入 50 字</p>

  <h2>待办</h2>
  <p><input id="todo" placeholder="输入后按回车添加"></p>
  <ul id="todos"></ul>
</body>
</html>
```

`<textarea>` 是多行文本框，`maxlength="50"` 让浏览器最多只允许输入 50 个字符。

**练习 1：剩余字数**

备注每输入或删除一个字，下方实时显示「还能输入 N 字」。

验收标准：输入「请尽快发货」后显示 `还能输入 45 字`；输满 50 字后显示 `还能输入 0 字`。

**练习 2：回车添加待办**

在待办框里按回车，把内容加到下面的列表并清空输入框；内容为空或只有空格时不添加。

验收标准：依次输入「核对报价」回车、三个空格回车、「联系医院」回车，列表只有两条，输入框为空。

卡住了看文末参考答案。

## 📌 一句话总结

实时反应用 input，改完才处理用 change，按键看 event.key，进出输入框用 focus / blur。

## 下一章

点在按钮里的图标上，`event.target` 是图标而不是按钮；点一个按钮，外面的表格也收到了点击。第 15 章讲事件冒泡：事件在 DOM 树里是怎样一层层往外传的。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch14\answers\todo.js
// 练习 1：每输入一个字就更新剩余字数，用 input 事件
const remark = document.querySelector('#remark');
const remain = document.querySelector('#remain');
remark.addEventListener('input', () => {
  remain.textContent = '还能输入 ' + (50 - remark.value.length) + ' 字';
});

// 练习 2：按回车添加待办；空内容不添加；中文输入法选字时的回车不算
const todo = document.querySelector('#todo');
const todos = document.querySelector('#todos');
todo.addEventListener('keydown', (event) => {
  if (event.isComposing || event.key !== 'Enter') {
    return;
  }
  const text = todo.value.trim();     // trim 去掉首尾空格，只输入空格也算空
  if (text === '') {
    return;
  }
  const li = document.createElement('li');
  li.textContent = text;
  todos.append(li);
  todo.value = '';
});
```

思路：

- 练习 1：字数要实时变，所以用 `input`；`value.length` 是字符个数，中文一个字算 1 个。
- 练习 2：先排除「不是回车」和「输入法选字」两种情况，再用 `trim()` 去掉首尾空格判断是否为空。`||` 是「或者」。

实测：输入「请尽快发货」后显示 `还能输入 45 字`；填入 60 个字符时实际只保留 50 个，显示 `还能输入 0 字`；待办列表为「核对报价」「联系医院」两条，输入框为空。
