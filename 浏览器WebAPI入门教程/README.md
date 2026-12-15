# 浏览器 Web API 入门教程

> **版本基线**
>
> - 前端：原生 HTML + **纯 JavaScript** + 浏览器自带的 Web API（不用 TypeScript、npm、打包工具和框架）
> - 浏览器：Microsoft Edge 或 Google Chrome 最新稳定版（Chromium 内核）；教程实测用 Chromium 151
> - 后端（第 2 章起放页面，第 23 章起提供接口）：.NET 10（实测 SDK 10.0.405）+ C# 14 + Visual Studio 2026 + ASP.NET Core Minimal API，数据放内存 `List`，不用数据库；页面放在后端项目的 `wwwroot` 里，前后端同一个网站
> - 编辑器：第 1 章用记事本，第 2 章起用 Visual Studio 2026
> - 规范例外：本教程已登记为《教程编写规范》6.1 的独立教程（2026-12-15）——前端允许纯 JavaScript；内容完整优先，单章可超过 400 行；每章新概念不超过 3 个

## 这本教程写给谁

- 有多年后端开发经验，会写 HTML 表单，但没有系统学过浏览器编程的人。
- 学完能不靠任何框架写出一个带查询、增删改、记住用户设置的页面。之后学 React、Vue，能看懂框架底层调用的是哪些浏览器功能。

讲法：每章先给能运行的最小例子，再讲原理，然后故意改错一处，看会出什么问题。示例统一用「产品价格查询」的场景。

**内容范围**：正文只讲日常开发几乎每天要用的 Web API，并且讲全、讲透；不常用的 API 放在附录 A，每个只做简单介绍，用到时再查 MDN。

## 学习路径

| 路径 | 章节 | 时间 | 学完能做什么 |
|---|---|---|---|
| 最短路径 | 第 1–19 章 + 第 23–27 章 + 第 32 章 | 约 25 章，30 小时 | 做出带查询、新增、修改、删除的页面 |
| 完整路径 | 第 1–40 章 + 附录 | 40 章，约 50 小时；每天 2 小时约 5–6 周 | 再加上上传文件、取消请求、跨域、存储、网址同步和综合实战 |

## 进度表

| 章 | 状态 |
|---|---|
| 第 1 章 HTML、DOM、Web API 各管什么 | ✅ |
| 第 2 章 准备环境和开发者工具 | ✅ |
| 第 3 章 脚本什么时候运行 | ✅ |
| 第 4 章 找到一个元素 | ✅ |
| 第 5 章 找到一组元素 | ✅ |
| 第 6 章 找不到元素怎么办 | ✅ |
| 第 7 章 修改文字 | ✅ |
| 第 8 章 修改样式 | ✅ |
| 第 9 章 属性 | ✅ |
| 第 10 章 创建和删除元素 | ✅ |
| 第 11 章 在元素之间查找 | ✅ |
| 第 12 章 【组合】按数据生成表格 | ✅ |
| 第 13 章 监听事件 | ✅ |
| 第 14 章 常用事件 | ✅ |
| 第 15 章 事件冒泡 | ✅ |
| 第 16 章 事件委托 | ✅ |
| 第 17 章 阻止默认行为 | ✅ |
| 第 18 章 读取表单 | ✅ |
| 第 19 章 断点调试 | ✅ |
| 第 20 章 定时器 | ✅ |
| 第 21 章 Promise 和 async/await | ✅ |
| 第 22 章 【组合】搜索框防抖 | ✅ |
| 第 23 章 HTTP 请求和响应 | ✅ |
| 第 24 章 用 fetch 读取数据 | ✅ |
| 第 25 章 两类错误 | ✅ |
| 第 26 章 拼接查询条件 | ✅ |
| 第 27 章 提交数据 | ✅ |
| 第 28 章 上传文件 | ✅ |
| 第 29 章 取消请求和超时 | ✅ |
| 第 30 章 跨域（CORS） | ✅ |
| 第 31 章 【组合】封装 api() 函数 | ✅ |
| 第 32 章 localStorage 和 sessionStorage | ✅ |
| 第 33 章 存对象 | ✅ |
| 第 34 章 cookie | ✅ |
| 第 35 章 location | ✅ |
| 第 36 章 history | ✅ |
| 第 37 章 【组合】把查询条件放进网址 | ✅ |
| 第 38 章 查询和列表 | ✅ |
| 第 39 章 新增、修改、删除 | ✅ |
| 第 40 章 记住用户设置 | ✅ |
| 附录 A 用时再查的 Web API | ✅ |
| 附录 B 常用 API 速查表 | ✅ |
| 附录 C 常见报错对照 | ✅ |

## 目录

### 准备篇：浏览器怎么运行你的代码

| 章 | 标题 | 讲什么 |
|---|---|---|
| 1 | [HTML、DOM、Web API 各管什么](docs/ch01-html-dom-webapi.md) | 浏览器把 HTML 解析成 DOM 树，JS 通过 Web API 修改 DOM；JS 语言和 Web API 的区别；`window` 全局对象 |
| 2 | [准备环境和开发者工具](docs/ch02-setup-devtools.md) | 用 VS 2026 建 .NET 10 空网站放练习页面（`wwwroot`）；Console、Elements 面板；`console.log` / `table` / `error` |
| 3 | [脚本什么时候运行](docs/ch03-script-timing.md) | `<script>` 的位置、`defer`、`type="module"`、`DOMContentLoaded`；为什么脚本有时找不到元素 |

### 第一部分 DOM：读取和修改页面

| 章 | 标题 | 讲什么 |
|---|---|---|
| 4 | [找到一个元素](docs/ch04-query-selector.md) | `querySelector` 和 CSS 选择器写法、`getElementById` |
| 5 | [找到一组元素](docs/ch05-query-selector-all.md) | `querySelectorAll`，NodeList 和数组的区别，用 `forEach` 遍历 |
| 6 | [找不到元素怎么办](docs/ch06-null-element.md) | 返回 `null` 的情况、`Cannot read properties of null` 报错、先判断再使用、可选链 `?.` |
| 7 | [修改文字](docs/ch07-text-content-inner-html.md) | `textContent` 和 `innerHTML` 的区别，`innerHTML` 拼用户输入会造成脚本注入（XSS），实际演示 |
| 8 | [修改样式](docs/ch08-class-style.md) | `classList` 的 add / remove / toggle，`style` 行内样式；什么时候用 class，什么时候用 style |
| 9 | [属性](docs/ch09-attribute-property.md) | HTML 属性（attribute）和 DOM 属性（property）的区别、`value` 的两个值、`dataset` |
| 10 | [创建和删除元素](docs/ch10-create-remove.md) | `createElement`、`append`、`remove`、`replaceChildren` |
| 11 | [在元素之间查找](docs/ch11-traversal.md) | `closest`、`parentElement`、`children`，从按钮找到它所在的行 |
| 12 | [【组合】按数据生成表格](docs/ch12-render-table.md) | 把产品数组渲染成表格，数据变了就整块重新渲染 |

### 第二部分 事件：响应用户操作

| 章 | 标题 | 讲什么 |
|---|---|---|
| 13 | [监听事件](docs/ch13-add-event-listener.md) | `addEventListener`、事件对象、`removeEventListener` |
| 14 | [常用事件](docs/ch14-common-events.md) | `click`、`input` 和 `change` 的区别、`keydown`（回车查询）、`focus` / `blur` |
| 15 | [事件冒泡](docs/ch15-bubbling.md) | 事件从里往外传递，`target` 和 `currentTarget` 的区别 |
| 16 | [事件委托](docs/ch16-delegation.md) | 在表格上挂一个监听，处理每一行的按钮；新加的行也能响应 |
| 17 | [阻止默认行为](docs/ch17-prevent-default.md) | `preventDefault`，表单提交会刷新页面的原因，`stopPropagation` 和它的副作用 |
| 18 | [读取表单](docs/ch18-read-form.md) | `form.elements`、`new FormData(form)`、浏览器自带的校验（`required`、`checkValidity`） |
| 19 | [断点调试](docs/ch19-breakpoints.md) | Sources 面板、断点、`debugger`、单步执行和查看变量 |

### 第三部分 定时器和异步

| 章 | 标题 | 讲什么 |
|---|---|---|
| 20 | [定时器](docs/ch20-timers.md) | `setTimeout`、`setInterval` 和对应的 clear 方法；用事件循环解释为什么设成 0 毫秒也不会立刻执行 |
| 21 | [Promise 和 async/await](docs/ch21-promise-async.md) | 为学 fetch 做准备：异步结果怎么拿到、`await` 等的是什么、`try/catch` 捕获错误 |
| 22 | [【组合】搜索框防抖](docs/ch22-debounce.md) | 用户停止输入 300 毫秒后再查询 |

### 第四部分 网络请求

| 章 | 标题 | 讲什么 |
|---|---|---|
| 23 | [HTTP 请求和响应](docs/ch23-http-basics.md) | 用 Minimal API 写第一个接口；方法、网址、请求头、请求体、状态码；用 Network 面板逐项查看 |
| 24 | [用 fetch 读取数据](docs/ch24-fetch-get.md) | GET 请求、`response.ok`、`response.json()`；为什么要 `await` 两次 |
| 25 | [两类错误](docs/ch25-fetch-errors.md) | 网络失败会抛异常，404 / 500 不会抛异常；两类错误都要处理 |
| 26 | [拼接查询条件](docs/ch26-url-search-params.md) | `URL`、`URLSearchParams`，中文和特殊字符的编码 |
| 27 | [提交数据](docs/ch27-post-put-delete.md) | POST / PUT / DELETE，`Content-Type`、`JSON.stringify`，读取后端返回的校验错误 |
| 28 | [上传文件](docs/ch28-upload-file.md) | `<input type="file">`、`File` 对象、`FormData`，为什么上传时不要手动设 `Content-Type` |
| 29 | [取消请求和超时](docs/ch29-abort-timeout.md) | `AbortController`、`AbortSignal.timeout`；连续查询时旧结果覆盖新结果的问题 |
| 30 | [跨域（CORS）](docs/ch30-cors.md) | 同源是什么、浏览器为什么拦截、预检请求；用两个端口实测，为什么必须由后端来解决 |
| 31 | [【组合】封装 api() 函数](docs/ch31-api-function.md) | 统一处理网址、JSON、错误和超时，前面各章的代码改为调用它 |

### 第五部分 浏览器存储

| 章 | 标题 | 讲什么 |
|---|---|---|
| 32 | [localStorage 和 sessionStorage](docs/ch32-local-storage.md) | 保存时间的区别、按网站隔离、容量限制、只能存字符串 |
| 33 | [存对象](docs/ch33-store-objects.md) | `JSON.stringify` / `JSON.parse`，读到损坏或旧格式数据时怎么处理 |
| 34 | [cookie](docs/ch34-cookie.md) | 每次请求自动带给服务器，`HttpOnly` 让 JS 读不到，为什么登录凭证一般由后端放在 cookie 里 |

### 第六部分 网址和导航

| 章 | 标题 | 讲什么 |
|---|---|---|
| 35 | [location](docs/ch35-location.md) | 读取网址各部分、`assign` 和 `replace` 的区别、`reload` |
| 36 | [history](docs/ch36-history.md) | `pushState`、`replaceState`、`popstate` 事件；单页应用的路由是怎么实现的 |
| 37 | [【组合】把查询条件放进网址](docs/ch37-query-in-url.md) | 刷新页面、复制链接后还能看到同样的查询结果，后退按钮也能正常用 |

### 第七部分 综合实战：产品价格管理页

| 章 | 标题 | 讲什么 |
|---|---|---|
| 38 | [查询和列表](docs/ch38-project-list.md) | 查询条件 + 防抖 + 网址同步 + 加载中和错误提示 |
| 39 | [新增、修改、删除](docs/ch39-project-edit.md) | 表单校验、确认删除、保存后刷新列表 |
| 40 | [记住用户设置](docs/ch40-project-paging.md) | 每页条数、上次的查询条件存入 localStorage |

### 附录

| 附录 | 内容 |
|---|---|
| A [用时再查的 Web API](docs/appendix-a-more-apis.md) | 每个 API 简单介绍：能做什么、典型场景、最小示例、浏览器支持情况、MDN 链接。包括观察器（Intersection / Resize / Mutation）、Canvas、WebGL / WebGPU、音视频与摄像头、WebRTC、WebSocket、SSE、IndexedDB、Cache API、Service Worker、Push、Notifications、Web Workers、BroadcastChannel、Clipboard、拖放、File System Access、Geolocation、Web Share、Fullscreen、Wake Lock、Web Crypto、WebAuthn、Performance、`sendBeacon` |
| B [常用 API 速查表](docs/appendix-b-cheatsheet.md) | 第 1–37 章的 API 按功能列成表，一行一个，带一句用法 |
| C [常见报错对照](docs/appendix-c-errors.md) | `Cannot read properties of null`、`Unexpected token <`、CORS 报错、`Failed to fetch` 等，写明原因和改法 |

## 文件组织

```text
浏览器WebAPI入门教程/
├── README.md
├── docs/
│   ├── ch01-html-dom-webapi.md … ch40-project-paging.md   # 40 章正文
│   ├── appendix-a-more-apis.md                            # 附录 A
│   ├── appendix-b-cheatsheet.md                           # 附录 B
│   ├── appendix-c-errors.md                               # 附录 C
│   └── images/                                            # 截图和示意图，chNN-序号-中文名.png
├── code/
│   ├── ch01/                     # 第 1 章：双击打开的单个 HTML
│   └── chNN/                     # 第 2 章起：按 WebApiStudy 项目的目录结构存放本章新增或修改的文件
│       ├── Program.cs            # 本章改了后端时才有，是完整文件
│       ├── Properties/           # 第 2、30 章改了 launchSettings.json
│       └── wwwroot/
│           ├── chNN/             # 本章页面；answers/ 是练习参考答案
│           └── js/               # 第 31、33 章的共用模块 api.js、storage.js
└── tools/                        # 实测用的脚本（见 tools/README.md）
```

读者的项目只有一个：`D:\webapi-study\WebApiStudy`（第 2 章创建）。每章把 `code\chNN\` 下的文件放到项目里对应的位置即可；`Program.cs` 以最近一章给出的完整文件为准（第 2、23、25、26、27、28、29、30、34、36、40 章有改动）。
