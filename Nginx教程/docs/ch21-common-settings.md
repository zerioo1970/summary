# 第 21 章 常用设置：上传大小、超时、压缩、缓存

> 第七部分"运维"的第 2 章。

## 这一章解决什么问题

nginx 的默认设置对"放一个小网站"足够，真正上线后，下面几件事几乎都会遇到：

- 用户上传一个 5 MB 的价格表，返回 413；
- 导出一份大报表要 2 分钟，浏览器等到第 60 秒就收到 504；
- React 打包出来的 JS 有 250 KB，手机网络下打开很慢；
- 用户的浏览器缓存了旧版本，发布后看到的还是旧页面；
- 安全扫描报告说"响应头暴露了 nginx 版本号"。

这一章逐个调整。每个设置都先看默认值下的问题，再改，再验证。

## 开始之前

- 第 20 章的 `web` 站点（单独的访问日志、`detail` 格式）正在运行。本章改好的文件在仓库 [`code/ch21/`](../code/ch21/)。
- 第 20 章已经见过 413 和 504 的现象和错误日志。
- 测试函数：

  ```bash
  ubuntu@web01:~$ W(){ curl -s --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 "$@"; }
  ubuntu@web01:~$ E(){ W -D - -o /dev/null "$@" | grep -iE '^(HTTP|cache-control|etag|last-modified|server|content-encoding|vary|content-length)'; }
  ubuntu@web01:~$ head -c 2000000 /dev/zero > /tmp/2mb.bin
  ubuntu@web01:~$ head -c 40000000 /dev/zero > /tmp/40mb.bin
  ```

  `W(){ ...; }` 定义一个叫 `W` 的 shell 函数（`E` 在 `W` 的基础上再用 `grep` 只留下几种响应头），把每次都要写的参数起个短名字；`"$@"` 代表调用时写在 `W` 后面的所有参数。关掉 ssh 窗口后函数就没了，下次登录要重新执行这一行（README"提示符和测试用的写法"有说明）。

  后两行生成两个测试用的文件：`head -c 2000000 /dev/zero` 取 2000000 个字节的 0，`>` 写进 `/tmp/2mb.bin`，也就是一个约 2 MB 的文件，用来模拟上传。

- **怎样改配置**：正文里说"`web` 站点改成……""加上……"时，两种做法任选：①`sudo nano -l /etc/nginx/sites-available/web` 照着正文改；②把仓库 `code/ch21/web.conf`（改好的完整文件）放到 `D:\nginx-study\ch21\`，上传后覆盖：`scp ch21\web.conf ubuntu@192.168.1.50:~/`，再 `cp /etc/nginx/sites-available/web ~/nginx-backup/web.$(date +%Y%m%d-%H%M)` 备份、`sudo cp ~/web.conf /etc/nginx/sites-available/web`。两种做法之后都是 `sudo nginx -t && sudo systemctl reload nginx`。

本章 3 个新概念：**请求大小和超时的限制**、**gzip 压缩**、**浏览器缓存（Cache-Control、ETag、304）**。

---

## 21.1 请求大小和超时

### 白话定义

| 指令 | 默认值 | 超出时 | 管什么 |
|---|---|---|---|
| `client_max_body_size` | `1m` | 413 | 访问者发来的请求内容（上传的文件、提交的表单）最大多少 |
| `proxy_read_timeout` | `60s` | 504 | nginx 等后端回答，最多等多久（准确地说，是两次收到数据之间最多隔多久） |
| `proxy_connect_timeout` | `60s` | 504 | nginx 连接后端最多等多久。后端在同一台机器上时，连接是瞬间的，一般不用调 |

这些都是单值指令，可以写在 `http`、`server`、`location`。**写在需要的那个 location 里**：只有上传接口需要大文件，只有导出接口需要长时间等待，其他地方保持默认，限制越紧越安全。

### 💻 动手：上传大小

**步骤 1**：默认 1 MB，上传 2 MB（实测）：

```bash
ubuntu@web01:~$ W -w '%{http_code}\n' --data-binary @/tmp/2mb.bin https://www.price.test/api/upload | grep -E '<h1>|^[0-9]'
<center><h1>413 Request Entity Too Large</h1></center>
413
```

**步骤 2**：给上传接口单独一个 location。在 `web` 站点 443 的 server 里，`location /api/` 前面加（仓库 [`code/ch21/web.conf`](../code/ch21/web.conf)）：

```nginx
    # 上传接口单独放宽大小限制，其他地方仍是默认的 1 MB
    location = /api/upload {
        client_max_body_size 50m;
        proxy_pass http://127.0.0.1:5080;
        include proxy_params;
        error_page 502 504 = @api_down;         # 精确匹配的 location 不会继承 /api/ 里的设置，要再写一次
    }
```

`location = /api/upload` 和 `location /api/` 是两个并排的 location，请求进了前者就不会再用后者的设置。所以第 19 章写在 `/api/` 里的 `error_page 502 504 = @api_down;` 要在这里再写一次，否则上传时后端出问题，前端拿到的是 HTML 错误页而不是 JSON。

检查、reload（实测）：

```bash
ubuntu@web01:~$ W -w ' %{http_code}\n' --data-binary @/tmp/2mb.bin https://www.price.test/api/upload
{"bytes":2000000} 200
ubuntu@web01:~$ W -o /dev/null -w '%{http_code}\n' --data-binary @/tmp/2mb.bin https://www.price.test/api/products
413
```

上传接口放宽了，别的接口仍然拒绝 2 MB 的请求。

**步骤 3**：再上传 40 MB（没超过 nginx 的 50 MB）（实测）：

```bash
ubuntu@web01:~$ W -w ' %{http_code}\n' --data-binary @/tmp/40mb.bin https://www.price.test/api/upload
 413
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/www.access.log
192.168.1.50 - - [11/Dec/2026:07:36:40 +0000] "POST /api/upload HTTP/2.0" 413 0 "-" "curl/8.18.0" host=www.price.test rid=41151c16e0e918cde3496a73dea8d733 rt=0.067 urt=0.022 ust=413
```

还是 413，但这次 `ust=413`：是**后端**拒绝的（第 20 章的日志格式立刻说明了这一点）。PriceApi 的日志（实测）：

```text
fail: Microsoft.AspNetCore.Server.Kestrel[13]
      Microsoft.AspNetCore.Server.Kestrel.Core.BadHttpRequestException: Request body too large. The max request body size is 30000000 bytes.
```

### 🔍 拆解：两层限制

```mermaid
graph TB
    A["上传 40 MB"] --> B{"nginx<br/>client_max_body_size 50m"}
    B -->|"没超"| C{"Kestrel<br/>默认 30000000 字节"}
    C -->|"超了"| D["Kestrel 返回 413"]
```

请求要经过 nginx 和 Kestrel 两道门，**两边都要放宽**。Kestrel 的默认上限是 30000000 字节（约 28.6 MB）。在 `Program.cs` 的 `var app = builder.Build();` 之前加一行（仓库 [`code/ch21/PriceApi/Program.cs`](../code/ch21/PriceApi/Program.cs)）：

```csharp
// 允许最大 100 MB 的请求内容（Kestrel 默认 30000000 字节，约 28.6 MB）
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 100 * 1024 * 1024);
```

重新发布后，40 MB 实测返回 `{"bytes":40000000} 200`。

> 测试时也试过在 `appsettings.json` 里写 `"Kestrel": { "Limits": { "MaxRequestBodySize": 104857600 } }`，以及用环境变量 `Kestrel__Limits__MaxRequestBodySize`，在这个程序里实测都**没有生效**，仍然返回 413。所以这里用代码设置。

和 IIS 对照：IIS 上要同时改 `requestLimits maxAllowedContentLength`（IIS 这一层）和 Kestrel 的限制，道理一样，只是第一层从 IIS 换成了 nginx。

### 💻 动手：超时

第 20 章临时把 `proxy_read_timeout` 改成 3 秒，看到了 504（被 `@api_down` 换成了 502）。默认 60 秒下，5 秒的请求实测正常 200。

假设报表导出接口 `/api/slow` 最长要 2 分钟，给它单独放宽：

```nginx
    # 报表导出接口最长要 2 分钟，单独放宽超时
    location /api/slow {
        proxy_read_timeout 120s;                # 只有这个接口允许等 2 分钟
        proxy_pass http://127.0.0.1:5080;
        include proxy_params;
        error_page 502 504 = @api_down;
    }
```

放在 `location /api/` 前面（仓库 `code/ch21/web.conf` 里就在 `/api/upload` 下面）。`/api/slow` 比 `/api/` 长，按最长前缀它会被选中（第 8 章）。检查、reload 后测试（实测）：

```bash
ubuntu@web01:~$ W -o /dev/null -w '%{http_code} %{time_total}\n' "https://www.price.test/api/slow?seconds=5"
200 5.008084
```

`%{time_total}` 是这个请求总共用了几秒。

### 改坏一处试试：单位写错

第 5 章表格第 10 条：`client_max_body_size 50MB;` 报 `invalid value`，单位只能是 `k`、`m`、`g`。时间的单位是 `s`（秒）、`m`（分钟）、`ms`（毫秒），`proxy_read_timeout 2m;` 是 2 分钟。

### 什么时候不该调大

| 情况 | 原因 |
|---|---|
| 把 `client_max_body_size` 写在 `http` 层设成 `0`（不限制） | 任何人都可以往任何接口发几个 GB 的数据，占满硬盘和带宽 |
| 报表要跑 10 分钟，就把超时调成 10 分钟 | 用户的浏览器、中间的网络设备也有自己的超时，很可能先断。长任务应该改成"提交任务 → 后台处理 → 前端隔一会儿查一次结果" |

---

## 21.2 gzip 压缩

### 白话定义

浏览器请求时会带上 `Accept-Encoding: gzip`，表示"我能解压"。nginx 发送前用 gzip 压缩，响应头写 `Content-Encoding: gzip`，浏览器收到后解压。JS、CSS、JSON 这类文本一般能压到原来的三分之一左右。

### 💻 动手

**步骤 1**：`nginx.conf` 里写了 `gzip on;`，但看看实际效果（实测）：

```bash
ubuntu@web01:~$ grep -n gzip /etc/nginx/nginx.conf
47:	gzip on;
49:	# gzip_vary on;
50:	# gzip_proxied any;
51:	# gzip_comp_level 6;
52:	# gzip_buffers 16 8k;
53:	# gzip_http_version 1.1;
54:	# gzip_types text/plain text/css application/json application/javascript text/xml application/xml application/xml+rss text/javascript;
ubuntu@web01:~$ E -H 'Accept-Encoding: gzip' https://www.price.test/assets/index-CPfE80ey.js
HTTP/2 200 
content-length: 258824
```

（`E` 的过滤条件里有好几种头，这里和后面都只列出与当前话题有关的行，你看到的会多几行，比如 `server`、`etag`。）

没有 `content-encoding: gzip`，258824 字节原样发送。因为 `gzip_types` 被注释了，它的默认值只有 `text/html`，**只压缩 HTML，不压缩 JS、CSS、JSON**。

**步骤 2**：补全设置。不改 `nginx.conf`，放进 `conf.d`（仓库 [`code/ch21/gzip.conf`](../code/ch21/gzip.conf)）：

```nginx
# /etc/nginx/conf.d/gzip.conf：补全压缩设置（第 21 章）。nginx.conf 里已经有 gzip on;
gzip_types text/css application/javascript application/json image/svg+xml text/plain;   # text/html 总是会压缩，不用写
gzip_min_length 1024;      # 小于 1 KB 的不压缩，压缩省下的还不如多花的时间
gzip_comp_level 5;         # 1 最快、9 最小，5 是常用的折中
gzip_vary on;              # 响应里加 Vary: Accept-Encoding，让中间的缓存分别保存压缩版和未压缩版
gzip_proxied any;          # 经过 CDN 等代理转来的请求也压缩
```

上传并放进 `conf.d`：

```powershell
PS D:\nginx-study> scp ch21\gzip.conf ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ sudo cp ~/gzip.conf /etc/nginx/conf.d/
```

**步骤 3**：检查、reload，再看（实测）：

```bash
ubuntu@web01:~$ E -H 'Accept-Encoding: gzip' https://www.price.test/assets/index-CPfE80ey.js
HTTP/2 200 
vary: Accept-Encoding
content-encoding: gzip
ubuntu@web01:~$ W -o /dev/null -w '%{size_download}\n' --compressed https://www.price.test/assets/index-CPfE80ey.js
82376
ubuntu@web01:~$ W -o /dev/null -w '%{size_download}\n' https://www.price.test/assets/index-CPfE80ey.js
258824
```

`--compressed` 让 curl 像浏览器一样声明支持 gzip。实际传输从 258824 字节降到 82376 字节，约为原来的 32%。不声明支持的客户端仍然收到原样的文件。

`/api/products` 的 JSON 也压缩了（实测有 `content-encoding: gzip`）。只有 194 字节却也被压缩，是因为后端的响应头里没有 `Content-Length`。直接问 PriceApi 就能看到（实测）：

```bash
ubuntu@web01:~$ curl -s -D - -o /dev/null http://127.0.0.1:5080/api/products
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8
Date: Fri, 11 Dec 2026 07:36:41 GMT
Server: Kestrel
Transfer-Encoding: chunked
```

`Transfer-Encoding: chunked` 表示程序边生成边发送，事先不说总长度。`gzip_min_length` 要靠 `Content-Length` 判断大小，没有这个头就判断不了，只好压缩。首页 `index.html` 是 nginx 自己读的文件，知道只有 400 字节，实测没有压缩。

### 改坏一处试试：在 conf.d 里再写一次 gzip on

`gzip.conf` 里加一行 `gzip on;`，实测：

```text
2026/12/11 07:37:44 [emerg] 76#76: "gzip" directive is duplicate in /etc/nginx/conf.d/gzip.conf:7
```

`conf.d` 的文件被拼进 `nginx.conf` 的同一个 `http` 块，同一层里同一个单值指令只能写一次。往 `conf.d` 里加设置前，先 `grep` 一下 `nginx.conf` 里有没有写过。

### 什么时候不该压缩

| 情况 | 原因 |
|---|---|
| 图片（png、jpg）、视频、zip 文件 | 本身已经压缩过，再压缩几乎不变小，白费 CPU。所以 `gzip_types` 里只写文本类型 |
| 服务器 CPU 已经很紧张 | 压缩要花 CPU；可以把 `gzip_comp_level` 调低到 1–3 |

---

## 21.3 浏览器缓存

### 白话定义

浏览器会把下载过的文件存起来，下次能不能直接用、要不要再问服务器，由响应头决定：

| 响应头 | 含义 |
|---|---|
| `Cache-Control: public, max-age=31536000, immutable` | 一年之内直接用缓存，**不再问服务器** |
| `Cache-Control: no-cache` | 可以缓存，但每次用之前都要**问一下服务器**有没有变 |
| `ETag: "6b1ba22f-190"`、`Last-Modified` | 文件的"版本号"和修改时间，nginx 自动生成。浏览器"问一下"时把它带回来 |
| 状态码 `304 Not Modified` | 服务器回答"没变，用你缓存里的"，不再传内容 |

### 业务里的场景：React 的 dist 怎么缓存

| 文件 | 文件名变不变 | 怎样缓存 |
|---|---|---|
| `/assets/index-CPfE80ey.js` 等 | 内容一变，文件名就变（第 9 章） | 缓存一年。发布新版本时文件名变了，浏览器自然会去下载新文件 |
| `index.html` | 永远叫这个名字 | `no-cache`：每次都问。否则用户会一直用旧的 `index.html`，它引用的是旧的 JS 文件名 |

### 💻 动手

**步骤 1**：第 17 章已经给 `/assets/` 加了一年的缓存。现在给 `location /` 加上 `no-cache`（仓库 [`code/ch21/web.conf`](../code/ch21/web.conf)）：

```nginx
    location / {
        try_files $uri $uri/ /index.html;
        add_header Cache-Control "no-cache";                        # index.html 每次都要问服务器有没有新版本
        include snippets/security-headers.conf;                     # 写了 add_header，要再拼一次（第 17 章）
    }
```

**步骤 2**：检查、reload，看响应头（实测）：

```bash
ubuntu@web01:~$ E https://www.price.test/
HTTP/2 200 
server: nginx/1.28.3 (Ubuntu)
last-modified: Fri, 11 Dec 2026 07:11:43 GMT
etag: "6b1ba22f-190"
cache-control: no-cache
ubuntu@web01:~$ E https://www.price.test/assets/index-CPfE80ey.js
HTTP/2 200 
server: nginx/1.28.3 (Ubuntu)
last-modified: Fri, 11 Dec 2026 07:11:43 GMT
etag: "6b1ba22f-3f308"
cache-control: public, max-age=31536000, immutable
```

`/products/2` 走路由回退，返回的也是 `index.html`，实测同样是 `no-cache`。

**步骤 3**：模拟浏览器"问一下"：带上刚才的 ETag（实测）：

```bash
ubuntu@web01:~$ E -H 'If-None-Match: "6b1ba22f-190"' https://www.price.test/
HTTP/2 304 
server: nginx/1.28.3 (Ubuntu)
last-modified: Fri, 11 Dec 2026 07:11:43 GMT
etag: "6b1ba22f-190"
cache-control: no-cache
```

304：文件没变，不传内容。所以 `no-cache` 并不慢，每次只是一个很小的来回。发布新版本后 `index.html` 变了，ETag 也变，浏览器就拿到新的。

两种文件在浏览器第二次打开网站时的走法：

```mermaid
graph TB
    A["浏览器第二次打开网站"] --> B["index.html<br/>Cache-Control: no-cache"]
    A --> C["assets 里的 JS、CSS<br/>max-age=31536000, immutable"]
    B --> D{"带着 If-None-Match<br/>问服务器：变了吗"}
    D -->|"没变"| E["304，不传内容<br/>用本地那份"]
    D -->|"变了（发布了新版本）"| F["200，拿新的 index.html<br/>里面引用新的 JS 文件名"]
    C --> G["一年内直接用本地那份<br/>根本不问服务器"]
```

新版本的 JS 文件名不同（第 9 章：文件名按内容算出来），新的 `index.html` 引用的是新文件名，浏览器本地没有，自然会去下载。旧文件名的缓存不会被用到。

### 改坏一处试试：index.html 也缓存一年

如果把一年的缓存写在 server 层，`index.html` 也被缓存一年。发布新版本后，老用户的浏览器继续用旧的 `index.html`，加载旧的 JS 文件；第 9 章发布时又把旧 JS 删了，于是白屏，直到用户手动强制刷新。

> ⚠️ 本条是按缓存规则推断的，未在浏览器里实机验证。

### 什么时候不该缓存

| 情况 | 原因 |
|---|---|
| 接口返回的数据（`/api/...`） | 价格随时会变。PriceApi 没有发 `Cache-Control`，nginx 也不要替它加长时间缓存 |
| 文件名不带内容指纹的静态文件（比如 `/logo.png`） | 改了内容文件名不变，缓存一年就要等一年才能看到新图。用 `no-cache` 或较短的 `max-age` |

---

## 21.4 顺手做的事：隐藏版本号

nginx 的响应头和错误页都显示了版本号（实测）：

```text
server: nginx/1.28.3 (Ubuntu)
```

```html
<center><h1>405 Not Allowed</h1></center>
<hr><center>nginx/1.28.3 (Ubuntu)</center>
```

攻击者看到版本号，可以直接去查这个版本已知的漏洞。第 4 章看过，`nginx.conf` 里有一行 `server_tokens build;`，旁边的英文注释就建议关掉。

这一次要**直接改 `nginx.conf`**，因为同一条指令不能在 `conf.d` 里再写一次（实测在 `conf.d` 里写 `server_tokens off;` 报 `"server_tokens" directive is duplicate`）：

```bash
ubuntu@web01:~$ sudo cp /etc/nginx/nginx.conf ~/nginx-backup/nginx.conf.$(date +%Y%m%d-%H%M)
ubuntu@web01:~$ sudo sed -i 's|^\tserver_tokens build;|\tserver_tokens off;|' /etc/nginx/nginx.conf
ubuntu@web01:~$ grep -n server_tokens /etc/nginx/nginx.conf
22:	server_tokens off; # Recommended practice is to turn this off
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
```

`sed -i 's|旧|新|'` 直接替换文件里的文字（`\t` 是行首的 Tab）。也可以用 `sudo nano -l` 改第 22 行。之后（实测）：

```text
server: nginx
```

```html
<hr><center>nginx</center>
```

只剩下 `nginx`，不再显示版本。

第 4 章 4.2 节提到过：改了 `nginx.conf` 以后，将来 `sudo apt upgrade` 升级 nginx、而新版本的软件包也改了这个文件时，apt 会停下来问你，大致是这样（⚠️ 未实机验证，文字以你看到的为准）：

```text
Configuration file '/etc/nginx/nginx.conf'
 ==> Modified (by you or by a script) since installation.
 ==> Package distributor has shipped an updated version.
   What would you like to do about it ?  Your options are:
    Y or I  : install the package maintainer's version
    N or O  : keep your currently-installed version
      D     : show the differences between the versions
      Z     : start a shell to examine the situation
 The default action is to keep your current version.
*** nginx.conf (Y/I/N/O/D/Z) [default=N] ?
```

| 按键 | 结果 |
|---|---|
| `N` 或直接回车 | **保留你改过的版本**（推荐）。新版本的文件另存为 `/etc/nginx/nginx.conf.dpkg-dist`，以后可以对照 |
| `Y` | 换成软件包的新版本，你的修改（`server_tokens off;`）就没了，要重新改 |
| `D` | 先看两个版本差在哪，看完再选 |

选 `N` 以后，用 `diff /etc/nginx/nginx.conf /etc/nginx/nginx.conf.dpkg-dist` 看看新版本加了什么，有需要的再手动加进来。

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| 两层上传限制 | 快递要过小区门卫和单元门禁两道关，门卫放行了，单元门的尺寸不够也进不去 |
| proxy_read_timeout | 前台给业务员打电话，规定最多等 60 秒；做报表的同事要 2 分钟，单独给他放宽 |
| gzip | 寄衣服前用真空袋压一下，到了再放气，体积小三分之二 |
| 缓存一年 + 文件名带指纹 | 每一版的说明书印上版本号，换版时直接印新的号，旧的放在书架上也不会拿错 |
| no-cache + 304 | 每次出门前打电话问"通知有没有更新"，没更新就照旧，只花一个电话的工夫 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 上传返回 413，错误日志 `client intended to send too large body`（实测） | nginx 默认只收 1 MB | 在上传接口的 location 里设 `client_max_body_size` |
| nginx 放宽了，大文件还是 413，访问日志 `ust=413`（实测） | Kestrel 默认上限 30000000 字节 | `ConfigureKestrel` 设置 `MaxRequestBodySize`（实测 appsettings 和环境变量写法在本程序里没生效） |
| 长时间的接口收到 504（或者被 `@api_down` 换成的 502） | `proxy_read_timeout` 默认 60 秒 | 给那个接口单独放宽；更长的任务改成异步 |
| 写了 `gzip on`，JS、CSS 却没压缩（实测） | `gzip_types` 默认只有 `text/html` | 在 `conf.d/gzip.conf` 里写 `gzip_types` |
| `"gzip" directive is duplicate`、`"server_tokens" directive is duplicate`（实测） | 同一条单值指令在 `http` 层写了两次 | `nginx.conf` 里已经有的，直接改 `nginx.conf` |
| 发布后部分用户白屏，强制刷新才好 | `index.html` 被浏览器长期缓存 | `index.html` 用 `no-cache`，只有带指纹的 `/assets/` 缓存一年 |

---

## 🎯 动手练习

**练习 1：按文件类型缓存**

`docs.price.test` 的 `/files/` 下载区里放的是会更新的 csv、txt（文件名不变）。给 `/files/` 设置：可以缓存，但最多 10 分钟；超过后要问服务器。

验收标准：`curl -s -D - -o /dev/null -H "Host: docs.price.test" http://192.168.1.50/files/notice.txt | grep -i cache-control` 显示 `Cache-Control: max-age=600`。

提示：除了 `add_header`，nginx 还有一条 `expires` 指令，`expires 10m;` 会同时设置 `Cache-Control: max-age=600` 和 `Expires` 头。

**练习 2：检查压缩率**

用 `curl` 分别以"支持压缩"和"不支持压缩"两种方式下载 `https://www.price.test/assets/` 下的 CSS 文件，比较大小，并解释结果。

验收标准：给出两个数字和一句解释。

卡住了看文末参考答案。

---

## 📌 一句话总结

上传和超时在 location 里单独放宽，gzip 要写全 types，index.html 不长缓存，关掉版本号。

## 下一章

最后一章把全书串起来：从一台刚装好的 Ubuntu 开始，按顺序完整部署一遍，附上线前的检查清单。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：`expires 10m;` 是专门设置缓存时间的指令，比手写 `add_header` 少出错（它不是 `add_header`，不会触发第 17 章的整组替换）。

`price` 站点的 `location /files/` 改成：

```nginx
    location /files/ {
        autoindex on;
        expires 10m;                           # 浏览器可以缓存 10 分钟
    }
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -s -D - -o /dev/null -H "Host: docs.price.test" http://192.168.1.50/files/notice.txt | grep -iE 'cache-control|expires'
```

实测输出：

```text
Expires: Fri, 11 Dec 2026 07:49:27 GMT
Cache-Control: max-age=600
```

`Expires` 是"现在 + 10 分钟"的具体时间（GMT），给不认识 `Cache-Control` 的老客户端用。

### 练习 2

```bash
ubuntu@web01:~$ W -o /dev/null -w '%{size_download}\n' --compressed https://www.price.test/assets/index-M61W-sng.css
ubuntu@web01:~$ W -o /dev/null -w '%{size_download}\n' https://www.price.test/assets/index-M61W-sng.css
```

实测两次都是 `186`，也就是原始大小（第 9 章 `ls -l` 看到这个 CSS 正好 186 字节）。它小于 `gzip_min_length 1024`，nginx 不压缩。要看到压缩效果，换成 JS 文件（21.2 节）。
