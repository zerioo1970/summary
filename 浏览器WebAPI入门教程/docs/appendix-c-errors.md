# 附录 C 常见报错对照

本附录收集正文各章实测得到的报错原文（Chromium 151 的英文提示），按出现的位置分类。遇到报错时，先按 F12 打开 Console 看红字，复制一部分原文到本页搜索（`Ctrl+F`）。

> 开发者工具里，未被捕获的错误前面会显示 `Uncaught`，Promise 里未被处理的错误显示 `Uncaught (in promise)`，本附录省略这些前缀。中文版浏览器的报错文字可能不同，下面列出的是英文原文。

## C.1 找不到元素、变量

| 报错原文 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `TypeError: Cannot read properties of null (reading 'textContent')` | 对 `null` 读属性：`querySelector` 没找到元素（选择器写错，或脚本运行太早） | 检查选择器；脚本用 `type="module"`；必须有的元素用 `mustFind` | 3、6 |
| `TypeError: Cannot set properties of null (setting 'textContent')` | 对 `null` 写属性，原因同上 | 同上 | 1、6 |
| `TypeError: Cannot read properties of null (reading 'addEventListener')` | 按钮没找到 | 同上 | 6 |
| `TypeError: Cannot read properties of undefined (reading 'textContent')` | 下标越界（`list[5]`）、对象没有这个属性、`find` 没找到 | 检查下标和 id 类型（dataset 是字符串） | 5、16 |
| `ReferenceError: xxx is not defined` | 变量或函数不存在：拼错；模块里的变量在 Console 里访问不到；HTML 里 `onclick="f()"` 调用模块里的函数 | 改正拼写；在模块里用 `addEventListener` | 1、3、13 |
| `TypeError: document.querySeletor is not a function` | 方法名拼错 | 改正拼写（区分大小写） | 1 |
| `TypeError: ....map is not a function` | 对 NodeList 用 map；或者对 Promise 用 map（漏了 await） | `Array.from(列表)`；加上 `await` | 5、24 |
| `SyntaxError: Failed to execute 'querySelector' on 'Document': '#1001' is not a valid selector.` | 选择器本身写错（id 以数字开头、只写了一个点） | 改选择器；或用 `[id="1001"]` | 4 |
| `SyntaxError: Invalid left-hand side in assignment` | `?.` 写在赋值号左边 | 先 `if (元素 !== null)` 再赋值 | 6 |
| `InvalidCharacterError: ... The token provided ('a b') contains HTML space characters` | `classList.add('a b')` | `classList.add('a', 'b')` | 8 |
| `InvalidCharacterError: Failed to execute 'createElement' on 'Document': The tag name provided ('<tr>') is not a valid name.` | createElement 的参数带了尖括号 | `createElement('tr')` | 10 |

## C.2 脚本和模块加载

| 报错原文 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `Failed to load resource: the server responded with a status of 404 (Not Found)` | 文件路径写错；单页应用里用了相对路径 | 检查 `src`、`href`；写以 `/` 开头的路径 | 3、36 |
| `Access to script at 'file:///...' from origin 'null' has been blocked by CORS policy` | 双击打开页面，模块不能从 `file://` 加载 | 通过 `http://localhost:5080/...` 打开 | 3 |
| `SyntaxError: Unexpected reserved word` | 在没有 `async` 的函数里用了 `await` | 函数前加 `async` | 21 |
| `SyntaxError: The requested module '/js/api.js' does not provide an export named 'Api'` | import 的名字不对（大小写），或者没有 export | 名字一致；定义处加 `export` | 31 |
| `TypeError: Failed to fetch dynamically imported module: .../js/api` | import 路径错，或漏了 `.js` | 写完整路径和扩展名 | 31 |
| `Failed to load module script: Expected a JavaScript-or-Wasm module script but the server responded with a MIME type of "text/html"` | 请求 js 文件拿到的是 HTML（单页应用回退规则接管了 js 文件） | 回退规则加 `:nonfile` | 36 |

## C.3 fetch 和 JSON

| 报错原文 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `TypeError: Failed to fetch` | 网络错误：网站没开、端口错、断网；或被 CORS 拦截 | 确认网站运行；看 Console 里有没有 CORS 的红字 | 25、30 |
| `Failed to load resource: net::ERR_CONNECTION_REFUSED` | 这个地址上没有网站在运行 | 启动网站；检查端口 | 25 |
| `SyntaxError: Failed to execute 'json' on 'Response': Unexpected end of JSON input` | 响应体是空的（404、204）还去解析 JSON | 先判断 `response.ok`；204 不读响应体 | 24、25、27 |
| `SyntaxError: Unexpected token '<', "<!-- ..."... is not valid JSON` | 拿到的是 HTML 页面（地址错、被重定向） | 看 Network 里这个请求的状态码和内容 | 25 |
| `SyntaxError: Unexpected token 'S', "System.Inv"... is not valid JSON` | 500 时后端返回了纯文字的异常信息 | 先判断 `response.ok`；看后端日志 | 25 |
| `TypeError: Failed to execute 'json' on 'Response': body stream already read` | 同一个响应读了两次 | 读一次存进变量 | 24 |
| `SyntaxError: Expected property name or '}' in JSON at position 1 (line 1 column 2)` | JSON 里用了单引号，或者 localStorage 里的数据被改坏 | 用 `JSON.stringify` 生成；读 localStorage 用 try / catch（`loadJson`） | 23、33 |
| `SyntaxError: Expected double-quoted property name in JSON at position 9 (line 1 column 10)` | JSON 最后多了一个逗号 | 去掉多余的逗号 | 23 |
| `SyntaxError: "undefined" is not valid JSON` | `JSON.parse(undefined)` | 先判断要解析的是不是字符串 | 33 |
| `AbortError: signal is aborted without reason` | 请求被 `controller.abort()` 取消了（通常是正常的） | catch 里判断 `error.name === 'AbortError'` 时不提示 | 29 |
| `TimeoutError: signal timed out` | 超过了 `AbortSignal.timeout` 设定的时间 | 提示用户超时；检查后端为什么慢 | 29 |
| `rows is not iterable` | 对 Promise 用了 `for...of`（漏了 await） | 加上 `await` | 21 |

## C.4 后端返回的状态码

| 状态码 | 常见原因（本教程） | 怎么改 | 章 |
|---|---|---|---|
| 400，`errors: { ... }`（`application/problem+json`） | 后端校验失败 | 按 errors 显示到对应字段 | 27 |
| 400，`Failed to read parameter "ProductInput input" from the request body as JSON.` | 请求体不是合法 JSON；body 忘了 `JSON.stringify` | `body: JSON.stringify(对象)` | 27 |
| 400，`Missing content-type boundary.` | 上传时手动写了 `Content-Type: multipart/form-data` | 去掉 Content-Type | 28 |
| 400，`Required parameter "IFormFile file" was not provided from form file.` | 上传的字段名和后端参数名不一致 | 两边都叫 `file` | 28 |
| 400（`minPrice=abc`） | 查询参数转不成后端要的类型 | 前端用 `type="number"`；提交前检查 | 26 |
| 401 | 没登录，或 cookie 没带上（跨域请求默认不带） | 先登录；尽量同源 | 34 |
| 404 | 地址错；数据不存在或已被删除；单页应用刷新子地址 | 检查地址；提示「已被删除」并刷新；配置 `MapFallbackToFile` | 23、25、36、39 |
| 405 Method Not Allowed | 这个地址不支持这个方法（例如只写了 MapGet） | 检查 method 和后端的 Map 方法 | 23 |
| 415 Unsupported Media Type | 发 JSON 时没写 `Content-Type: application/json` | 加上请求头 | 27 |
| 500，`contains anti-forgery metadata, but a middleware was not found that supports anti-forgery` | 接收表单或文件的接口没有 `.DisableAntiforgery()` | 练习环境加 `.DisableAntiforgery()` | 28 |
| 500，`System.InvalidOperationException: ...` | 后端代码抛了异常 | 看网站控制台窗口或响应内容里的异常信息 | 25 |

## C.5 跨域（CORS）

| 报错原文（节选） | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `has been blocked by CORS policy: No 'Access-Control-Allow-Origin' header is present on the requested resource.` | 后端没有放行这个来源 | 后端 `AddCors` + `WithOrigins(页面的来源)` + `UseCors()` | 30 |
| `Response to preflight request doesn't pass access control check` | 预检请求没有通过（PUT、DELETE、JSON 的 POST 会先发 OPTIONS） | 同上，并允许相应的方法 | 30 |
| `Request header field content-type is not allowed by Access-Control-Allow-Headers in preflight response.` | 没有允许 Content-Type 请求头 | `AllowAnyHeader()` | 30 |
| `The value of the 'Access-Control-Allow-Credentials' header in the response is '' which must be 'true' when the request's credentials mode is 'include'.` | 跨域请求要带 cookie，后端没有允许 | 后端 `AllowCredentials()`；或者改成同源 | 34 |

## C.6 存储、history 和其他

| 报错原文 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `QuotaExceededError: Failed to execute 'setItem' on 'Storage': Setting the value of 'big' exceeded the quota.` | localStorage 超出容量（约 5 MB） | 不要存大数据；用 try / catch 包住 | 32 |
| `SecurityError: Failed to execute 'pushState' on 'History': A history state object with URL '...' cannot be created in a document with origin '...'` | pushState 的地址和当前页不同源 | 只能改成同源地址 | 36 |
| `TypeError: Failed to construct 'URL': Invalid URL` | `new URL('/api/...')` 相对地址缺基准 | `new URL('/api/...', location.origin)` | 26 |
| `TypeError: form.reset is not a function` | 表单里有 `id="reset"`（或 name）的控件，遮住了表单的方法 | 不要用 `reset`、`submit` 等做控件的 id / name | 38 |
| `NotAllowedError: Failed to execute 'writeText' on 'Clipboard': Write permission denied.` | 没有剪贴板权限（不是用户操作触发、或非安全来源） | 在点击监听里调用；用 https 或 localhost | 附录 A |
| `NotFoundError: Requested device not found` | getUserMedia 时没有摄像头 | 检查设备；提示用户 | 附录 A |

## C.7 编译错误（C#）

| 报错原文 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `error CS8803: Top-level statements must precede namespace and type declarations.` | `record` 写在了其他语句前面 | 把 record 放到 Program.cs 最后 | 23 |

## C.8 没有报错，但是不对

这一类最难查，因为 Console 是干净的。

| 现象 | 常见原因 | 章 |
|---|---|---|
| 按钮没反应 | 事件名拼错（`'clik'`）；登记时写成了 `fn()`；脚本中途报错停止了 | 13 |
| 页面一闪，结果没出来，地址栏多了 `?keyword=` | 表单默认提交，没有 `preventDefault` | 17 |
| 数字计算变成拼接（`'30781'`） | `textContent`、`value`、`dataset`、localStorage 读出来都是字符串 | 5、9、32 |
| 存的 `false` 读出来当成了真 | localStorage 里是字符串 `'false'` | 32 |
| 显示的是之前的查询结果 | 旧请求比新请求晚回来，没有取消 | 29 |
| 改了 HTML 刷新后没变化 | 文件没保存；网站没在运行；浏览器缓存 | 2、3 |
| 用户输入的 `<b>` 变成了加粗 | 用了 innerHTML 显示用户输入（XSS 风险） | 7 |
| 循环删除只删了一半 | 在动态列表（getElementsByClassName）上边遍历边删 | 10 |
| 中文变成乱码 | 文件存成了 ANSI / GBK，而 meta 写的是 utf-8 | 1 |
