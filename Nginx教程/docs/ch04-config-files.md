# 第 4 章 配置文件在哪、怎么组织

> 本章是"配置初级"的第 1 章。配置初级共 5 章（第 4–8 章），学完你能看懂默认配置、自己写出一个站点，改错了能发现、能恢复。

## 这一章解决什么问题

在 IIS 上，网站设置都在"IIS 管理器"里点开就能看到，背后存在 `applicationHost.config` 和各网站的 `web.config` 里，但你很少直接打开它们。nginx 没有管理界面，**所有设置都写在 `/etc/nginx` 下的文本文件里**。

第 3 章你知道了 nginx 的配置都在 `/etc/nginx` 里。这一章把这个目录打开，逐个说清：每个文件管什么、nginx 启动时按什么顺序读它们、你自己的网站配置应该放在哪里。这一章以"看"为主，只做几个做完马上恢复原样的小实验；真正修改配置从第 6 章开始。

## 开始之前

- 上一章你已经会了：用 apt 装好 nginx，用 systemctl 管理它，浏览器能打开欢迎页。
- 本章的命令都在 ssh 登录服务器后执行：

  ```powershell
  PS C:\Users\zhang> ssh ubuntu@192.168.1.50
  ```

- 读取 `/etc/nginx` 下的文件，普通用户就有权限，不用加 `sudo`。装 `tree`、在网站目录里放测试文件、复制配置文件这几步要改系统目录，所以要加 `sudo`；做完都会删掉，不会改变 nginx 的配置。

本章 3 个新概念：**主配置文件 nginx.conf**、**include（把别的文件拼进来）**、**sites-available 和 sites-enabled**。

---

## 4.1 /etc/nginx 里都有什么

### 💻 动手

**步骤 1**：列出目录结构。Ubuntu Server 默认没有 `tree`，先装上（它只是一个显示目录树的小工具）：

```bash
ubuntu@web01:~$ sudo apt install -y tree
ubuntu@web01:~$ tree -F /etc/nginx
```

实测输出：

```text
/etc/nginx/
├── conf.d/
├── fastcgi.conf
├── fastcgi_params
├── koi-utf
├── koi-win
├── mime.types
├── modules-available/
├── modules-enabled/
├── nginx.conf
├── proxy_params
├── scgi_params
├── sites-available/
│   └── default
├── sites-enabled/
│   └── default -> /etc/nginx/sites-available/default
├── snippets/
│   ├── fastcgi-php.conf
│   └── snakeoil.conf
├── uwsgi_params
└── win-utf

7 directories, 14 files
```

`-F` 让目录名后面带 `/`，一眼能分出哪些是目录。`default -> ...` 表示它是一个**软链接**（4.4 节讲）。

最后一行的 `7 directories` 把最上面的 `/etc/nginx` 自己也算进去了，所以是 6 个子目录加 1。`14 files` 里包括 `sites-enabled/default` 这个软链接。

### 🔍 拆解：每一项是干什么的

按"你会不会去改它"分成三类：

**你经常要打交道的**：

| 文件或目录 | 作用 | 本教程哪里用 |
|---|---|---|
| `nginx.conf` | **主配置文件**。nginx 启动时只读这一个文件，其他文件都是它用 `include` 拼进来的 | 本章 4.2 |
| `sites-available/` | 存放**所有**网站的配置，一个网站一个文件 | 第 7 章起 |
| `sites-enabled/` | 存放**启用了的**网站，里面只放指向 `sites-available` 的软链接 | 第 7 章起 |
| `snippets/` | 存放可以复用的配置片段，多个网站共用 | 第 14、17 章 |

**偶尔会用到的**：

| 文件或目录 | 作用 |
|---|---|
| `conf.d/` | 另一个放配置的目录，里面以 `.conf` 结尾的文件会被读入。Ubuntu 默认是空的。nginx 官网的安装包只用它，没有 `sites-*` 目录 |
| `mime.types` | 文件扩展名和文件类型的对照表，比如 `.css` 是 `text/css`（4.3 节） |
| `proxy_params` | 反向代理常用的几行设置，第 12 章会用到 |
| `modules-available/`、`modules-enabled/` | 动态模块（可选功能插件）的开关。Ubuntu 的 nginx 默认没有装额外模块，所以都是空的 |

**基本用不到的**：

| 文件 | 作用 |
|---|---|
| `fastcgi.conf`、`fastcgi_params`、`snippets/fastcgi-php.conf` | 运行 PHP 程序用的。本教程后端是 .NET，不用它们 |
| `scgi_params`、`uwsgi_params` | 运行 Python 等程序的另外两种方式，用不到 |
| `koi-utf`、`koi-win`、`win-utf` | 俄文老编码的转换表，用不到 |
| `snippets/snakeoil.conf` | 指向 Ubuntu 自动生成的测试证书，第 14 章提一下 |

**步骤 2**：确认这些文件都来自 nginx 的安装包：

```bash
ubuntu@web01:~$ dpkg -S /etc/nginx/nginx.conf /etc/nginx/sites-available/default /etc/nginx/mime.types
```

实测输出：

```text
nginx-common: /etc/nginx/nginx.conf
nginx-common: /etc/nginx/sites-available/default
nginx-common: /etc/nginx/mime.types
```

`dpkg -S` 回答"这个文件是哪个软件包装的"。它们都属于第 3 章装 nginx 时一起装上的 `nginx-common`。

### 和 IIS 对照

| IIS | nginx（Ubuntu） |
|---|---|
| `C:\Windows\System32\inetsrv\config\applicationHost.config`（全局设置和网站列表） | `/etc/nginx/nginx.conf` + `sites-enabled/` 里的文件 |
| 每个网站目录下的 `web.config` | 没有对应。nginx **不会**去网站目录里读配置文件，所有设置都在 `/etc/nginx` 里 |
| IIS 管理器 → 网站 → 停止 | 把网站的软链接从 `sites-enabled` 里删掉（4.4 节） |
| IIS 管理器 → "MIME 类型" | `/etc/nginx/mime.types` |

第二行很重要：在 IIS 上，开发人员把 `web.config` 跟着网站文件一起发布就能改设置；在 nginx 上，**网站目录里的任何文件都不会改变 nginx 的行为**，要改只能改 `/etc/nginx` 下的文件，并且要有 sudo 权限。

---

## 4.2 主配置文件 nginx.conf

### 白话定义

`nginx.conf` 是 nginx 启动时读的**唯一一个**配置文件。所有设置要么直接写在它里面，要么通过它里面的 `include` 拼进来。它的位置是在编译 nginx 时定好的：

```bash
ubuntu@web01:~$ nginx -V 2>&1 | tr ' ' '\n' | grep conf-path
--conf-path=/etc/nginx/nginx.conf
```

`nginx -V` 显示 nginx 编译时的全部参数（一长串），`tr` 把空格换成换行，`grep` 挑出配置文件位置那一项。`2>&1` 是因为 `nginx -V` 把信息输出到"错误输出"，要先合并过来 `grep` 才能处理。

### 🖼 图解：nginx.conf 的四层结构

```mermaid
graph TB
    A["main 层（文件最外面）<br/>user、worker_processes、pid、error_log<br/>管 nginx 进程本身"] --> B["events 块<br/>worker_connections<br/>管怎么接收连接"]
    A --> C["http 块<br/>mime.types、日志、gzip<br/>管所有网站的公共设置"]
    C --> D["server 块（每个网站一个）<br/>从 sites-enabled 拼进来<br/>端口、域名、网站目录"]
```

花括号 `{ }` 括起来的一段叫**块**（block）。块可以套块：`http` 里面有 `server`，`server` 里面还可以有 `location`（第 8 章）。下一章专门讲这个结构的规则，这里先认识它。

### 💻 动手：逐行读默认的 nginx.conf

```bash
ubuntu@web01:~$ cat /etc/nginx/nginx.conf
```

实测输出（文件末尾有一段被 `#` 注释掉的 `mail` 配置，用不到，这里没有列出）：

```nginx
user www-data;
worker_processes auto;
worker_cpu_affinity auto;
pid /run/nginx.pid;
error_log /var/log/nginx/error.log;
include /etc/nginx/modules-enabled/*.conf;

events {
	worker_connections 768;
	# multi_accept on;
}

http {

	##
	# Basic Settings
	##

	sendfile on;
	tcp_nopush on;
	types_hash_max_size 2048;
	server_tokens build; # Recommended practice is to turn this off

	# server_names_hash_bucket_size 64;
	# server_name_in_redirect off;

	include /etc/nginx/mime.types;
	default_type application/octet-stream;

	##
	# SSL Settings
	##

	ssl_protocols TLSv1.2 TLSv1.3; # Dropping SSLv3 (POODLE), TLS 1.0, 1.1
	ssl_prefer_server_ciphers off; # Don't force server cipher order.

	##
	# Logging Settings
	##

	access_log /var/log/nginx/access.log;

	##
	# Gzip Settings
	##

	gzip on;

	# gzip_vary on;
	# gzip_proxied any;
	# gzip_comp_level 6;
	# gzip_buffers 16 8k;
	# gzip_http_version 1.1;
	# gzip_types text/plain text/css application/json application/javascript text/xml application/xml application/xml+rss text/javascript;

	##
	# Virtual Host Configs
	##

	include /etc/nginx/conf.d/*.conf;
	include /etc/nginx/sites-enabled/*;
}
```

以 `#` 开头的是注释，nginx 不读。去掉注释，真正生效的只有二十几行。

### 🔍 拆解：每一行的意思

**main 层**（不在任何花括号里）：

| 行 | 含义 | 你需要改吗 |
|---|---|---|
| `user www-data;` | worker 进程以 `www-data` 用户运行（第 3 章 `ps` 看到的就是它） | 不改。网站文件要让 www-data 能读，第 9 章细讲 |
| `worker_processes auto;` | worker 进程个数，`auto` 表示等于 CPU 核数。不写这一行时 nginx 只开 1 个，Ubuntu 替你写好了 `auto` | 不改 |
| `worker_cpu_affinity auto;` | 每个 worker 固定在一个 CPU 核上运行，减少切换 | 不改 |
| `pid /run/nginx.pid;` | 把 master 进程的进程号写到这个文件。`nginx -s reload` 靠它找到正在运行的 nginx | 不改 |
| `error_log /var/log/nginx/error.log;` | 错误日志的位置。**出问题先看它**，第 20 章细讲 | 不改 |
| `include /etc/nginx/modules-enabled/*.conf;` | 读入启用的动态模块，现在是空的 | 不改 |

**events 块**：

| 行 | 含义 |
|---|---|
| `worker_connections 768;` | 每个 worker 最多同时处理 768 个连接。8 核机器约 6000 个，对一般企业网站足够 |

**http 块**（对所有网站都生效的设置）：

| 行 | 含义 | 本教程哪里细讲 |
|---|---|---|
| `sendfile on;`、`tcp_nopush on;` | 发送文件时让操作系统直接把文件送到网卡，速度更快 | 不用管 |
| `types_hash_max_size 2048;` | 内部查表用的大小，配合 `mime.types` | 不用管 |
| `server_tokens build;` | 响应头 `Server:` 里显示版本号。注释说建议关掉 | 第 21 章 |
| `include /etc/nginx/mime.types;` | 读入扩展名和类型对照表 | 本章 4.3 |
| `default_type application/octet-stream;` | 对照表里查不到的扩展名，一律当作"二进制文件"，浏览器会下载而不是显示 | 本章 4.3 |
| `ssl_protocols ...`、`ssl_prefer_server_ciphers ...` | HTTPS 允许的协议版本 | 第 14 章 |
| `access_log /var/log/nginx/access.log;` | 访问日志的位置，每个请求一行 | 第 20 章 |
| `gzip on;` | 打开压缩，下面被注释的几行是更细的设置 | 第 21 章 |
| `include /etc/nginx/conf.d/*.conf;` | 读入 `conf.d` 里所有 `.conf` 文件 | 本章 4.3 |
| `include /etc/nginx/sites-enabled/*;` | 读入 `sites-enabled` 里的**所有**文件，每个网站的 `server` 块就是这样进来的 | 本章 4.4 |

### 这个文件要不要改

**一般不改 `nginx.conf`，你的网站配置都写在 `sites-available` 里**。原因有两个：

1. 所有网站共用 `nginx.conf`，改错一处，所有网站都受影响；
2. 升级 nginx 软件包时，如果你改过 `nginx.conf`，apt 会停下来问你是保留自己的版本还是用新版本。不改就不会被问。

> ⚠️ 第 2 点（升级时的询问）未实机验证。

需要对所有网站生效的设置（比如第 21 章的上传大小限制），推荐写成一个文件放进 `conf.d/`，效果和写在 `http` 块里一样，又不用动 `nginx.conf`。

---

## 4.3 include：把别的文件拼进来

### 白话定义

`include 文件路径;` 的作用是：**nginx 读到这一行时，把那个文件的内容原样放在这个位置，就像你亲手抄进来一样**。路径里可以用 `*` 一次匹配多个文件。

### 🖼 图解

```mermaid
graph TB
    A["nginx.conf 的 http 块"] --> B["include mime.types<br/>→ 拼进扩展名对照表"]
    A --> C["include conf.d/*.conf<br/>→ 拼进 conf.d 里的 .conf 文件"]
    A --> D["include sites-enabled/*<br/>→ 拼进每个启用网站的 server 块"]
```

拼完之后，nginx 眼里只有一个很长的配置。第 6 章会用 `nginx -T` 把拼好的完整配置打印出来看。

nginx 启动（或 reload、`nginx -t`）时读文件的顺序，从上往下：

```mermaid
graph TB
    A["/etc/nginx/nginx.conf<br/>从第 1 行开始读"] --> B["modules-enabled/*.conf<br/>（现在是空的）"]
    B --> C["进入 http 块<br/>mime.types"]
    C --> D["conf.d/*.conf<br/>只读 .conf 结尾的"]
    D --> E["sites-enabled/*<br/>里面的所有文件"]
    E --> F["顺着软链接读到<br/>sites-available/default"]
```

顺序有影响：同一个端口有好几个网站、又都没标 `default_server` 时，**先读到的那个**当默认网站（第 7 章）；`conf.d` 先于 `sites-enabled` 读入。

### 💻 动手：看 mime.types 被拼进来以后起什么作用

**步骤 1**：看对照表里几种常见文件的写法：

```bash
ubuntu@web01:~$ grep -nE 'text/html|text/css|application/javascript|image/png|application/json' /etc/nginx/mime.types
```

实测输出：

```text
2:    text/html                                        html htm shtml;
3:    text/css                                         css;
7:    application/javascript                           js;
18:    image/png                                        png;
31:    application/json                                 json;
```

每一行是"类型 + 扩展名"。

**步骤 2**：在网站目录里放三个测试文件，看 nginx 返回的类型：

```bash
ubuntu@web01:~$ printf 'body{}\n' | sudo tee /var/www/html/a.css > /dev/null
ubuntu@web01:~$ printf '{"a":1}\n' | sudo tee /var/www/html/a.json > /dev/null
ubuntu@web01:~$ printf 'x\n' | sudo tee /var/www/html/report.xyz > /dev/null
ubuntu@web01:~$ curl -sI http://localhost/a.css | grep Content-Type
Content-Type: text/css
ubuntu@web01:~$ curl -sI http://localhost/a.json | grep Content-Type
Content-Type: application/json
ubuntu@web01:~$ curl -sI http://localhost/report.xyz | grep Content-Type
Content-Type: application/octet-stream
```

`> /dev/null` 是把 `tee` 显示到屏幕上的内容丢掉，只写文件。

**步骤 3**：删掉测试文件：

```bash
ubuntu@web01:~$ sudo rm /var/www/html/a.css /var/www/html/a.json /var/www/html/report.xyz
```

### 🔍 拆解运行结果

- `.css`、`.json` 在对照表里，nginx 返回对应的 `Content-Type`，浏览器就知道该当样式表还是数据来处理。
- `.xyz` 不在表里，用了 `default_type application/octet-stream`。浏览器看到这个类型会弹出下载，而不是显示内容。
- 这个对照表只写在 `nginx.conf` 的 `http` 块里一次，所有网站都能用。为什么写一次就能管所有网站，下一章讲"继承"时说清。

### 两个 include 的写法不一样

仔细看 `nginx.conf` 最后两行：

| 写法 | 读入哪些文件 |
|---|---|
| `include /etc/nginx/conf.d/*.conf;` | 只读以 `.conf` 结尾的。`test.conf.bak` 不会被读 |
| `include /etc/nginx/sites-enabled/*;` | 读**所有**文件，不管叫什么名字 |

这个差别是下面"改坏一处"的根源。一个文件会不会被读进来，按这张图判断：

```mermaid
graph TB
    A["/etc/nginx 下的一个文件"] --> B{"在 sites-enabled 里吗"}
    B -->|"在"| C["一定被读入<br/>不管叫什么名字"]
    B -->|"不在"| D{"在 conf.d 里<br/>并且以 .conf 结尾吗"}
    D -->|"是"| E["被读入"]
    D -->|"不是"| F["不读<br/>（sites-available 里的文件<br/>只有被链接才生效）"]
```

### 改坏一处试试：在 sites-enabled 里留一个备份文件

很多人改配置前习惯"复制一份备份放在旁边"。在 `sites-enabled` 里这样做：

```bash
ubuntu@web01:~$ sudo cp /etc/nginx/sites-enabled/default /etc/nginx/sites-enabled/default.bak
ubuntu@web01:~$ sudo nginx -t
```

`nginx -t` 的意思是"检查配置有没有错，但不真正启动"，第 6 章细讲。实测输出：

```text
2026/12/01 08:32:14 [emerg] 22#22: a duplicate default server for 0.0.0.0:80 in /etc/nginx/sites-enabled/default.bak:22
nginx: configuration file /etc/nginx/nginx.conf test failed
```

`sites-enabled/*` 把 `default.bak` 也读了进去，于是同一个网站出现了两次，nginx 报"重复的默认站点"。如果这时重启 nginx，它会**起不来**。删掉备份就好了：

```bash
ubuntu@web01:~$ sudo rm /etc/nginx/sites-enabled/default.bak
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
```

同样的备份文件放在 `conf.d` 里，名字叫 `xxx.conf.bak`，就不会被读入（实测 `nginx -t` 通过）。不过也别依赖这一点。**备份文件一律放到家目录里**，第 6 章的做法就是这样。

### 什么时候不该用 include

| 情况 | 原因 |
|---|---|
| 只有一个网站用的设置 | 直接写在该网站的文件里更清楚。拆成好几个小文件再 include，排查时要来回翻 |
| 想用 `*` 一次读入某个目录，但那个目录里还放着别的东西 | 什么都会被读进来，像上面的 `.bak` 一样出错。被 include 的目录里只放配置文件 |

---

## 4.4 sites-available 和 sites-enabled

### 白话定义

这是 Ubuntu（以及 Debian）打包 nginx 时定的一套约定：

- `sites-available/`：**所有**网站的配置文件都放这里，相当于"仓库"；
- `sites-enabled/`：只放**启用**的网站。里面不放真正的文件，而是放**软链接**（symbolic link，相当于 Windows 的快捷方式），指向 `sites-available` 里的文件。

nginx 只读 `sites-enabled/*`。所以：

| 要做的事 | 操作 |
|---|---|
| 启用一个网站 | 在 `sites-enabled` 里建一个指向它的软链接 |
| 停用一个网站 | 删掉 `sites-enabled` 里的软链接。`sites-available` 里的配置文件还在，随时可以再启用 |
| 修改网站配置 | 改 `sites-available` 里的文件。软链接指向它，改完自动生效（还要 reload，第 6 章） |

### 🖼 图解

```mermaid
graph TB
    A["sites-available/<br/>default、price、test<br/>（所有网站的配置文件）"] -.->|"软链接指向"| B["sites-enabled/<br/>default 指向 sites-available/default<br/>price 指向 sites-available/price<br/>（只放启用的）"]
    B --> C["nginx.conf<br/>include sites-enabled/*<br/>只读这里"]
```

图里 `test` 在 `sites-available` 里，但 `sites-enabled` 里没有它的链接，所以它不生效。

### 💻 动手：看清软链接

**步骤 1**：对比两个目录：

```bash
ubuntu@web01:~$ ls -l /etc/nginx/sites-available /etc/nginx/sites-enabled
```

实测输出：

```text
/etc/nginx/sites-available:
total 4
-rw-r--r-- 1 root root 2412 Mar 27  2026 default

/etc/nginx/sites-enabled:
total 0
lrwxrwxrwx 1 root root 34 Nov 25 06:27 default -> /etc/nginx/sites-available/default
```

软链接的时间是第 3 章安装 nginx 的时间（安装时建的链接），你看到的会是你自己安装的时间。

**步骤 2**：问一下这个链接最终指向哪个真实文件：

```bash
ubuntu@web01:~$ readlink -f /etc/nginx/sites-enabled/default
/etc/nginx/sites-available/default
```

### 🔍 拆解运行结果

| 看哪里 | `sites-available/default` | `sites-enabled/default` |
|---|---|---|
| 第一个字符 | `-`：普通文件 | `l`：软链接（link） |
| 大小 | 2412 字节，是真实内容 | 34 字节，就是 `/etc/nginx/sites-available/default` 这串路径的长度 |
| 箭头 `->` | 没有 | 指向真实文件 |

所以第 3 章读的 `/etc/nginx/sites-enabled/default` 和 `/etc/nginx/sites-available/default` 其实是**同一个文件**。

### 读一下默认网站的配置

```bash
ubuntu@web01:~$ grep -v '^\s*#' /etc/nginx/sites-available/default | grep -v '^\s*$'
```

`grep -v` 的意思是"只显示**不匹配**的行"。引号里的是正则表达式（一种描述文字模式的写法）：

| 写法 | 含义 |
|---|---|
| `^` | 行的开头 |
| `\s*` | 任意多个空白（空格或 Tab），也可以一个都没有 |
| `#` | 井号本身 |
| `$` | 行的结尾 |

所以 `^\s*#` 是"开头是空白、接着是 `#` 的行"，即注释行；`^\s*$` 是"从头到尾只有空白的行"，即空行。两个 `grep -v` 用 `|` 连起来，先去掉注释行，再去掉空行。实测输出：

```nginx
server {
	listen 80 default_server;
	listen [::]:80 default_server;
	root /var/www/html;
	index index.html index.htm index.nginx-debian.html;
	server_name _;
	location / {
		try_files $uri $uri/ =404;
	}
}
```

整个文件 91 行，真正生效的只有这 10 行。前面的 `listen`、`root`、`index` 第 3 章见过；`server_name`、`default_server` 第 7 章讲；`location`、`try_files` 第 8 章讲。

文件开头的英文注释里有一句值得知道：多数管理员会把它从 `sites-enabled` 里移走，留在 `sites-available` 里当参考。第 7 章建自己的网站时就这样做。

### 和 IIS 对照

| IIS 管理器里的操作 | nginx 的做法 |
|---|---|
| 添加网站 | 在 `sites-available` 新建一个文件，再在 `sites-enabled` 建软链接 |
| 右键网站 → 管理网站 → 停止 | 删掉 `sites-enabled` 里的软链接，reload |
| 右键网站 → 删除 | 删掉软链接，再删掉 `sites-available` 里的文件 |

### 什么时候不该用这套约定

| 情况 | 说明 |
|---|---|
| 你用的是 nginx 官网的安装包（不是 Ubuntu 自带的） | 官网包的 `nginx.conf` 里只有 `include /etc/nginx/conf.d/*.conf;`，没有 `sites-*` 目录。那就把网站文件以 `.conf` 结尾放进 `conf.d`，停用时改名成 `.conf.off` |
| 公司已经有统一的做法（比如全部放 `conf.d`） | 跟着公司走。两种方式 nginx 都支持，混用反而难找 |

本教程用 Ubuntu 自带的 nginx，按 `sites-available` + `sites-enabled` 的方式写。

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| nginx.conf | 公司的《员工手册》总册，目录里写着"第 5 章见附件 A""第 6 章见附件 B" |
| include | 总册里"见附件 A"那一行，看的时候把附件 A 的内容当作就在这里 |
| sites-available 和 sites-enabled | 档案柜里存着所有店铺的营业方案（available）；门口公告栏上只钉着正在营业的那几家的索引卡（enabled），撤下索引卡就是暂停营业，方案还在柜子里 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `nginx -t` 报 `a duplicate default server for 0.0.0.0:80 in /etc/nginx/sites-enabled/default.bak:22`（实测） | 在 `sites-enabled` 里留了备份文件，`include sites-enabled/*` 把它也读进来了 | 删掉 `sites-enabled` 里的备份；备份一律放到家目录 |
| 在 `conf.d` 里新建了 `upload` 文件，写的设置不生效，也不报错 | `conf.d` 只读 `*.conf`，文件名没有 `.conf` 结尾就被忽略 | 改名为 `upload.conf` |
| 在网站目录里放了一个配置文件，以为能像 `web.config` 那样改设置 | nginx 只读 `/etc/nginx` 下被 include 的文件，网站目录里的文件只会被当成普通网页文件 | 改 `/etc/nginx/sites-available/` 里对应网站的文件 |
| 上网照着教程找 `/etc/nginx/conf.d/default.conf`，Ubuntu 上没有 | 那是 nginx 官网安装包的布局，Ubuntu 自带的 nginx 默认站点在 `sites-available/default` | 先用 `ls /etc/nginx` 确认自己的布局，再照教程改 |

---

## 🎯 动手练习

**练习 1：顺着 include 找到网站目录**

不看本章内容，只用命令从 `nginx.conf` 开始，一步一步找出"默认网站的文件放在哪个目录"。要求：

1. 先在 `nginx.conf` 里找到把网站配置拼进来的那一行；
2. 再看那个目录里有哪些文件，各自真正指向哪里；
3. 最后在真正的文件里找到网站目录。

验收标准：最后得出 `/var/www/html`，并且说出这条路线上经过的 3 个文件或目录。

**练习 2：判断这些文件会不会被 nginx 读入**

假设有人在服务器上建了下面 5 个文件。判断每一个会不会被 nginx 读入，写出依据（看 `nginx.conf` 里的哪一行）：

1. `/etc/nginx/conf.d/upload.conf`
2. `/etc/nginx/conf.d/upload.conf.old`
3. `/etc/nginx/sites-available/shop`（`sites-enabled` 里没有它的链接）
4. `/etc/nginx/sites-enabled/shop.bak`
5. `/var/www/html/nginx.conf`

验收标准：5 个判断都对，依据都落在 `nginx.conf` 的两行 `include` 上。

卡住了看文末参考答案。

---

## 📌 一句话总结

nginx 只读 nginx.conf，其余文件靠 include 拼进来，网站配置放 sites-available。

## 下一章

知道了文件在哪，下一章学配置文件的语法：指令、块、哪个指令能写在哪一层，以及怎么读懂 nginx 的报错。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：`nginx.conf` → `include` 指向的目录 → 软链接指向的真实文件 → 文件里的 `root`。

```bash
ubuntu@web01:~$ grep -n include /etc/nginx/nginx.conf
```

实测输出：

```text
6:include /etc/nginx/modules-enabled/*.conf;
27:	include /etc/nginx/mime.types;
60:	include /etc/nginx/conf.d/*.conf;
61:	include /etc/nginx/sites-enabled/*;
```

第 61 行把网站配置拼进来。看这个目录：

```bash
ubuntu@web01:~$ ls -l /etc/nginx/sites-enabled
lrwxrwxrwx 1 root root 34 Nov 25 06:27 default -> /etc/nginx/sites-available/default
```

`conf.d` 是空的，所以网站只有这一个，真正的文件是 `/etc/nginx/sites-available/default`。在里面找 `root`：

```bash
ubuntu@web01:~$ grep -n 'root' /etc/nginx/sites-available/default
```

实测输出：

```text
41:	root /var/www/html;
65:	# deny access to .htaccess files, if Apache's document root
85:#	root /var/www/example.com;
```

第 65、85 行在 `#` 后面，是注释。真正生效的是第 41 行。

路线：`/etc/nginx/nginx.conf`（第 61 行）→ `/etc/nginx/sites-enabled/default`（软链接）→ `/etc/nginx/sites-available/default`（第 41 行）→ `/var/www/html`。

### 练习 2

| 文件 | 会不会读入 | 依据 |
|---|---|---|
| 1. `conf.d/upload.conf` | 会 | `include /etc/nginx/conf.d/*.conf;`，以 `.conf` 结尾 |
| 2. `conf.d/upload.conf.old` | 不会 | 结尾是 `.old`，不符合 `*.conf` |
| 3. `sites-available/shop` | 不会 | nginx 不读 `sites-available`，只读 `sites-enabled/*` |
| 4. `sites-enabled/shop.bak` | **会** | `include /etc/nginx/sites-enabled/*;` 不看扩展名，所有文件都读 |
| 5. `/var/www/html/nginx.conf` | 不会 | 没有任何 `include` 指向网站目录。它只是一个普通文件，有人访问 `http://192.168.1.50/nginx.conf` 时会被当作网页文件发出去（这本身也是风险，别把配置文件放进网站目录） |

第 4 个最容易判断错，正是 4.3 节"改坏一处"演示的情况。
