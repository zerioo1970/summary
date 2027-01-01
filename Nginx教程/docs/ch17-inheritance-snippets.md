# 第 17 章 继承的陷阱和配置复用

> 配置高级第 3 章。

## 这一章解决什么问题

第 5 章学过继承：外层写了，里层没写就沿用。按这个理解，你在 server 里写了两条安全相关的响应头，又在 `location /assets/` 里加了一条缓存头，期望 `/assets/` 的响应有三个头。实际上**只剩一个**，外层的两个不见了，`nginx -t` 不报错，日志也什么都不说。

同样的事会发生在 `proxy_set_header` 上：在某个 location 里多加一个请求头，`include proxy_params` 带来的四个头一起消失，程序又开始看到 127.0.0.1。

这一章把这个规则实测清楚，再用 `snippets` 目录把要重复写的配置做成片段，每个需要的地方 `include` 一次。

## 开始之前

- 第 5 章 5.4 节学过继承；第 12 章用过 `include proxy_params`；第 15 章练习 1 用过 `add_header ... always`。
- 本章在 `web`（第 14 章的 HTTPS 版）和 `api`（第 12 章）两个站点上做。文件在仓库 [`code/ch17/`](../code/ch17/)。
- **本章的起点**：17.1 节用 `code/ch17/` 里的 `web.conf` **整个替换** `web` 站点。这个文件是在第 14 章的版本上加安全响应头，所以第 16 章加的跳转规则（旧网址对照表、`/price.aspx`、`/promo` 等）、第 15 章练习里加的 `X-Request-Id` 都不在里面了。后面各章都从这个版本继续。需要保留跳转规则的话，照第 16 章把那几段再加进去，效果不受影响。
- 实测时 `--interface 192.168.1.20` 模拟 Windows 电脑，**你做的时候去掉它**（你的服务器上没有这个地址，照抄会失败），`remoteIp` 会显示服务器自己的 `192.168.1.50`。
- 本章用一个 shell 函数 `H` 只看关心的几个响应头。在服务器上执行一次：

  ```bash
  ubuntu@web01:~$ H(){ curl -s -D - -o /dev/null --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 "https://www.price.test$1" | grep -iE '^(HTTP|x-frame|x-content|referrer|cache-control)'; }
  ```

  `H(){ ...; }` 定义一个叫 `H` 的 shell 函数，`$1` 代表调用时写在 `H` 后面的第一个参数，所以 `H /assets/` 就是访问 `https://www.price.test/assets/`（README"提示符和测试用的写法"有说明）。`-D -` 把响应头打印出来，`-o /dev/null` 丢掉内容。用的是普通 GET，不用 `curl -I`（第 15 章练习 1 发现 PriceApi 不接受 HEAD）。

- **怎样改配置**：正文里说"`web` 站点改成……""加上……"时，两种做法任选：①`sudo nano -l /etc/nginx/sites-available/web` 照着正文改；②把仓库 `code/ch17/web.conf`（改好的完整文件）放到 `D:\nginx-study\ch17\`，上传后覆盖：`scp ch17\web.conf ubuntu@192.168.1.50:~/`，再 `cp /etc/nginx/sites-available/web ~/nginx-backup/web.$(date +%Y%m%d-%H%M)` 备份、`sudo cp ~/web.conf /etc/nginx/sites-available/web`。两种做法之后都是 `sudo nginx -t && sudo systemctl reload nginx`。

本章 3 个新概念：**数组型指令"整组替换"的规则**、**proxy_set_header 的同一个陷阱**、**snippets 复用配置**。

---

## 17.1 add_header：里层一写，外层全丢

### 白话定义

`root`、`index` 这类指令一次只有一个值，里层写了就替换外层，你在第 5 章已经见过。`add_header` 不一样：它可以写很多条，每条加一个响应头，合起来是"一组"。nginx 对这一组的继承规则是：

> **当前这一层一条 `add_header` 都没写，才继承外层的那一组；只要写了一条，外层的整组都不要了。**

nginx 官方文档对 `add_header` 的说明里写着同样的规则。`proxy_set_header` 也是这样（17.2 节）。

### 🖼 图解

```mermaid
graph TB
    A["server 层<br/>add_header X-Frame-Options<br/>add_header X-Content-Type-Options"] --> B["location /<br/>自己没写 add_header<br/>→ 继承外层两个头"]
    A --> C["location /assets/<br/>自己写了 add_header Cache-Control<br/>→ 只有 Cache-Control，外层两个丢了"]
```

### 💻 动手：先做错

**步骤 1**：先认识要用的三个安全响应头：

| 响应头 | 作用 |
|---|---|
| `X-Frame-Options: SAMEORIGIN` | 不允许别的网站用 `<iframe>` 把你的页面嵌进去（防止"点击劫持"） |
| `X-Content-Type-Options: nosniff` | 浏览器严格按 `Content-Type` 处理文件，不自己猜类型 |
| `Referrer-Policy: strict-origin-when-cross-origin` | 从你的网站点链接到别的网站时，只告诉对方来源域名，不带完整网址（网址里可能有产品编号等信息） |

**步骤 2**：在 `web` 站点 443 的 server 里加两条，在 `location /assets/` 里加一条缓存头（仓库 [`code/ch17/web-wrong.conf`](../code/ch17/web-wrong.conf)，下面只列改动）：

```nginx
    root /var/www/web;
    index index.html;

    # 安全相关的响应头，写在 server 层，希望所有请求都带上
    add_header X-Frame-Options SAMEORIGIN always;
    add_header X-Content-Type-Options nosniff always;
```

```nginx
    location /assets/ {
        try_files $uri =404;
        add_header Cache-Control "public, max-age=31536000, immutable";   # 打包文件名带内容指纹，可以缓存一年
    }
```

`Cache-Control` 的含义第 21 章细讲，这里只需要知道它是一个响应头。

**步骤 3**：检查、reload，看三个网址的响应头（实测）：

```bash
ubuntu@web01:~$ H /
HTTP/2 200 
x-frame-options: SAMEORIGIN
x-content-type-options: nosniff
ubuntu@web01:~$ H /assets/index-M61W-sng.css
HTTP/2 200 
cache-control: public, max-age=31536000, immutable
ubuntu@web01:~$ H /api/products
HTTP/2 200 
x-frame-options: SAMEORIGIN
x-content-type-options: nosniff
```

### 🔍 拆解运行结果

| 请求 | 进的 location | 这一层有没有 add_header | 结果 |
|---|---|---|---|
| `/` | `location /` | 没有 | 继承 server 层的两个 ✅ |
| `/assets/...css` | `location /assets/` | 有一条 | **只有自己那一条**，安全头丢了 ❌ |
| `/api/products` | `location /api/` | 没有 | 继承 server 层的两个 ✅ |

这个错误很隐蔽：首页检查是好的，只有某些路径缺头。安全扫描工具报出"缺少 X-Frame-Options"时，你去看首页却一切正常。

### 和 IIS 对照

IIS 的"HTTP 响应标头"在子目录里添加一条时，父级的标头**仍然有效**，是合并的。nginx 不合并，这是从 IIS 转过来最容易想当然的地方。

### 什么时候外层写 add_header 没问题

整个网站所有 location 都**没有**自己的 `add_header` 时，写在 server 层就够了。一旦某个 location 要加自己的头，就要按 17.3 节的方法处理。

---

## 17.2 proxy_set_header：同一个陷阱

### 💻 动手

**步骤 1**：有人觉得每个 location 都写 `include proxy_params` 太啰嗦，把它挪到 server 层，然后在 `/api/whoami` 里多加一个请求编号（仓库 [`code/ch17/api-wrong.conf`](../code/ch17/api-wrong.conf)）：

```nginx
# /etc/nginx/sites-available/api：错误示范，location 里加了一条 proxy_set_header（第 17 章）
server {
    listen 80;
    listen [::]:80;

    server_name api.price.test;

    include proxy_params;                       # 写在 server 层，以为所有 location 都会带上

    location / {
        proxy_pass http://127.0.0.1:5080;
    }

    location /api/whoami {
        proxy_pass http://127.0.0.1:5080;
        proxy_set_header X-Request-Id $request_id;   # 只想多加一个头
    }
}
```

**步骤 2**：备份原来的 `api`，覆盖、检查、reload，然后访问 whoami（实测）：

```bash
ubuntu@web01:~$ curl -s --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/whoami
{"instance":"1","remoteIp":"127.0.0.1","scheme":"http","host":"127.0.0.1:5080","xForwardedFor":""}
```

和第 12 章 12.1 节"只有 proxy_pass"时一模一样：`proxy_params` 的四个头全没了。

**步骤 3**：在 `/api/whoami` 里也写上 `include proxy_params;`：

```nginx
    location /api/whoami {
        proxy_pass http://127.0.0.1:5080;
        include proxy_params;
        proxy_set_header X-Request-Id $request_id;
    }
```

reload 后（实测）：

```bash
ubuntu@web01:~$ curl -s --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/whoami
{"instance":"1","remoteIp":"192.168.1.20","scheme":"http","host":"api.price.test","xForwardedFor":""}
```

恢复正常。做完用备份恢复 `api` 站点。

### 🔍 哪些指令是这样

| 类型 | 例子 | 里层写了以后 |
|---|---|---|
| 单值指令 | `root`、`index`、`client_max_body_size`、`proxy_read_timeout` | 替换外层的值，其他指令不受影响 |
| 可以写多条、合成一组的指令 | `add_header`、`proxy_set_header` | **整组替换**，外层写的全部失效 |
| 同样规则的其他常用指令 | `allow`/`deny`（第 18 章）、`error_page`（第 19 章）、`access_log`（第 20 章） | 里层写了一条，外层写的同类规则全部不再生效。比如 server 里写了 `deny 10.0.0.0/8;`，某个 location 里又写了 `allow 192.168.1.0/24; deny all;`，这个 location 只按自己的两条判断 |

判断方法：同一层能写好几条、每条加一项的，就要小心。不确定时，用 `curl` 实际看一下效果。

> nginx 官方较新的版本（1.29 系列）加了一个 `add_header_inherit` 指令，可以让里层的 `add_header` 和外层的合并，而不是整组替换。本教程用的 Ubuntu 26.04 自带 1.28.3，没有这个指令（实测 `nginx -t` 报 `unknown directive "add_header_inherit"`），所以仍用 17.3 节的片段做法。

```mermaid
graph TB
    A["server 层<br/>include proxy_params（4 个头）"] --> B["location /<br/>自己没写 proxy_set_header"]
    A --> C["location /api/whoami<br/>自己写了 1 条 X-Request-Id"]
    B --> D["继承外层<br/>转发时带 4 个头"]
    C --> E["外层整组作废<br/>只带 X-Request-Id 这 1 个"]
```

### 什么时候可以把 proxy_params 放在 server 层

server 里所有转发的 location 都不写自己的 `proxy_set_header`。只要有一个 location 要多加或修改请求头，就在每个转发的 location 里各写一次 `include proxy_params;`，最不容易出错。本教程一直是这样写的。

---

## 17.3 snippets：写一次，到处 include

### 白话定义

`/etc/nginx/snippets/` 是 Ubuntu 准备好的目录（第 4 章看过），专门放**配置片段**：几行指令存成一个文件，需要的地方 `include snippets/文件名;`。`proxy_params` 也是这样一个片段，只是放在了 `/etc/nginx` 下。

用它解决 17.1 节的问题：安全头写成一个片段，server 层 include 一次；自己写了 `add_header` 的 location 里再 include 一次。改安全头时只改片段这一个文件。

```mermaid
graph TB
    A["snippets/security-headers.conf<br/>三条 add_header"] --> B["server 层<br/>include 一次"]
    A --> C["location /assets/<br/>自己的 Cache-Control<br/>再 include 一次"]
    B --> D["其他 location<br/>继承 server 层的三个头"]
    C --> E["这里四个头都有"]
```

### 💻 动手

**步骤 1**：新建片段（仓库 [`code/ch17/snippets/security-headers.conf`](../code/ch17/snippets/security-headers.conf)）：

```nginx
# /etc/nginx/snippets/security-headers.conf：每个需要的地方 include 一次（第 17 章）
add_header X-Frame-Options SAMEORIGIN always;           # 不允许别的网站用 iframe 嵌入本站页面
add_header X-Content-Type-Options nosniff always;       # 浏览器严格按 Content-Type 处理，不自己猜
add_header Referrer-Policy strict-origin-when-cross-origin always;   # 跳到别的网站时只带域名，不带完整网址
```

`always`：404、500 等错误响应也加上这些头（第 15 章练习 1）。

上传到服务器，再放进 `snippets`：

```powershell
PS D:\nginx-study> scp ch17\snippets\security-headers.conf ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ sudo cp ~/security-headers.conf /etc/nginx/snippets/
```

**步骤 2**：`web` 站点改成（仓库 [`code/ch17/web.conf`](../code/ch17/web.conf)，下面只列改动）：

```nginx
    # 安全相关的响应头：server 层 include 一次，自己写了 add_header 的 location 里再 include 一次
    include snippets/security-headers.conf;
```

```nginx
    location /assets/ {
        try_files $uri =404;
        add_header Cache-Control "public, max-age=31536000, immutable";   # 打包文件名带内容指纹，可以缓存一年
        include snippets/security-headers.conf;                           # 这里写了 add_header，外层的不再继承，要再拼一次
    }
```

**步骤 3**：检查、reload（实测）：

```bash
ubuntu@web01:~$ H /
HTTP/2 200 
x-frame-options: SAMEORIGIN
x-content-type-options: nosniff
referrer-policy: strict-origin-when-cross-origin
ubuntu@web01:~$ H /assets/index-M61W-sng.css
HTTP/2 200 
cache-control: public, max-age=31536000, immutable
x-frame-options: SAMEORIGIN
x-content-type-options: nosniff
referrer-policy: strict-origin-when-cross-origin
```

两处都有完整的头了。以后要加第四个安全头，只改 `security-headers.conf`，所有 include 它的地方一起生效。

### 🔍 片段文件的规则

| 规则 | 原因 |
|---|---|
| 片段里只写指令，不写 `server { }` | 它被拼进哪里，就属于哪一层（第 5 章 5.3 节） |
| 片段里的指令必须能用在 include 它的那一层 | 否则报 `not allowed here`，见下面"改坏一处" |
| 文件名带 `.conf` 结尾 | 只是习惯，`include` 不看扩展名。但别放进 `conf.d/`，那里的 `.conf` 会被自动读进 `http` 层 |

### 改坏一处试试（1）：片段文件名写错

实测：

```text
2026/12/11 07:23:32 [emerg] 77#77: open() "/etc/nginx/snippets/security-header.conf" failed (2: No such file or directory) in /etc/nginx/sites-enabled/web:27
```

报错指出的是 include 那一行所在的文件和行号。

### 改坏一处试试（2）：片段里的指令不能用在这一层

片段 `bad.conf` 里写了 `server_name x.price.test;`，在 location 里 include 它，实测：

```text
2026/12/11 07:23:32 [emerg] 80#80: "server_name" directive is not allowed here in /etc/nginx/snippets/bad.conf:1
```

这次报错指向的是片段文件自己的行号。看到报错路径在 `snippets/` 下，就去查是哪里 include 了它。

### 什么时候不该做成片段

| 情况 | 原因 |
|---|---|
| 只有一个地方用 | 直接写在那里，排查时不用来回翻文件 |
| 片段里又 include 别的片段，一层套一层 | 很难看出最终生效的是什么。真要排查时用 `sudo nginx -T` 看展开后的全文（第 6 章） |

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| 单值指令的继承 | 公司规定上班时间 9 点，部门改成 8 点半，只改了上班时间，其他规定照旧 |
| add_header 整组替换 | 公司发了一张"入职必带物品清单"三项，部门自己发一张只写了一项的清单，员工只带那一项，公司清单作废 |
| snippets | 把公司那张清单印成标准表格，部门发清单时直接把标准表格订在后面 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 某些路径缺少 server 层写的响应头（实测 `/assets/` 只剩 `cache-control`） | 那个 location 里写了自己的 `add_header`，外层整组失效 | 用片段，在那个 location 里再 include 一次 |
| 某个接口里程序又看到 127.0.0.1，Host 也错了（实测） | 那个 location 里写了 `proxy_set_header`，外层的 `proxy_params` 失效 | 每个转发的 location 都写 `include proxy_params;` |
| 安全头在 404、500 页面上没有 | `add_header` 默认只对 200、3xx 等状态码生效 | 加 `always` |
| `open() "/etc/nginx/snippets/xxx" failed (2: No such file or directory)`（实测） | 片段文件名写错或没放进去 | `ls /etc/nginx/snippets/` 核对 |
| 报错指向 `snippets/xxx.conf:1`，`not allowed here`（实测） | 片段里有不能用在当前层的指令 | 片段只放能用在 include 它的那一层的指令 |
| 用 `curl -I` 检查接口的响应头，看不到 | HEAD 请求被 PriceApi 返回 405，再叠加上一条 | 用 `curl -s -D - -o /dev/null` 发 GET |

---

## 🎯 动手练习

**练习 1：给 api 站点做一个 proxy 片段**

在 `snippets/` 里建 `proxy-priceapi.conf`，内容包括 `proxy_pass http://127.0.0.1:5080;`、`include proxy_params;` 和 `proxy_set_header X-Request-Id $request_id;`。改造 `api` 站点：`location /` 和 `location /api/whoami` 都只写一行 `include snippets/proxy-priceapi.conf;`。

验收标准：

- `curl -s --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/whoami` 里 `host` 是 `api.price.test`；
- 执行 `sudo nginx -T 2>/dev/null | grep -c 'proxy_pass http://127.0.0.1:5080;'`（数一数完整配置里有几行这样的 `proxy_pass`），说出结果里每一处来自哪个文件；片段被两个 location 用到，为什么只数到它一次。

**练习 2：找出被吞掉的头**

在 `www.price.test` 的 `location /api/` 里加一条 `add_header X-Api yes always;`，不做别的修改。

验收标准：先**预测** `/api/products` 的响应头里有哪些（只看 `x-frame`、`x-content`、`referrer`、`x-api`），再用 `curl` 验证；然后修正，让四个头都出现。

卡住了看文末参考答案。

---

## 📌 一句话总结

add_header、proxy_set_header 里层一写外层整组作废，重复的配置做成片段处处 include。

## 下一章

下一章做访问控制：只允许公司内网访问后台、给页面加用户名密码、防止接口被刷。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：片段里放 location 层能用的指令。`proxy_pass` 也能放进片段，因为它就是 location 里的一条指令。

```nginx
# /etc/nginx/snippets/proxy-priceapi.conf：转给 PriceApi 的标准写法（第 17 章练习 1）
proxy_pass http://127.0.0.1:5080;
include proxy_params;
proxy_set_header X-Request-Id $request_id;
```

`api` 站点：

```nginx
# /etc/nginx/sites-available/api：用片段转发（第 17 章练习 1）
server {
    listen 80;
    listen [::]:80;

    server_name api.price.test;

    location / {
        include snippets/proxy-priceapi.conf;
    }

    location /api/whoami {
        include snippets/proxy-priceapi.conf;
    }
}
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -s --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/whoami
{"instance":"1","remoteIp":"192.168.1.20","scheme":"http","host":"api.price.test","xForwardedFor":""}
ubuntu@web01:~$ sudo nginx -T 2>/dev/null | grep -c 'proxy_pass http://127.0.0.1:5080;'
```

实测输出 `2`：一处是 `web` 站点里直接写的 `proxy_pass`，一处是片段文件。`nginx -T` 把每个文件的内容只打印一次，所以片段虽然被两个 location 使用，在输出里只出现一次；nginx 在内存里会为两个 location 各展开一份。文件在 [`code/ch17/answers/`](../code/ch17/answers/)。

### 练习 2

预测：`location /api/` 里有了自己的 `add_header`，外层（server 层 include 的安全头）全部失效，只剩 `x-api: yes`。

```bash
ubuntu@web01:~$ curl -s -D - -o /dev/null --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 https://www.price.test/api/products | grep -iE '^(HTTP|x-frame|x-content|referrer|x-api)'
HTTP/2 200 
x-api: yes
```

实测输出，和预测一致。

修正：在 `location /api/` 里也 include 片段：

```nginx
    location /api/ {
        proxy_pass http://127.0.0.1:5080;
        include proxy_params;
        add_header X-Api yes always;
        include snippets/security-headers.conf;
    }
```

reload 后再执行同一条命令（实测）：

```text
HTTP/2 200 
x-api: yes
x-frame-options: SAMEORIGIN
x-content-type-options: nosniff
referrer-policy: strict-origin-when-cross-origin
```
