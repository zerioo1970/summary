# 第 31 章 【组合】封装 api() 函数

## 这一章解决什么问题

第 24–30 章每调一次接口，都要写一遍：拼 fetch 的选项、`JSON.stringify`、加 `Content-Type`、设超时、判断网络错误、判断 `response.ok`、区分 204、按状态码给中文提示、取出字段错误……一个页面有五六个接口，这些代码就重复五六遍，改一处要改好几个地方。这一章把它们集中写进一个**共用模块** `wwwroot\js\api.js`，提供一个 `api()` 函数。以后所有页面调接口都只写一行，只关心「成功了显示什么、失败了提示什么」。

本章是组合章，用到的 Web API 都是前面学过的；新的是 JS 模块的 `export` / `import` 写法。

## 开始之前

- 第 3 章：`<script type="module">`；第 21 章已经用过一次 `import`。
- 第 24–29 章：fetch、错误处理、POST JSON、FormData、204、取消和超时。
- `Program.cs` 沿用第 30 章，不用改。本章文件：`wwwroot\js\api.js`（共用）和 `wwwroot\ch31\`。

---

## 31.1 export 和 import：在文件之间共享函数

### 白话定义

模块（`type="module"` 加载的 js 文件）里的变量和函数默认**只在这个文件里有效**（第 3 章）。要给别的文件用：

- 在定义前面写 **`export`**（导出）：`export async function api(...) { ... }`
- 在使用的文件开头写 **`import`**（导入）：`import { api } from '/js/api.js';`

`import` 的路径规则和 `<script src>` 一样：以 `/` 开头是从网站根目录算起；**必须写完整的文件名，包括 `.js`**。没有 export 的函数（本章的 `makeError`、`describe`）别的文件拿不到，相当于「内部使用」。

### 🖼 图解

```mermaid
graph TB
  A["wwwroot/js/api.js<br/>export function api(...)<br/>内部：makeError、describe"] --> B["ch31/app.js<br/>import { api } from '/js/api.js'"]
  A --> C["ch31/answers/detail.js<br/>import { api } from '/js/api.js'"]
```

---

## 31.2 api.js

在 `wwwroot` 下新建文件夹 `js`，再新建 `api.js`：

{{ch31/wwwroot/js/api.js}}

把前几章分散的处理按顺序排一遍：

| 步骤 | 处理 | 来自 |
|---|---|---|
| 1 | body 是 FormData 就原样发送，否则转 JSON 并加 Content-Type | 第 27、28 章 |
| 2 | 超时和调用者的取消信号合并成一个 | 第 29 章 |
| 3 | fetch 抛错：取消的原样抛出；超时、网络错误换成中文提示，status 为 0 | 第 25、29 章 |
| 4 | 204 返回 `null` | 第 27 章 |
| 5 | 按 Content-Type 决定读 JSON 还是文字，避免 `Unexpected token` | 第 25 章 |
| 6 | 不是 2xx：按状态码给中文提示，带上 status 和字段错误 | 第 25、27 章 |

几个写法：

| 写法 | 说明 |
|---|---|
| `{ method = 'GET', body, timeout = 10000, signal } = {}` | 第二个参数是一个对象，从里面取出这几项（解构），没传的用 `=` 后面的默认值；整个参数没传时用 `{}` |
| `error.status = status` | Error 对象和普通对象一样，可以加自己的属性 |
| `data?.errors` | data 可能是字符串（500 时的纯文字），用 `?.` 安全读取 |

---

## 31.3 用 api() 改写产品维护页

{{ch31/wwwroot/ch31/index.html}}

`<link href="../ch27/style.css">` 直接用第 27 章的样式。

{{ch31/wwwroot/ch31/app.js}}

和第 27 章对比，调接口的部分：

| 第 27 章 | 第 31 章 |
|---|---|
| `fetch(...)` + `headers` + `JSON.stringify` + 判断 400 + 判断 ok + `response.json()`，约 20 行 | `await api('/api/products', { method: 'POST', body: {...} })` |
| 删除：fetch + 判断 204 | `await api('/api/products/' + id, { method: 'DELETE' })` |
| 网络错误、超时没有处理 | 全部变成 `error.message`，在 catch 里显示 |

### 🔍 拆解运行结果

打开 `http://localhost:5080/ch31/`，实测列表 5 行。什么都不填点「新增」：四个字段都显示错误（`编码必填`、`名称必填`、`分类必填`、`价格必须大于 0`），下方 `请按提示修改`。填好 P009 / 探头 G / 探头 / 4100 再点：`已新增：探头 G`，列表 6 行。点它的「删除」：`已删除 id 6`，列表 5 行。

![使用 api 函数的产品维护页](images/ch31-01-使用api函数.png)

在 Console 里逐个试 api() 的各种情况（实测）：

| 调用 | 结果 |
|---|---|
| `api('/api/products/2')` | 返回主机 B 对象 |
| `api('/api/products/99')` | 抛错：`找不到要操作的数据，可能已被删除`，status `404`，errors `{}` |
| `api('/api/error')` | 抛错：`服务器出错了，请稍后重试`，status `500` |
| `api('/api/products', { method: 'POST', body: { code: '' } })` | 抛错：`请按提示修改`，status `400`，errors 里有四个字段 |
| `api('http://localhost:5999/x')` | 抛错：`网络连接失败，请检查网络`，status `0` |
| `api('/api/search?delay=2000', { timeout: 300 })` | 抛错：`请求超时，请稍后重试`，status `0` |
| 传入 signal，100 毫秒后 abort | 抛出原样的 `AbortError` |
| DELETE 一个存在的产品 | 返回 `null` |
| `api('/ch31/index.html')` | 返回 HTML 文字（不是 JSON 时按文字读，不会报 `Unexpected token '<'`） |

在 Console 里可以用 `const { api } = await import('/js/api.js');` 临时拿到这个函数来试（`import()` 带括号的写法是在运行时加载模块）。

### 改坏一处试试

| 写错 | 实测报错 |
|---|---|
| 路径写成 `/js/apis.js` | 用 `import()` 加载时报 `TypeError: Failed to fetch dynamically imported module: http://localhost:5080/js/apis.js`；写在 app.js 开头时 Console 显示这个文件 404，整个 app.js 不运行（⚠️ 后者的报错原文未实测） |
| 漏写扩展名 `/js/api` | `Failed to fetch dynamically imported module: http://localhost:5080/js/api`：浏览器不会自动补 `.js` |
| 名字写错 `import { Api }` | `SyntaxError: The requested module '/js/api.js' does not provide an export named 'Api'`：大小写也要一致 |

---

## 31.4 什么时候不该再往 api() 里加东西

| 想加的功能 | 建议 |
|---|---|
| 某个页面特有的提示文字 | 放在页面的 catch 里，不要写进共用函数 |
| 所有请求都要带的登录令牌、统一的接口前缀 | 适合放进 api()，改一处全站生效 |
| 自动重试 | 只对读取类请求重试；保存类请求重试可能导致重复保存，不要放进通用函数 |

共用函数只放**所有调用都需要**的处理。它越简单，出问题时越好查。

---

## 31.5 模块只运行一次

### 白话定义

一个页面里，同一个模块文件**不管被 import 多少次，都只下载、运行一次**。浏览器按模块的完整地址记住它，第二次 import 时直接拿已经运行好的那一份。所以 api.js 被十个脚本 import，也只有一份，里面定义的变量也只有一份。

### 💻 最小可运行代码

在 `wwwroot\ch31` 下建一个 `once` 文件夹，放四个文件：

{{ch31/wwwroot/ch31/once/counter.js}}

{{ch31/wwwroot/ch31/once/a.js}}

{{ch31/wwwroot/ch31/once/b.js}}

{{ch31/wwwroot/ch31/once/index.html}}

### 🔍 拆解运行结果

打开 `http://localhost:5080/ch31/once/`，实测 Console：

```text
counter.js 运行了
a.js 看到 count = 1
b.js 看到 count = 2
```

![同一个模块只运行一次](images/ch31-02-模块只运行一次.png)

| 现象 | 说明 |
|---|---|
| 「counter.js 运行了」只打印一次 | a.js 和 b.js 都 import 了它，但只运行了一次 |
| b.js 看到的是 2 | 两个文件拿到的是**同一个** count，a.js 加过的 1 次 b.js 也看得到 |
| a.js、b.js 都没有直接给 count 赋值 | import 进来的变量是**只读的连接**：原变量变了这里跟着变，但不能在导入的地方写 `count = 5`（实测报 `TypeError: Assignment to constant variable.`）；要改就调用模块提供的函数，比如 add() |

第 22 章 app.js 里的注释「callCount 是从模块里 import 进来的，模块里的值变了，这里读到的也跟着变」，就是这个原因。

### 什么时候要注意

把「每个页面各自一份」的数据（例如当前页面的产品列表）写成模块里的全局变量是可以的，因为每次打开页面都重新加载；但同一个页面里多个脚本共用它时，任何一个改了，其他的都会看到，这是好处也是坑。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `does not provide an export named 'Api'` | 名字或大小写写错，或者函数前面忘了写 `export`（实测） | 两边名字一致；定义处加 `export` |
| `Failed to fetch dynamically imported module` | import 路径错，或漏了 `.js`（实测） | 写完整路径和扩展名 |
| 用普通 `<script>` 加载的文件里写 import 报语法错误 | 只有模块能用 import | `<script type="module">` |
| catch 里 `error.errors[...]` 报 `Cannot read properties of undefined` | 自己 throw 的 Error 没带 errors | api() 里统一设 `error.errors = errors ?? {}`（本章做法） |
| 取消的请求也提示「网络连接失败」 | 把 AbortError 也当网络错误处理了 | AbortError 原样抛出，调用处判断 `error.name` |

## 🎯 动手练习

新建 `answers\detail.html`，内容如下；再写 `answers\detail.js`：

{{ch31/wwwroot/ch31/answers/detail.html}}

**练习 1：用 api() 改写详情查询**

点「查看」用 `api()` 请求 `/api/products/id`，成功显示「名称：价格 元」，失败显示「error.message（状态码 N）」。

验收标准：id 2 显示 `主机 B：52000 元`；id 99 显示 `找不到要操作的数据，可能已被删除（状态码 404）`。

**练习 2：自定义超时**

点「慢查询」请求 `/api/search?delay=3000`，用 `timeout` 选项把超时设为 1 秒。

验收标准：约 1 秒后显示 `请求超时，请稍后重试（状态码 0）`。

卡住了看文末参考答案。

## 📌 一句话总结

调接口的公共处理写进 api.js，用 export 导出、import 导入，页面只管成功和失败。

## 下一章

第四部分结束。接下来是浏览器存储：第 32 章用 localStorage 记住用户的设置，关掉浏览器再打开还在。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

{{ch31/wwwroot/ch31/answers/detail.js}}

思路：两个按钮都只写「调用 → 成功显示 → 失败显示 error.message」，判断状态码、超时这些都在 api() 里完成了。`timeout: 1000` 覆盖了默认的 10 秒。

实测：id 2 显示 `主机 B：52000 元`；id 99 显示 `找不到要操作的数据，可能已被删除（状态码 404）`；慢查询约 1 秒后显示 `请求超时，请稍后重试（状态码 0）`。
