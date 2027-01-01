# 第 14 章 配置 HTTPS

> 第五部分"HTTPS"，只有这一章。

## 这一章解决什么问题

现在网站用的是 http，浏览器地址栏显示"不安全"。用户登录时输入的密码、提交的价格数据，在网络上都是明文，同一个 Wi-Fi 里的人都能看到。而且很多浏览器功能（定位、摄像头、剪贴板）只在 https 下才能用。

在 IIS 上，你在"服务器证书"里导入证书，再给网站加一个 https 绑定。nginx 的做法是在配置里写证书文件的位置。这一章先用**自己生成的证书**把整个流程走通（不需要域名，在测试服务器上就能做），再讲怎样用 certbot 申请浏览器认可的**正式免费证书**。

## 开始之前

- 上一章你已经完成：`www.price.test` 同时提供 React 页面和 `/api/` 接口。
- 本章只给 `www.price.test` 配 HTTPS。`docs.price.test` 和 `api.price.test` 保持 http，练习 2 里你可以自己给它们配。
- 服务器上已经装有 `openssl`（Ubuntu Server 自带，实测版本 `OpenSSL 3.5.5 27 Jan 2026`）。

本章 3 个新概念：**证书和私钥**、**listen 443 ssl 和 http 跳转 https**、**用 certbot 申请正式证书**。

---

## 14.1 证书和私钥

### 白话定义

HTTPS 是"HTTP + 加密"。浏览器和服务器开始传网页之前，先做一次**握手**（TLS handshake）：服务器出示**证书**，证明"我就是 www.price.test"；双方商量出一把只有它们俩知道的密钥，后面的内容都用它加密。

| 文件 | 内容 | 能不能公开 |
|---|---|---|
| 证书（`.crt`） | 域名、有效期、公钥，以及"谁给我盖的章"（签发机构） | 可以，每个访问者都会收到它 |
| 私钥（`.key`） | 和证书里的公钥配对的私钥 | **绝不能**。别人拿到它就能冒充你的网站 |

浏览器只认可**受信任的签发机构**（CA，Certificate Authority）盖章的证书。自己给自己盖章的叫**自签证书**（self-signed），加密照样有效，但浏览器会警告"不受信任"。练习时用它，正式上线用 14.4 节的正式证书。

### 🖼 图解

```mermaid
graph TB
    A["浏览器连接 www.price.test:443"] --> B["nginx 出示证书 price.test.crt"]
    B --> C{"浏览器检查<br/>① 盖章的机构可信吗<br/>② 域名对吗 ③ 过期了吗"}
    C -->|"都通过"| D["用私钥完成握手<br/>之后的内容全部加密"]
    C -->|"有一项不通过"| E["显示安全警告"]
```

### 💻 动手：生成自签证书

**步骤 1**：生成证书和私钥。命令很长，整条复制，一行执行：

```bash
ubuntu@web01:~$ sudo openssl req -x509 -newkey rsa:2048 -nodes -days 365 -keyout /etc/ssl/private/price.test.key -out /etc/ssl/certs/price.test.crt -subj "/CN=www.price.test" -addext "subjectAltName=DNS:www.price.test"
```

输出是一大串 `.+...+++` 和最后一行 `-----`，这是生成密钥时的进度，正常。

| 参数 | 含义 |
|---|---|
| `req -x509` | 直接生成一张证书（而不是"申请文件"） |
| `-newkey rsa:2048` | 同时生成一把 2048 位的 RSA 私钥 |
| `-nodes` | 私钥不加密码（否则 nginx 每次启动都要你输密码） |
| `-days 365` | 有效期 365 天 |
| `-keyout`、`-out` | 私钥和证书存到哪 |
| `-subj "/CN=www.price.test"` | 证书的名字 |
| `-addext "subjectAltName=DNS:www.price.test"` | **证书适用的域名**。现在的浏览器只看这一项，不写会被判为域名不匹配 |

**步骤 2**：看文件和权限（实测）：

```bash
ubuntu@web01:~$ sudo ls -l /etc/ssl/certs/price.test.crt /etc/ssl/private/price.test.key
-rw-r--r-- 1 root root 1164 Dec 11 07:15 /etc/ssl/certs/price.test.crt
-rw------- 1 root root 1704 Dec 11 07:15 /etc/ssl/private/price.test.key
ubuntu@web01:~$ ls -ld /etc/ssl/private
drwx------ 2 root root 4096 Nov 25 06:06 /etc/ssl/private
```

私钥是 `600`、所在目录是 `700`：只有 root 能读。nginx 的 master 进程以 root 运行，启动时读入私钥，所以没问题（第 3 章）。这和第 9 章网站文件要让 www-data 能读正好相反：**私钥越少人能读越好**。

**步骤 3**：看证书里写了什么（实测）：

```bash
ubuntu@web01:~$ openssl x509 -in /etc/ssl/certs/price.test.crt -noout -subject -issuer -dates -ext subjectAltName
subject=CN=www.price.test
issuer=CN=www.price.test
notBefore=Dec 11 07:15:18 2026 GMT
notAfter=Dec 11 07:15:18 2027 GMT
X509v3 Subject Alternative Name: 
    DNS:www.price.test
```

`subject`（证书是谁的）和 `issuer`（谁签发的）一样，这就是"自签"。`notAfter` 是过期时间。以后证书出问题，第一件事就是用这条命令看域名和日期。

### 什么时候不该用自签证书

| 情况 | 原因 |
|---|---|
| 给外部用户、客户用的网站 | 每个访问者都会看到安全警告，而且会被教育成"警告点继续就行"，真正被攻击时也分不出来 |
| 有真实域名、服务器能被公网访问 | 用 14.4 节的免费正式证书，不比自签麻烦 |

---

## 14.2 listen 443 ssl，http 跳转到 https

### 💻 动手

**步骤 1**：修改 `web` 站点（仓库 [`code/ch14/web.conf`](../code/ch14/web.conf)）：

```nginx
# /etc/nginx/sites-available/web：www.price.test 改为 HTTPS（第 14 章）

# 80 端口只做一件事：把 http 的访问跳转到 https
server {
    listen 80;
    listen [::]:80;

    server_name www.price.test;

    return 301 https://$host$request_uri;      # 保留原来的路径和参数，只把 http 换成 https
}

server {
    listen 443 ssl;                             # ssl：这个端口上先做加密握手
    listen [::]:443 ssl;
    http2 on;                                   # 允许浏览器用 HTTP/2，更快

    server_name www.price.test;

    ssl_certificate     /etc/ssl/certs/price.test.crt;      # 证书（公开的）
    ssl_certificate_key /etc/ssl/private/price.test.key;    # 私钥（绝不能泄露）

    root /var/www/web;
    index index.html;

    location /api/ {
        proxy_pass http://127.0.0.1:5080;       # nginx 和 .NET 之间仍是 http，只在服务器内部
        include proxy_params;                   # 其中的 X-Forwarded-Proto 会告诉程序"访问者用的是 https"
    }

    location / {
        try_files $uri $uri/ /index.html;
    }

    location /assets/ {
        try_files $uri =404;
    }
}
```

一个网站现在是**两个 server 块**：80 的只负责跳转，443 的真正干活。

| 指令 | 含义 |
|---|---|
| `listen 443 ssl;` | 443 是 HTTPS 的标准端口；`ssl` 告诉 nginx 这个端口上的连接要先握手 |
| `http2 on;` | nginx 1.25 起的写法。老教程里写成 `listen 443 ssl http2;`，实测 `nginx -t` 会给出警告 `the "listen ... http2" directive is deprecated, use the "http2" directive instead` |
| `ssl_certificate`、`ssl_certificate_key` | 证书和私钥的位置 |
| `return 301 https://$host$request_uri;` | `$host` 是访问的域名，`$request_uri` 是路径加参数。跳转后用户输入的网址不变，只是换成 https |

HTTPS 协议版本不用另外写：第 4 章看过，`nginx.conf` 的 `http` 块里已经有 `ssl_protocols TLSv1.2 TLSv1.3;`，所有网站都继承它。

**步骤 2**：上传，再备份、覆盖、检查、reload：

```powershell
PS D:\nginx-study> scp ch14\web.conf ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ cp /etc/nginx/sites-available/web ~/nginx-backup/web.$(date +%Y%m%d-%H%M)
ubuntu@web01:~$ sudo cp ~/web.conf /etc/nginx/sites-available/web
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ sudo ss -tln | grep -E ':80 |:443 '
LISTEN  0  511     0.0.0.0:80      0.0.0.0:*
LISTEN  0  511     0.0.0.0:443     0.0.0.0:*
LISTEN  0  511        [::]:80         [::]:*
LISTEN  0  511        [::]:443        [::]:*
```

nginx 开始监听 443 了。

**步骤 3**：防火墙放行 443。第 3 章只放行了 `Nginx HTTP`（80），换成 `Nginx Full`（80 和 443）：

```bash
ubuntu@web01:~$ sudo ufw allow 'Nginx Full'
ubuntu@web01:~$ sudo ufw delete allow 'Nginx HTTP'
ubuntu@web01:~$ sudo ufw status
```

> ⚠️ 本步骤未在本章实测；`Nginx Full` 对应 `80,443/tcp` 是第 3 章实测的。云服务器还要在安全组里放行 TCP 443。

**步骤 4**：验证跳转（实测）：

```bash
ubuntu@web01:~$ curl -sI --resolve www.price.test:80:192.168.1.50 http://www.price.test/products/2?from=mail | grep -E 'HTTP|Location'
HTTP/1.1 301 Moved Permanently
Location: https://www.price.test/products/2?from=mail
```

路径 `/products/2` 和参数 `?from=mail` 都保留了。

`--resolve www.price.test:80:192.168.1.50` 是 curl 的一个参数，意思是"访问 `www.price.test` 的 80 端口时，直接连 `192.168.1.50`，不用去查域名"。服务器上没有改过 hosts 文件，不加它 curl 就不知道 `www.price.test` 在哪。和第 10 章用 `-H "Host: ..."` 相比，`--resolve` 更接近浏览器的真实行为：HTTPS 握手时要说出域名（14.3 节的 SNI），只改 Host 头做不到这一点。端口 80 和 443 要分别写，所以下面访问 https 时写的是 `:443:`。在 Windows 上已经改好 hosts 的话，直接 `curl.exe https://www.price.test/` 就行，不用这个参数。

**步骤 5**：用 https 访问（实测）：

```bash
ubuntu@web01:~$ curl -sS --resolve www.price.test:443:192.168.1.50 https://www.price.test/
curl: (60) SSL certificate OpenSSL verify result: self-signed certificate (18)
More details here: https://curl.se/docs/sslcerts.html
```

curl 和浏览器一样，不信任自签证书。两种绕过办法：

```bash
ubuntu@web01:~$ curl -s -k --resolve www.price.test:443:192.168.1.50 https://www.price.test/ | grep title
    <title>产品价格</title>
ubuntu@web01:~$ curl -sI --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 https://www.price.test/ | head -1
HTTP/2 200 
```

| 参数 | 含义 |
|---|---|
| `-k` | 不检查证书，直接连。只在测试时用 |
| `--cacert 证书` | "把这张证书当作可信的"。更好，因为它仍然会检查域名 |

`HTTP/2 200`：`http2 on;` 生效了。

**步骤 6**：程序看到的 scheme（实测）：

```bash
ubuntu@web01:~$ curl -s --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 https://www.price.test/api/whoami
{"instance":"1","remoteIp":"192.168.1.50","scheme":"https","host":"www.price.test","xForwardedFor":""}
```

`scheme` 是 `https`。nginx 和 PriceApi 之间明明是 http，但 `proxy_params` 里的 `X-Forwarded-Proto $scheme` 把"访问者用的是 https"转交了过去，第 12 章的 `UseForwardedHeaders` 据此修正了 `Request.Scheme`。程序里判断"是否安全连接"、生成跳转链接都会正确。

**步骤 7**：Windows 浏览器打开 `https://www.price.test`，会看到"你的连接不是专用连接"之类的警告（Chrome、Edge 的错误码是 `NET::ERR_CERT_AUTHORITY_INVALID`，无头浏览器实测得到的正是这个错误）。点"高级" → "继续前往"才能打开。打开 `http://www.price.test` 会被自动跳到 https。

> ⚠️ 浏览器警告页的界面文字未实机验证。

### 让 Windows 信任这张自签证书（可选）

只在你自己的电脑上消除警告，方便测试：

```powershell
PS C:\Users\zhang> scp ubuntu@192.168.1.50:/etc/ssl/certs/price.test.crt D:\nginx-study\
PS C:\Users\zhang> Import-Certificate -FilePath D:\nginx-study\price.test.crt -CertStoreLocation Cert:\CurrentUser\Root
```

Windows 会弹出确认框，选"是"。之后重新打开浏览器，`https://www.price.test` 不再警告。不需要了就在 `certmgr.msc` → "受信任的根证书颁发机构" → "证书" 里删掉 `www.price.test`。

> ⚠️ 本段在 Windows 上未实机验证。只对你这台电脑有效，**不要**把自签证书装到别人的电脑上代替正式证书。

### 🔍 拆解：一个网站两个 server 块

| 访问 | 进哪个 server | 结果 |
|---|---|---|
| `http://www.price.test/...` | 80 的那个 | 301 跳到 https |
| `https://www.price.test/...` | 443 的那个 | 正常页面和接口 |

它们的 `server_name` 一样，但端口不同，nginx 分别在 80 和 443 上按域名找，互不冲突。

### 改坏一处试试（1）：443 上漏了 ssl

把 `listen 443 ssl;` 写成 `listen 443;`。`nginx -t` 通过（实测），但用 https 访问（实测）：

```text
curl: (35) TLS connect error: error:0A00010B:SSL routines::wrong version number
```

443 端口上 nginx 在讲普通的 http（实测 `curl http://www.price.test:443/` 反而能拿到页面），浏览器发来加密握手，nginx 听不懂。看到 `wrong version number`，先查 `listen` 后面有没有 `ssl`。

### 改坏一处试试（2）：证书和私钥不是一对

先生成另一把私钥：

```bash
ubuntu@web01:~$ sudo openssl genrsa -out /root/other.key 2048
```

成功时不显示任何东西。然后 `sudo nano -l /etc/nginx/sites-available/web`，把 443 那个 server 里的 `ssl_certificate_key /etc/ssl/private/price.test.key;` 改成 `ssl_certificate_key /root/other.key;`，保存后 `sudo nginx -t` 实测：

```text
2026/12/11 07:15:32 [emerg] 17#17: SSL_CTX_use_PrivateKey("/root/other.key") failed (SSL: error:05800074:x509 certificate routines::key values mismatch)
nginx: configuration file /etc/nginx/nginx.conf test failed
```

`key values mismatch`：证书里的公钥和这把私钥对不上。续期、换证书时最容易把新证书配上旧私钥。把那一行改回 `/etc/ssl/private/price.test.key`，再 `sudo nginx -t` 确认通过，然后 `sudo rm /root/other.key`。

### 改坏一处试试（3）：证书文件名写错

实测：

```text
2026/12/11 07:15:33 [emerg] 38#38: cannot load certificate "/etc/ssl/certs/price-test.crt": BIO_new_file() failed (SSL: error:80000002:system library::No such file or directory:calling fopen(/etc/ssl/certs/price-test.crt, r) error:10000080:BIO routines::no such file)
nginx: configuration file /etc/nginx/nginx.conf test failed
```

报错很长，抓住 `cannot load certificate "文件名"` 和 `No such file or directory` 两处就够了。

### 什么时候不该强制跳转 https

| 情况 | 原因 |
|---|---|
| 还没有正式证书，网站要给别人用 | 跳到 https 后对方全是警告，不如先保持 http |
| 有老设备、老程序只会访问 http 的某个接口 | 给那个接口单独留 http，其余跳转 |

---

## 14.3 443 上的兜底站点

### 💻 动手

**步骤 1**：先看问题。`docs.price.test` 没有配 https，但访问一下（实测）：

```bash
ubuntu@web01:~$ curl -sS --cacert /etc/ssl/certs/price.test.crt --resolve docs.price.test:443:192.168.1.50 https://docs.price.test/
curl: (60) SSL: no alternative certificate subject name matches target hostname 'docs.price.test'
```

443 端口上只有一个 server（www），对不上的请求都交给它（第 10 章：没有 `default_server` 时交给第一个），于是出示了 `www.price.test` 的证书，域名不匹配。如果访问者点了"继续"，看到的是 React 页面。

**步骤 2**：第 10 章的兜底站点只管 80。给它加上 443（仓库 [`code/ch14/00-default.conf`](../code/ch14/00-default.conf)）：

```nginx
# /etc/nginx/sites-available/00-default：兜底站点，80 和 443 都管（第 14 章）
server {
    listen 80 default_server;
    listen [::]:80 default_server;
    server_name _;
    return 444;
}

server {
    listen 443 ssl default_server;
    listen [::]:443 ssl default_server;
    server_name _;
    ssl_reject_handshake on;                    # 不认识的域名，在加密握手阶段就拒绝，不需要证书
}
```

`ssl_reject_handshake on;`：握手时浏览器会先说出要访问的域名（这个机制叫 SNI），对不上就直接拒绝。这样兜底站点不需要准备证书。

加上兜底站点后，一个 https 请求到达 443 端口时 nginx 的选择过程：

```mermaid
graph TB
    A["https 请求到达 443"] --> B["握手的第一句话<br/>浏览器说出域名（SNI）"]
    B --> C{"443 上有 server_name<br/>对得上这个域名吗"}
    C -->|"www.price.test"| D["443 的 web 站点<br/>出示证书，正常访问"]
    C -->|"对不上<br/>docs、IP 或别的"| E["00-default<br/>ssl_reject_handshake<br/>握手就拒绝"]
```

80 端口上还是第 10 章的规则：对得上的 `server_name` 照常访问（`www.price.test` 会被 301 跳到 https），对不上的交给 `00-default`，`return 444` 断开。

**步骤 3**：检查、reload、验证（实测）：

```bash
ubuntu@web01:~$ curl -sS -k --resolve docs.price.test:443:192.168.1.50 https://docs.price.test/
curl: (35) TLS connect error: error:0A000458:SSL routines::tlsv1 unrecognized name
ubuntu@web01:~$ curl -sS -k https://192.168.1.50/
curl: (35) TLS connect error: error:0A000458:SSL routines::tlsv1 unrecognized name
```

连 `-k` 都进不去了：`unrecognized name`，服务器说"不认识这个名字"。`www.price.test` 不受影响。

---

## 14.4 用 certbot 申请正式证书

### 白话定义

Let's Encrypt 是一个免费的证书签发机构，所有主流浏览器都信任它。它签发的证书有效期 90 天。certbot 是它官方推荐的客户端：替你申请证书、把证书写进 nginx 配置、到期前自动续期。

申请时，Let's Encrypt 要确认"这个域名确实归你管"。最常用的办法是：它从互联网上访问 `http://你的域名/.well-known/acme-challenge/一串随机字符`，你的服务器能回答出来，就算证明了。所以有这几个前提：

| 前提 | 说明 |
|---|---|
| 一个真实的域名 | `.test` 不行。在域名服务商那里加一条 A 记录，指向服务器的**公网 IP** |
| 服务器能从互联网访问 80 端口 | 防火墙、云服务器安全组放行 80（验证走的是 http） |
| 服务器在中国大陆时，域名要先完成 ICP 备案 | 否则云服务商会拦截 80/443 端口的访问，验证失败 |
| nginx 里已经有这个域名的 `server` 块 | certbot 的 nginx 插件按 `server_name` 找到它并修改 |

> ⚠️ 本节需要真实的公网域名，测试环境做不到，**申请和续期的过程未实机验证**。下面实测过的只有：certbot 的安装、版本、插件和自动续期定时器。

### 💻 动手

下面用 `price.example.com` 代表你的真实域名。

**步骤 1**：安装 certbot 和 nginx 插件。Ubuntu 26.04 软件源里就有：

```bash
ubuntu@web01:~$ sudo apt install -y certbot python3-certbot-nginx
ubuntu@web01:~$ certbot --version
certbot 4.0.0
```

实测输出。看看装了哪些插件：

```bash
ubuntu@web01:~$ sudo certbot plugins
```

实测输出中的三项：`nginx`（Nginx Web Server plugin）、`standalone`、`webroot`。本节用 `nginx`。

**步骤 2**：先准备好普通的 http 站点，`server_name price.example.com;`，确认外网能用 `http://price.example.com` 访问。

**步骤 3**：申请并自动配置：

```bash
ubuntu@web01:~$ sudo certbot --nginx -d price.example.com
```

第一次运行会问你：

1. 联系邮箱（账号和重要通知用。注意：Let's Encrypt 从 2025 年 6 月起**不再发送证书快到期的提醒邮件**，续期是否正常要靠步骤 4 自己检查）；
2. 是否同意服务条款（输入 `Y`）；
3. 是否愿意接收新闻邮件（随意）。

成功后，certbot 会：

- 把证书放在 `/etc/letsencrypt/live/price.example.com/`，其中 `fullchain.pem` 是证书、`privkey.pem` 是私钥；
- 修改你的 `server` 块：加上 `listen 443 ssl`、`ssl_certificate`、`ssl_certificate_key`，以及 http 跳转 https；
- 自动 reload nginx。

改完的配置和 14.2 节自己写的基本一样，只是证书路径不同。你也可以用 `sudo certbot certonly --nginx -d price.example.com` 只申请证书、不改配置，再按 14.2 节自己写，路径换成：

```nginx
    ssl_certificate     /etc/letsencrypt/live/price.example.com/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/price.example.com/privkey.pem;
```

**步骤 4**：确认自动续期。安装 certbot 时已经带了一个 systemd 定时器（实测文件内容）：

```ini
# /usr/lib/systemd/system/certbot.timer
[Unit]
Description=Run certbot twice daily

[Timer]
OnCalendar=*-*-* 00,12:00:00
RandomizedDelaySec=43200
Persistent=true

[Install]
WantedBy=timers.target
```

每天两次执行 `certbot -q renew`（实测 `certbot.service` 里的 `ExecStart=/usr/bin/certbot -q renew --no-random-sleep-on-renew`），证书剩余不到 30 天时才真正续期。查看和演练：

```bash
ubuntu@web01:~$ systemctl list-timers certbot.timer
ubuntu@web01:~$ sudo certbot renew --dry-run
```

`--dry-run` 只演练续期过程，不保存证书。它成功了，以后的自动续期基本就不会出问题。

### 和 IIS 对照

| IIS | nginx + certbot |
|---|---|
| 服务器证书 → 导入 .pfx | 证书和私钥是两个文件，写在配置里。手上只有 IIS 用的 `.pfx`，用下面的命令拆成两个文件 |
| 网站 → 绑定 → 添加 https，选证书 | `listen 443 ssl;` + `ssl_certificate*` |
| URL 重写规则把 http 跳转到 https | `return 301 https://$host$request_uri;` |
| 用 win-acme 之类的工具申请 Let's Encrypt | `certbot --nginx` |

公司买的证书只给了 `.pfx` 文件（IIS 导出的也是这种），先上传到服务器家目录，再拆成 nginx 要的证书和私钥（实测，`Abc12345` 换成 .pfx 的密码）：

```bash
ubuntu@web01:~$ openssl pkcs12 -in ~/site.pfx -nokeys -out ~/site.crt -passin pass:Abc12345
ubuntu@web01:~$ openssl pkcs12 -in ~/site.pfx -nocerts -nodes -out ~/site.key -passin pass:Abc12345
ubuntu@web01:~$ sudo mv ~/site.crt /etc/ssl/certs/ && sudo mv ~/site.key /etc/ssl/private/
ubuntu@web01:~$ sudo chmod 600 /etc/ssl/private/site.key
```

| 参数 | 含义 |
|---|---|
| `-nokeys` | 只导出证书（包括中间证书），不要私钥 |
| `-nocerts -nodes` | 只导出私钥，并且不给私钥加密码（nginx 启动时不能输密码） |
| `-passin pass:密码` | .pfx 的密码。不写就会提示 `Enter Import Password:` 让你输入 |

导出的文件开头有几行 `Bag Attributes` 说明文字，不用删，nginx 会跳过它们（实测 `nginx -t` 通过）。配置里写 `ssl_certificate /etc/ssl/certs/site.crt;`、`ssl_certificate_key /etc/ssl/private/site.key;`。用完删掉家目录里的 `site.pfx`，它里面有私钥。

### 什么时候不该用 certbot

| 情况 | 做法 |
|---|---|
| 公司已经买了正式证书（比如通配符证书 `*.example.com`） | 把证书文件和私钥放到 `/etc/ssl/` 下，按 14.2 节写路径。证书机构发来的中间证书要拼在证书文件后面 |
| 服务器在内网，互联网访问不到 80 端口 | 用 DNS 验证方式（certbot 的 `--manual --preferred-challenges dns` 或 DNS 服务商插件），或者用公司内部 CA 签发的证书 |

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| 证书 | 营业执照：写着店名、有效期、发证机关，挂在门口给每个顾客看 |
| 私钥 | 公章：只有你有，丢了别人就能以你的名义签合同 |
| 自签证书 | 自己给自己写一张"营业执照"盖自己的章，顾客不认 |
| Let's Encrypt 验证 | 工商局的人来你店门口，看你能不能打开写着店名的那扇门 |
| http 跳转 https | 旧门口贴告示"请走新门"，并把人领过去 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `curl: (60) SSL certificate OpenSSL verify result: self-signed certificate (18)`；浏览器 `NET::ERR_CERT_AUTHORITY_INVALID`（实测） | 自签证书不被信任 | 测试时 `curl --cacert 证书` 或 `-k`；正式上线换 Let's Encrypt 证书 |
| `SSL: no alternative certificate subject name matches target hostname`（实测） | 证书里的域名不包括访问的域名；或者请求被别的网站的 443 接待了 | `openssl x509 -noout -ext subjectAltName` 看证书域名；加 443 兜底站点 |
| `wrong version number`（实测） | `listen 443` 漏了 `ssl` | 写成 `listen 443 ssl;` |
| `key values mismatch`（实测） | 证书和私钥不是一对 | 确认两个文件来自同一次申请 |
| 外面打不开 https，服务器上 `curl` 正常 | 防火墙或安全组没放行 443 | `sudo ufw allow 'Nginx Full'`；云服务器安全组加 TCP 443 |
| 程序生成的链接还是 http | 没有 `X-Forwarded-Proto` 或程序没 `UseForwardedHeaders` | `include proxy_params;` + 第 12 章的 .NET 设置（实测 scheme 为 https） |
| 证书 90 天后过期，网站打不开 | 续期失败（80 端口被关、域名解析改了） | `sudo certbot renew --dry-run` 检查；`sudo certbot certificates` 看每张证书还剩几天。Let's Encrypt 已不再发到期提醒邮件，要自己定期看 |

---

## 🎯 动手练习

**练习 1：查看证书剩余天数**

用一条 `openssl` 命令，**从网络上**（而不是读本地文件）取得 `www.price.test` 正在使用的证书的到期时间。

验收标准：输出 `notAfter=` 开头的一行，日期和 14.1 节步骤 3 看到的一致。

提示：`openssl s_client -connect 地址:443 -servername 域名` 会做一次握手并打印证书；把它的输出交给 `openssl x509 -noout -dates`。

**练习 2：给 docs.price.test 也配上 HTTPS**

为 `docs.price.test` 生成一张自签证书（文件名用 `docs.price.test.crt`、`docs.price.test.key`），改造 `price` 站点：80 跳转到 443，443 提供原来的内容。

验收标准：

- `curl -sI --resolve docs.price.test:80:192.168.1.50 http://docs.price.test/about | grep Location` 显示 `Location: https://docs.price.test/about`；
- `curl -s --cacert /etc/ssl/certs/docs.price.test.crt --resolve docs.price.test:443:192.168.1.50 https://docs.price.test/health` 显示 `ok`；
- `www.price.test` 仍然正常。

卡住了看文末参考答案。

---

## 📌 一句话总结

listen 443 ssl 加证书和私钥，80 端口 301 跳到 https，正式证书用 certbot。

## 下一章

配置初级和 HTTPS 都学完了。下一章开始"配置高级"：先认识 nginx 的变量，`$host`、`$request_uri` 这些到底是什么值，以及怎样用 `map` 按条件取值。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：`s_client` 和服务器握手，把证书打印出来；`-servername` 告诉服务器要哪个域名的证书（否则会被 443 兜底站点拒绝）；`</dev/null` 让它握手完就退出。

```bash
ubuntu@web01:~$ openssl s_client -connect 192.168.1.50:443 -servername www.price.test </dev/null 2>/dev/null | openssl x509 -noout -dates
notBefore=Dec 11 07:15:18 2026 GMT
notAfter=Dec 11 07:15:18 2027 GMT
```

这条命令对任何 https 网站都有效（把地址换成域名），可以用来检查正式证书还剩多久。

### 练习 2

思路：和 14.1、14.2 节完全一样，换一个域名。

```bash
ubuntu@web01:~$ sudo openssl req -x509 -newkey rsa:2048 -nodes -days 365 -keyout /etc/ssl/private/docs.price.test.key -out /etc/ssl/certs/docs.price.test.crt -subj "/CN=docs.price.test" -addext "subjectAltName=DNS:docs.price.test"
```

`price` 站点改成（仓库 [`code/ch14/answers/price-https.conf`](../code/ch14/answers/price-https.conf)）：

```nginx
# /etc/nginx/sites-available/price：docs.price.test 改为 HTTPS（第 14 章练习 2）
server {
    listen 80;
    listen [::]:80;
    server_name docs.price.test;
    return 301 https://$host$request_uri;
}

server {
    listen 443 ssl;
    listen [::]:443 ssl;
    http2 on;

    server_name docs.price.test;

    ssl_certificate     /etc/ssl/certs/docs.price.test.crt;
    ssl_certificate_key /etc/ssl/private/docs.price.test.key;

    root /var/www/price;
    index index.html;

    location / {
        try_files $uri $uri.html $uri/ =404;
    }

    location = /health {
        default_type text/plain;
        return 200 "ok\n";
    }

    location /files/ {
        autoindex on;
    }

    location ~ /\. {
        deny all;
    }
}
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -sI --resolve docs.price.test:80:192.168.1.50 http://docs.price.test/about | grep Location
Location: https://docs.price.test/about
ubuntu@web01:~$ curl -s --cacert /etc/ssl/certs/docs.price.test.crt --resolve docs.price.test:443:192.168.1.50 https://docs.price.test/health
ok
```

443 端口上现在有两个网站，nginx 根据握手时浏览器说出的域名（SNI）各自出示自己的证书。
