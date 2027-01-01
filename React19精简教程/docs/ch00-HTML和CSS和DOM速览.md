# 第 0 章 HTML、CSS 与 DOM 速览：网页是怎么组成的

## 这一章解决什么问题

React 写出来的东西，最终都是浏览器里的网页。后面每一章都会用到这几样东西：

- `<h2>`、`<p>`、`<section>` 这样的**标签**，以及 `class="card"`、`id="root"` 这样的**属性**；
- `.card { … }` 这样的 **CSS 规则**，决定页面长什么样；
- 第 1B 章的 `document.getElementById('root')`、第 2B 章「元素面板」里看到的 **DOM**。

如果你从没自己写过网页，这一章用一个 `.html` 文件，把这三样东西各讲清楚一遍：HTML 负责「页面上有什么」，CSS 负责「长什么样」，DOM 是浏览器读完 HTML 后在内存里建的一棵树，JavaScript 改它，页面就跟着变。React 做的事，说到底就是替你改 DOM。

本章讲三个技术点：**HTML 标签和属性**、**CSS 选择器**、**DOM**。

## 开始之前

- 需要：Windows 电脑上的 Chrome 或 Edge 浏览器、记事本。本章不用装任何开发工具，第 1A 章才装 Node.js 和 VS Code。
- 本章在 `D:\react-study\ch00` 文件夹里做。新建这个文件夹。
- 预计耗时：40 分钟。

## 正文

### 0.1 HTML：用标签描述页面上有什么

**白话定义**：HTML 是一种写在纯文本文件里的标记语言（HyperText Markup Language）。它用**标签**把内容包起来，告诉浏览器「这一段是标题」「这一段是段落」。一对标签加上中间的内容，叫一个**元素**（element）。

```html
<h2>凸阵探头 C5-2</h2>
```

| 部分 | 叫什么 | 意思 |
| --- | --- | --- |
| `<h2>` | 开始标签 | 标题从这里开始。`h2` 是二级标题 |
| `凸阵探头 C5-2` | 内容 | 要显示的文字，也可以是别的元素 |
| `</h2>` | 结束标签 | 多一个斜杠，表示标题到这里结束 |

开始标签里还可以写**属性**，格式是 `名字="值"`，给元素加上额外信息：

```html
<p class="subtitle">超声事业部 · 内部报价参考</p>
```

这里 `class` 是属性名，`subtitle` 是值。最常用的两个属性：

| 属性 | 作用 | 规则 |
| --- | --- | --- |
| `class` | 给元素分类，CSS 按类设置样式 | 同一个类可以用在很多元素上；一个元素可以有多个类，用空格隔开：`class="stock low"` |
| `id` | 给元素起一个唯一的名字，JavaScript 按名字找到它 | 整个页面里不能重复 |

元素可以一层套一层：`<section>` 里面放 `<h2>` 和几个 `<p>`。被包在里面的叫**子元素**，外面那个叫**父元素**。

**业务场景**：一张产品卡片，外面一个 `<section>` 当框，里面一个标题、三行文字。表格、表单、按钮也都是这样用标签写出来的。

**反例（什么时候不该用）**：HTML 只管「有什么」，不管「长什么样」。不要为了让字变大就把普通文字写成 `<h1>`：标题标签表示「这是标题」，字号应该用 CSS 调。

#### 🖼 图解

```mermaid
graph TB
    A["html<br/>整个页面"] --> B["head<br/>标题、编码、样式<br/>不直接显示"]
    A --> C["body<br/>页面上显示的内容"]
    C --> D["header<br/>h1 标题 + p 副标题"]
    C --> E["main id=root<br/>两个 section class=card"]
```

#### 💻 最小可运行代码

1. 打开记事本，把下面的内容粘贴进去。
2. 点「文件」→「另存为」，文件夹选 `D:\react-study\ch00`，文件名填 `index.html`，「保存类型」选「所有文件」，编码选「UTF-8」，点「保存」。⚠ 记事本的菜单文字未实机验证，以你电脑上显示的为准。
3. 双击 `index.html`，它会用浏览器打开。

```html
<!-- index.html（0.1 版本：只有 HTML） -->
<!doctype html>
<html lang="zh-CN">
  <head>
    <!-- meta charset：告诉浏览器这个文件按 UTF-8 编码，中文才不会乱码 -->
    <meta charset="UTF-8" />
    <!-- title：显示在浏览器标签页上的标题，不显示在页面里 -->
    <title>产品价格清单</title>
  </head>
  <body>
    <header>
      <h1>产品价格清单</h1>
      <p class="subtitle">超声事业部 · 内部报价参考</p>
    </header>
    <main id="root">
      <section class="card">
        <h2>凸阵探头 C5-2</h2>
        <p>编号：P-001</p>
        <p>单价：12,800 元</p>
        <p>库存：<span class="stock">6</span> 台</p>
      </section>
      <section class="card">
        <h2>线阵探头 L12-5</h2>
        <p>编号：P-002</p>
        <p>单价：15,600 元</p>
        <!-- 一个元素可以有多个类，用空格隔开：这里同时有 stock 和 low 两个类 -->
        <p>库存：<span class="stock low">3</span> 台</p>
      </section>
    </main>
  </body>
</html>
```

文件里 `<!-- … -->` 是 HTML 的注释，浏览器不显示。

#### 🔍 拆解运行结果

页面上从上到下是大标题「产品价格清单」、一行副标题，然后是两个产品的名称、编号、单价、库存。浏览器标签页上显示「产品价格清单」，那是 `<title>` 里的文字。

![只有 HTML：内容都在，但没有边框、颜色，一行一行往下排](images/ch00-只有HTML.png)

页面很朴素：没有卡片边框，库存 3 也没有标红。因为还没写 CSS，浏览器只用自带的默认样式（标题加粗变大、段落之间有空行）。

这个文件用到的标签：

| 标签 | 意思 |
| --- | --- |
| `<!doctype html>` | 第一行固定写法，告诉浏览器这是现代 HTML |
| `<html lang="zh-CN">` | 整个页面，`lang` 说明页面语言是中文 |
| `<head>` | 页面的「说明」：编码、标题、样式，不直接显示 |
| `<meta charset="UTF-8" />` | 文件编码。末尾 `/>` 表示它没有内容和结束标签（自闭合） |
| `<title>` | 标签页标题 |
| `<body>` | 页面上显示的全部内容 |
| `<header>`、`<main>`、`<section>` | 页头、主要内容、一块独立的区域。它们本身看不出样子，是给内容分块用的 |
| `<h1>`、`<h2>` | 一级、二级标题 |
| `<p>` | 段落 |
| `<span>` | 一小段文字，本身没有任何样子，专门用来给其中几个字单独加类（这里给库存数字加 `stock`、`low`） |

后面各章还会遇到这些标签，用到时再细讲：

| 标签 | 用途 | 在哪章 |
| --- | --- | --- |
| `<button>` | 按钮 | 第 4A 章 |
| `<table>`、`<tr>`、`<th>`、`<td>` | 表格、行、表头格、普通格 | 第 5A 章 |
| `<form>`、`<label>`、`<input>`、`<select>`、`<option>` | 表单、说明文字、输入框、下拉框、下拉选项 | 第 6A 章 |
| `<a>` | 链接 | 第 9B 章 |
| `<div>` | 通用的块，本身没有样子，和 `<span>` 一样只用来分块 | 多处 |

### 0.2 CSS：规定元素长什么样

**白话定义**：CSS（Cascading Style Sheets，层叠样式表）是一组**规则**，每条规则由两部分组成：**选择器**说明「选中哪些元素」，花括号里的**声明**说明「把它们设成什么样」。

```css
.low {
  color: #dc2626;
  font-weight: bold;
}
```

| 部分 | 意思 |
| --- | --- |
| `.low` | 选择器：所有 `class` 里有 `low` 的元素 |
| `color: #dc2626;` | 一条声明：属性 `color`（文字颜色）设成 `#dc2626`（红色）。冒号前是属性，后面是值，分号结尾 |
| `font-weight: bold;` | 文字加粗 |

常用的选择器：

| 写法 | 叫什么 | 选中谁 | 本章例子 |
| --- | --- | --- | --- |
| `body` | 标签选择器 | 所有这种标签的元素 | 整个页面的边距和字体 |
| `.card` | 类选择器（点 + 类名） | `class` 里有 `card` 的元素 | 两张卡片的边框 |
| `#root` | id 选择器（井号 + id） | `id` 是 `root` 的那一个元素 | 和下一行合用 |
| `#root h2` | 后代选择器（中间空格） | `#root` 里面的所有 `h2` | 卡片标题的字号 |

**业务场景**：库存偏少的数字标红、卡片加边框、表格加线。同一条规则写一次，所有带这个类的元素都生效：以后有 100 张卡片，`.card` 也只写一次。

**反例（什么时候不该用）**：不要在每个元素上各写一遍样式。样式应该写成类，再把类加到元素上，要改时只改一处。

#### 💻 最小可运行代码

用下面的内容整个替换 `index.html`（只在 `<head>` 里多了一个 `<style>`），保存后刷新：

```html
<!-- index.html -->
<!doctype html>
<html lang="zh-CN">
  <head>
    <!-- meta charset：告诉浏览器这个文件按 UTF-8 编码，中文才不会乱码 -->
    <meta charset="UTF-8" />
    <!-- title：显示在浏览器标签页上的标题，不显示在页面里 -->
    <title>产品价格清单</title>
    <!-- style：在这里写 CSS，规定页面上的元素长什么样 -->
    <style>
      /* 标签选择器：所有 body 元素（整个页面只有一个） */
      body {
        margin: 24px;
        font-family: system-ui, 'Microsoft YaHei', sans-serif;
      }

      /* 类选择器：点 + 类名，选中所有 class 里有 subtitle 的元素 */
      .subtitle {
        color: #666;
      }

      .card {
        border: 1px solid #ddd;
        border-radius: 6px;
        padding: 8px 16px;
        margin-bottom: 12px;
        max-width: 360px;
      }

      /* 库存偏少时标红。只有同时写了 low 类的那个 span 才会变红 */
      .low {
        color: #dc2626;
        font-weight: bold;
      }

      /* id 选择器 + 后代选择器：id 是 root 的元素里面的所有 h2 */
      #root h2 {
        font-size: 20px;
        margin: 8px 0;
      }
    </style>
  </head>
  <body>
    <header>
      <h1>产品价格清单</h1>
      <p class="subtitle">超声事业部 · 内部报价参考</p>
    </header>
    <main id="root">
      <section class="card">
        <h2>凸阵探头 C5-2</h2>
        <p>编号：P-001</p>
        <p>单价：12,800 元</p>
        <p>库存：<span class="stock">6</span> 台</p>
      </section>
      <section class="card">
        <h2>线阵探头 L12-5</h2>
        <p>编号：P-002</p>
        <p>单价：15,600 元</p>
        <!-- 一个元素可以有多个类，用空格隔开：这里同时有 stock 和 low 两个类 -->
        <p>库存：<span class="stock low">3</span> 台</p>
      </section>
    </main>
  </body>
</html>
```

#### 🔍 拆解运行结果

两个产品变成了带边框的卡片，副标题变成灰色，线阵探头的库存 3 变成红色粗体，凸阵探头的库存 6 还是黑色。

![每条 CSS 规则选中了谁](images/ch00-HTML加CSS.png)

框和标签是为说明而加的标注，你的页面上没有这些样式。

两个库存数字都有 `stock` 类，只有第二个同时有 `low` 类，所以只有它变红。CSS 没有写 `.stock` 的规则，这个类暂时不起作用，它只是一个名字，方便以后找到「所有库存数字」。

#### 改坏一处试试

**① 少写一个结束标签（HTML）。** 删掉第一张卡片最后的 `</section>`（在「库存：6 台」那一行下面），保存，回到浏览器按 `F5` 刷新。实测：页面**没有任何报错**，但第二张卡片跑进了第一张卡片里面：

![少写了 </section>：浏览器把第二张卡片当成第一张的子元素](images/ch00-少写结束标签.png)

浏览器对 HTML 很宽容：少了结束标签，它就自己猜在哪里结束，猜的结果是「第一张卡片一直延续到 `</main>` 前」，于是第二个 `<section>` 成了第一个的子元素。不报错，只是结果不对。第 2B 章会看到，React 的 JSX 正好相反：少一个结束标签直接报错。

把 `</section>` 加回去。

**② 类名拼错（CSS）。** 把 `class="stock low"` 改成 `class="stock lwo"`，保存刷新。实测：库存 3 变回普通黑字，**没有任何报错**。浏览器找不到叫 `lwo` 的规则，就当没有。类名写错是最常见的「样式不生效」原因，而且浏览器不会提醒你，只能自己检查。改回 `low`。

### 0.3 DOM：浏览器里的那棵树

**白话定义**：浏览器打开 `index.html` 后，会把这段文本读一遍，在内存里建出一棵由元素组成的树：`html` 下面是 `head` 和 `body`，`body` 下面是 `header` 和 `main`……这棵树叫 **DOM**（Document Object Model，文档对象模型）。浏览器**按这棵树**把页面画出来，不是按文件。JavaScript 可以找到树上的某个元素、修改它，页面随即跟着变。

```mermaid
graph TB
    A["index.html 文件<br/>一段纯文本"] --> B["浏览器读一遍<br/>建出 DOM 树"]
    B --> C["按 DOM 树<br/>画出页面"]
    D["JavaScript 修改<br/>DOM 里的某个元素"] --> E["浏览器按新的树<br/>重新画这一块"]
```

**业务场景**：点了按钮数字加一、表格里删掉一行、加载完数据显示列表，这些都是 JavaScript 在改 DOM。React 替你做这件事：你写「页面应该是什么样」，React 算出 DOM 要改哪里，再去改（第 1B、4C 章）。

**反例（什么时候不该用）**：学了 React 以后，不要再自己用 `document.getElementById` 去改 React 管的那部分页面。React 不知道你改了什么，下次它重新画时会把你的修改覆盖掉。本章手动改 DOM，只是为了看清原理。

#### 💻 最小可运行代码

不用改文件，在浏览器里操作：

1. 在页面上按 `F12` 打开开发者工具，切到「元素（Elements）」标签。这里显示的就是 DOM 树，可以点前面的小三角一层层展开。
2. 切到「控制台（Console）」标签，在最下面的输入行里输入下面这一行，按回车：

   ```js
   document.getElementById('root').querySelector('h2').textContent = '改过了'
   ```

   ⚠ Chrome 第一次往控制台里**粘贴**代码时，可能提示先输入 `allow pasting` 才允许粘贴，这是防止被人骗着粘贴恶意代码的保护。手动输入不受影响。本条界面提示未实机验证。
3. 再按 `Ctrl + U`，打开「查看网页源代码」。
4. 回到页面，按 `F5` 刷新。

#### 🔍 拆解运行结果

| 步骤 | 实测结果 |
| --- | --- |
| 第 2 步回车后 | 第一张卡片的标题立刻变成「改过了」；元素面板里那个 `<h2>` 也变成了 `<h2>改过了</h2>` |
| 第 3 步源代码 | 仍然是 `<h2>凸阵探头 C5-2</h2>`。源代码显示的是**文件**，元素面板显示的是 **DOM**，JavaScript 改的是后者 |
| 第 4 步刷新后 | 标题变回「凸阵探头 C5-2」。刷新就是重新读文件、重新建 DOM，刚才的修改只存在于上一棵树里 |

第 2 步那一行代码，拆开看：

| 代码 | 意思 |
| --- | --- |
| `document` | 浏览器提供的对象，代表整个 DOM 树 |
| `.getElementById('root')` | 找到 `id` 是 `root` 的元素，也就是 `<main>` |
| `.querySelector('h2')` | 在它里面找第一个符合选择器 `h2` 的元素。括号里写的就是 0.2 节的 CSS 选择器 |
| `.textContent = '改过了'` | 把这个元素里的文字换掉 |

记住「元素面板看 DOM，`Ctrl+U` 看文件」这个区别，第 1B 章会用它证明：React 页面的 `index.html` 文件里几乎是空的，内容全是 JavaScript 后来放进 DOM 的。

#### 改坏一处试试

**③ 找一个不存在的 id。** 在控制台输入 `document.getElementById('nope').textContent = 'x'`，回车。实测报错：

```text
Uncaught TypeError: Cannot set properties of null (setting 'textContent')
```

页面上没有 `id="nope"` 的元素，`getElementById` 找不到时返回 `null`（「什么都没有」），对 `null` 设置 `textContent` 就报错了。第 1B 章 `main.tsx` 里的 `document.getElementById('root')!` 末尾那个 `!`，就是在告诉 TypeScript「我保证这个元素存在，不会是 `null`」；如果 `index.html` 里真没有 `id="root"`，报的就是类似的错误。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
| --- | --- | --- |
| 少写了结束标签，页面没报错，但布局乱了（一个块跑进另一个块里） | 浏览器自己猜元素在哪里结束 | 在元素面板里看 DOM 树的层级对不对；写 React 时 JSX 会直接报错，不会有这个问题 |
| 写了 CSS 类，样式就是不生效，也没有报错 | 类名拼错，或者 HTML 里忘了加这个类 | 在元素面板选中那个元素，看它的 `class` 和右侧「样式」里有没有这条规则 |
| 在控制台改了页面，刷新后又变回去了 | 改的是 DOM，不是文件 | 正常现象。要永久改，改 `index.html` 文件 |
| 控制台报 `Cannot set properties of null` | `getElementById` 没找到元素，返回了 `null` | 检查 id 拼写，或者元素是不是真的在页面上 |

## 🎯 动手练习

**练习 1：单价数字标蓝**

让两张卡片里的单价数字（12,800、15,600）变成蓝色粗体，「单价：」和「元」不变。

验收标准：

- 只有数字变蓝，前后的文字仍是黑色。
- 元素面板里，数字在一个带 `class="price"` 的 `<span>` 里。

**练习 2：DOM 和文件的区别**

给线阵探头的库存数字加上 `id="stock2"`（它原来的两个类保留）。在控制台用 `getElementById` 把它的文字改成 `0`。然后回答：这时 `Ctrl+U` 里显示几？按 `F5` 刷新后页面显示几？

验收标准：

- 控制台执行后，页面上的 3 变成 0，而且仍是红色。
- 能说出 `Ctrl+U` 里仍是 3、刷新后变回 3 的原因。

卡住了看文末参考答案。

## 📌 一句话总结

HTML 写有什么，CSS 写长什么样，浏览器建成 DOM 树来画；改 DOM 页面就变。

## 下一章

第 1A 章装好 Node.js 和 VS Code，用 Vite 建第一个 React 项目，把你在本章手写的 `index.html` 换成由 React 生成内容的页面。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

两个练习都做完后的 `index.html`：

```html
<!-- index.html -->
<!doctype html>
<html lang="zh-CN">
  <head>
    <!-- meta charset：告诉浏览器这个文件按 UTF-8 编码，中文才不会乱码 -->
    <meta charset="UTF-8" />
    <!-- title：显示在浏览器标签页上的标题，不显示在页面里 -->
    <title>产品价格清单</title>
    <!-- style：在这里写 CSS，规定页面上的元素长什么样 -->
    <style>
      /* 标签选择器：所有 body 元素（整个页面只有一个） */
      body {
        margin: 24px;
        font-family: system-ui, 'Microsoft YaHei', sans-serif;
      }

      /* 类选择器：点 + 类名，选中所有 class 里有 subtitle 的元素 */
      .subtitle {
        color: #666;
      }

      .card {
        border: 1px solid #ddd;
        border-radius: 6px;
        padding: 8px 16px;
        margin-bottom: 12px;
        max-width: 360px;
      }

      /* 库存偏少时标红。只有同时写了 low 类的那个 span 才会变红 */
      .low {
        color: #dc2626;
        font-weight: bold;
      }

      /* 练习 1：单价数字蓝色加粗。先给数字包一层 span，再写这个类 */
      .price {
        color: #2563eb;
        font-weight: bold;
      }

      /* id 选择器 + 后代选择器：id 是 root 的元素里面的所有 h2 */
      #root h2 {
        font-size: 20px;
        margin: 8px 0;
      }
    </style>
  </head>
  <body>
    <header>
      <h1>产品价格清单</h1>
      <p class="subtitle">超声事业部 · 内部报价参考</p>
    </header>
    <main id="root">
      <section class="card">
        <h2>凸阵探头 C5-2</h2>
        <p>编号：P-001</p>
        <p>单价：<span class="price">12,800</span> 元</p>
        <p>库存：<span class="stock">6</span> 台</p>
      </section>
      <section class="card">
        <h2>线阵探头 L12-5</h2>
        <p>编号：P-002</p>
        <p>单价：<span class="price">15,600</span> 元</p>
        <!-- 练习 2：给这个 span 加 id，控制台里就能用 getElementById('stock2') 找到它 -->
        <!-- 一个元素可以有多个类，用空格隔开：这里同时有 stock 和 low 两个类 -->
        <p>库存：<span class="stock low" id="stock2">3</span> 台</p>
      </section>
    </main>
  </body>
</html>
```

### 练习 1

思路：CSS 只能选中元素，「单价：12,800 元」是一整个 `<p>`，没法只选中里面的数字。所以先用 `<span class="price">` 把数字单独包起来，再写 `.price` 规则。这正是 `<span>` 的用途。

### 练习 2

思路：控制台里执行 `document.getElementById('stock2').textContent = '0'`。一个元素可以同时有 `id` 和 `class`，互不影响，所以改完仍是红色。`Ctrl+U` 显示的是文件，仍是 3；刷新会重新读文件、重建 DOM，也变回 3。控制台只改了内存里的 DOM，文件从没被改过。
