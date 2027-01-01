# 第 20 章 看日志和排错

> 第七部分"运维"的第 1 章。

## 这一章解决什么问题

用户打电话说"网站打不开"。打不开有很多种：403、404、413、502、504、连接被拒绝、证书错误……每一种的原因和排查方向都不一样。前面每章都零散地看过错误日志，这一章把它系统化：

- 访问日志每一列是什么，怎样加上"耗时""后端状态"这些排查用得上的字段；
- 错误日志怎么读；
- 拿到一个状态码，按什么顺序查。

和 IIS 对照：访问日志相当于 `C:\inetpub\logs\LogFiles` 下的 W3C 日志，错误日志相当于"事件查看器"里 IIS 和 ASP.NET Core 模块的记录。

## 开始之前

- 第 19 章的 `web` 站点（错误页、维护开关、`@api_down`）正在运行，PriceApi 在运行。
- 本章改好的配置在仓库 [`code/ch20/`](../code/ch20/)。
- 测试函数（和第 19 章一样）：

  ```bash
  ubuntu@web01:~$ W(){ curl -s --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 "$@"; }
  ```

  `W(){ ...; }` 定义一个叫 `W` 的 shell 函数，把每次都要写的参数起个短名字；`"$@"` 代表调用时写在 `W` 后面的所有参数。关掉 ssh 窗口后函数就没了，下次登录要重新执行这一行（README"提示符和测试用的写法"有说明）。

- 实测时 `--interface 192.168.1.20` 模拟 Windows 电脑。**你做的时候去掉 `--interface 192.168.1.20`**（你的服务器上没有这个地址，照抄会失败，带 `-s` 时什么都不显示），日志里的来访 IP 会是服务器自己的 `192.168.1.50`。

- **怎样改配置**：正文里说"`web` 站点改成……""加上……"时，两种做法任选：①`sudo nano -l /etc/nginx/sites-available/web` 照着正文改；②把仓库 `code/ch20/web.conf`（改好的完整文件）放到 `D:\nginx-study\ch20\`，上传后覆盖：`scp ch20\web.conf ubuntu@192.168.1.50:~/`，再 `cp /etc/nginx/sites-available/web ~/nginx-backup/web.$(date +%Y%m%d-%H%M)` 备份、`sudo cp ~/web.conf /etc/nginx/sites-available/web`。两种做法之后都是 `sudo nginx -t && sudo systemctl reload nginx`。

本章 3 个新概念：**访问日志和 log_format**、**错误日志**、**按状态码的排查顺序**。

---

## 20.1 访问日志

### 💻 动手：看一行默认格式的日志

**步骤 1**：日志文件在哪、谁能读（实测）：

```bash
ubuntu@web01:~$ ls -l /var/log/nginx
total 4
-rw-r----- 1 www-data adm   0 Dec 11 07:34 access.log
-rw-r----- 1 www-data adm 438 Dec 11 07:32 error.log
```

权限 `640`、组 `adm`：只有 root 和 `adm` 组的用户能读。Ubuntu 安装时创建的第一个用户默认在 `adm` 组里，`id` 命令能看到；不在的话读日志要加 `sudo`。下面的命令都加了 `sudo`。

**步骤 2**：从"Windows 电脑"打开首页、再点进产品详情（`-e` 设置来源页 Referer），看最后一行（实测）：

```bash
ubuntu@web01:~$ W --interface 192.168.1.20 -o /dev/null -A "Mozilla/5.0 (Windows NT 10.0)" -e https://www.price.test/ https://www.price.test/products/2
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/access.log
192.168.1.20 - - [11/Dec/2026:07:34:16 +0000] "GET /products/2 HTTP/2.0" 200 400 "https://www.price.test/" "Mozilla/5.0 (Windows NT 10.0)"
```

### 🔍 拆解：默认格式（combined）的每一列

| 位置 | 本例 | 变量 | 含义 |
|---|---|---|---|
| 1 | `192.168.1.20` | `$remote_addr` | 访问者 IP |
| 2 | `-` | — | 固定是 `-` |
| 3 | `-` | `$remote_user` | 第 18 章 auth_basic 登录的用户名，没有就是 `-` |
| 4 | `[11/Dec/2026:07:34:16 +0000]` | `$time_local` | 时间。`+0000` 表示 UTC，比北京时间晚 8 小时 |
| 5 | `"GET /products/2 HTTP/2.0"` | `$request` | 请求方法、路径（含参数）、协议 |
| 6 | `200` | `$status` | **状态码** |
| 7 | `400` | `$body_bytes_sent` | 返回内容的字节数 |
| 8 | `"https://www.price.test/"` | `$http_referer` | 从哪个页面点过来的 |
| 9 | `"Mozilla/5.0 (Windows NT 10.0)"` | `$http_user_agent` | 浏览器标识 |

按空格数，状态码是第 9 个字段（时间那一列中间有个空格，算两个字段）。所以统计状态码用 `awk '{print $9}'`，下面会用到。

这个格式有两个不足：看不出访问的是哪个网站（所有网站默认写同一个文件）；看不出慢在哪、后端回了什么。下一步自己定义格式。

### 💻 动手：自定义 log_format

**步骤 1**：定义格式。`log_format` 只能写在 `http` 层，放进 `conf.d`（仓库 [`code/ch20/log-format.conf`](../code/ch20/log-format.conf)）：

```nginx
# /etc/nginx/conf.d/log-format.conf：定义一种更好排查问题的日志格式（第 20 章）
# 在默认格式基础上加了：域名、请求编号、总耗时、后端耗时、后端状态码
log_format detail '$remote_addr - $remote_user [$time_local] "$request" '
                  '$status $body_bytes_sent "$http_referer" "$http_user_agent" '
                  'host=$host rid=$request_id rt=$request_time '
                  'urt=$upstream_response_time ust=$upstream_status';
```

| 新加的变量 | 含义 |
|---|---|
| `$host` | 访问的域名 |
| `$request_id` | 请求编号（第 15 章练习 1） |
| `$request_time` | 从收到请求到发完响应，**总共**用了多少秒 |
| `$upstream_response_time` | 等**后端**回答用了多少秒；没有经过后端时是 `-` |
| `$upstream_status` | **后端**返回的状态码；没有经过后端时是 `-` |

`key=值` 的写法是为了好认、好 `grep`，nginx 不要求。上传并放进 `conf.d`：

```powershell
PS D:\nginx-study> scp ch20\log-format.conf ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ sudo cp ~/log-format.conf /etc/nginx/conf.d/
```

**步骤 2**：在 `web` 站点 443 的 server 里，`root`、`index` 下面加一行：

```nginx
    access_log /var/log/nginx/www.access.log detail;   # 这个网站单独一个日志文件，用 detail 格式
```

`access_log 文件 格式名;`。写在 server 里，这个网站的请求就只写进这个文件，不再写进默认的 `access.log`（`access_log` 也是第 17 章说的"里层一写，外层就不要了"）。

**步骤 3**：检查、reload，制造四种请求：正常接口、不存在的文件、慢接口、后端停掉（实测）：

```bash
ubuntu@web01:~$ W --interface 192.168.1.20 -o /dev/null https://www.price.test/api/products
ubuntu@web01:~$ W --interface 192.168.1.20 -o /dev/null https://www.price.test/assets/nothing.js
ubuntu@web01:~$ W --interface 192.168.1.20 -o /dev/null "https://www.price.test/api/slow?seconds=1"
ubuntu@web01:~$ sudo systemctl stop priceapi
ubuntu@web01:~$ W --interface 192.168.1.20 -o /dev/null https://www.price.test/api/products
ubuntu@web01:~$ sudo cat /var/log/nginx/www.access.log
```

实测输出：

```text
192.168.1.20 - - [11/Dec/2026:07:34:17 +0000] "GET /api/products HTTP/2.0" 200 194 "-" "curl/8.18.0" host=www.price.test rid=d8f37a7922fa5cd1bd7541a8951af785 rt=0.008 urt=0.007 ust=200
192.168.1.20 - - [11/Dec/2026:07:34:17 +0000] "GET /assets/nothing.js HTTP/2.0" 404 332 "-" "curl/8.18.0" host=www.price.test rid=b31fe8c1fb28d2d09df04a90ba5c69da rt=0.000 urt=- ust=-
192.168.1.20 - - [11/Dec/2026:07:34:18 +0000] "GET /api/slow?seconds=1 HTTP/2.0" 200 12 "-" "curl/8.18.0" host=www.price.test rid=388f2cbcff73ffffde61dc96b52b6321 rt=1.012 urt=1.012 ust=200
192.168.1.20 - - [11/Dec/2026:07:34:18 +0000] "GET /api/products HTTP/2.0" 502 51 "-" "curl/8.18.0" host=www.price.test rid=5bd5b00bac0fef529189b85f7fb8f9f4 rt=0.000 urt=0.000 ust=502
```

```bash
ubuntu@web01:~$ sudo systemctl start priceapi
```

### 🔍 拆解：从新字段读出了什么

| 行 | 读出的信息 |
|---|---|
| 1 | 后端用了 0.007 秒，nginx 总共 0.008 秒，一切正常 |
| 2 | `urt=-`：根本没到后端，是 nginx 自己回的 404（找不到文件） |
| 3 | `rt=1.012 urt=1.012`：慢在后端，不是 nginx 或网络 |
| 4 | `ust=502`：连不上后端。这一行的 502 是 nginx 给的（第 19 章的 `@api_down`），后端根本没回答 |

**`rt` 远大于 `urt`** 说明时间花在了 nginx 和访问者之间（网络慢、文件大）；**两者接近**说明时间花在了后端。

看到一个 5xx，用 `urt`、`ust` 两列判断问题在哪一边：

```mermaid
graph TB
    A["访问日志里<br/>一行 502 或 504"] --> B{"ust 是什么"}
    B -->|"ust=- 或 urt=-"| C["没去后端<br/>nginx 自己的问题<br/>看 error.log 和配置"]
    B -->|"ust 有值"| D{"ust 是几"}
    D -->|"502 / 504<br/>（nginx 记下的）"| E["连不上或等超时<br/>后端没运行、太慢<br/>看 error.log 的 upstream 一行"]
    D -->|"500 等<br/>（后端回答的）"| F["后端程序出错<br/>journalctl -u priceapi"]
```

### 💻 动手：用一行命令统计

```bash
ubuntu@web01:~$ sudo awk '{print $9}' /var/log/nginx/www.access.log | sort | uniq -c
      2 200
      1 404
      1 502
ubuntu@web01:~$ sudo grep -o ' rt=[0-9.]*' /var/log/nginx/www.access.log | cut -d= -f2 | sort -rn | head -2
1.012
0.008
ubuntu@web01:~$ sudo awk '{print $1}' /var/log/nginx/www.access.log | sort | uniq -c | sort -rn | head -3
      4 192.168.1.20
```

三条命令分别是：每种状态码有多少个；最慢的两个请求用了几秒；访问最多的 IP。和 SQL 对照，第一条相当于 `SELECT status, COUNT(*) FROM log GROUP BY status`。你的日志里请求多，数字会不一样。

用到的几个命令：

| 命令 | 作用 |
|---|---|
| `awk '{print $9}'` | 把每一行按空格分成字段，只打印第 9 个（状态码）。`$1` 是第 1 个字段（来访 IP） |
| `grep -o ' rt=[0-9.]*'` | `-o` 只输出匹配到的那一段，而不是整行。`[0-9.]*` 是"任意多个数字或点" |
| `cut -d= -f2` | 以 `=` 为分隔符（`-d`），取第 2 段（`-f2`），也就是 `rt=` 后面的数字 |
| `sort` / `sort -rn` | 排序 / 按数字（`-n`）倒序（`-r`）排 |
| `uniq -c` | 把**相邻的**相同行合并并计数，所以前面要先 `sort` |
| `head -2` / `head -3` | 只看前 2 / 3 行。对应的 `tail -n 数字` 看最后几行 |

> 网上常见的写法 `sort -t= -k2 -rn`（按 `=` 分隔后的第 2 段排序），在 Ubuntu 26.04 上实测报 `sort: separator must be exactly one character long: ''`：26.04 的 `sort` 是用 Rust 重写的版本，`-t` 和分隔符之间要有空格，写成 `sort -t '=' -k2 -rn` 就正常。本章用 `cut` 先取出数字，避开这个差别。

### 日志文件会不会越来越大

Ubuntu 已经配好了日志轮转（实测 `/etc/logrotate.d/nginx` 的主要内容）：

```text
/var/log/nginx/*.log {
	daily
	missingok
	rotate 14
	compress
	delaycompress
	notifempty
	create 0640 www-data adm
```

| 行 | 含义 |
|---|---|
| `/var/log/nginx/*.log` | 这个目录下所有 `.log`，包括新建的 `www.access.log` |
| `daily`、`rotate 14` | 每天换一个新文件，保留 14 份旧的 |
| `compress`、`delaycompress` | 旧文件压缩成 `.gz`，但最近的一份旧文件暂不压缩 |

所以日志文件名以 `.log` 结尾、放在 `/var/log/nginx/` 下，就不用操心。查前几天的日志：`access.log.1` 是昨天的，`access.log.2.gz` 起是压缩的，用 `zcat` 或 `zgrep` 查看。

> ⚠️ 轮转后的文件名规律未实机验证（测试环境没有跑 logrotate）。

### 改坏一处试试：格式名写错

`access_log ... detail;` 引用的名字在 `log_format` 里不存在，实测：

```text
2026/12/11 07:34:18 [emerg] 85#85: unknown log format "detail" in /etc/nginx/sites-enabled/web:26
```

### 什么时候不该记这么详细

| 情况 | 原因 |
|---|---|
| 健康检查、监控每秒都在访问的网址 | 日志被刷满，正经请求反而难找。可以在那个 location 里写 `access_log off;` |
| 网址参数里带手机号、身份证号之类的个人信息 | 日志会保留 14 天，可能违反公司的数据规定。这类信息不该放在网址里 |

---

## 20.2 错误日志

### 白话定义

`/var/log/nginx/error.log` 记录 nginx 自己遇到的问题。每一行的级别（中括号里）从轻到重：

| 级别 | 本教程见过的例子 |
|---|---|
| `[notice]` | `signal process started`（reload 时） |
| `[warn]` | `conflicting server name`（第 10 章）、`the "listen ... http2" directive is deprecated`（第 14 章） |
| `[error]` | `directory index ... is forbidden`（第 7 章）、`connect() failed`（第 12 章） |
| `[crit]` | `stat() ... failed (13: Permission denied)`（第 9 章）、密码文件读不到（第 18 章） |
| `[emerg]` | 配置写错，nginx 起不来（第 5 章那 11 种） |

默认只记 `error` 及更严重的（Ubuntu 的 `nginx.conf` 写的是 `error_log /var/log/nginx/error.log;`，没写级别时就是 `error`），所以 `[notice]`、`[warn]` 主要在执行 `nginx -t`、`reload` 时显示在屏幕上。

### 🔍 怎么读一行错误日志

以第 12 章的 502 为例：

```text
2026/12/11 07:08:52 [error] 73#73: *11 connect() failed (111: Connection refused) while connecting to upstream, client: 192.168.1.20, server: api.price.test, request: "GET /api/products HTTP/1.1", upstream: "http://127.0.0.1:5080/api/products", host: "api.price.test"
```

| 部分 | 含义 |
|---|---|
| `*11` | 连接编号。同一个请求的多行错误编号相同 |
| `connect() failed (111: Connection refused)` | **出了什么事**。括号里是系统错误码和说明 |
| `while connecting to upstream` | **在哪一步出的事** |
| `client:`、`server:`、`request:`、`host:` | 谁、哪个网站、哪个请求 |
| `upstream:` | 后端的实际地址，可以直接拿来 `curl` |

括号里的系统错误码在 nginx 日志里反复出现，记住这几个就够了：

| 错误码 | 说明 | 常见原因 |
|---|---|---|
| `2: No such file or directory` | 文件不存在 | root、alias、证书路径写错 |
| `13: Permission denied` | 没有权限 | www-data 读不到文件或进不去目录 |
| `98: Address already in use` | 端口被占用 | 另一个程序占着 80/443/5080 |
| `110: Connection timed out` | 超时 | 后端太慢 |
| `111: Connection refused` | 连接被拒绝 | 后端没在运行 |

### 实时盯着日志

一边重现问题，一边看日志：

```bash
ubuntu@web01:~$ sudo tail -f /var/log/nginx/error.log /var/log/nginx/www.access.log
```

`tail -f` 同时跟踪两个文件，新内容一出现就显示，并标出是哪个文件的。按 `Ctrl+C` 退出。

---

## 20.3 按状态码排查

### 🖼 图解：排查顺序

```mermaid
graph TB
    A["① curl -sI 看状态码<br/>或者浏览器 F12 → 网络"] --> B["② sudo tail error.log<br/>找同一时间的那一行"]
    B --> C["③ 访问日志里 urt、ust<br/>判断到没到后端"]
    C --> D["④ 到了后端：journalctl -u priceapi<br/>没到：sudo nginx -T 看配置"]
```

### 常见状态码速查

| 状态码 | 谁返回的 | 错误日志里的样子（本教程实测） | 先查什么 | 见第几章 |
|---|---|---|---|---|
| 连接被拒绝 / 超时（没有状态码） | — | 没有记录 | nginx 是否在运行；防火墙、安全组 | 3 |
| 证书错误（没有状态码） | — | 没有记录 | 证书域名、有效期、是否自签 | 14 |
| 301/302 循环 | nginx | 没有记录 | `curl -sI` 一步步看 `Location` | 16 |
| 401 | nginx（auth_basic） | `user "zhang": password mismatch` | 用户名密码 | 18 |
| 403 | nginx | `directory index of ... is forbidden` | 目录里有没有 index 文件 | 7 |
| 403 | nginx | `access forbidden by rule` | allow/deny、`location ~ /\.` | 8、18 |
| 403 | nginx | `open() ... failed (13: Permission denied)` | 文件权限 | 9 |
| 404 | nginx | `open() "实际路径" failed (2: No such file or directory)` | 日志里的实际路径对不对：root、alias | 9 |
| 404 | nginx（`try_files ... =404`） | **没有记录**：`try_files` 挨个试文件，找不到就返回 404，不写错误日志（20.1 节 `/assets/nothing.js` 那一行就是这样） | 访问日志里 `urt=-`；对照 `root` 看硬盘上有没有这个文件 | 8 |
| 404 | 后端 | 没有记录；访问日志 `ust=404` | 程序里有没有这个接口；`proxy_pass` 末尾的 `/` | 13 |
| 413 | nginx | `client intended to send too large body: 2000000 bytes` | `client_max_body_size` | 21 |
| 429 / 503 | nginx（限流） | `limiting requests` / `limiting connections` | rate、burst | 18 |
| 500 | nginx | `rewrite or internal redirection cycle` | `try_files` 最后一项、权限 | 8、9 |
| 500 | 后端 | 没有记录；访问日志 `ust=500` | `journalctl -u priceapi` | 11 |
| 502 | nginx | `connect() failed (111: Connection refused) while connecting to upstream` | 后端是否在运行、端口对不对 | 12 |
| 504 | nginx | `upstream timed out (110: Connection timed out) while reading response header from upstream` | 后端为什么慢；`proxy_read_timeout` | 21 |

**"日志里没有记录"本身就是线索**：说明 nginx 没觉得有问题，问题在 nginx 之前（网络、防火墙、证书）或者之后（程序自己返回的错误）。

### 💻 动手：重现 413 和 504

这两个状态码前面还没见过，在这里先看一眼现象，第 21 章再讲怎么调。

**413**：上传一个 2 MB 的文件到 `/api/upload`（实测）：

```bash
ubuntu@web01:~$ head -c 2000000 /dev/zero > /tmp/2mb.bin
ubuntu@web01:~$ W --interface 192.168.1.20 -o /dev/null -w '%{http_code}\n' --data-binary @/tmp/2mb.bin https://www.price.test/api/upload
413
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/error.log
2026/12/11 07:34:29 [error] 41#41: *1 client intended to send too large body: 2000000 bytes, client: 192.168.1.20, server: www.price.test, request: "POST /api/upload HTTP/2.0", host: "www.price.test"
```

`head -c 2000000 /dev/zero` 生成一个 2000000 字节、内容全是 0 的文件。nginx 默认最多接受 1 MB 的请求内容，这个请求根本没送到 PriceApi。

**504**：临时在 `location /api/` 里加一行 `proxy_read_timeout 3s;`（后端 3 秒不回答就放弃，默认是 60 秒），reload 后请求一个要 5 秒的接口（实测）：

```bash
ubuntu@web01:~$ W --interface 192.168.1.20 -o /dev/null -w '%{http_code} %{time_total}\n' "https://www.price.test/api/slow?seconds=5"
502 3.005382
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/error.log
2026/12/11 07:34:33 [error] 57#57: *2 upstream timed out (110: Connection timed out) while reading response header from upstream, client: 192.168.1.20, server: www.price.test, request: "GET /api/slow?seconds=5 HTTP/2.0", upstream: "http://127.0.0.1:5080/api/slow?seconds=5", host: "www.price.test"
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/www.access.log
192.168.1.20 - - [11/Dec/2026:07:34:33 +0000] "GET /api/slow?seconds=5 HTTP/2.0" 502 51 "-" "curl/8.18.0" host=www.price.test rid=ed3b19e22393983cfca8fe3a6f71dc07 rt=3.001 urt=3.002 ust=504
```

注意：访问者拿到的是 **502**，访问日志里却是 `ust=504`。这是第 19 章的 `error_page 502 504 = @api_down;` 把 504 也换成了 `@api_down` 里的 `return 502`。**状态码被错误页改过时，只有 `$upstream_status` 和错误日志能告诉你真正发生了什么**，这正是自定义日志格式的价值。（想让访问者也看到 504，可以再写一个 `@api_timeout` 返回 504。）

做完把 `proxy_read_timeout 3s;` 删掉，reload。

### 改坏一处试试：只看访问日志不看错误日志

只看访问日志的 `502`，你会以为是"后端挂了"，去重启 PriceApi，问题依旧；错误日志里写的是 `upstream timed out`，后端其实活着，只是慢。**状态码只告诉你"结果"，错误日志才告诉你"原因"**。

### 什么时候日志帮不上忙

| 情况 | 该看哪里 |
|---|---|
| 浏览器报证书错误、连接超时 | 请求可能根本没到 nginx：浏览器 F12、`curl -v`、防火墙 |
| 后端程序返回的 500 | nginx 只记了 `ust=500`，原因在程序日志 `journalctl -u priceapi` |
| 页面能打开但显示不对 | 浏览器 F12 的"控制台"和"网络"面板 |

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| 访问日志 | 前台的来访登记本：每位访客一行，写着几点来、找谁、办成没办成 |
| 自定义格式 | 登记本上加两栏："在会议室等了多久""业务员怎么答复的" |
| 错误日志 | 值班经理的事故记录：只记出了问题的事，而且写明原因 |
| 排查顺序 | 客户投诉时：先问清结果（状态码），再查事故记录（错误日志），最后找经手的人（后端日志） |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `tail` 日志报 `Permission denied` | 日志是 `640 www-data:adm` | 加 `sudo`，或把自己加入 `adm` 组 |
| 访问者看到 502，以为后端挂了，重启也没用 | 实际是 504（超时），被 `error_page` 改成了 502（实测 `ust=504`） | 日志格式加上 `$upstream_status`；看错误日志 |
| `unknown log format "detail"`（实测） | `log_format` 名字写错或没放在 `http` 层 | 放进 `conf.d/*.conf`，核对名字 |
| 网站单独配了日志，默认的 `access.log` 里就没有它的记录了 | `access_log` 里层写了就替换外层 | 这是正常的。排查时先确认这个网站写到哪个文件 |
| 统计命令 `sort -t= ...` 报 `separator must be exactly one character long`（实测） | Ubuntu 26.04 的 `sort` 是 Rust 重写的版本，`-t=` 连写时分隔符读成了空的 | 写成 `sort -t '=' ...`，或者改用 `cut -d= -f2 \| sort -rn`（20.1 节） |
| 时间对不上 | 日志用的是 UTC（`+0000`） | 加 8 小时换算成北京时间 |

---

## 🎯 动手练习

**练习 1：找出最慢的接口**

用 `/api/slow?seconds=1`、`/api/slow?seconds=2`、`/api/products` 各访问几次，然后用一条命令从 `www.access.log` 里找出 `rt` 最大的那一行，显示它的请求路径和耗时。

验收标准：输出类似 `2.005 "GET /api/slow?seconds=2 HTTP/2.0"`（数字以实际为准）。

提示：用 `awk` 同时打印 `rt=` 那一列和 `$request` 那几列；`$request` 有三个字段（方法、路径、协议）。

**练习 2：健康检查不写日志**

第 13 章练习 1 给 `www.price.test` 加过 `location = /api/health`，第 17 章整个替换 `web.conf` 时它已经没有了。先把它加回 443 的 server 里（第 13 章答案里的那个 location），再让它的请求不写进访问日志。

验收标准：访问 10 次 `/api/health` 后，`sudo grep -c /api/health /var/log/nginx/www.access.log` 的数字没有增加；访问 `/api/products` 仍然有记录。

卡住了看文末参考答案。

---

## 📌 一句话总结

访问日志看结果，加上耗时和后端状态更好查；错误日志看原因；先查状态码，再查日志。

## 下一章

本章遇到的 413（上传太大）、504（超时）都和 nginx 的默认限制有关。下一章调整这些常用设置，再加上压缩、缓存和隐藏版本号。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：`detail` 格式里，`$request` 是第 6、7、8 个字段（带引号），`rt=` 在后面。用 `awk` 找出以 `rt=` 开头的字段，把它和请求一起打印，再按数字倒序排。

```bash
ubuntu@web01:~$ for s in 1 2; do W -o /dev/null "https://www.price.test/api/slow?seconds=$s"; done; W -o /dev/null https://www.price.test/api/products
ubuntu@web01:~$ sudo awk '{for(i=1;i<=NF;i++) if($i ~ /^rt=/) {sub("rt=","",$i); print $i, $6, $7, $8}}' /var/log/nginx/www.access.log | sort -rn | head -1
```

实测输出：

```text
3.001 "GET /api/slow?seconds=5 HTTP/2.0"
```

测试时日志里还留着 20.3 节那个 5 秒的请求（被 3 秒超时截断），所以它排在最前面。你的日志里没有它的话，排第一的是 `seconds=2` 那一行，约 2 秒。

### 练习 2

思路：`access_log off;` 写在那个 location 里。它只影响这一个 location，其他 location 仍然继承 server 层的 `access_log`。

```nginx
    location = /api/health {
        proxy_pass http://127.0.0.1:5080/api/products;
        include proxy_params;
        access_log off;                        # 监控每分钟都来，不写日志
    }
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ sudo grep -c /api/health /var/log/nginx/www.access.log
ubuntu@web01:~$ for i in $(seq 10); do W -o /dev/null https://www.price.test/api/health; done
ubuntu@web01:~$ sudo grep -c /api/health /var/log/nginx/www.access.log
```

实测两次 `grep -c` 都是 `0`，而 `/api/health` 本身正常返回 200。错误日志不受 `access_log off` 影响：健康检查失败（后端挂了）时，错误日志照样会记录。
