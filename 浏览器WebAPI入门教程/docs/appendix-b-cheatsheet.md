# 附录 B 常用 API 速查表

第 1–40 章用到的 API，按功能分类，一行一个。「章」列是详细讲解所在的章节。

## B.1 找元素

| 写法 | 作用 | 章 |
|---|---|---|
| `document.querySelector('选择器')` | 找第一个，找不到返回 `null` | 4 |
| `document.querySelectorAll('选择器')` | 找全部，返回静态 NodeList，找不到是空列表 | 5 |
| `元素.querySelector(...)` | 只在这个元素里面找 | 4 |
| `document.getElementById('id')` | 按 id 找，参数不带 `#` | 4 |
| `Array.from(列表)` | NodeList 转数组，才能用 map / filter | 5 |
| `元素.closest('选择器')` | 从自己开始往上找最近的符合条件的 | 11 |
| `元素.parentElement` / `children` | 上级 / 下一层的所有元素 | 11 |
| `firstElementChild` / `lastElementChild` | 第一个 / 最后一个子元素 | 11 |
| `previousElementSibling` / `nextElementSibling` | 前一个 / 后一个兄弟元素 | 11 |
| `表单.elements.名字` | 按 name 拿到表单里的控件 | 18 |

常用选择器：`#id`、`.class`、`标签`、`[属性="值"]`、`A B`（里面的）、`A > B`（下一层）、`AB`（同时满足）、`A, B`（或者）。

## B.2 改内容、样式、属性

| 写法 | 作用 | 章 |
|---|---|---|
| `元素.textContent = 文字` | 改成纯文字，外部数据一律用它 | 7 |
| `元素.innerHTML = HTML` | 当成 HTML 解析，只用于自己写死的内容 | 7 |
| `元素.classList.add / remove / toggle / contains` | 加、去掉、切换、判断 class | 8 |
| `元素.classList.toggle('x', 条件)` | 条件为真加上，为假去掉 | 8 |
| `元素.style.fontSize = '20px'` | 行内样式，驼峰写法，带单位 | 8 |
| `getComputedStyle(元素).color` | 读最终样式 | 8 |
| `元素.hidden = true / false` | 隐藏 / 显示 | 8 |
| `元素.getAttribute / setAttribute` | 读写 HTML 属性（原样文字） | 9 |
| `input.value` / `checkbox.checked` / `button.disabled` | DOM 属性，当前值 | 9 |
| `元素.dataset.productId` | 读写 `data-product-id`，值是字符串 | 9 |
| `元素.focus()` | 让元素获得焦点 | 39 |

## B.3 建元素、删元素

| 写法 | 作用 | 章 |
|---|---|---|
| `document.createElement('tr')` | 建一个元素，此时不在页面上 | 10 |
| `父.append(a, b, '文字')` / `prepend` | 放到最后 / 最前；字符串当纯文字 | 10 |
| `元素.before(a)` / `after(a)` | 放到这个元素前面 / 后面 | 10 |
| `元素.remove()` | 删除 | 10 |
| `父.replaceChildren(...新元素数组)` | 整体替换；不传参数是清空 | 10、12 |
| `元素.cloneNode(true)` | 复制（不带事件监听） | 10 |

## B.4 事件

| 写法 | 作用 | 章 |
|---|---|---|
| `元素.addEventListener('click', 函数)` | 登记监听，函数不加括号 | 13 |
| `元素.removeEventListener('click', 同一个函数)` | 取消监听 | 13 |
| `addEventListener(类型, 函数, { once: true })` | 只运行一次 | 13 |
| `addEventListener(类型, 函数, { capture: true })` | 在捕获阶段运行 | 15 |
| `event.target` / `event.currentTarget` | 实际点到的 / 登记监听的元素 | 13、15 |
| `event.key` / `event.isComposing` | 按的键 / 是否在用输入法选字 | 14 |
| `event.ctrlKey` / `shiftKey` / `altKey` | 是否按住了这些键 | 13 |
| `event.preventDefault()` | 阻止默认行为（表单提交、链接跳转） | 17 |
| `event.stopPropagation()` | 阻止冒泡，会让上级的监听收不到，尽量不用 | 17 |
| `元素.click()` | 用代码模拟一次点击 | 15 |
| `表单.requestSubmit()` | 用代码提交表单，会触发校验和 submit | 26 |

常用事件：`click`、`input`（每次变化）、`change`（改完）、`keydown`、`focus` / `blur`（不冒泡）、`focusin` / `focusout`（冒泡）、`submit`、`DOMContentLoaded`、`load`、`hashchange`、`popstate`。

## B.5 表单

| 写法 | 作用 | 章 |
|---|---|---|
| `new FormData(表单)` | 读出所有带 name、未禁用的控件，值是字符串 | 18 |
| `data.get / getAll / has / append` | 取一个 / 取同名全部 / 是否有 / 追加 | 18、28 |
| `Object.fromEntries(data)` | 转成普通对象（同名只留最后一个） | 18 |
| `required` / `min` / `max` / `maxlength` / `pattern` | 浏览器自带校验 | 18 |
| `表单.checkValidity()` / `控件.reportValidity()` | 检查 / 检查并提示 | 18 |
| `控件.setCustomValidity('提示')` | 自定义错误，`''` 表示清除 | 18 |
| `表单.reset()` | 恢复成 HTML 里的初始值 | 18 |
| `input.files[0]` | 用户选的文件（File 对象：name、size、type） | 28 |
| `URL.createObjectURL(文件)` | 生成临时地址，用于预览 | 28 |

## B.6 定时器和异步

| 写法 | 作用 | 章 |
|---|---|---|
| `const id = setTimeout(函数, 毫秒)` / `clearTimeout(id)` | 延后运行一次 / 取消 | 20 |
| `const id = setInterval(函数, 毫秒)` / `clearInterval(id)` | 重复运行 / 停止 | 20 |
| `new Promise((resolve, reject) => { ... })` | 自己创建 Promise | 21 |
| `promise.then(函数).catch(函数)` | 登记成功 / 失败时做什么 | 21 |
| `async function` / `await promise` | 等结果，失败时抛错 | 21 |
| `try { } catch (error) { } finally { }` | 捕获错误；finally 一定运行 | 21 |
| 防抖：`clearTimeout(timer); timer = setTimeout(fn, 300);` | 停下来一段时间才执行 | 22 |

## B.7 网络请求

| 写法 | 作用 | 章 |
|---|---|---|
| `const response = await fetch('/api/...')` | GET 请求，地址以 `/` 开头 | 24 |
| `response.ok` / `status` / `headers.get('名称')` | 是否 2xx / 状态码 / 响应头 | 24 |
| `await response.json()` / `text()` / `blob()` | 读响应体（只能读一次） | 24 |
| `fetch(地址, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(对象) })` | 提交 JSON | 27 |
| `fetch(地址, { method: 'POST', body: formData })` | 上传文件，不写 Content-Type | 28 |
| `fetch(地址, { method: 'DELETE' })` | 删除，成功通常是 204，不读响应体 | 27 |
| `new URLSearchParams({ ... })` / `set` / `toString()` | 拼查询字符串，自动编码 | 26 |
| `new URL('/api/...', location.origin)` / `url.searchParams` | 组合地址 | 26 |
| `const c = new AbortController(); fetch(地址, { signal: c.signal }); c.abort();` | 取消请求，抛 AbortError | 29 |
| `AbortSignal.timeout(毫秒)` | 超时，抛 TimeoutError | 29 |
| `AbortSignal.any([信号1, 信号2])` | 任何一个触发就中止 | 29 |
| `api(地址, { method, body, timeout, signal })` | 本教程的共用函数（`wwwroot\js\api.js`） | 31 |

两类错误：网络错误 fetch 抛 `TypeError: Failed to fetch`；HTTP 错误（404、500）不抛错，要判断 `response.ok`（第 25 章）。

## B.8 存储

| 写法 | 作用 | 章 |
|---|---|---|
| `localStorage.setItem / getItem / removeItem / clear` | 一直保留；按来源隔离；只能存字符串 | 32 |
| `sessionStorage.*` | 同上，只在这个标签页有效 | 32 |
| `JSON.stringify(对象)` / `JSON.parse(字符串)` | 对象 ↔ 字符串；parse 坏数据会抛错 | 33 |
| `{ ...默认值, ...读出的值 }` | 合并，后面的覆盖前面的 | 33 |
| `saveJson(键, 对象)` / `loadJson(键, 默认值)` | 本教程的共用函数（`wwwroot\js\storage.js`） | 33 |
| `document.cookie = '名=值; max-age=秒; path=/'` | JS 写 cookie，每次一个 | 34 |
| `document.cookie` | 读出 JS 能看到的 cookie（不含 HttpOnly 的） | 34 |

## B.9 网址和导航

| 写法 | 作用 | 章 |
|---|---|---|
| `location.href / origin / pathname / search / hash` | 当前网址的各部分 | 35 |
| `new URLSearchParams(location.search).get('id')` | 读网址里的参数（自动解码） | 35 |
| `location.assign(地址)` / `location.href = 地址` | 跳转，可后退 | 35 |
| `location.replace(地址)` | 跳转，替换当前记录，不可后退 | 35 |
| `location.reload()` | 重新加载 | 35 |
| `history.pushState(null, '', 地址)` | 改地址不加载，新增记录 | 36 |
| `history.replaceState(null, '', 地址)` | 改地址不加载，替换记录 | 36 |
| `history.back()` / `forward()` / `length` | 后退 / 前进 / 记录条数 | 35、36 |
| `window.addEventListener('popstate', ...)` | 后退、前进时触发（pushState 不触发） | 36 |

## B.10 调试和其他

| 写法 | 作用 | 章 |
|---|---|---|
| `console.log / table / warn / error` | 输出到 Console | 2 |
| `debugger;` | 开发者工具打开时在这里暂停 | 19 |
| F12 → Elements / Console / Sources / Network / Application | 看 DOM / 输出和试代码 / 断点 / 请求 / 存储 | 2、19、23、32 |
| `alert('…')` / `confirm('…')` | 提示框 / 确认框（返回 true / false） | 1、27 |
| `<script type="module" src="app.js">` | 模块脚本：DOM 建好才运行，变量不全局 | 3 |
| `export function f()` / `import { f } from '/js/x.js'` | 模块之间共享，路径写完整含 `.js` | 31 |
| `数字.toLocaleString('zh-CN')` | 千分位格式 | 9 |

## B.11 后端（Program.cs）

| 写法 | 作用 | 章 |
|---|---|---|
| `app.UseDefaultFiles(); app.UseStaticFiles();` | 提供 wwwroot 下的页面，前者在前 | 2 |
| `app.MapGet / MapPost / MapPut / MapDelete("/api/...", 处理函数)` | 定义接口 | 23、27 |
| `(string? keyword, decimal? minPrice)` | 从查询字符串取参数 | 26 |
| `(ProductInput input)` | 从 JSON 请求体取数据 | 27 |
| `(IFormFile file)` + `.DisableAntiforgery()` | 接收上传的文件 | 28 |
| `Results.Ok / Created / NoContent / NotFound / ValidationProblem / Unauthorized` | 200 / 201 / 204 / 404 / 400（带 errors） / 401 | 23、27、34 |
| `builder.Services.AddCors(...)` + `app.UseCors()` | 跨域放行 | 30 |
| `context.Response.Cookies.Append(名, 值, new CookieOptions { HttpOnly = true })` | 写 HttpOnly cookie | 34 |
| `app.MapFallbackToFile("/ch36/{*path:nonfile}", "ch36/index.html")` | 单页应用刷新不 404 | 36 |
