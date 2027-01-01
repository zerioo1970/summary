# 第 19 章 自定义错误页和维护页

> 配置高级第 5 章，也是配置高级的最后一章。

## 这一章解决什么问题

到现在为止，出错时访问者看到的都是 nginx 自带的错误页：白底黑字的 `404 Not Found`，下面一行 `nginx/1.28.3 (Ubuntu)`。对普通用户来说既看不懂，也不知道下一步该干什么；对 React 页面来说更麻烦：接口出错时拿到的是一段 HTML，前端解析 JSON 直接报错。

还有一个上线时的常见需求：发布新版本、升级数据库要停一会儿，希望所有访问者看到"系统维护中，预计 30 分钟恢复"，而不是一堆报错。

这一章用 `error_page` 换掉默认错误页，给接口返回 JSON 格式的错误，再做一个**不用改配置、不用 reload** 的维护开关。顺带讲清楚 `if`：哪些用法是安全的，哪些会出你想不到的问题。

## 开始之前

- 第 17 章的 `web` 站点（带 `snippets/security-headers.conf`）是本章的起点。本章改好的文件是仓库 [`code/ch19/web.conf`](../code/ch19/web.conf)。
- 第 16 章用过 `if ($new_uri) { return 301 ...; }`，第 15 章学过变量。
- 测试函数（`-s` 已经包含在里面）：

  ```bash
  ubuntu@web01:~$ W(){ curl -s --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 "$@"; }
  ```

  `W(){ ...; }` 定义一个叫 `W` 的 shell 函数，把每次都要写的参数起个短名字；`"$@"` 代表调用时写在 `W` 后面的所有参数。关掉 ssh 窗口后函数就没了，下次登录要重新执行这一行（README"提示符和测试用的写法"有说明）。

- 实测时 `--interface 192.168.1.20` 模拟 Windows 电脑、`--interface 10.0.0.5` 模拟公司外面的电脑。**你做的时候去掉 `--interface 地址`**（你的服务器上没有这两个地址，照抄会失败，带 `-s` 时什么都不显示），日志里的来访 IP 会是服务器自己的 `192.168.1.50`。

- **怎样改配置**：正文里说"`web` 站点改成……""加上……"时，两种做法任选：①`sudo nano -l /etc/nginx/sites-available/web` 照着正文改；②把仓库 `code/ch19/web.conf`（改好的完整文件）放到 `D:\nginx-study\ch19\`，上传后覆盖：`scp ch19\web.conf ubuntu@192.168.1.50:~/`，再 `cp /etc/nginx/sites-available/web ~/nginx-backup/web.$(date +%Y%m%d-%H%M)` 备份、`sudo cp ~/web.conf /etc/nginx/sites-available/web`。两种做法之后都是 `sudo nginx -t && sudo systemctl reload nginx`。

本章 3 个新概念：**error_page 和 internal**、**命名 location 和维护开关**、**if 的安全用法**。

---

## 19.1 error_page：换掉默认错误页

### 白话定义

```nginx
error_page 状态码 [状态码 ...] 网址;
```

出现这些状态码时，nginx 不显示自带的错误页，而是**内部转去处理那个网址**，把它的内容作为响应，状态码保持不变（仍然是 404、503……）。

`internal;` 写在 location 里，表示这个 location 只能被 nginx 内部转过来，访问者直接访问它会得到 404。错误页放在这样的 location 里，就不会被人当普通页面打开。

### 💻 动手

**步骤 1**：错误页文件放在单独的目录 `/var/www/errors`。不放进 `/var/www/web`，是因为第 9 章发布 React 时会先清空那个目录。

`404.html`（仓库 [`code/ch19/errors/404.html`](../code/ch19/errors/404.html)）：

```html
<!-- /var/www/errors/404.html：找不到页面时显示（第 19 章） -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>页面不存在</title>
</head>
<body>
  <h1>页面不存在</h1>
  <p>您访问的地址不存在，可能已经更换。请回到 <a href="/">首页</a>。</p>
</body>
</html>
```

`maintenance.html`（仓库 [`code/ch19/errors/maintenance.html`](../code/ch19/errors/maintenance.html)）：

```html
<!-- /var/www/errors/maintenance.html：系统维护时显示（第 19 章） -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>系统维护中</title>
</head>
<body>
  <h1>系统维护中</h1>
  <p>系统正在升级，预计 30 分钟内恢复。给您带来不便，敬请谅解。</p>
</body>
</html>
```

把两个文件放在 Windows 的 `D:\nginx-study\ch19\errors\` 里，上传到服务器家目录：

```powershell
PS D:\nginx-study> scp ch19\errors\404.html ch19\errors\maintenance.html ubuntu@192.168.1.50:~/
```

再放到 `/var/www/errors`：

```bash
ubuntu@web01:~$ sudo mkdir -p /var/www/errors
ubuntu@web01:~$ sudo cp ~/404.html ~/maintenance.html /var/www/errors/
ubuntu@web01:~$ ls /var/www/errors
404.html  maintenance.html
```

**步骤 2**：在 `web` 站点 443 的 server 里，`root`、`index` 下面加（完整文件见 [`code/ch19/web.conf`](../code/ch19/web.conf)，维护相关的几行 19.2 节讲）：

```nginx
    error_page 404 /404.html;                  # 404 时显示自己的 404 页

    location = /404.html {
        root /var/www/errors;
        internal;                              # 只能由 error_page 内部使用，外面直接访问是 404
    }
```

**步骤 3**：检查、reload，测试（实测）：

```bash
ubuntu@web01:~$ W -w '%{http_code}\n' https://www.price.test/assets/nothing.js | grep -E '<h1>|^[0-9]'
  <h1>页面不存在</h1>
404
ubuntu@web01:~$ W -o /dev/null -w '%{http_code}\n' https://www.price.test/404.html
404
```

| 请求 | 结果 | 说明 |
|---|---|---|
| `/assets/nothing.js` | 显示自己的"页面不存在"，状态码仍是 404 | `location /assets/` 的 `try_files $uri =404` 产生 404，`error_page` 换上了自己的页面 |
| `/404.html` | 404（这次显示的也是自己的 404 页） | `internal` 不允许直接访问 |

React 的页面路由（比如 `/products/9`）走的是 `/index.html` 回退，状态码是 200，不会出现这个 404 页。没有这个产品时显示什么，由 React 自己决定。

### 💻 动手：接口出错时返回 JSON

React 页面调用 `/api/...`，PriceApi 停了时，nginx 返回 502 的 HTML 页面，前端拿到会报第 13 章那个 `Unexpected token '<'`。让 `/api/` 出错时返回 JSON：

```nginx
    location /api/ {
        proxy_pass http://127.0.0.1:5080;       # nginx 和 .NET 之间仍是 http，只在服务器内部
        include proxy_params;                   # 其中的 X-Forwarded-Proto 会告诉程序"访问者用的是 https"
        error_page 502 504 = @api_down;         # 后端出问题时，给前端一个 JSON，而不是 HTML 错误页
    }

    # 命名 location：@ 开头，只能被 error_page、try_files 等内部跳转使用
    location @api_down {
        default_type application/json;
        return 502 '{"error":"服务暂时不可用，请稍后再试"}';
    }
```

| 写法 | 含义 |
|---|---|
| `@api_down` | **命名 location**：名字以 `@` 开头，没有对应的网址，外面根本访问不到，只能被内部跳转使用 |
| `error_page 502 504 = @api_down` | 中间的 `=` 表示"状态码以目标返回的为准"。这里目标自己 `return 502`，所以最终是 502 |

停掉 PriceApi 后测试（实测）：

```bash
ubuntu@web01:~$ sudo systemctl stop priceapi
ubuntu@web01:~$ W -D - https://www.price.test/api/products | grep -iE '^HTTP|content-type|error'
HTTP/2 502 
content-type: application/json
x-content-type-options: nosniff
{"error":"服务暂时不可用，请稍后再试"}
ubuntu@web01:~$ sudo systemctl start priceapi
```

前端的 `fetchProducts` 看到 `response.ok` 为 false，按第 13 章的代码显示"读取失败：接口返回 502"，不会再出现 JSON 解析错误。

注意 `error_page` 只处理 **nginx 自己产生的**错误（连不上后端的 502、超时的 504）。PriceApi 自己返回的 404、500 会原样转给前端（第 13 章练习 2 里 `/api/products/9` 的 404 就是 PriceApi 返回的）。

### 改坏一处试试：错误页本身不存在

把 `/var/www/errors/404.html` 改名，再访问 `/assets/nothing.js`（实测）：

```text
<center><h1>404 Not Found</h1></center>
<hr><center>nginx/1.28.3 (Ubuntu)</center>
404
```

nginx 转去处理 `/404.html` 时又是 404，它不会无限循环，而是放弃自定义页面，显示自带的 404 页。看到自带错误页又出现了，先检查错误页文件还在不在。

### 什么时候不该自定义错误页

| 情况 | 原因 |
|---|---|
| 接口是给别的程序调用的，对方按状态码处理 | 状态码对就行，内容随意；但不要用 `error_page 404 =200` 之类的写法把错误伪装成成功 |
| 想用 `error_page 404 =200 /index.html` 代替第 9 章的 `try_files` | 能用，但 `try_files` 更直观。两种混用时很难看出一个 404 到底是怎么来的 |

---

## 19.2 维护开关：touch 一个文件就进入维护

### 白话定义

`if (-f 文件) { ... }` 判断文件是否存在。nginx 对**每个请求**都会判断一次，所以只要创建或删除这个文件，就能立即进入或退出维护状态，**不用改配置，不用 reload**。

### 🖼 图解

```mermaid
graph TB
    A["请求到达 443"] --> B{"/var/www/errors/maintenance.on<br/>存在吗"}
    B -->|"不存在"| C["正常处理"]
    B -->|"存在"| D["return 503"]
    D --> E["error_page 503 @maintenance<br/>显示维护页 + Retry-After"]
```

### 💻 动手

**步骤 1**：在 `web` 站点 443 的 server 里加（就在 `root`、`index` 下面）：

```nginx
    # 维护开关：这个文件存在，就对所有请求返回 503（不需要 reload，touch 或 rm 这个文件即可）
    if (-f /var/www/errors/maintenance.on) {
        return 503;
    }

    error_page 503 @maintenance;               # 503 时显示维护页。用命名 location，原因见本节"改坏一处试试"

    location @maintenance {
        root /var/www/errors;
        rewrite ^ /maintenance.html break;     # 不管原来访问的是什么，都读 maintenance.html
        add_header Retry-After 1800 always;    # 告诉客户端和搜索引擎：30 分钟后再来
        include snippets/security-headers.conf;   # 这里写了 add_header，server 层的安全头不再继承（第 17 章），再 include 一次
    }
```

| 写法 | 含义 |
|---|---|
| `rewrite ^ /maintenance.html break;` | `^` 对任何路径都成立；改写成 `/maintenance.html`，`break` 表示就在这个 location 里读文件（第 16 章） |
| `Retry-After 1800` | 1800 秒后再试。搜索引擎看到 503 加这个头，就知道是临时维护，不会把网站从结果里删掉 |
| `include snippets/security-headers.conf;` | 第 17 章的规则：这个 location 自己写了 `add_header`，server 层 include 的三个安全头就不继承了，所以这里再 include 一次 |

**步骤 2**：检查、reload。然后进入维护（实测）：

```bash
ubuntu@web01:~$ sudo touch /var/www/errors/maintenance.on
ubuntu@web01:~$ W -D - https://www.price.test/products/2 | grep -iE '^HTTP|retry-after|<h1>'
HTTP/2 503 
retry-after: 1800
  <h1>系统维护中</h1>
ubuntu@web01:~$ W -s -o /dev/null -w '%{http_code}\n' https://www.price.test/api/products
503
```

页面和接口都是 503。浏览器里看到的是：

![维护页](images/ch19-维护页.png)

*图 19-1：进入维护状态后访问 `https://www.price.test/`（无头浏览器实测截图）。*

**步骤 3**：维护完成，退出维护（实测）：

```bash
ubuntu@web01:~$ sudo rm /var/www/errors/maintenance.on
ubuntu@web01:~$ W -o /dev/null -w '%{http_code}\n' https://www.price.test/products/2
200
```

发布流程可以写成：`touch` → 停 PriceApi、换文件、启动 → 验证 → `rm`。

### 改坏一处试试：维护页显示不出来

第一次写的时候，很自然会照着 19.1 节的 404 页写：

```nginx
    error_page 503 /maintenance.html;

    location = /maintenance.html {
        root /var/www/errors;
        internal;
        add_header Retry-After 1800 always;
    }
```

（仓库 [`code/ch19/web-wrong.conf`](../code/ch19/web-wrong.conf)）进入维护后访问（实测）：

```bash
ubuntu@web01:~$ W -D - https://www.price.test/products/2 | grep -iE '^HTTP|retry-after|<h1>'
HTTP/2 503 
<center><h1>503 Service Temporarily Unavailable</h1></center>
```

显示的是 nginx 自带的 503 页，没有 `Retry-After`，错误日志里也什么都没有。原因：

1. 请求进来，server 层的 `if` 发现文件存在，`return 503`；
2. `error_page` 内部转去处理 `/maintenance.html`；
3. 转去一个**网址**时，nginx 会从头再走一遍，server 层的 `if` 又执行一次，又是 503；
4. nginx 不会让错误页再次触发错误页，于是放弃，显示自带页面。

改成**命名 location**（`@maintenance`）就没问题了：转去命名 location 时直接进入那个 location，不会再执行 server 层的 `if`。

```mermaid
graph TB
    A["server 层的 if<br/>return 503"] --> B{"error_page 503<br/>后面写的是"}
    B -->|"网址 /maintenance.html"| C["从头再处理一遍<br/>server 层的 if 又执行"]
    B -->|"命名 location @maintenance"| D["直接进入 @maintenance<br/>不再经过 server 层"]
    C --> E["又是 503<br/>只能显示 nginx 自带页面"]
    D --> F["读 maintenance.html<br/>带 Retry-After"]
```

把这一章加的东西放在一起，维护开关打开时，一个请求在 443 的 server 里是这样走的：

```mermaid
graph TB
    A["请求到达 443 的 server"] --> B{"maintenance.on<br/>存在吗"}
    B -->|"存在"| C["return 503<br/>转 @maintenance 显示维护页"]
    B -->|"不存在"| D["按第 8 章规则挑 location<br/>/api/、/assets/、/"]
    D --> E{"处理结果"}
    E -->|"404"| F["error_page 404<br/>显示 /404.html"]
    E -->|"502 / 504（接口）"| G["error_page 转 @api_down<br/>返回 JSON"]
```

正常的 200 没画出来：`E` 处是 200 时直接返回。

### 什么时候不该用这个维护开关

| 情况 | 原因 |
|---|---|
| 维护期间你自己要先测一下新版本 | 你也被挡在外面了。练习 1 解决这个问题 |
| 只是更新 React 的 dist | 复制文件只要几秒，不需要维护页；第 22 章介绍不中断的发布方法 |

---

## 19.3 if：哪些能用，哪些不能用

### 白话定义

nginx 的 `if` 看起来像编程语言里的 if，其实不是：它只能判断一个条件（没有 `and`、`or`、`else`），而且放在 location 里时，会让 nginx 把这一段当成一个特殊的小 location 来处理，里面没写的东西就不执行了。nginx 官方的说法是：在 location 里使用 `if` 时，唯一 100% 安全的是在里面写 `return` 或者 `rewrite ... last`。

### 能用的写法（本教程都用过）

| 写法 | 例子 |
|---|---|
| `if` 里只写 `return` | 第 16 章 `if ($new_uri) { return 301 ...; }`；本章的维护开关 |
| **server 层**的 `if` 里只写 `set` | 给变量赋值，后面再用（本章练习 1 的答案就是这样）。写在 server 层、location 外面，不会出现下面说的"小 location"问题 |

可用的条件：

| 条件 | 含义 |
|---|---|
| `if ($变量)` | 变量不为空，也不是 `0` |
| `if ($变量 = 值)`、`if ($变量 != 值)` | 等于、不等于 |
| `if ($变量 ~ 正则)`、`~*` | 符合正则（区分 / 不区分大小写） |
| `if (-f 文件)`、`if (!-f 文件)` | 文件存在 / 不存在；`-d` 是目录 |

### 💻 动手：一个看起来没问题的 if

想在访问时带 `?debug=1` 就多返回一个调试头，于是在 `location /` 里写：

```nginx
    location / {
        if ($arg_debug) {
            add_header X-Debug on;
        }
        try_files $uri $uri/ /index.html;
    }
```

`nginx -t` 通过。测试（实测）：

```bash
ubuntu@web01:~$ W -o /dev/null -w '%{http_code}\n' https://www.price.test/about
200
ubuntu@web01:~$ W -D - -o /dev/null "https://www.price.test/about?debug=1" | grep -iE '^HTTP|x-debug'
HTTP/2 404 
```

不带参数一切正常；带上 `?debug=1`，页面变成了 404，调试头也没有。

### 🔍 拆解

条件成立时，nginx 进入 `if` 那个"小 location"，里面只有 `add_header`，**没有 `try_files`**，于是按普通的方式去找 `/var/www/web/about` 这个文件，找不到就 404（404 不在 `add_header` 默认生效的状态码里，所以头也没了）。

这种问题只在条件成立时出现，平时测试很难发现。规则：**location 里的 `if` 只写 `return`**。需要"条件成立时加个头"，用第 15 章的 `map` 算出头的值，空值时 `add_header` 自动不发：

```nginx
map $arg_debug $debug_header {
    default "";
    ~.      on;          # 有任意内容就是 on
}
```

```nginx
    location / {
        add_header X-Debug $debug_header;
        try_files $uri $uri/ /index.html;
    }
```

实测：`/index.html?debug=1` 的响应里有 `x-debug: on`，不带参数时没有这个头。但 `/about?debug=1` 仍然没有：`try_files` 退回 `/index.html` 时，参数没有一起带过去，`$arg_debug` 变成了空的。另外这个 location 里写了 `add_header`，server 层的安全头按第 17 章的规则又丢了，要再 include 一次片段。一个"小小的调试开关"牵出这么多规则，这正是 nginx 配置里不建议放业务逻辑的原因。

### 什么时候不该用 if

| 需求 | 用什么 |
|---|---|
| 按条件给变量取值 | `map`（第 15 章） |
| 按网址分开处理 | `location`（第 8 章） |
| 按 IP 拒绝 | `allow`/`deny`（第 18 章） |
| 文件不存在时用另一个 | `try_files`（第 8 章） |

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| error_page | 店门口的"暂停服务"牌子：不是让顾客看见后厨乱成一团，而是挂一块写清楚原因和下一步的牌子 |
| internal | 员工通道，只有店里的人能走，顾客推不开 |
| 维护开关 | 门口挂一块"今日盘点"牌子就关门，摘下牌子就营业，不用重新装修 |
| 命名 location | 内部电话分机，没有对外号码，只有总机能转过去 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 进入维护后显示的是 nginx 自带的 503 页，没有 Retry-After，日志也没有记录（实测） | `error_page 503` 转向的是网址，server 层的 `if` 再次执行又返回 503 | `error_page 503 @maintenance;` 用命名 location |
| 带某个参数时页面变成 404，自定义的头也没出现（实测） | location 里的 `if` 里没有 `try_files`，条件成立时只执行 `if` 里的内容 | location 里的 `if` 只写 `return`；按条件加头用 `map` |
| 前端报 `Unexpected token '<'`，接口其实是 502 | nginx 返回了 HTML 错误页 | 给 `/api/` 配 `error_page 502 504 = @api_down;` 返回 JSON |
| 自定义错误页能被直接打开、被搜索引擎收录 | 错误页的 location 没写 `internal` | 加 `internal;` |
| 发布 React 后自定义错误页没了 | 错误页放在了 `/var/www/web` 里，发布时被清空 | 放到 `/var/www/errors` 这样单独的目录 |
| `error_page` 对 PriceApi 返回的 500 不起作用 | 默认只处理 nginx 自己产生的错误 | 一般正是我们想要的；确实要拦截后端的错误码时，查 `proxy_intercept_errors` 指令 |

---

## 🎯 动手练习

**练习 1：维护期间公司内网照常访问**

维护时，公司内网（192.168.1.0/24）仍然能正常访问，用来测试新版本；外面看到维护页。

提示：`if` 不能写两个条件。先用第 15 章的方法写一个 `map`，算出变量 `$maint_bypass`（内网是 `office`，其余是空）。再用 `if` 按文件把 `$maint` 设成 `1`，最后把两个变量拼起来判断。

验收标准：

- 维护开关打开时，`W --interface 192.168.1.20 -o /dev/null -w '%{http_code}\n' https://www.price.test/` 是 `200`；
- 从 `10.0.0.5` 访问是 `503`；
- 关掉开关后两边都是 `200`。

（`--interface` 要求服务器上有这两个地址，实测环境里有。在你自己的环境里去掉 `--interface`：用 Windows 电脑访问是内网，用手机流量访问是外网。**注意**：在服务器上执行 `W` 时，来访 IP 是服务器自己的 `192.168.1.50`，也在 `192.168.1.0/24` 里，所以在服务器上测永远是"内网"，看不到 503。要看外网效果，用手机，或者临时把 map 里的网段换成一个不包含 `192.168.1.` 的。）

**练习 2：给 docs.price.test 加 404 页**

给 `docs.price.test`（第 18 章的 `price` 站点）也用上 `/var/www/errors/404.html`。

验收标准：`curl -s -H "Host: docs.price.test" http://192.168.1.50/nothing | grep '<h1>'` 显示 `<h1>页面不存在</h1>`，状态码是 404。

卡住了看文末参考答案。

---

## 📌 一句话总结

error_page 换上自己的错误页，维护开关用 if 加命名 location，location 里的 if 只写 return。

## 下一章

配置高级到这里结束。下一章进入第七部分"运维"：读懂 nginx 的日志，按 403、404、413、502、504 一步步排查。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：`if` 只能判断一个条件，就把两个条件拼成一个字符串再判断。`$maint` 是 `1`、`$maint_bypass` 是空时，拼起来是 `1`，这时才返回 503。

`web` 站点文件最上面（`server` 外面）加：

```nginx
# 内网访问时绕过维护（第 19 章练习 1）
map $remote_addr $maint_bypass {
    default          "";
    ~^192\.168\.1\.  office;          # 不要用 1，原因见下面的表
}
```

443 的 server 里，把维护开关那段换成：

```nginx
    set $maint "";
    if (-f /var/www/errors/maintenance.on) {
        set $maint 1;
    }
    set $maint_check "${maint}${maint_bypass}";   # if 的条件里只能写一个变量，先拼好；变量紧挨着时用 {} 分开
    if ($maint_check = 1) {                    # 维护中，并且不是内网
        return 503;
    }
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ sudo touch /var/www/errors/maintenance.on
ubuntu@web01:~$ W --interface 192.168.1.20 -o /dev/null -w '%{http_code}\n' https://www.price.test/
200
ubuntu@web01:~$ W --interface 10.0.0.5 -o /dev/null -w '%{http_code}\n' https://www.price.test/
503
ubuntu@web01:~$ sudo rm /var/www/errors/maintenance.on
ubuntu@web01:~$ W --interface 192.168.1.20 -o /dev/null -w '%{http_code}\n' https://www.price.test/
200
ubuntu@web01:~$ W --interface 10.0.0.5 -o /dev/null -w '%{http_code}\n' https://www.price.test/
200
```

实测输出。四种情况拼出来的 `$maint_check`：

| 情况 | `$maint` | `$maint_bypass` | `$maint_check` | 结果 |
|---|---|---|---|---|
| 维护中、内网 | `1` | `office` | `1office` | 正常 |
| 维护中、外网 | `1` | 空 | `1` | 503 |
| 不维护、内网 | 空 | `office` | `office` | 正常 |
| 不维护、外网 | 空 | 空 | 空 | 正常 |

写的过程中实测踩到的三个坑：

| 写法 | 结果 |
|---|---|
| `if ($maint$maint_bypass = 1)` | `nginx -t` 报 `unknown "maint$maint_bypass" variable`：两个变量紧挨着，nginx 把它们读成了一个名字 |
| `if (${maint}${maint_bypass} = 1)` | 报 `unknown "{maint}${maint_bypass}" variable`：`if` 的条件左边只能是一个变量，不能拼接，所以要先 `set` |
| map 里内网的值写成 `1` 而不是 `office` | 不维护时，内网拼出来是空 + `1` = `1`，**内网反而被挡在外面**（实测 503） |

完整文件 [`code/ch19/answers/web-office-bypass.conf`](../code/ch19/answers/web-office-bypass.conf)。

这个练习也说明了为什么能不用 `if` 就不用：一个看似简单的"并且"，要绕好几步，还容易漏想一种情况。

### 练习 2

思路：和 19.1 节一样，`error_page` 和一个 `internal` 的 location。

在 `price` 站点的 server 里加：

```nginx
    error_page 404 /404.html;
    location = /404.html {
        root /var/www/errors;
        internal;
    }
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -s -w '%{http_code}\n' -H "Host: docs.price.test" http://192.168.1.50/nothing | grep -E '<h1>|^[0-9]'
  <h1>页面不存在</h1>
404
```

同一个错误页文件可以给多个网站用。
