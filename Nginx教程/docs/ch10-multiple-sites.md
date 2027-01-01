# 第 10 章 一台服务器跑多个网站

> 第三部分"网站"的第 2 章。

## 这一章解决什么问题

公司只有一台服务器、一个公网 IP，却要放好几个系统：产品页面、产品资料、以后还有接口。它们都想用 80 端口，访问者也不愿意在网址后面加 `:8088` 这样的端口号。

在 IIS 上，你在网站"绑定"里填不同的"主机名"就能共用 80 端口。nginx 的做法一样：每个网站写自己的 `server_name`，nginx 看请求里的域名决定交给谁。这一章让第 8 章的 `price` 和第 9 章的 `web` 同时在 80 端口运行，再加一个兜底站点挡住不认识的访问。没有真实域名也能练：改 Windows 的 hosts 文件。

## 开始之前

- 上一章你已经会了：部署 React 的 `dist`，`web` 站点现在是 80 端口的 `default_server`，`price` 已停用。
- 第 1 章 1.3 节演示过：服务器按请求里的 `Host` 头分发，直接用 IP 访问 nginx.org 会被断开。本章在自己的服务器上配出同样的效果。
- 本章用的域名以 `.test` 结尾。`.test` 是专门留给测试用的，互联网上永远不会有人注册，不会和真实网站冲突。

| 域名 | 网站 | 网站目录 |
|---|---|---|
| `www.price.test` | React 页面（`web` 站点） | `/var/www/web` |
| `docs.price.test` | 产品资料（`price` 站点） | `/var/www/price` |

**本章的起点**：本章用仓库 `code/ch10/` 里的 `web.conf`、`price.conf` **整个替换**服务器上的 `web`、`price` 两个文件（10.1 节步骤 3 会先备份）。替换后：

| 之前加过的 | 替换后 |
|---|---|
| 第 8 章练习 1 给 `price` 加的 `location = /version` | 不再保留。需要的话照第 8 章答案再加一次 |
| 第 9 章练习 2 给 `web` 加的 `location /manual/` | 不再保留。本章练习 1 把手册做成一个独立的网站 `manual.price.test` |

本章 3 个新概念：**按域名选网站（server_name 匹配）**、**兜底站点和 444**、**用 hosts 文件模拟域名**。

---

## 10.1 两个网站共用 80 端口

### 白话定义

同一个端口上有多个 `server` 时，nginx 拿请求里的 `Host` 头（浏览器地址栏里的域名）和每个 `server` 的 `server_name` 比对：

1. 对上了哪个，就交给哪个；
2. 都对不上，交给这个端口上标了 `default_server` 的那个；
3. 没有任何一个标 `default_server`，交给这个端口上**第一个出现的** `server`。

### 🖼 图解

```mermaid
graph TB
    A["请求到达 192.168.1.50:80<br/>带着 Host 头"] --> B{"Host 是<br/>www.price.test 吗"}
    B -->|"是"| C["web 站点<br/>/var/www/web"]
    B -->|"不是"| D{"Host 是<br/>docs.price.test 吗"}
    D -->|"是"| E["price 站点<br/>/var/www/price"]
    D -->|"都不是<br/>（IP 或别的域名）"| F["default_server<br/>（10.2 节的兜底站点）"]
```

图里是一个一个比对的样子。nginx 实际上是查表，不按文件顺序比对，结果一样：对上哪个 `server_name` 就交给哪个，谁都对不上才交给 `default_server`。

### 💻 动手

**步骤 1**：在 Windows 上准备两个配置文件（仓库 [`code/ch10/`](../code/ch10/)）。

`web.conf`：

```nginx
# /etc/nginx/sites-available/web：React 页面，域名 www.price.test（第 10 章）
server {
    listen 80;                         # 不再是 default_server：只接待访问 www.price.test 的请求
    listen [::]:80;

    server_name www.price.test;

    root /var/www/web;
    index index.html;

    location / {
        try_files $uri $uri/ /index.html;
    }

    location /assets/ {
        try_files $uri =404;
    }
}
```

`price.conf`：

```nginx
# /etc/nginx/sites-available/price：产品资料站，域名 docs.price.test（第 10 章）
server {
    listen 80;
    listen [::]:80;

    server_name docs.price.test;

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

和上一章比，两处变化：`listen` 去掉了 `default_server`；`server_name` 从 `_` 换成了真实域名。

**步骤 2**：上传、备份、覆盖、启用两个站点：

```powershell
PS D:\nginx-study> scp ch10\web.conf ch10\price.conf ubuntu@192.168.1.50:~/
```

`scp` 后面可以一次写多个文件，最后一个参数是目标。

```bash
ubuntu@web01:~$ cp /etc/nginx/sites-available/web /etc/nginx/sites-available/price ~/nginx-backup/
ubuntu@web01:~$ sudo cp ~/web.conf /etc/nginx/sites-available/web
ubuntu@web01:~$ sudo cp ~/price.conf /etc/nginx/sites-available/price
ubuntu@web01:~$ sudo ln -s /etc/nginx/sites-available/price /etc/nginx/sites-enabled/
ubuntu@web01:~$ ls /etc/nginx/sites-enabled
price  web
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
ubuntu@web01:~$ sudo systemctl reload nginx
```

`web` 的软链接第 9 章就建好了，这里只启用 `price`。

**步骤 3**：在服务器上用 `curl` 模拟不同的域名。`-H "Host: ..."` 手动指定 Host 头，连接的还是 `192.168.1.50`（实测输出）：

```bash
ubuntu@web01:~$ curl -s -H "Host: www.price.test" http://192.168.1.50/ | grep -E 'id="root"|<h1>'
    <div id="root"></div>
ubuntu@web01:~$ curl -s -H "Host: docs.price.test" http://192.168.1.50/ | grep -E 'id="root"|<h1>'
  <h1>产品价格首页</h1>
```

`<div id="root">` 是 React 的 `index.html`，`<h1>产品价格首页</h1>` 是 `price` 的首页。同一个 IP、同一个端口，按域名分到了两个网站。

另一种写法 `--resolve 域名:端口:IP`，让 curl 把这个域名当作指向这个 IP，网址里就能直接写域名（实测）：

```bash
ubuntu@web01:~$ curl -s --resolve docs.price.test:80:192.168.1.50 http://docs.price.test/health
ok
```

**步骤 4**：用 IP 访问、用没登记的域名访问（实测）：

```bash
ubuntu@web01:~$ curl -s http://192.168.1.50/ | grep -E 'id="root"|<h1>'
  <h1>产品价格首页</h1>
ubuntu@web01:~$ curl -s -H "Host: shop.price.test" http://192.168.1.50/ | grep -E 'id="root"|<h1>'
  <h1>产品价格首页</h1>
```

### 🔍 拆解运行结果

步骤 4 的两个请求都对不上任何 `server_name`，也没有 `default_server`，于是走第 3 条规则：交给 80 端口上**第一个出现的** `server`。

谁是第一个：`include /etc/nginx/sites-enabled/*;` 按文件名的字母顺序读入，`price` 排在 `web` 前面。所以访问者用 IP、或者把随便一个域名解析到你的服务器，看到的都是产品资料站。这是"碰巧"的结果，加一个网站、改一个文件名就可能变成别的网站。下一节用兜底站点把它固定下来。

域名比对**不区分大小写**：`curl -H "Host: WWW.Price.Test"` 实测同样进了 React 站点。

### 和 IIS 对照

| IIS | nginx |
|---|---|
| 网站绑定：类型 http，IP "全部未分配"，端口 80，主机名 `www.price.test` | `listen 80;` + `server_name www.price.test;` |
| 一个网站绑定多个主机名 | `server_name docs.price.test manual.price.test;`，空格分开（实测 `manual.price.test` 访问 `/health` 返回 `ok`） |
| 主机名留空的那个绑定接收其余请求 | `listen 80 default_server;` |

### 改坏一处试试：两个网站写了同一个域名

把 `price` 的 `server_name` 也写成 `www.price.test`，`nginx -t` 实测：

```text
2026/12/11 06:58:51 [warn] 94#94: conflicting server name "www.price.test" on 0.0.0.0:80, ignored
2026/12/11 06:58:51 [warn] 94#94: conflicting server name "www.price.test" on [::]:80, ignored
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
```

注意结尾是 `test is successful`。这只是 `[warn]` 警告，nginx 照样能 reload，后读到的那个 `server_name` 被忽略（`ignored`），访问 `www.price.test` 永远进先读到的那个网站。**`nginx -t` 通过了也要看一眼有没有 `[warn]`**。

### 改坏一处试试：域名太长

`server_name` 写一个 80 多个字符的长域名，`nginx -t` 实测：

```text
2026/12/11 06:58:51 [emerg] 97#97: could not build server_names_hash, you should increase server_names_hash_bucket_size: 64
nginx: configuration file /etc/nginx/nginx.conf test failed
```

nginx 内部用一张表存所有域名，每格默认 64 字节，装不下就报这个错。第 4 章看到 `nginx.conf` 里有一行被注释掉的 `# server_names_hash_bucket_size 64;`，就是为这种情况准备的。把它改成 `server_names_hash_bucket_size 128;`（去掉 `#`），或者在 `conf.d` 里新建一个 `.conf` 文件写这一行（实测：新建 `/etc/nginx/conf.d/server-names.conf`，内容 `server_names_hash_bucket_size 128;`，同一个长域名 `nginx -t` 就通过了）。

### 什么时候不该按域名分网站

| 情况 | 原因 |
|---|---|
| 内部小工具，不想申请域名 | 可以用不同端口区分（第 7 章练习 1），但每个端口都要在防火墙放行 |
| 两个"网站"其实是同一个系统的页面和接口 | 放在同一个域名下按路径分（`/` 给页面、`/api/` 给接口），第 13 章就这样做，还能避免跨域问题 |

---

## 10.2 兜底站点和 444

### 白话定义

专门建一个只写 `default_server` 的站点，用来接待"对不上任何域名"的请求，并且**不给任何内容**。这样：

- 有人用 IP 扫描你的服务器，看不到任何网站；
- 别人把他的域名解析到你的 IP（误配或恶意），也不会显示你的网站。

`return 444;` 是 nginx 自己定义的特殊代码（HTTP 标准里没有 444）：不发送任何响应，直接关闭连接。

### 💻 动手

**步骤 1**：兜底站点配置 `00-default.conf`：

```nginx
# /etc/nginx/sites-available/00-default：兜底站点（第 10 章）
# 用 IP 或者没登记的域名访问时，由它接待，直接断开连接，不暴露任何网站
server {
    listen 80 default_server;
    listen [::]:80 default_server;

    server_name _;

    return 444;                        # 444 是 nginx 专用的：不回任何内容，直接关闭连接
}
```

文件名用 `00-` 开头，在 `sites-enabled` 里排在最前面，一眼就能看出它是兜底的。真正起作用的是 `default_server`，不是文件名。

**步骤 2**：上传、启用：

```powershell
PS D:\nginx-study> scp ch10\00-default.conf ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ sudo cp ~/00-default.conf /etc/nginx/sites-available/00-default
ubuntu@web01:~$ sudo ln -s /etc/nginx/sites-available/00-default /etc/nginx/sites-enabled/
ubuntu@web01:~$ ls /etc/nginx/sites-enabled
00-default  price  web
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
```

**步骤 3**：验证（实测输出）：

```bash
ubuntu@web01:~$ curl -sS http://192.168.1.50/
curl: (52) Empty reply from server
ubuntu@web01:~$ curl -sS -H "Host: shop.price.test" http://192.168.1.50/
curl: (52) Empty reply from server
ubuntu@web01:~$ curl -s -H "Host: www.price.test" http://192.168.1.50/ | grep -E 'id="root"|<h1>'
    <div id="root"></div>
```

`Empty reply from server`：连接建立了，但服务器什么都没回就关了。登记过的域名照常工作。

在 Windows 浏览器里打开 `http://192.168.1.50`，会显示类似"该网页无法正常运作 / 未发送任何数据"（Chrome、Edge 的错误码是 `ERR_EMPTY_RESPONSE`）。

> ⚠️ 浏览器的提示文字未实机验证。

### 🔍 拆解

| 请求 | 结果 | 依据 |
|---|---|---|
| `Host: www.price.test` | web 站点 | `server_name` 对上 |
| `Host: docs.price.test` | price 站点 | `server_name` 对上 |
| `Host: 192.168.1.50`（直接用 IP） | 444 断开 | 对不上，交给 `default_server` |
| `Host: shop.price.test` | 444 断开 | 同上 |

### 改坏一处试试：从此不能用 IP 访问了

前面几章你都用 `http://192.168.1.50` 访问，现在不行了。这正是兜底站点的目的。要访问网站，就得用域名，下一节在 Windows 上配好域名。

如果你暂时还需要用 IP 访问某个网站，把那个网站的 `default_server` 加回去、删掉兜底站点的软链接即可。

### 什么时候不该用 444

| 情况 | 原因 |
|---|---|
| 服务器只有一个网站，也没有域名 | 用 IP 访问就是正常用法，让这个网站当 `default_server` 就行（第 7、9 章的写法） |
| 公司内网，同事习惯用 IP 打开 | 444 会让他们以为服务器坏了。可以改成 `return 404;`，或者跳转到正确的域名（第 16 章） |
| 配了 HTTPS 的 443 端口 | 兜底站点在 443 上需要有证书才能完成握手，第 14 章再处理 |

---

## 10.3 在 Windows 上用 hosts 文件模拟域名

### 白话定义

浏览器拿到域名，要先查出它对应的 IP 才能连接。Windows 在问 DNS 服务器之前，会先看本机的 hosts 文件 `C:\Windows\System32\drivers\etc\hosts`。在里面写一行"IP 域名"，就等于告诉自己的电脑"这个域名在这台服务器上"。只对你这台电脑生效，别人的电脑不受影响。

### 🖼 图解

```mermaid
graph TB
    A["浏览器打开 http://www.price.test"] --> B["查 hosts 文件<br/>找到 192.168.1.50"]
    B --> C["连接 192.168.1.50:80<br/>Host: www.price.test"]
    C --> D["nginx 按 server_name<br/>交给 web 站点"]
```

### 💻 动手

> ⚠️ 本节在 Windows 上的操作未实机验证（测试环境没有 Windows）。

**步骤 1**：以管理员身份打开记事本：按 `Win` 键，输入 `记事本`，在"记事本"上右键 → "以管理员身份运行"。不用管理员身份打开，保存时会提示没有权限。

**步骤 2**：记事本里 `文件` → `打开`，路径栏输入 `C:\Windows\System32\drivers\etc\hosts`，右下角文件类型选"所有文件"，打开。

**步骤 3**：在文件最后加一行，保存：

```text
192.168.1.50    www.price.test docs.price.test
```

一行写一个 IP，后面可以跟多个域名，用空格分开。以 `#` 开头的行是注释。

**步骤 4**：在 PowerShell 里确认 Windows 已经认出这个域名：

```powershell
PS C:\Users\zhang> ping -n 1 www.price.test
```

输出里应出现 `正在 Ping www.price.test [192.168.1.50]`。即使 ping 不通（服务器防火墙没放行 ping），只要方括号里的 IP 对，就说明 hosts 生效了。

**步骤 5**：用 Windows 自带的 `curl.exe` 访问：

```powershell
PS C:\Users\zhang> curl.exe -s http://docs.price.test/health
ok
```

**步骤 6**：浏览器打开 `http://www.price.test`，看到第 9 章的 React 页面；打开 `http://docs.price.test`，看到产品价格首页；打开 `http://192.168.1.50`，显示"未发送任何数据"。

**一定要在地址栏里写上 `http://`**。只输入 `www.price.test`，浏览器可能把它当成搜索关键字，或者自动改成 `https://`（现在还没有 HTTPS，会打不开）。

### 改坏一处试试：浏览器开着代理

如果电脑设置了代理（第 1 章 1.2 节），浏览器会把 `www.price.test` 交给代理去访问，而代理不知道你的 hosts 文件，就打不开。`curl.exe` 默认不走系统代理，所以会出现"curl 能访问、浏览器打不开"。在代理设置里关掉代理，或者在"请勿对以下条目开头的地址使用代理服务器"里加上 `*.price.test`。

> ⚠️ 本条未实机验证。

### 什么时候不该用 hosts 文件

| 情况 | 原因 |
|---|---|
| 网站要给全公司或者外部用户用 | 不可能让每个人都改 hosts。要在公司 DNS 服务器上加记录，或者注册真实域名并在域名服务商那里加 A 记录指向服务器公网 IP（第 14 章申请正式证书时需要） |
| 测试完忘了删 | 以后真的有了同名域名，你的电脑还会连到旧 IP。测试完把这一行删掉或在前面加 `#` |

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| server_name | 同一栋楼里几家公司共用一个大门，前台问"您找哪家"，按回答带到不同楼层 |
| 没有 default_server 时交给第一个 | 访客说不清找谁，前台就随手带到名单上的第一家，那家公司莫名其妙接待了陌生人 |
| 兜底站点 444 | 前台规定：说不出公司名字的，一律不让进 |
| hosts 文件 | 你手机里的私人通讯录：别人查不到这个号码，但你自己拨这个名字就能打通 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 用 IP 或陌生域名访问，看到的是某个网站，而且加了新网站以后又变成了别的网站（实测） | 没有 `default_server`，nginx 交给第一个读到的 `server`（按文件名排序） | 建兜底站点 `00-default`，`listen 80 default_server;` + `return 444;` |
| `nginx -t` 通过，但有 `conflicting server name ... ignored`，某个网站怎么也访问不到（实测） | 两个 `server` 写了同一个域名，后读到的被忽略 | `grep -rn server_name /etc/nginx/sites-enabled/` 找出重复的（`-r` 在目录里逐个文件找，`-n` 显示行号，每行开头是"文件名:行号:"） |
| `could not build server_names_hash, you should increase server_names_hash_bucket_size: 64`（实测） | 有一个很长的域名 | `nginx.conf` 里打开 `server_names_hash_bucket_size 128;` |
| 改了 hosts，浏览器还是打不开 | 没用管理员身份保存（文件没改成功）；浏览器走了代理；地址栏没写 `http://` 被改成了 https；Windows 还记着改 hosts 之前查到的结果 | 用记事本重新打开 hosts 确认那一行在；关代理；地址栏写全 `http://`；在 PowerShell 里执行 `ipconfig /flushdns` 清掉 Windows 的域名缓存，再关掉浏览器重新打开。⚠️ 未实机验证 |
| `server_name` 写成 `www.price.test:80` 或 `http://www.price.test` | `server_name` 只写域名 | 写成 `server_name www.price.test;`，端口写在 `listen` 里 |

---

## 🎯 动手练习

**练习 1：第三个网站**

再建一个站点 `manual`：域名 `manual.price.test`，网站目录用第 9 章的 `/srv/manual`，首页是 `guide.html`。

注意：10.1 节"和 IIS 对照"里演示过给 `price` 加 `manual.price.test`。如果你照着做了，先把它从 `price` 的 `server_name` 里删掉，否则会出现 `conflicting server name`。

验收标准：

- `curl -s -H "Host: manual.price.test" http://192.168.1.50/` 显示 `<h1>操作手册</h1>`；
- `www.price.test`、`docs.price.test` 不受影响；
- `sudo nginx -t` 的输出里没有任何 `[warn]`。

**练习 2：把兜底改成 404**

把兜底站点从 `return 444;` 改成返回 404 和一行纯文本 `unknown site`。

验收标准：`curl -s -w ' %{http_code}\n' http://192.168.1.50/` 显示 `unknown site 404`。

卡住了看文末参考答案。

---

## 📌 一句话总结

同一端口按 server_name 分网站，再加一个 default_server 兜底。

## 下一章

前端网站都放好了。下一章进入第四部分：把 .NET 10 程序发布到 Ubuntu，做成开机自动启动的系统服务。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：和 10.1 节一样再写一个 `server`；`index` 改成 `guide.html`。

```nginx
# /etc/nginx/sites-available/manual：操作手册站点（第 10 章练习 1）
server {
    listen 80;
    listen [::]:80;

    server_name manual.price.test;

    root /srv/manual;
    index guide.html;
}
```

```bash
ubuntu@web01:~$ sudo cp ~/manual.conf /etc/nginx/sites-available/manual
ubuntu@web01:~$ sudo ln -s /etc/nginx/sites-available/manual /etc/nginx/sites-enabled/
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -s -H "Host: manual.price.test" http://192.168.1.50/
<h1>操作手册</h1>
```

文件在仓库 [`code/ch10/answers/manual.conf`](../code/ch10/answers/manual.conf)。Windows 上要用浏览器访问，hosts 那一行后面加上 `manual.price.test`。

### 练习 2

思路：`return` 第二个参数是返回的文字；用 `default_type` 让它按纯文本显示（第 8 章 `/health` 的写法）。

```nginx
# /etc/nginx/sites-available/00-default：兜底站点，返回 404（第 10 章练习 2）
server {
    listen 80 default_server;
    listen [::]:80 default_server;

    server_name _;

    default_type text/plain;
    return 404 "unknown site";
}
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -s -w ' %{http_code}\n' http://192.168.1.50/
unknown site 404
```

文字末尾没写 `\n`，所以 `-w` 输出的状态码紧跟在同一行。文件在 [`code/ch10/answers/00-default-404.conf`](../code/ch10/answers/00-default-404.conf)。后面的章节继续用 444 版本。
