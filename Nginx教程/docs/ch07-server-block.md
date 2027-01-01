# 第 7 章 server 块：建自己的第一个站点

> 配置初级第 4 章。

## 这一章解决什么问题

到现在为止，你一直在用 nginx 自带的默认站点。真正上线时，你要放自己的网站：自己的目录、自己的首页，以后还要加自己的规则。在 IIS 上这是"添加网站"，填物理路径、端口、主机名。

在 nginx 上，一个网站就是一个 `server` 块。这一章写出"产品价格"网站的 `server` 块，启用它，停用默认站点，并弄清楚访问一个目录时 nginx 是怎么决定返回哪个文件的。

## 开始之前

- 上一章你已经会了：改配置的固定流程，备份、修改、`sudo nginx -t`、`sudo systemctl reload nginx`、访问验证。
- 第 4 章知道了：网站配置放 `sites-available`，在 `sites-enabled` 里建软链接才生效。
- 服务器上现在只启用了默认站点 `default`。

本章 3 个新概念：**server 块的四条基本指令**、**启用和停用站点（软链接）**、**访问目录时的规则（index、301、403）**。

---

## 7.1 准备网站文件

### 💻 动手

**步骤 1**：在 Windows 的 `D:\nginx-study` 下建文件夹 `price`，按下面的结构放文件。内容可以从仓库 [`code/ch07/price/`](../code/ch07/price/) 复制，记事本保存为 UTF-8：

```text
D:\nginx-study\price
├── index.html          ← 首页
├── about.html          ← 关于我们
├── docs
│   └── index.html      ← 使用说明（一个有首页的子目录）
└── files
    ├── notice.txt      ← 一个没有首页的子目录，放下载文件
    └── price-2026.csv
```

`index.html`：

```html
<!-- /var/www/price/index.html：产品价格站点首页 -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>产品价格</title>
</head>
<body>
  <h1>产品价格首页</h1>
  <p><a href="/about.html">关于我们</a> · <a href="/docs/">使用说明</a></p>
</body>
</html>
```

`about.html`：

```html
<!-- /var/www/price/about.html：关于页面 -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>关于我们</title>
</head>
<body>
  <h1>关于我们</h1>
</body>
</html>
```

`docs\index.html`：

```html
<!-- /var/www/price/docs/index.html：使用说明目录的首页 -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>使用说明</title>
</head>
<body>
  <h1>使用说明</h1>
</body>
</html>
```

`files\notice.txt`：

```text
2026 年 12 月价格调整通知
```

`files\price-2026.csv`：

```text
型号,单价
US-100,12800
US-200,25600
```

**步骤 2**：上传到服务器家目录：

```powershell
PS D:\nginx-study> scp -r price ubuntu@192.168.1.50:~/
```

**步骤 3**：登录服务器，复制到 `/var/www/price`：

```bash
ubuntu@web01:~$ sudo cp -r ~/price /var/www/price
ubuntu@web01:~$ tree /var/www/price
```

实测输出：

```text
/var/www/price
├── about.html
├── docs
│   └── index.html
├── files
│   ├── notice.txt
│   └── price-2026.csv
└── index.html

3 directories, 5 files
```

为什么不直接 `scp` 到 `/var/www/price`：第 2 章讲过，普通用户不能写 `/var/www`，scp 又不能加 sudo。

---

## 7.2 写 server 块

### 白话定义

`server` 块描述**一个网站**：它在哪个端口接待访问（`listen`）、它叫什么名字（`server_name`）、文件放在哪（`root`）、访问目录时找哪个文件（`index`）。这四条是每个静态网站都要写的。

### 💻 动手

**步骤 1**：在 Windows 的 `D:\nginx-study` 下用记事本新建 `price.conf`（仓库 [`code/ch07/price.conf`](../code/ch07/price.conf)）：

```nginx
# /etc/nginx/sites-available/price：产品价格站点（第 7 章）
server {
    listen 80 default_server;          # 80 端口；default_server：别的站点都对不上时由它接待
    listen [::]:80 default_server;     # 同上，IPv6

    server_name _;                     # 还没有域名，先写 _（不会和任何真实域名重名）

    root /var/www/price;               # 网站文件放在这里
    index index.html;                  # 访问目录时，找这个文件
}
```

**步骤 2**：上传，再放到 `sites-available` 里，文件名就叫 `price`（Ubuntu 的习惯是不带扩展名，`sites-enabled/*` 也不看扩展名）：

```powershell
PS D:\nginx-study> scp price.conf ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ sudo cp ~/price.conf /etc/nginx/sites-available/price
```

### 🔍 拆解：四条指令

| 指令 | 这里的值 | 含义 | 和 IIS 对照 |
|---|---|---|---|
| `listen` | `80 default_server` | 在 80 端口接待。`default_server` 的含义见下面 | 网站绑定里的"端口" |
| `server_name` | `_` | 这个网站的域名，可以写多个，用空格分开 | 网站绑定里的"主机名" |
| `root` | `/var/www/price` | 网站文件的根目录。访问 `/about.html` 就去找 `/var/www/price/about.html` | 网站的"物理路径" |
| `index` | `index.html` | 访问目录时找的文件，可以写多个，按顺序找 | "默认文档" |

**`server_name _` 和 `default_server` 是什么关系**：

一台服务器上的多个网站都监听 80 端口时，nginx 按请求里的 `Host` 头（访问者输入的域名，第 1 章 1.3 节）去和每个网站的 `server_name` 比对，对上谁就交给谁。都对不上时（比如访问者直接输入 IP 地址），交给这个端口上标了 `default_server` 的那个网站。

| 写法 | 作用 |
|---|---|
| `server_name _;` | `_` 只是一个不可能是真实域名的占位名字，本身**没有**"匹配所有"的意思 |
| `listen 80 default_server;` | 这才是"对不上的都归我"。同一个端口只能有一个 `default_server` |

现在没有域名，访问者都用 IP 访问，所以全都由 `default_server` 接待。第 10 章配多个网站时，再用真实的 `server_name` 区分。

**一个端口上谁都没写 `default_server` 怎么办**：nginx 就把这个端口上**第一个读到的** `server` 块当作默认网站。"第一个"按第 4 章讲的读入顺序：`conf.d/*.conf` 先于 `sites-enabled/*`，同一个目录里按文件名的字母顺序。这种情况下，新加一个文件名排在前面的网站，默认网站就悄悄换了，所以**总是明确写上 `default_server`**。

一个请求到了 80 端口，nginx 选网站的过程：

```mermaid
graph TB
    A["请求到达 80 端口"] --> B{"Host 头和某个网站的<br/>server_name 对得上吗"}
    B -->|"对得上"| C["交给那个网站"]
    B -->|"对不上（比如用 IP 访问）"| D{"这个端口上有网站<br/>写了 default_server 吗"}
    D -->|"有"| E["交给 default_server<br/>的那个网站"]
    D -->|"没有"| F["交给这个端口上<br/>第一个读到的网站"]
```

---

## 7.3 启用新站点，停用默认站点

以后每加一个网站都是这几步，先看全貌：

```mermaid
graph TB
    A["配置文件放进<br/>sites-available/price"] --> B["ln -s 建软链接<br/>到 sites-enabled/"]
    B --> C{"sudo nginx -t<br/>通过吗"}
    C -->|"不通过"| D["按报错修改<br/>比如两个 default_server"]
    D --> C
    C -->|"通过"| E["sudo systemctl reload nginx"]
    E --> F["curl 或浏览器<br/>访问验证"]
```

### 💻 动手

**步骤 1**：备份（第 6 章的习惯）。这次要动的是 `sites-enabled` 目录，记录一下它现在的样子：

```bash
ubuntu@web01:~$ ls -l /etc/nginx/sites-enabled > ~/nginx-backup/sites-enabled.20261201-1000.txt
```

**步骤 2**：在 `sites-enabled` 里建软链接，启用 `price`：

```bash
ubuntu@web01:~$ sudo ln -s /etc/nginx/sites-available/price /etc/nginx/sites-enabled/
ubuntu@web01:~$ ls -l /etc/nginx/sites-enabled
```

实测输出：

```text
total 0
lrwxrwxrwx 1 root root 34 Nov 25 06:27 default -> /etc/nginx/sites-available/default
lrwxrwxrwx 1 root root 32 Dec  1 08:35 price -> /etc/nginx/sites-available/price
```

`default` 的时间是第 3 章安装 nginx 时建链接的时间，`price` 是刚刚建的。

| `ln -s` 的写法 | 含义 |
|---|---|
| `ln -s 目标 链接放在哪` | 建一个软链接（`-s`，symbolic），指向"目标" |
| 目标写**完整路径** `/etc/nginx/sites-available/price` | 软链接里存的就是这串文字，写完整路径最不容易出错（见"改坏一处"） |
| 链接位置写目录 `/etc/nginx/sites-enabled/` | 链接名自动和目标同名，叫 `price` |

**步骤 3**：检查：

```bash
ubuntu@web01:~$ sudo nginx -t
```

实测输出：

```text
2026/12/01 08:35:28 [emerg] 13#13: a duplicate default server for 0.0.0.0:80 in /etc/nginx/sites-enabled/price:3
nginx: configuration file /etc/nginx/nginx.conf test failed
```

不通过。`default` 和 `price` 都写了 `listen 80 default_server`，同一个端口出现了两个默认站点。幸好先检查了，没有直接 reload。

**步骤 4**：停用默认站点。只删 `sites-enabled` 里的软链接，`sites-available/default` 留着当参考：

```bash
ubuntu@web01:~$ sudo rm /etc/nginx/sites-enabled/default
ubuntu@web01:~$ ls -l /etc/nginx/sites-enabled
```

实测输出：

```text
total 0
lrwxrwxrwx 1 root root 32 Dec  1 08:35 price -> /etc/nginx/sites-available/price
```

`rm` 一个软链接，只删除链接本身，不会删除它指向的文件：

```bash
ubuntu@web01:~$ ls /etc/nginx/sites-available
default  price
```

**步骤 5**：再检查，通过后 reload：

```bash
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
ubuntu@web01:~$ sudo systemctl reload nginx
```

**步骤 6**：验证：

```bash
ubuntu@web01:~$ curl -s http://192.168.1.50/ | grep '<h1>'
  <h1>产品价格首页</h1>
ubuntu@web01:~$ curl -s http://192.168.1.50/about.html | grep '<h1>'
  <h1>关于我们</h1>
```

Windows 浏览器打开 `http://192.168.1.50`：

![产品价格首页](images/ch07-产品价格首页.png)

*图 7-1：启用 price 站点后的首页（无头浏览器实测截图）。*

### 改坏一处试试（1）：软链接用了相对路径

有人习惯先 `cd` 进目录再建链接：

```bash
ubuntu@web01:~$ cd /etc/nginx/sites-available
ubuntu@web01:/etc/nginx/sites-available$ sudo rm /etc/nginx/sites-enabled/price
ubuntu@web01:/etc/nginx/sites-available$ sudo ln -s price ../sites-enabled/price
ubuntu@web01:/etc/nginx/sites-available$ ls -l /etc/nginx/sites-enabled
```

实测输出：

```text
total 0
lrwxrwxrwx 1 root root 5 Dec  1 08:35 price -> price
```

链接里存的是 `price` 这 5 个字。软链接里的相对路径是**相对于链接所在的目录**（`sites-enabled`）来解释的，所以它指向 `sites-enabled/price`，也就是它自己：

```bash
ubuntu@web01:/etc/nginx/sites-available$ sudo nginx -t
```

实测输出：

```text
2026/12/01 08:35:29 [emerg] 33#33: open() "/etc/nginx/sites-enabled/price" failed (40: Too many levels of symbolic links) in /etc/nginx/nginx.conf:61
nginx: configuration file /etc/nginx/nginx.conf test failed
```

`Too many levels of symbolic links`：链接指向自己，绕不出来。删掉重建，目标写完整路径：

```bash
ubuntu@web01:/etc/nginx/sites-available$ sudo rm /etc/nginx/sites-enabled/price
ubuntu@web01:/etc/nginx/sites-available$ sudo ln -s /etc/nginx/sites-available/price /etc/nginx/sites-enabled/
ubuntu@web01:/etc/nginx/sites-available$ cd
ubuntu@web01:~$ sudo nginx -t
```

最后的 `cd` 不带参数，回到家目录。

### 改坏一处试试（2）：先建链接，后放配置文件

如果 `sites-available/price` 还不存在就建了链接（比如文件名打错了），`nginx -t` 实测报：

```text
2026/12/01 08:35:21 [emerg] 22#22: open() "/etc/nginx/sites-enabled/price" failed (2: No such file or directory) in /etc/nginx/nginx.conf:61
nginx: configuration file /etc/nginx/nginx.conf test failed
```

`No such file or directory`：链接指向的文件不存在。用 `ls -l /etc/nginx/sites-enabled` 看箭头后面的路径，和 `ls /etc/nginx/sites-available` 对一对。

### 什么时候不该停用 default

| 情况 | 说明 |
|---|---|
| 服务器上有多个网站，并且都配了 `server_name` | 可以保留一个"兜底"站点，专门接待用 IP 或未知域名访问的请求，返回 404 或者拒绝，避免随便哪个域名指过来都显示你的网站。第 10 章会这样做 |

本章只有一个网站，让它兼任默认站点最简单。

---

## 7.4 访问目录时的三种结果

### 🖼 图解

```mermaid
graph TB
    A["请求 /docs 或 /files/"] --> B{"对应的是目录吗"}
    B -->|"是，但网址末尾没有 /"| C["301 跳转到加了 / 的网址"]
    B -->|"是，网址末尾有 /"| D{"目录里有 index<br/>写的文件吗"}
    D -->|"有"| E["200 返回这个文件"]
    D -->|"没有"| F["403 禁止列出目录"]
```

### 💻 动手

**步骤 1**：目录末尾不带 `/`：

```bash
ubuntu@web01:~$ curl -sI http://192.168.1.50/docs
```

实测输出：

```text
HTTP/1.1 301 Moved Permanently
Server: nginx/1.28.3 (Ubuntu)
Date: Tue, 01 Dec 2026 08:35:36 GMT
Content-Type: text/html
Content-Length: 178
Location: http://192.168.1.50/docs/
Connection: keep-alive
```

**步骤 2**：带 `/`：

```bash
ubuntu@web01:~$ curl -s http://192.168.1.50/docs/ | grep '<h1>'
  <h1>使用说明</h1>
```

**步骤 3**：没有首页的目录：

```bash
ubuntu@web01:~$ curl -sI http://192.168.1.50/files/
```

实测输出：

```text
HTTP/1.1 403 Forbidden
Server: nginx/1.28.3 (Ubuntu)
Date: Tue, 01 Dec 2026 08:35:36 GMT
Content-Type: text/html
Content-Length: 162
Connection: keep-alive
```

看错误日志：

```bash
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/error.log
```

实测输出：

```text
2026/12/01 08:35:36 [error] 33#33: *5 directory index of "/var/www/price/files/" is forbidden, client: 192.168.1.50, server: _, request: "HEAD /files/ HTTP/1.1", host: "192.168.1.50"
```

**步骤 4**：目录里的文件直接要，是可以的：

```bash
ubuntu@web01:~$ curl -s http://192.168.1.50/files/notice.txt
2026 年 12 月价格调整通知
```

### 🔍 拆解运行结果

| 请求 | 结果 | 原因 |
|---|---|---|
| `/docs` | 301，`Location: http://192.168.1.50/docs/` | `docs` 是目录。nginx 让浏览器换成带 `/` 的网址，这样页面里的相对链接才会以 `/docs/` 为基准。浏览器会自动跟着跳，你几乎察觉不到 |
| `/docs/` | 200，`docs/index.html` | 目录里有 `index` 指定的 `index.html` |
| `/files/` | 403 | 目录里没有 `index.html`。nginx 默认**不列出目录里的文件**，返回 403，日志写 `directory index ... is forbidden` |
| `/files/notice.txt` | 200 | 直接指定了文件名，和 `index` 无关 |

和 IIS 一样：IIS 默认也不开"目录浏览"，没有默认文档时返回 403。如果确实要列出文件，第 8 章会在 `/files/` 上打开 nginx 的目录列表功能。

日志里的 `server: _` 告诉你这个请求由 `server_name` 为 `_` 的网站处理，多个网站时靠它判断请求进了哪个网站。

### 改坏一处试试：index 写成网站里没有的文件名

用 `sudo nano -l /etc/nginx/sites-available/price` 打开配置，把第 9 行 `index index.html;` 改成 `index default.htm;`（IIS 用户的习惯），保存后 `sudo nginx -t && sudo systemctl reload nginx`，再访问首页：

```bash
ubuntu@web01:~$ curl -sI http://192.168.1.50/ | head -1
HTTP/1.1 403 Forbidden
```

错误日志（实测）：

```text
2026/12/01 08:45:28 [error] 25#25: *1 directory index of "/var/www/price/" is forbidden, client: 192.168.1.50, server: _, request: "HEAD / HTTP/1.1", host: "192.168.1.50"
```

首页也是一个目录 `/`，里面找不到 `default.htm`，于是 403。网站上线后首页 403，先查 `index` 和文件名是否一致。同样用 `sudo nano -l` 把第 9 行改回 `index index.html;`，再 `sudo nginx -t && sudo systemctl reload nginx`。

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| server 块 | 一家店铺的登记表：门牌（端口）、招牌（域名）、仓库地址（root）、进门先看哪块展板（index） |
| default_server | 商场的总服务台：顾客说不清找哪家店时，都先带到这里 |
| 软链接启用 | 把店铺的登记表复印件贴到商场导览牌上；撕下复印件，店铺就不再对外营业，原件还在档案里 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `a duplicate default server for 0.0.0.0:80 in /etc/nginx/sites-enabled/price:3`（实测） | 新站点和 `default` 都写了 `default_server` | 删掉 `sites-enabled/default` 软链接；或者去掉其中一个的 `default_server` |
| `open() "/etc/nginx/sites-enabled/price" failed (40: Too many levels of symbolic links)`（实测） | `ln -s` 的目标写了相对路径，链接指向了自己 | 删掉重建，目标写完整路径 `/etc/nginx/sites-available/price` |
| `open() "/etc/nginx/sites-enabled/price" failed (2: No such file or directory)`（实测） | 链接指向的文件不存在（文件名打错、还没复制过去） | `ls -l /etc/nginx/sites-enabled` 看箭头指向哪里，再对照 `sites-available` |
| 改了 `sites-available/price`，网站没变 | `sites-enabled` 里的不是软链接，而是当初用 `cp` 复制过去的一份独立文件 | `ls -l` 看开头是不是 `l`、有没有 `->`。不是的话删掉它，用 `ln -s` 重建 |
| `server_name` 写成 `http://price.example.com` 或带了 `/` | `server_name` 只写域名本身 | 写成 `server_name price.example.com;` |
| 访问子目录返回 403，日志 `directory index of ... is forbidden`（实测） | 目录里没有 `index` 指定的文件 | 放一个 `index.html`，或者访问具体文件名，或者按第 8 章打开目录列表 |

---

## 🎯 动手练习

**练习 1：再建一个站点，然后停用它**

建一个监听 8088 端口的测试站点 `test8088`：网站目录 `/var/www/test8088`，首页内容 `<h1>8088 测试站点</h1>`。启用、验证，然后停用它（配置文件保留）。

提示：它不能写 `default_server`，80 端口的默认站点仍然是 `price`。8088 端口没有在防火墙放行，只在服务器上用 `curl` 验证。

验收标准：

- 启用后 `curl http://localhost:8088/` 显示 `<h1>8088 测试站点</h1>`，同时 `curl -s http://localhost/ | grep '<h1>'` 仍然是"产品价格首页"；
- 停用后 `curl -sS http://localhost:8088/` 报 `Failed to connect to localhost port 8088`；
- `ls /etc/nginx/sites-available` 里还能看到 `test8088`。

**练习 2：让 /files/ 显示通知**

只改 `price` 里的一条指令，让 `http://192.168.1.50/files/` 不再是 403，而是显示 `notice.txt` 的内容。首页 `/` 仍然显示产品价格首页。

验收标准：

- `curl http://192.168.1.50/files/` 显示 `2026 年 12 月价格调整通知`；
- `curl -s http://192.168.1.50/ | grep '<h1>'` 仍是 `<h1>产品价格首页</h1>`；
- 能说出为什么首页没有受影响。

卡住了看文末参考答案。

---

## 📌 一句话总结

一个网站一个 server 块，放 sites-available，用完整路径软链接启用。

## 下一章

现在整个网站只有一套规则。下一章学 `location`，让不同的网址走不同的规则：健康检查、下载区列出文件、禁止访问隐藏文件。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：和 7.2、7.3 节一样建文件、建链接；不写 `default_server` 就不会和 `price` 冲突。停用只删链接。

配置文件（仓库 [`code/ch07/test8088.conf`](../code/ch07/test8088.conf)）：

```nginx
# /etc/nginx/sites-available/test8088：练习用的第二个站点（第 7 章练习 1）
server {
    listen 8088;                       # 不写 default_server：80 端口的默认站点仍是 price

    server_name _;

    root /var/www/test8088;
    index index.html;
}
```

把它上传到家目录后：

```bash
ubuntu@web01:~$ sudo mkdir -p /var/www/test8088
ubuntu@web01:~$ echo '<h1>8088 测试站点</h1>' | sudo tee /var/www/test8088/index.html
ubuntu@web01:~$ sudo cp ~/test8088.conf /etc/nginx/sites-available/test8088
ubuntu@web01:~$ sudo ln -s /etc/nginx/sites-available/test8088 /etc/nginx/sites-enabled/
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl http://localhost:8088/
<h1>8088 测试站点</h1>
ubuntu@web01:~$ curl -s http://localhost/ | grep '<h1>'
  <h1>产品价格首页</h1>
```

停用：

```bash
ubuntu@web01:~$ sudo rm /etc/nginx/sites-enabled/test8088
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -sS http://localhost:8088/
curl: (7) Failed to connect to localhost port 8088 after 0 ms: Could not connect to server
ubuntu@web01:~$ ls /etc/nginx/sites-available
default  price  test8088
```

`-sS`：`-s` 不显示进度，`-S` 出错时仍然显示错误信息。

### 练习 2

思路：`/files/` 返回 403 是因为目录里没有 `index` 指定的文件。把 `notice.txt` 加进 `index` 列表的后面：首页目录里有 `index.html`，排在前面先找到，不受影响；`files` 目录里没有 `index.html`，就找到了 `notice.txt`。

把 `price` 里的：

```nginx
    index index.html;
```

改成：

```nginx
    index index.html notice.txt;
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl http://192.168.1.50/files/
2026 年 12 月价格调整通知
ubuntu@web01:~$ curl -s http://192.168.1.50/ | grep '<h1>'
  <h1>产品价格首页</h1>
```

这个练习是为了理解 `index` 的查找顺序。真实网站里不建议这样做，下载区用第 8 章的目录列表更合适。做完把 `index` 改回 `index index.html;`，第 8 章从这个状态开始。
