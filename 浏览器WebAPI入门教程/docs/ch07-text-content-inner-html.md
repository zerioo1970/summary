# 第 7 章 修改文字

## 这一章解决什么问题

用户在备注里输入 `<b>加急</b>`，页面上应该原样显示这几个字，还是显示成加粗的「加急」？如果用户输入的是一段带脚本的 HTML，页面会不会去运行它？元素内容可以用 `textContent` 改，也可以用 `innerHTML` 改。这一章讲清两者的区别，并实际演示用错 `innerHTML` 会怎样让别人在你的页面上运行脚本。

## 开始之前

- 上一章你已经会了：找不到元素时怎么排查；必须有的元素用 `mustFind`，可有可无的用 `?.`。
- 本章文件放在 `wwwroot\ch07\`，打开 `http://localhost:5080/ch07/`。
- 本章用到输入框的 `input.value`，它是输入框里**当前**的文字，第 9 章细讲。

---

## 7.1 textContent：当成纯文字

### 白话定义

**`textContent`** 是元素里的**纯文字**。

- **读**：把元素里所有文字（包括子元素里的、被隐藏的）按顺序连起来，标签不要。
- **写**：先清空元素里的全部内容，再放进一个文字节点。写进去的 `<`、`>` 会原样显示成字符，**不会变成标签**。

### 💻 最小可运行代码

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch07\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 7 章 修改文字</title>
  <script type="module" src="app.js"></script>
</head>
<body>
  <h1>产品备注</h1>

  <p id="note">价格单位：<b>元</b>，<span style="display: none">内部成本 2100</span>含税</p>

  <p>
    <input id="input" size="50" value="<b>加急</b> 请本周发货">
  </p>
  <p>
    <button id="byText">用 textContent 显示</button>
    <button id="byHtml">用 innerHTML 显示</button>
  </p>

  <div id="output">（这里显示备注）</div>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch07\app.js
const note = document.querySelector('#note');
const input = document.querySelector('#input');
const output = document.querySelector('#output');

// 读：两种属性拿到的内容不一样
console.log('textContent：', note.textContent);
console.log('innerHTML：', note.innerHTML);

// 写：textContent 把内容当成纯文字，尖括号原样显示
document.querySelector('#byText').addEventListener('click', () => {
  output.textContent = input.value;
});

// 写：innerHTML 把内容当成 HTML 解析，尖括号会变成标签
document.querySelector('#byHtml').addEventListener('click', () => {
  output.innerHTML = input.value;
});
```

`style="display: none"` 让这个 span 不显示在页面上，用来演示「隐藏的文字」。

### 🔍 拆解运行结果

**读**：打开页面，实测 Console 第一行：

```text
textContent： 价格单位：元，内部成本 2100含税
```

`<b>` 标签去掉了，只留下「元」；页面上看不到的「内部成本 2100」**也读出来了**。

**写**：点「用 textContent 显示」，实测页面上显示的是：

```text
<b>加急</b> 请本周发货
```

![用 textContent 显示：尖括号原样出现](images/ch07-01-textContent显示.png)

尖括号原样显示，没有加粗。在 Console 里看 `output.innerHTML`，实测是 `&lt;b&gt;加急&lt;/b&gt; 请本周发货`：浏览器把 `<` 存成了 `&lt;`、`>` 存成了 `&gt;`（HTML 里表示「小于号、大于号这两个字符本身」的写法），所以它们只是字符，不是标签。`output.children.length`（子元素个数）实测是 `0`。

### 改坏一处试试：读到了不该显示的文字

`textContent` 会读出隐藏的「内部成本 2100」。如果你用它把页面内容复制给客户（例如「复制报价」按钮），隐藏的成本价也会被复制出去。

另一个属性 **`innerText`** 只读**页面上看得见的**文字。实测 `note.innerText` 是 `价格单位：元，含税`，没有隐藏的部分。

| 属性 | 读到隐藏文字 | 速度 | 用途 |
|---|---|---|---|
| `textContent` | 会 | 快，直接读 DOM | 日常读写文字都用它 |
| `innerText` | 不会 | 慢，要先算出页面的显示效果 | 只在需要「用户看到的文字」时用 |

### 业务场景

产品名称、客户填写的备注、审批意见、接口返回的任何文字，显示到页面上时都用 `textContent`。

### 什么时候不该用 textContent

需要显示带格式的内容（加粗、换行、链接）时，`textContent` 只能放纯文字。这时要么用 7.2 的 `innerHTML`（只限内容可信时），要么用第 10 章的 `createElement` 一个个建元素。

---

## 7.2 innerHTML：当成 HTML 解析

### 白话定义

**`innerHTML`** 是元素里面内容的 **HTML 文字**。

- **读**：把元素里的全部内容写成一段 HTML 字符串，标签都在。
- **写**：把赋给它的字符串**当成 HTML 解析**，建成新的 DOM 节点，替换掉原来的全部内容。

### 💻 最小可运行代码

同一个页面，点「用 innerHTML 显示」。

### 🔍 拆解运行结果

**读**：Console 第二行（实测）：

```text
innerHTML： 价格单位：<b>元</b>，<span style="display: none">内部成本 2100</span>含税
```

**写**：页面上显示加粗的「加急」，后面是「请本周发货」。实测 `output.children.length` 是 `1`：多了一个 `<b>` 元素。

![用 innerHTML 显示：加急变成了加粗](images/ch07-02-innerHTML显示.png)

两者对比：

| 对比 | `textContent` | `innerHTML` |
|---|---|---|
| 读到的 | 纯文字，没有标签 | HTML 字符串，带标签 |
| 写入 `<b>加急</b>` | 显示 `<b>加急</b>` 这几个字符 | 显示加粗的「加急」 |
| 写入后的子元素 | 没有，只有一个文字节点 | 按 HTML 建出新元素 |
| 安全性 | 安全 | 内容来自用户时**危险**（下一节） |

### 改坏一处试试：写入数字、清空内容

在 Console 里试（实测）：

| 输入 | 结果 |
|---|---|
| `output.textContent = 3800` 后读 `typeof output.textContent` | `'string'`：写数字会自动转成字符串 |
| `output.textContent = ''` 后读 `output.childNodes.length` | `0`：赋空字符串是清空元素内容最简单的写法 |
| `note.textContent = '新的 <i>说明</i>'` 后读 `note.innerHTML` | `'新的 &lt;i&gt;说明&lt;/i&gt;'`，原来的 `<b>`、`<span>` 全没了 |

最后一行说明：**写 `textContent` 或 `innerHTML` 都会替换掉元素里原来的全部内容**，包括子元素。

### 业务场景

页面上固定的结构，内容完全由你自己写死、不含任何外部数据时，可以用 `innerHTML`，例如清空表格后放一行「暂无数据」：`tbody.innerHTML = '<tr><td colspan="4">暂无数据</td></tr>'`。

### 什么时候不该用 innerHTML

**只要字符串里拼进了用户输入或接口返回的数据，就不要用 `innerHTML`**。原因见下一节。

---

## 7.3 XSS：用户输入被当成脚本运行

### 白话定义

**XSS**（Cross-Site Scripting，跨站脚本攻击）：攻击者把一段 HTML 写进你的页面数据里（例如填在备注、审批意见里），你的页面用 `innerHTML` 显示它，浏览器就把它当成 HTML 解析，其中的脚本在**其他用户**打开页面时运行。脚本运行在你的网站里，能读这个用户在页面上能看到的一切，能以他的身份调用接口。

### 🖼 图解

```mermaid
graph TB
  A["攻击者在审批意见里填写<br/>一段带 onerror 的 img 标签"] --> B["保存进数据库"]
  B --> C["审批人打开页面<br/>代码用 innerHTML 显示意见"]
  C --> D["浏览器把意见解析成 img 元素<br/>图片加载失败，触发 onerror"]
  D --> E["onerror 里的脚本<br/>以审批人的身份运行"]
```

### 💻 最小可运行代码

在本章页面的输入框里，把内容换成下面这一行（这是测试用的攻击字符串，只会弹一个对话框）：

```html
<img src="x" onerror="alert('你的登录信息被偷走了：' + document.cookie)">
```

然后分别点两个按钮。

### 🔍 拆解运行结果

| 点哪个按钮 | 实测结果 |
|---|---|
| 用 textContent 显示 | 整段字符原样显示在页面上，什么也没运行 |
| 用 innerHTML 显示 | 弹出对话框「你的登录信息被偷走了：」；Console 里有一条 `Failed to load resource: the server responded with a status of 404 (Not Found)` |

用 innerHTML 时发生了什么：

1. 字符串被解析成一个 `<img>` 元素，`src="x"`。
2. 浏览器去加载图片 `x`，网站返回 404（就是 Console 里那条）。
3. 图片加载失败，触发 `onerror` 属性里的代码，弹出对话框。
4. `document.cookie` 是当前网站的 cookie（第 34 章细讲）；本例里没有，所以冒号后面是空的。真正的攻击不会弹框，而是悄悄把数据发到攻击者的服务器。

> 对话框文字和 404 消息已实测；对话框的外观未实机验证。

下图对比两种写法拿到同一段文字以后，浏览器分别做了什么：

![textContent 和 innerHTML 对同一段文字的处理](images/ch07-04-两种写法的解析.png)

### 改坏一处试试：script 标签不会运行

把输入框换成 `<script>alert('script 标签')</script>`，点「用 innerHTML 显示」。实测**不弹框**：用 `innerHTML` 插入的 `<script>` 标签浏览器规定不运行。但这挡不住攻击，`onerror`、`onclick` 等事件属性照样会运行，所以「过滤掉 script 标签」不是有效的防御。

### 怎么防

| 做法 | 说明 |
|---|---|
| 显示外部数据一律用 `textContent` | 最简单、最可靠 |
| 需要格式时，固定结构用 `innerHTML`，数据部分用 `textContent` 填 | 练习 2 的做法 |
| 用 `createElement` 一个个建元素，文字用 `textContent` 填 | 第 10 章讲，最正规 |
| 后端也要防 | 前端防的是「显示时被执行」；后端保存、输出时也要校验和转义，不能只靠前端 |

### 什么时候不需要担心 XSS

字符串里完全是你自己写死的内容、没有拼接任何变量时，用 `innerHTML` 是安全的。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 用户输入的 `<b>` 变成了加粗，或者弹出了莫名其妙的对话框 | 用 `innerHTML` 显示了用户输入（实测会运行 onerror） | 改用 `textContent` |
| 想显示 `<b>加急</b>` 的加粗效果，结果显示的是尖括号 | `textContent` 不解析 HTML（实测） | 内容可信时用 `innerHTML`；否则建元素 |
| 改了一段文字，元素里原来的子元素（链接、图标）都没了 | 写 `textContent` / `innerHTML` 会替换全部内容（实测） | 只改要改的那个子元素：先 `querySelector` 找到它再改 |
| 「复制报价」把隐藏的成本价也复制了出去 | `textContent` 会读到隐藏元素的文字（实测） | 用 `innerText` 读看得见的文字；更稳妥的是隐藏内容根本不放进页面 |
| 以为过滤掉 `<script>` 就安全了 | innerHTML 插入的 script 本来就不运行，攻击用的是 onerror 等事件属性（实测） | 不要自己写过滤，外部数据用 `textContent` |

## 🎯 动手练习

**练习 1：预测读出的内容**

不运行，先写下下面两行在 `http://localhost:5080/ch07/` 的 Console 里的结果，再运行核对（刷新页面后再试，避免前面的操作改过 `#note`）：

```js
// 在 ch07 页面的 Console 里输入
document.querySelector('#note b').innerHTML
document.querySelector('#note').innerText
```

验收标准：两个结果都和你写下的一致。

**练习 2：修好有漏洞的审批意见**

新建 `answers\comments.html` 和 `answers\comments-unsafe.js`（内容如下，有 XSS 漏洞）。先用攻击字符串验证漏洞存在，再写一个安全的 `answers\comments.js`，并把 `comments.html` 改成加载 `comments.js`。

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch07\answers\comments.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 7 章 练习 2：审批意见</title>
  <script type="module" src="comments.js"></script>
</head>
<body>
  <h1>审批意见</h1>
  <p>
    <input id="comment" size="50" placeholder="输入审批意见">
    <button id="add">添加</button>
  </p>
  <!-- 添加的意见显示在这里，每条一行 -->
  <div id="list"></div>
</body>
</html>
```

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch07\answers\comments-unsafe.js
// 练习 2 的题目：这段代码有 XSS 漏洞
const comment = document.querySelector('#comment');
const list = document.querySelector('#list');

document.querySelector('#add').addEventListener('click', () => {
  list.innerHTML = list.innerHTML + '<p>意见：' + comment.value + '</p>';
  comment.value = '';
});
```

> 上面的 html 里加载的是 `comments.js`。验证漏洞时先临时改成 `comments-unsafe.js`。

验收标准（用修好的 `comments.js`）：

- 依次添加 `同意，<b>请尽快</b>` 和 7.3 的攻击字符串，页面上出现两行「意见：……」，尖括号都原样显示。
- 不弹对话框。
- 每一行前面的「意见：」三个字仍然正常显示（说明固定结构保留了下来）。

卡住了看文末参考答案。

## 📌 一句话总结

外部数据用 textContent 显示；innerHTML 只用于自己写死的 HTML。

## 下一章

文字会改了，接下来改外观：第 8 章用 `classList` 给停产产品加灰色、给超预算的金额标红，并讲清楚什么时候用 class、什么时候直接改 style。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

实测结果：

| 输入 | 结果 |
|---|---|
| `document.querySelector('#note b').innerHTML` | `'元'`：`<b>` 里面只有文字，没有标签 |
| `document.querySelector('#note').innerText` | `'价格单位：元，含税'`：隐藏的 span 不算 |

思路：`#note b` 是 #note 里面的 b 元素；innerHTML 只包含元素**里面**的内容，不包括元素自己的标签。

### 练习 2

```js
// D:\webapi-study\WebApiStudy\wwwroot\ch07\answers\comments.js
// 练习 2 答案：固定的结构用 innerHTML 写，用户输入的部分用 textContent 填进去
const comment = document.querySelector('#comment');
const list = document.querySelector('#list');

document.querySelector('#add').addEventListener('click', () => {
  // 1. 先加一个空的段落，结构是固定的，不含用户输入
  list.innerHTML = list.innerHTML + '<p>意见：<span></span></p>';
  // 2. 找到刚加的最后一个 span，用 textContent 填入用户输入
  const spans = list.querySelectorAll('span');
  spans[spans.length - 1].textContent = comment.value;
  comment.value = '';
});
```

思路：拼进 innerHTML 的只有自己写死的 `<p>意见：<span></span></p>`，用户输入通过 textContent 放进 span，永远只是文字。

实测：

| 版本 | 添加两条后 | 弹框 |
|---|---|---|
| `comments-unsafe.js` | 第一条「请尽快」被加粗；第二条变成一个加载失败的 img 元素 | 弹出「你的登录信息被偷走了：」 |
| `comments.js` | 两行都原样显示尖括号 | 不弹 |

![修好后：尖括号原样显示](images/ch07-03-练习2修复后.png)

`list.innerHTML = list.innerHTML + ...` 会把已有内容重新解析一遍，已有的文字在读出时已被转成 `&lt;` 等写法，所以重新解析后仍是文字，实测是安全的。但每加一条就重建整个列表，效率低。第 10 章学了 `append` 之后，可以只追加新的一行。
