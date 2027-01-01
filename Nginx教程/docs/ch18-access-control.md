# 第 18 章 访问控制和限流

> 配置高级第 4 章。

## 这一章解决什么问题

网站上线以后，总有几类请求需要拦住：

- `/admin/` 后台只给公司内网的人用，外面的人连看都不该看到；
- 后台还要再加一道用户名密码，防止内网里谁都能进；
- 有人写个脚本每秒请求接口几百次，把 PriceApi 拖慢，别人都用不了。

在 IIS 上，第一件事是"IP 地址和域限制"，第二件是"身份验证 → 基本身份验证"，第三件是"动态 IP 限制"。nginx 分别用 `allow`/`deny`、`auth_basic`、`limit_req`/`limit_conn`。这一章逐个配好、逐个实测被拦住时是什么样子。

## 开始之前

- 第 15 章学过 `$remote_addr`，第 12 章 `api` 站点在 80 端口转发给 PriceApi。
- 本章在 `docs.price.test`（第 10 章的 `price` 站点，http 版）上做后台，在 `api.price.test` 上做限流。文件在仓库 [`code/ch18/`](../code/ch18/)。
- 和前几章一样：`192.168.1.20` 模拟公司内网的 Windows 电脑，`10.0.0.5` 模拟公司外面的电脑。**你做的时候去掉 `--interface 地址`**（你的服务器上没有这两个地址，照抄会失败）：
  - 在服务器上执行，来访 IP 是服务器自己的 `192.168.1.50`，属于 `192.168.1.0/24`，效果等同于"内网"；
  - 在 Windows 上用 `curl.exe` 执行（或者用浏览器），来访 IP 是你电脑的 IP（`ipconfig` 看"IPv4 地址"）。如果它不在 `192.168.1.0/24` 里，把配置里的网段换成你电脑所在的网段；
  - 想看"外面的电脑"被拒绝的效果，可以临时把 `allow 192.168.1.0/24;` 改成一个不包含你的网段（比如 `allow 172.16.0.0/16;`），看完改回来。
- **本章的起点**：`docs.price.test` 用的是第 10 章的 `price` 站点；18.1 节用 `code/ch18/price-admin.conf` 整个替换它，只多了一个 `location /admin/`。
- 本章示例用户 `zhang` 的密码是 `Abc12345`。你自己设的时候换成足够长的密码。
- 先建一个后台首页：

  ```bash
  ubuntu@web01:~$ sudo mkdir -p /var/www/price/admin
  ubuntu@web01:~$ echo '<h1>后台管理</h1>' | sudo tee /var/www/price/admin/index.html
  ```

- 测试函数：

  ```bash
  ubuntu@web01:~$ A(){ curl -s -o /dev/null -w '%{http_code}\n' -H "Host: docs.price.test" "$@"; }
  ```

  `A(){ ...; }` 定义一个叫 `A` 的 shell 函数，把每次都要写的参数起个短名字；`"$@"` 代表调用时写在 `A` 后面的所有参数。关掉 ssh 窗口后函数就没了，下次登录要重新执行这一行（README"提示符和测试用的写法"有说明）。

本章 3 个新概念：**allow 和 deny**、**auth_basic 用户名密码**、**limit_req 和 limit_conn 限流**。

---

## 18.1 allow 和 deny：按 IP 放行或拒绝

### 白话定义

```nginx
allow 地址或网段;
deny  地址或网段;
```

写在 `location`（也可以写在 `server`、`http`）里，**从上往下逐条比对来访 IP（`$remote_addr`），第一条对上的生效**，后面的不再看。被拒绝返回 403。网段写法 `192.168.1.0/24` 表示 `192.168.1.0`–`192.168.1.255`。

### 💻 动手

**步骤 1**：`price` 站点里加 `/admin/`（仓库 [`code/ch18/price-admin.conf`](../code/ch18/price-admin.conf)，这里先只看 allow/deny 部分，auth_basic 两行 18.2 节讲）：

```nginx
    # 后台：只允许公司内网，并且要输入用户名密码
    location /admin/ {
        allow 192.168.1.0/24;                  # 公司内网
        allow 127.0.0.1;                       # 服务器自己（方便在服务器上用 curl 检查）
        deny  all;                             # 其余一律拒绝。规则从上往下，第一条对上的生效

        auth_basic "Price Admin";              # 弹出登录框，引号里的文字某些浏览器会显示
        auth_basic_user_file /etc/nginx/htpasswd-admin;   # 用户名和加密后的密码存在这里
    }
```

**步骤 2**：先建好密码文件（命令的含义 18.2 节细讲，这里先照做，提示输入密码时两次都输 `Abc12345`）。没有密码文件就 reload，访问 `/admin/` 会因为找不到文件而出错：

```bash
ubuntu@web01:~$ sudo apt install -y apache2-utils
ubuntu@web01:~$ sudo htpasswd -c /etc/nginx/htpasswd-admin zhang
ubuntu@web01:~$ sudo chown root:www-data /etc/nginx/htpasswd-admin
ubuntu@web01:~$ sudo chmod 640 /etc/nginx/htpasswd-admin
```

**步骤 3**：上传配置，备份、覆盖、检查、reload：

```powershell
PS D:\nginx-study> scp ch18\price-admin.conf ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ cp /etc/nginx/sites-available/price ~/nginx-backup/price.$(date +%Y%m%d-%H%M)
ubuntu@web01:~$ sudo cp ~/price-admin.conf /etc/nginx/sites-available/price
ubuntu@web01:~$ sudo nginx -t && sudo systemctl reload nginx
```

**步骤 4**：从公司外面访问（实测）：

```bash
ubuntu@web01:~$ A --interface 10.0.0.5 http://192.168.1.50/admin/
403
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/error.log
2026/12/11 07:25:38 [error] 10#10: *1 access forbidden by rule, client: 10.0.0.5, server: docs.price.test, request: "GET /admin/ HTTP/1.1", host: "docs.price.test"
```

`access forbidden by rule`：被 `deny` 拦住。和第 8 章禁止访问 `.env` 是同一条日志。

**步骤 5**：从内网访问（实测）：

```bash
ubuntu@web01:~$ A --interface 192.168.1.20 http://192.168.1.50/admin/
401
```

IP 这一关过了，现在是要求登录（18.2 节）。网站其他页面不受影响：`A --interface 192.168.1.20 http://192.168.1.50/about` 实测是 `200`。

`/admin/` 的一个请求要过两道关：

```mermaid
graph TB
    A["请求 /admin/"] --> B{"来访 IP 按 allow/deny<br/>从上往下第一条对上的"}
    B -->|"deny"| C["403<br/>access forbidden by rule"]
    B -->|"allow"| D{"带了正确的<br/>用户名密码吗"}
    D -->|"没带或错了"| E["401<br/>浏览器弹出登录框"]
    D -->|"正确"| F["200<br/>后台页面"]
```

### 改坏一处试试：deny all 写在最前面

把顺序改成：

```nginx
        deny  all;
        allow 192.168.1.0/24;
        allow 127.0.0.1;
```

内网带着正确的密码访问（实测）：

```bash
ubuntu@web01:~$ A --interface 192.168.1.20 -u zhang:Abc12345 http://192.168.1.50/admin/
403
```

第一条 `deny all` 对所有人都成立，后面的 `allow` 永远轮不到。**先写 allow，最后写 deny all**。

### 什么时候 allow/deny 不管用

| 情况 | 原因 |
|---|---|
| nginx 前面还有 CDN 或负载均衡 | `$remote_addr` 是 CDN 的地址，按它判断等于没判断。要先用 `real_ip` 模块换出真实 IP（本教程不展开） |
| 公司员工在家、出差时也要用后台 | 他们的 IP 不固定。改用 VPN 连回公司，或者只用 18.2 节的密码 |

---

## 18.2 auth_basic：给页面加用户名密码

### 白话定义

HTTP 基本认证（Basic Authentication）：nginx 返回 401 并要求认证，浏览器弹出登录框，用户输入后浏览器把"用户名:密码"放在每个请求的 `Authorization` 头里发来。用户名和密码存在一个文本文件里，密码是加密过的。

### 💻 动手

**步骤 1**：18.1 节步骤 2 已经建好了密码文件，这里解释那几条命令，再加一个用户。`htpasswd` 在 `apache2-utils` 软件包里（只是一个小工具，不会装 Apache）：

```bash
ubuntu@web01:~$ sudo apt install -y apache2-utils
ubuntu@web01:~$ sudo htpasswd -c /etc/nginx/htpasswd-admin zhang
New password: 
Re-type new password: 
Adding password for user zhang
```

实测输出（输入密码时不显示）。`-c` 表示新建文件。**再加用户时不要带 `-c`**，否则会把文件清空重建。加第二个用户 `li`（密码也输 `Abc12345`）：

```bash
ubuntu@web01:~$ sudo htpasswd /etc/nginx/htpasswd-admin li
New password: 
Re-type new password: 
Adding password for user li
```

两次密码输得不一样时，实测显示 `htpasswd: password verification error`，用户没有加上。

**步骤 2**：看文件内容和权限（实测）：

```bash
ubuntu@web01:~$ sudo cat /etc/nginx/htpasswd-admin
zhang:$apr1$Rl4h5wvs$MzNdpZmdlG8resgIRNyYE/
li:$apr1$ZuLSZ8BM$JxLWmxuNfOF6jMA/nx0id1
ubuntu@web01:~$ sudo chown root:www-data /etc/nginx/htpasswd-admin
ubuntu@web01:~$ sudo chmod 640 /etc/nginx/htpasswd-admin
ubuntu@web01:~$ ls -l /etc/nginx/htpasswd-admin
-rw-r----- 1 root www-data 85 Dec 11 07:25 /etc/nginx/htpasswd-admin
```

一个用户一行，`用户名:加密后的密码`。`$apr1$` 开头表示用 Apache 的 MD5 方式加密，看不出原密码；同样的密码每次加密结果都不同，你看到的和这里不一样是正常的。权限设成 `640`、组 `www-data`：nginx 的 worker（www-data）能读，其他普通用户读不到。`htpasswd` 加用户后文件权限保持不变（实测仍是 640），所以这两条以后不用每次都执行；这里再执行一遍也没关系。

**步骤 3**：测试（实测，密码文件每次请求时现读，加用户不用 reload）：

```bash
ubuntu@web01:~$ curl -s -D - -o /dev/null --interface 192.168.1.20 -H "Host: docs.price.test" http://192.168.1.50/admin/ | grep -iE 'HTTP|www-auth'
HTTP/1.1 401 Unauthorized
WWW-Authenticate: Basic realm="Price Admin"
ubuntu@web01:~$ A --interface 192.168.1.20 -u zhang:wrong http://192.168.1.50/admin/
401
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/error.log
2026/12/11 07:25:38 [error] 14#14: *4 user "zhang": password mismatch, client: 192.168.1.20, server: docs.price.test, request: "GET /admin/ HTTP/1.1", host: "docs.price.test"
ubuntu@web01:~$ curl -s --interface 192.168.1.20 -u zhang:Abc12345 -H "Host: docs.price.test" http://192.168.1.50/admin/
<h1>后台管理</h1>
```

`curl -u 用户名:密码` 模拟登录。浏览器打开 `http://docs.price.test/admin/` 会弹出登录框。

> ⚠️ 浏览器登录框的样子未实机验证。

### 🔍 拆解：密码在网络上是什么样

```bash
ubuntu@web01:~$ curl -s -u zhang:Abc12345 -v -H "Host: docs.price.test" http://192.168.1.50/admin/ 2>&1 | grep -i '> Authorization'
> Authorization: Basic emhhbmc6QWJjMTIzNDU=
ubuntu@web01:~$ echo emhhbmc6QWJjMTIzNDU= | base64 -d; echo
zhang:Abc12345
```

实测输出。`Basic` 后面只是把"用户名:密码"做了 Base64 **编码**，不是加密，任何人都能还原。所以：

- **基本认证一定要配合 HTTPS 使用**（第 14 章）。本节在 http 上做只是为了演示；
- 它适合给内部后台、测试环境加一道门，不适合做正式的用户登录（没有退出、没有锁定、没有找回密码）。

### 改坏一处试试：密码文件 nginx 读不到

把权限改成 `600`（只有 root 能读），用正确的密码访问（实测）：

```bash
ubuntu@web01:~$ A --interface 192.168.1.20 -u zhang:Abc12345 http://192.168.1.50/admin/
500
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/error.log
2026/12/11 07:25:38 [crit] 15#15: *7 open() "/etc/nginx/htpasswd-admin" failed (13: Permission denied), client: 192.168.1.20, server: docs.price.test, request: "GET /admin/ HTTP/1.1", host: "docs.price.test"
```

和第 14 章的私钥不同：私钥由 root 身份的 master 在启动时读，密码文件由 www-data 身份的 worker 在**每次请求时**读。按步骤 2 改回 `640` 和组 `www-data`。

### 什么时候不该用 auth_basic

| 情况 | 原因 |
|---|---|
| 网站本身有登录功能（.NET 程序里做的） | 两道登录让用户很烦，而且程序拿不到 nginx 验证过的用户名 |
| 只有 http，没有 https | 密码等于明文传输 |
| 用户很多，要经常增减 | 每次都要登录服务器改文件。放到程序和数据库里管 |

---

## 18.3 limit_req 和 limit_conn：限流

### 白话定义

| 指令 | 限制什么 | 场景 |
|---|---|---|
| `limit_req` | 每个 IP **每秒多少个请求**（速度） | 防止脚本疯狂刷接口 |
| `limit_conn` | 每个 IP **同时有几个请求在处理**（并发） | 防止一个人同时开很多慢请求占满后端 |

两者都分两步：

1. 在 `http` 层用 `limit_req_zone` / `limit_conn_zone` 定义一个"计数器"（zone），说明按什么计数（这里按 IP）；
2. 在 `location` 里用 `limit_req` / `limit_conn` 使用这个计数器。

### 💻 动手

**步骤 1**：定义计数器。放在 `conf.d/` 里，它会被读进 `http` 层（第 4 章）。仓库 [`code/ch18/ratelimit.conf`](../code/ch18/ratelimit.conf)：

```nginx
# /etc/nginx/conf.d/ratelimit.conf：定义限流用的"计数器"（第 18 章）。conf.d 里的 .conf 会被读进 http 层
# 按来访 IP 计数，每个 IP 每秒最多 5 个请求；10m 是计数用的内存，约能记 16 万个 IP
limit_req_zone $binary_remote_addr zone=api_rate:10m rate=5r/s;
# 按来访 IP 统计同时进行中的连接数
limit_conn_zone $binary_remote_addr zone=api_conn:10m;
```

`$binary_remote_addr` 是 `$remote_addr` 的二进制形式，占的内存更少，专门用来做计数的键。

```powershell
PS D:\nginx-study> scp ch18\ratelimit.conf ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ sudo cp ~/ratelimit.conf /etc/nginx/conf.d/
```

**步骤 2**：先只加 `limit_req`，看默认效果。`api` 站点的 `location /` 改成：

```nginx
    location / {
        limit_req zone=api_rate burst=10 nodelay;   # 允许瞬间多来 10 个，超出的直接拒绝

        proxy_pass http://127.0.0.1:5080;
        include proxy_params;
    }
```

检查、reload，然后从同一个 IP 连续快速请求 30 次，统计每种状态码有几个（实测）：

```bash
ubuntu@web01:~$ for i in $(seq 30); do curl -s -o /dev/null -w '%{http_code}\n' --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/products; done | sort | uniq -c
     11 200
     19 503
ubuntu@web01:~$ sudo grep -m1 limiting /var/log/nginx/error.log
2026/12/11 07:25:57 [error] 55#55: *23 limiting requests, excess: 10.650 by zone "api_rate", client: 192.168.1.20, server: api.price.test, request: "GET /api/products HTTP/1.1", host: "api.price.test"
```

这一长串的意思：`for i in $(seq 30); do 命令; done` 把中间的命令重复执行 30 次（`seq 30` 产生 1 到 30 这 30 个数，`i` 依次取这些值，这里没用到它）；每次 curl 只输出一个状态码；`sort | uniq -c` 把相同的行排在一起再合并计数（相当于 SQL 的 `GROUP BY ... COUNT(*)`）。

### 🔍 拆解：为什么是 11 个成功

| 参数 | 含义 |
|---|---|
| `rate=5r/s` | 平均每秒 5 个，也就是每 200 毫秒放行 1 个 |
| `burst=10` | 允许"超前"10 个：短时间内多来的请求，最多先放 10 个进来 |
| `nodelay` | 这 10 个立即处理，不排队等待；没有 `nodelay` 时，它们会被延后，按 200 毫秒一个的速度放行 |

30 个请求几乎同时到达：第 1 个正常放行，再加上 burst 允许的 10 个，共 11 个成功；其余 19 个超出，被拒绝。日志里的 `excess: 10.650` 表示当时已经超出了约 10.65 个。

每个请求到达时，nginx 按这个 IP 的计数判断：

```mermaid
graph TB
    A["某个 IP 的请求到达"] --> B{"按 5r/s 算<br/>这个 IP 已经超前几个"}
    B -->|"没超前<br/>（够慢）"| C["正常处理"]
    B -->|"超前了"| D{"超前的个数<br/>在 burst=10 以内吗"}
    D -->|"在"| E["nodelay：立即处理<br/>（没有 nodelay 就排队等）"]
    D -->|"超过"| F["拒绝<br/>默认 503，可改成 429"]
```

"超前的个数"会随时间减少：每过 200 毫秒减 1 个。所以停一会儿再访问，又能正常通过。

正常使用的人不会被影响。每 0.25 秒请求一次（每秒 4 个，低于 5 个），实测 12 次全部 200：

```bash
ubuntu@web01:~$ for i in $(seq 12); do curl -s -o /dev/null -w '%{http_code}\n' --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/products; sleep 0.25; done | sort | uniq -c
     12 200
```

计数是**按 IP 分开的**：192.168.1.20 被限流的同时，10.0.0.5 访问实测是 200。

**步骤 3**：把状态码改成 429，并加上并发限制（仓库 [`code/ch18/api-limit.conf`](../code/ch18/api-limit.conf)）：

```nginx
# /etc/nginx/sites-available/api：给接口加上限流（第 18 章）
server {
    listen 80;
    listen [::]:80;

    server_name api.price.test;

    location / {
        limit_req zone=api_rate burst=10 nodelay;   # 允许瞬间多来 10 个，超出的直接拒绝
        limit_req_status 429;                       # 被限流时返回 429 Too Many Requests（默认是 503）
        limit_conn api_conn 2;                      # 同一个 IP 最多同时 2 个连接在处理
        limit_conn_status 429;

        proxy_pass http://127.0.0.1:5080;
        include proxy_params;
    }
}
```

503 的意思是"服务不可用"，监控系统看到会以为服务器坏了；429（Too Many Requests）明确表示"你请求太快了"，前端也能据此提示用户"操作太频繁"。

> ⚠️ **别漏了另一个入口**：第 13 章让 `www.price.test/api/` 也转给同一个 PriceApi。上面的限流只写在 `api.price.test` 的 server 里，从 `https://www.price.test/api/products` 访问**不受限制**，刷接口的人换个域名就绕过去了。所以 `web` 站点的 `location /api/` 里也要加上同样的四行：
>
> ```nginx
>     location /api/ {
>         limit_req zone=api_rate burst=10 nodelay;
>         limit_req_status 429;
>         limit_conn api_conn 2;
>         limit_conn_status 429;
>
>         proxy_pass http://127.0.0.1:5080;
>         include proxy_params;
>     }
> ```
>
> 两个站点用的是同一个计数器 `api_rate`，同一个 IP 从两个域名访问，次数是合在一起算的。第 22 章的完整配置只有 `www.price.test` 一个入口，它的 `/api/` 和 `/api/upload` 都加了限流。

**步骤 4**：再连续请求 30 次（实测）：

```text
     11 200
     19 429
```

**步骤 5**：测并发限制。同时发 4 个"慢请求"（每个要 2 秒才回答），`&` 表示放到后台同时运行，`wait` 等它们全部结束（实测）：

```bash
ubuntu@web01:~$ for i in 1 2 3 4; do curl -s -o /dev/null -w "%{http_code}\n" --interface 10.0.0.5 -H "Host: api.price.test" "http://192.168.1.50/api/slow?seconds=2" & done; wait
429
429
200
200
ubuntu@web01:~$ sudo grep -m1 'limiting connections' /var/log/nginx/error.log
2026/12/11 07:26:08 [error] 106#106: *110 limiting connections by zone "api_conn", client: 10.0.0.5, server: api.price.test, request: "GET /api/slow?seconds=2 HTTP/1.1", host: "api.price.test"
```

同时只有 2 个在处理，另外 2 个立即被拒绝。被拒绝的先返回，所以输出里 429 在前面。

### 改坏一处试试：zone 名字写错

`limit_req zone=api_rat ...`（少了一个 e），`nginx -t` 实测：

```text
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
2026/12/11 07:27:29 [emerg] 60#60: zero size shared memory zone "api_rat"
nginx: configuration file /etc/nginx/nginx.conf test failed
```

注意第一行说 `syntax is ok`，第二行才报错。意思是"用到了一个没有定义大小的计数器"，也就是没有对应的 `limit_req_zone`。

### 怎么定 rate 和 burst

| 情况 | 建议 |
|---|---|
| React 页面打开时会同时发好几个接口请求 | burst 至少大于一个页面同时发出的请求数，否则正常用户打开页面就会被拒 |
| 很多人在同一个公司网络后面（出口 IP 相同） | nginx 看到的是同一个 IP，所有人共用一个额度，rate 要放宽 |
| 不知道该定多少 | 先看第 20 章的访问日志，统计正常情况下每个 IP 每秒最多多少请求，再留出几倍余量 |

### 什么时候不该在 nginx 限流

| 情况 | 原因 |
|---|---|
| 按"用户账号"限制（每个用户每天最多导出 10 次） | nginx 不知道用户是谁，在 .NET 程序里做（ASP.NET Core 有自带的限流中间件） |
| 真正的大规模攻击（DDoS） | 流量在到达你的服务器之前就会占满带宽，要靠云服务商的防护 |

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| allow / deny | 门禁名单：门卫从上往下念名单，念到谁就按那一条处理；第一条写着"所有人不准进"，后面的名单就白写了 |
| auth_basic | 门禁之后再加一道密码锁，但密码是写在纸条上递进去的（所以要走 HTTPS 这条封闭通道） |
| limit_req | 银行叫号：每 12 秒叫一个号；门口允许 10 个人先排进来，再多的请明天再来 |
| limit_conn | 一个人最多同时占 2 个窗口 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 内网也访问不了，403（实测） | `deny all` 写在了 `allow` 前面 | 先 allow，最后 deny all |
| 403，日志 `access forbidden by rule`（实测） | 来访 IP 不在 allow 范围内 | 用日志里的 `client:` 核对 IP；前面有 CDN 时要先取真实 IP |
| 输入正确密码返回 500，日志 `open() "/etc/nginx/htpasswd-admin" failed (13: Permission denied)`（实测） | worker（www-data）读不到密码文件 | `sudo chown root:www-data 文件` + `sudo chmod 640 文件` |
| 加第二个用户后，第一个用户登录不了 | 第二次也带了 `htpasswd -c`，文件被重建 | 只有第一次用 `-c` |
| 正常用户打开页面也偶尔 429 | burst 太小，一个页面同时发的请求就超了；或者大家共用公司出口 IP | 加大 burst；按访问日志调整 rate |
| `zero size shared memory zone "xxx"`（实测） | location 里用的 zone 名字在 `limit_req_zone` 里没定义 | 核对名字；确认 `ratelimit.conf` 在 `conf.d/` 里且以 `.conf` 结尾 |
| 被限流时返回 503，监控报警说服务挂了（实测默认 503） | 没设 `limit_req_status` | 设成 `429` |

---

## 🎯 动手练习

**练习 1：内网免密码，外网要密码**

把 `/admin/` 改成：公司内网（192.168.1.0/24）直接进，不用密码；外面的人输入正确的用户名密码也能进。

提示：nginx 有一条指令 `satisfy any;`，意思是"IP 规则和密码，满足一个就行"（默认 `satisfy all;`，两个都要满足）。外网能进，所以要把 `deny all` 保留、但不能让它直接拒绝，想想 `satisfy any` 时它的作用是什么。

验收标准：

- `A --interface 192.168.1.20 http://192.168.1.50/admin/` 显示 `200`；
- `A --interface 10.0.0.5 http://192.168.1.50/admin/` 显示 `401`；
- `A --interface 10.0.0.5 -u zhang:Abc12345 http://192.168.1.50/admin/` 显示 `200`。

**练习 2：只限制写操作**

PriceApi 的 `POST /api/upload` 比较耗资源。在 `api` 站点里给它单独设一个更严的限制：每个 IP 每秒 1 个、burst 2，超出返回 429。其他接口仍用 18.3 节的限制。

验收标准：连续快速 POST 10 次（`curl -s -o /dev/null -w '%{http_code}\n' -d 'a=1' ...`），结果是 3 个 200、7 个 429；同时 `GET /api/products` 不受影响。

卡住了看文末参考答案。

---

## 📌 一句话总结

allow/deny 先放行后拒绝，auth_basic 要配 HTTPS，限流先在 http 层定义 zone 再在 location 里用。

## 下一章

被拦住、出错的时候，访问者看到的都是 nginx 那个简陋的英文错误页。下一章做自己的错误页，以及发布时显示的"系统维护中"页面。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：`satisfy any` 时，IP 规则和密码只要有一个通过就放行。IP 规则不通过（`deny all` 对上了）时，不再直接 403，而是再看密码：没有密码就 401，密码对了就放行。

```nginx
    location /admin/ {
        satisfy any;                           # IP 和密码满足一个即可

        allow 192.168.1.0/24;
        allow 127.0.0.1;
        deny  all;

        auth_basic "Price Admin";
        auth_basic_user_file /etc/nginx/htpasswd-admin;
    }
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ A --interface 192.168.1.20 http://192.168.1.50/admin/
200
ubuntu@web01:~$ A --interface 10.0.0.5 http://192.168.1.50/admin/
401
ubuntu@web01:~$ A --interface 10.0.0.5 -u zhang:Abc12345 http://192.168.1.50/admin/
200
```

完整文件 [`code/ch18/answers/price-satisfy-any.conf`](../code/ch18/answers/price-satisfy-any.conf)。

`satisfy any` 时的判断过程（和 18.1 节默认的 `satisfy all` 对比着看）：

```mermaid
graph TB
    A["请求 /admin/"] --> B{"IP 规则<br/>是 allow 吗"}
    B -->|"是"| C["直接放行 200<br/>不问密码"]
    B -->|"不是（deny all）"| D{"带了正确的<br/>用户名密码吗"}
    D -->|"是"| E["放行 200"]
    D -->|"不是"| F["401 要求登录"]
```

### 练习 2

思路：再定义一个计数器 `upload_rate`；给 `/api/upload` 单独一个 location。`= /api/upload` 精确匹配优先于 `location /`，所以上传只受这一个限制。

`/etc/nginx/conf.d/ratelimit.conf` 末尾加一行：

```nginx
limit_req_zone $binary_remote_addr zone=upload_rate:10m rate=1r/s;
```

`api` 站点里加：

```nginx
    location = /api/upload {
        limit_req zone=upload_rate burst=2 nodelay;
        limit_req_status 429;

        proxy_pass http://127.0.0.1:5080;
        include proxy_params;
    }
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ for i in $(seq 10); do curl -s -o /dev/null -w '%{http_code}\n' -d 'a=1' --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/upload; done | sort | uniq -c
      3 200
      7 429
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/products
200
```

1 个正常放行加 burst 2 个，共 3 个成功。完整文件在 [`code/ch18/answers/`](../code/ch18/answers/)。
