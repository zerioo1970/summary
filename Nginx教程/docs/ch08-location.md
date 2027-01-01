# 第 8 章 location：按网址把请求分开处理

> 配置初级第 5 章，也是配置初级的最后一章。

## 这一章解决什么问题

上一章的 `price` 网站只有一套规则：所有网址都去 `/var/www/price` 找文件。实际网站总有几个网址要特殊处理：

- 监控系统每分钟访问一次 `/health`，只要 nginx 回答 `ok` 就行，不用找文件；
- `/files/` 是下载区，希望列出里面的文件；
- 有人不小心把 `.env`（存数据库密码的文件）放进了网站目录，不能让外面下载到；
- 以后（第 13 章）`/api/` 开头的要转给 .NET 程序。

`location` 就是"网址符合某个条件时，用这一套规则"。这一章先在练习环境里把 location 的匹配顺序一条条试清楚，再给 `price` 网站加上上面这几条规则。

## 开始之前

- 上一章你已经会了：写 `server` 块，启用、停用站点；`price` 站点正在 80 端口运行，`index` 是 `index index.html;`。
- 第 5 章的练习环境 `~/lab` 还在，本章 8.1、8.2 节用它，不需要 sudo。
- 8.3 节改系统配置，按第 6 章流程来：备份、修改、`sudo nginx -t`、reload、验证。

本章 3 个新概念：**前缀匹配和最长前缀**、**修饰符和匹配顺序（`=`、`^~`、`~`、`~*`）**、**try_files**。

---

## 8.1 location 是什么：前缀匹配

### 白话定义

`location` 是写在 `server` 里的块，格式是：

```nginx
location 条件 {
    这个条件命中时用的指令
}
```

nginx 收到一个请求，拿出网址里的**路径**部分（域名后面、`?` 前面那段，比如 `/docs/guide.html`），在这个网站的所有 `location` 里挑**一个**来处理。只挑一个，不会几个叠加执行。

最常见的条件是**前缀**：`location /docs/ { }` 表示"路径以 `/docs/` 开头"。好几个前缀都对得上时，选**最长**的那个。

### 🖼 图解

```mermaid
graph TB
    A["请求路径<br/>/docs/api/products"] --> B["对得上的前缀<br/>/ 和 /docs/ 和 /docs/api/"]
    B --> C["选最长的<br/>location /docs/api/"]
```

### 💻 动手：准备一个"一看就知道谁接的"配置

**步骤 1**：在 Windows 上用记事本新建 `D:\nginx-study\match.conf`（仓库 [`code/ch08/match.conf`](../code/ch08/match.conf)），保存为 UTF-8。每个 `location` 用 `return` 回答自己的字母，访问一下就知道请求被谁处理了：

```nginx
# /home/ubuntu/lab/match.conf：看清楚一个网址会被哪个 location 处理（第 8 章）
pid /home/ubuntu/lab/nginx.pid;
error_log /home/ubuntu/lab/error.log;

events {
}

http {
    access_log /home/ubuntu/lab/access.log;
    default_type text/plain;               # 让 return 的文字按纯文本显示

    server {
        listen 8080;

        location = / {                     # 只匹配首页 /
            return 200 "A：= /\n";
        }
        location / {                       # 前缀 /：所有网址都以 / 开头，最后的兜底
            return 200 "B：/\n";
        }
        location /docs/ {                  # 前缀 /docs/
            return 200 "C：/docs/\n";
        }
        location /docs/api/ {              # 更长的前缀 /docs/api/
            return 200 "D：/docs/api/\n";
        }
        location ^~ /files/ {              # 前缀 /files/，并且命中后不再看正则
            return 200 "E：^~ /files/\n";
        }
        location ~ \.csv$ {                # 正则：以 .csv 结尾，区分大小写
            return 200 "F：~ 以 .csv 结尾\n";
        }
        location ~* \.(png|jpg)$ {         # 正则：以 .png 或 .jpg 结尾，不区分大小写
            return 200 "G：~* 以 .png/.jpg 结尾\n";
        }
    }
}
```

`default_type text/plain;` 的作用：`return` 返回的文字没有扩展名可查，不写这一行，浏览器会把它当成要下载的文件（第 4 章的 `application/octet-stream`）。

**步骤 2**：上传到练习目录，检查并启动：

```powershell
PS D:\nginx-study> scp match.conf ubuntu@192.168.1.50:~/lab/
```

```bash
ubuntu@web01:~$ nginx -t -c ~/lab/match.conf
nginx: the configuration file /home/ubuntu/lab/match.conf syntax is ok
nginx: configuration file /home/ubuntu/lab/match.conf test is successful
ubuntu@web01:~$ nginx -c ~/lab/match.conf
```

**步骤 3**：先只看前缀（A、B、C、D）：

```bash
ubuntu@web01:~$ curl http://localhost:8080/
A：= /
ubuntu@web01:~$ curl http://localhost:8080/index.html
B：/
ubuntu@web01:~$ curl http://localhost:8080/about
B：/
ubuntu@web01:~$ curl http://localhost:8080/docs/
C：/docs/
ubuntu@web01:~$ curl http://localhost:8080/docs/guide.html
C：/docs/
ubuntu@web01:~$ curl http://localhost:8080/docs/api/products
D：/docs/api/
```

以上都是实测输出。

### 🔍 拆解运行结果

| 请求路径 | 对得上的前缀 | 选中 | 说明 |
|---|---|---|---|
| `/` | `= /`、`/` | A | `=` 的含义在 8.2 节 |
| `/index.html` | `/` | B | 只有 `/` 对得上 |
| `/docs/guide.html` | `/`、`/docs/` | C | `/docs/` 更长 |
| `/docs/api/products` | `/`、`/docs/`、`/docs/api/` | D | `/docs/api/` 最长 |

前缀之间**和写在文件里的先后顺序无关**，只看长短。把 `location /docs/api/` 挪到 `location /docs/` 前面，结果一样。

`location / { }` 能对上所有路径（所有路径都以 `/` 开头），所以它是兜底：别的都对不上时由它处理。一个网站一般都要有它。

### 改坏一处试试：前缀和网址差一个斜杠

```bash
ubuntu@web01:~$ curl http://localhost:8080/docs
B：/
ubuntu@web01:~$ curl http://localhost:8080/DOCS/
B：/
```

实测输出。两个都没进 C：

| 请求 | 为什么不是 C |
|---|---|
| `/docs` | 前缀是 `/docs/`，带斜杠。`/docs` 比它少一个字符，不算"以 `/docs/` 开头" |
| `/DOCS/` | 前缀匹配**区分大小写** |

反过来，`location /docs`（不带斜杠）会对上 `/docs`、`/docs/`，也会对上 `/docsabc`、`/docs-old/`。所以**给目录写 location，前缀末尾带上 `/`**。

### 什么时候不该用 location

| 情况 | 原因 |
|---|---|
| 所有网址用同一套规则 | 规则直接写在 `server` 里，所有 location 都会继承（第 5 章）。写一个空的 `location / { }` 没有意义 |
| 想按网址的查询参数（`?id=1` 后面的部分）分开处理 | location 只看路径，不看 `?` 后面的内容（8.2 节有实测） |

---

## 8.2 修饰符和匹配顺序

### 白话定义

`location` 和路径之间可以加一个**修饰符**，改变匹配方式：

| 写法 | 名称 | 含义 |
|---|---|---|
| `location /docs/` | 前缀（不加修饰符） | 路径以 `/docs/` 开头 |
| `location = /` | 精确匹配 | 路径**完全等于** `/`，多一个字都不行 |
| `location ^~ /files/` | 前缀，优先于正则 | 和前缀一样；它是最长前缀时，不再去看正则 |
| `location ~ \.csv$` | 正则，区分大小写 | 路径符合这个正则表达式 |
| `location ~* \.(png\|jpg)$` | 正则，不区分大小写 | 同上，大小写都算 |

正则表达式（regular expression）是描述"文字长什么样"的写法。本教程只用到几个符号：

| 符号 | 含义 | 例子 |
|---|---|---|
| `\.` | 一个真正的点（单写 `.` 表示任意一个字符） | `\.csv` 是 ".csv" 这四个字 |
| `$` | 到这里结束 | `\.csv$`：以 .csv 结尾 |
| `^` | 从开头开始 | `^/api/`：以 /api/ 开头 |
| `(a\|b)` | a 或 b | `\.(png\|jpg)$`：以 .png 或 .jpg 结尾 |

> 表格里的 `\|` 是为了在 Markdown 表格中显示竖线，配置文件里写 `|`，不带反斜杠。

### 🖼 图解：nginx 挑 location 的顺序

```mermaid
graph TB
    A["① 有 = 完全相等的吗"] -->|"有"| Z1["就用它，结束"]
    A -->|"没有"| B["② 在所有前缀里<br/>找出最长的那个，先记下"]
    B --> C{"它带 ^~ 吗"}
    C -->|"带"| Z2["就用它，结束"]
    C -->|"不带"| D["③ 按文件里的顺序<br/>逐个试正则 ~ 和 ~*"]
    D -->|"有对上的"| Z3["用第一个对上的正则"]
    D -->|"一个都没对上"| Z4["用第②步记下的最长前缀"]
```

关键是第③步：**正则的优先级比普通前缀高**。最长前缀只是"候选"，只要有正则对得上，正则就赢。`^~` 就是用来让某个前缀不被正则抢走的。

### 💻 动手

练习环境的 nginx 还在运行，继续访问（实测输出）：

```bash
ubuntu@web01:~$ curl http://localhost:8080/docs/price.csv
F：~ 以 .csv 结尾
ubuntu@web01:~$ curl http://localhost:8080/files/price.csv
E：^~ /files/
ubuntu@web01:~$ curl http://localhost:8080/files/logo.png
E：^~ /files/
ubuntu@web01:~$ curl http://localhost:8080/img/logo.png
G：~* 以 .png/.jpg 结尾
ubuntu@web01:~$ curl http://localhost:8080/img/LOGO.PNG
G：~* 以 .png/.jpg 结尾
ubuntu@web01:~$ curl http://localhost:8080/report/a.CSV
B：/
ubuntu@web01:~$ curl "http://localhost:8080/docs/price.csv?v=2"
F：~ 以 .csv 结尾
```

### 🔍 拆解运行结果

按图解的三步逐个走：

| 请求 | ① = | ② 最长前缀 | 带 ^~？ | ③ 正则 | 结果 |
|---|---|---|---|---|---|
| `/docs/price.csv` | 无 | `/docs/`（C） | 否 | F 对上 | **F**：正则赢了最长前缀 |
| `/files/price.csv` | 无 | `/files/`（E） | **是** | 不看 | **E**：`^~` 挡住了正则 F |
| `/files/logo.png` | 无 | `/files/`（E） | 是 | 不看 | **E** |
| `/img/logo.png` | 无 | `/`（B） | 否 | G 对上 | **G** |
| `/img/LOGO.PNG` | 无 | `/`（B） | 否 | G 对上（`~*` 不分大小写） | **G** |
| `/report/a.CSV` | 无 | `/`（B） | 否 | F 是 `~`，区分大小写，对不上 | **B** |
| `/docs/price.csv?v=2` | 无 | `/docs/`（C） | 否 | F 对上 | **F**：`?v=2` 不参与匹配 |
| `/` | **A** | 不看 | — | — | **A** |

`=` 精确匹配一旦对上就直接用，后面什么都不看，所以它最快。首页、`/health` 这种固定网址适合用 `=`。

### 💻 动手：正则之间看先后顺序

前缀之间比长短，**正则之间比先后**：按文件里写的顺序逐个试，第一个对上的就用。

**步骤 1**：停掉练习 nginx，复制一份配置，在 F 前面插入一个更宽的正则 H：

```bash
ubuntu@web01:~$ nginx -c ~/lab/match.conf -s stop
ubuntu@web01:~$ cp ~/lab/match.conf ~/lab/order.conf
ubuntu@web01:~$ nano ~/lab/order.conf
```

在 `location ~ \.csv$ {` 这一行**上面**加：

```nginx
        location ~ \.(csv|txt)$ {         # 新加的正则，写在 F 前面
            return 200 "H：~ 以 .csv/.txt 结尾\n";
        }
```

**步骤 2**：启动并访问：

```bash
ubuntu@web01:~$ nginx -c ~/lab/order.conf
ubuntu@web01:~$ curl http://localhost:8080/docs/price.csv
H：~ 以 .csv/.txt 结尾
ubuntu@web01:~$ curl http://localhost:8080/docs/readme.txt
H：~ 以 .csv/.txt 结尾
ubuntu@web01:~$ nginx -c ~/lab/order.conf -s stop
```

实测输出。`.csv` 文件 H 和 F 都对得上，H 写在前面，H 赢。F 现在再也不会被用到了。**写正则 location 时，越具体的越要往前放**。

### 改坏一处试试（1）：同一个前缀写两次

`match.conf` 练习 2 还要用，所以在它的副本上改：

```bash
ubuntu@web01:~$ cp ~/lab/match.conf ~/lab/dup.conf
ubuntu@web01:~$ nano -l ~/lab/dup.conf
```

在第 36 行（`server` 块最后的那个 `}`）前面加一行 `location /docs/ { return 200 "again\n"; }`：光标移到第 35 行行尾，按 `Enter`，输入这一行。保存后检查：

```bash
ubuntu@web01:~$ nginx -t -c ~/lab/dup.conf
```

实测输出（报的是你新加的第 36 行）：

```text
2026/12/01 08:36:14 [emerg] 22#22: duplicate location "/docs/" in /home/ubuntu/lab/dup.conf:36
nginx: configuration file /home/ubuntu/lab/dup.conf test failed
```

同一个网站里，同样的条件只能写一次。

### 改坏一处试试（2）：location 写在 server 外面

同样用副本：`cp ~/lab/match.conf ~/lab/out.conf`，`nano -l ~/lab/out.conf`，把光标移到第 11 行（`server {` 上面那个空行），输入 `location /x/ { }`。这一行就在 `http` 里、`server` 外面。保存后 `nginx -t -c ~/lab/out.conf`，实测报：

```text
2026/12/01 08:36:14 [emerg] 24#24: "location" directive is not allowed here in /home/ubuntu/lab/out.conf:11
nginx: configuration file /home/ubuntu/lab/out.conf test failed
```

`location` 只能写在 `server` 里（或者另一个 `location` 里，本教程不用嵌套）。两个副本用完删掉：`rm ~/lab/dup.conf ~/lab/out.conf`。

### 改坏一处试试（3）：return 的文字里带 $

如果想在回答里原样显示正则，把 `match.conf` 里 F 的文字写成 `"F：~ \.csv$\n"`，实测 `nginx -t -c ~/lab/match.conf` 报（看完报错把 F 改回原样，练习 2 要用）：

```text
2026/12/01 08:35:59 [emerg] 5#5: invalid variable name in /home/ubuntu/lab/match.conf:31
```

在 nginx 的文字参数里，`$` 后面跟着的是**变量名**（第 15 章讲变量），`$\n` 不是合法的变量名。文字里不要随便写 `$`。正则条件（`location ~ \.csv$`）里的 `$` 不受影响，那里它表示"结尾"。

### 什么时候不该用正则 location

| 情况 | 原因 |
|---|---|
| 能用前缀解决的，比如按目录分开 | 前缀和长短无关顺序，加多少条都不会互相干扰；正则要排先后，越多越难推断谁会赢 |
| 想用正则管某个目录下的所有文件 | 用 `^~` 前缀更稳。比如下载区 `/files/`，用 `^~` 就不会被别处写的 `\.csv$` 之类的正则抢走 |

做完本节，停掉练习环境的 nginx（如果还在运行）：

```bash
ubuntu@web01:~$ nginx -c ~/lab/match.conf -s stop
```

---

## 8.3 try_files，以及给 price 网站加上 location

### 白话定义

`try_files` 写在 `location` 里，意思是"**按顺序试这几样，第一个存在的就用；都不存在，就用最后一项**"：

```nginx
try_files $uri $uri.html $uri/ =404;
```

| 项 | 含义 |
|---|---|
| `$uri` | 请求的路径本身，比如 `/about`，去找文件 `/var/www/price/about` |
| `$uri.html` | 路径加上 `.html`，找文件 `/var/www/price/about.html` |
| `$uri/` | 当作目录，找目录 `/var/www/price/about/`（找到后按 `index` 规则处理） |
| `=404` | 都没有，返回 404 |

`$uri` 是 nginx 的一个**变量**，每个请求进来时它的值就是请求路径。最后一项也可以写成一个网址（比如 `/index.html`），表示"都没有就改为处理这个网址"，见"改坏一处"。

默认站点里的 `try_files $uri $uri/ =404;`（第 4 章看过）就是这个用法，只是少了 `$uri.html`。

### 🖼 图解

```mermaid
graph TB
    A["请求 /about"] --> B{"① $uri<br/>文件 /var/www/price/about<br/>存在吗"}
    B -->|"是"| B1["返回这个文件"]
    B -->|"否"| C{"② $uri.html<br/>文件 about.html 存在吗"}
    C -->|"是"| D["返回 about.html"]
    C -->|"否"| E{"③ $uri/<br/>目录 about/ 存在吗"}
    E -->|"是"| E1["按 index 找首页<br/>（7.4 节的规则）"]
    E -->|"否"| F["④ 最后一项 =404<br/>返回 404"]
```

最后一项如果写的是网址（比如 `/index.html`），第④步就变成"改为处理这个网址"，从头再挑一次 location，见后面的"改坏一处"。

### 业务里的场景

| 需求 | 写法 |
|---|---|
| 网址里不想带 `.html`，`/about` 也能打开 `about.html` | `try_files $uri $uri.html $uri/ =404;` |
| React 这类单页面应用：所有网址都返回 `index.html`，由前端自己决定显示哪个页面 | `try_files $uri $uri/ /index.html;`，第 9 章细讲 |

### 💻 动手：给 price 网站加四个 location

**步骤 1**：先看看现在有什么问题。往网站目录里放一个模拟的 `.env` 文件（很多程序用它存数据库密码），然后从外面访问：

```bash
ubuntu@web01:~$ printf 'DB_PASSWORD=Abc12345\n' | sudo tee /var/www/price/.env
DB_PASSWORD=Abc12345
ubuntu@web01:~$ curl http://192.168.1.50/.env
DB_PASSWORD=Abc12345
```

实测输出。**密码被直接下载了**。再试两个本章要加的网址：

```bash
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' http://192.168.1.50/about
404
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' http://192.168.1.50/health
404
```

**步骤 2**：备份：

```bash
ubuntu@web01:~$ cp /etc/nginx/sites-available/price ~/nginx-backup/price.20261201-1100
```

**步骤 3**：把 `price` 改成下面这样（仓库 [`code/ch08/price.conf`](../code/ch08/price.conf)；在 Windows 上写好 `scp` 上去再 `sudo cp` 覆盖，或者 `sudo nano -l` 直接改）：

```nginx
# /etc/nginx/sites-available/price：产品价格站点（第 8 章，加上了 location）
server {
    listen 80 default_server;
    listen [::]:80 default_server;

    server_name _;

    root /var/www/price;
    index index.html;

    # 兜底：其余网址都按"文件 → 加 .html → 目录"的顺序找，都没有就 404
    location / {
        try_files $uri $uri.html $uri/ =404;
    }

    # 健康检查：监控程序访问它，只要回答 ok 就说明 nginx 活着
    location = /health {
        default_type text/plain;
        return 200 "ok\n";
    }

    # 下载区：没有 index.html 时列出文件清单
    location /files/ {
        autoindex on;
    }

    # 以点开头的文件和目录（.env、.git）一律拒绝，防止把密码、源码送出去
    location ~ /\. {
        deny all;
    }
}
```

| location | 新用到的指令 | 作用 |
|---|---|---|
| `location /` | `try_files` | 本节开头讲的 |
| `location = /health` | `default_type`、`return`（第 5 章用过） | 精确匹配，直接回答 `ok`，不读文件 |
| `location /files/` | `autoindex on;` | 目录里没有 index 文件时，列出文件清单，代替 403 |
| `location ~ /\.` | `deny all;` | 路径里出现"`/` 后面紧跟一个点"就拒绝，返回 403 |

`root` 和 `index` 写在 `server` 里，四个 location 都继承它们（第 5 章 5.4 节）。

**步骤 4**：检查、reload：

```bash
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
ubuntu@web01:~$ sudo systemctl reload nginx
```

**步骤 5**：逐个验证（实测输出）：

```bash
ubuntu@web01:~$ curl http://192.168.1.50/health
ok
ubuntu@web01:~$ curl -s http://192.168.1.50/about | grep '<h1>'
  <h1>关于我们</h1>
ubuntu@web01:~$ curl -sI http://192.168.1.50/.env | head -1
HTTP/1.1 403 Forbidden
ubuntu@web01:~$ curl -sI http://192.168.1.50/nothing | head -1
HTTP/1.1 404 Not Found
ubuntu@web01:~$ curl http://192.168.1.50/files/
```

最后一条的实测输出：

```html
<html>
<head><title>Index of /files/</title></head>
<body>
<h1>Index of /files/</h1><hr><pre><a href="../">../</a>
<a href="notice.txt">notice.txt</a>                                         01-Dec-2026 08:36                  34
<a href="price-2026.csv">price-2026.csv</a>                                     01-Dec-2026 08:36                  40
</pre><hr></body>
</html>
```

浏览器打开 `http://192.168.1.50/files/`：

![下载区文件清单](images/ch08-文件清单.png)

*图 8-1：`autoindex on` 列出的文件清单（无头浏览器实测截图），点击文件名就能下载。*

**步骤 6**：看看 `.env` 被拒绝时日志怎么写：

```bash
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/error.log
```

实测输出：

```text
2026/12/01 08:36:30 [error] 31#31: *7 access forbidden by rule, client: 192.168.1.50, server: _, request: "HEAD /.env HTTP/1.1", host: "192.168.1.50"
```

`access forbidden by rule`：被 `deny` 规则拒绝。

**步骤 7**：演示完，删掉模拟的 `.env`：

```bash
ubuntu@web01:~$ sudo rm /var/www/price/.env
```

**步骤 8**：验证都通过了，**再备份一次**。步骤 2 的备份是修改前的版本；这一份是"改好并验证过"的版本，以后改坏了就回到它：

```bash
ubuntu@web01:~$ cp /etc/nginx/sites-available/price ~/nginx-backup/price.20261201-1130-ok
```

### 🔍 拆解运行结果

用 8.2 节的三步把每个请求走一遍：

| 请求 | 选中的 location | 结果 |
|---|---|---|
| `/health` | `= /health`（第①步就命中） | 200 `ok` |
| `/about` | 前缀只有 `/` 对得上，没有正则对得上 → `location /` | `try_files` 找不到 `about`，找到 `about.html`，200 |
| `/.env` | 最长前缀 `/`，再看正则：`/\.` 对上（`/` 后面是点） | 403 |
| `/files/` | 最长前缀 `/files/`，正则对不上 | 列出文件 |
| `/nothing` | `location /`，`try_files` 三样都没有 | 404 |

注意 `/files/.env` 这样的请求：最长前缀是 `/files/`，不带 `^~`，于是继续看正则，`/\.` 对上，依然 403。这正是把"禁止访问隐藏文件"写成**正则**的好处：不管在哪个目录下都管得到。如果把 `/files/` 写成 `^~ /files/`，正则就管不到这个目录了。

这条规则也会挡住一个有正当用途的目录 `/.well-known/`：申请 HTTPS 证书、验证网站归属时，对方会来读这个目录下的文件。第 14 章用 `certbot --nginx` 申请证书时，certbot 会临时加一个 `=` 精确匹配的 location，`=` 比正则先生效（8.2 节），所以不受影响。如果你要自己在 `/.well-known/` 下放文件，在 `location ~ /\.` 前面加一个 `location ^~ /.well-known/ { }`，`^~` 让正则不再检查这个目录。

### 改坏一处试试（1）：最后一项写成首页

把 `location /` 的 `try_files` 改成：

```nginx
        try_files $uri $uri.html $uri/ /index.html;
```

检查、reload 后访问一个不存在的网址：

```bash
ubuntu@web01:~$ curl -s -w '%{http_code}\n' http://192.168.1.50/nothing | grep -E '<h1>|^[0-9]'
  <h1>产品价格首页</h1>
200
```

实测输出。不存在的网址返回了**首页**，状态码 200。React 这类单页面应用正需要这样（第 9 章）；但对普通网站这是错的：访问者打错网址看到的是首页，以为网站没问题，搜索引擎也会把无数个错误网址当成正常页面收录。普通网站最后一项用 `=404`。

### 改坏一处试试（2）：最后一项写成一个不存在的错误页

改成：

```nginx
        try_files $uri $uri.html $uri/ /404.html;
```

网站里并没有 `404.html`。检查、reload 后：

```bash
ubuntu@web01:~$ curl -sI http://192.168.1.50/nothing | head -1
HTTP/1.1 500 Internal Server Error
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/error.log
2026/12/01 08:36:45 [error] 36#36: *2 rewrite or internal redirection cycle while internally redirecting to "/404.html", client: 192.168.1.50, server: _, request: "HEAD /nothing HTTP/1.1", host: "192.168.1.50"
```

实测输出。过程是：`/nothing` 找不到 → 改为处理 `/404.html` → 又进了 `location /` → `/404.html` 也找不到 → 又改为处理 `/404.html` → ……nginx 发现在兜圈子（`redirection cycle`），返回 500。**`try_files` 的最后一项写网址时，那个文件必须存在**。

做完用步骤 8 的备份恢复。注意要用 `-ok` 那一份，步骤 2 那一份里还没有这四个 location：

```bash
ubuntu@web01:~$ sudo cp ~/nginx-backup/price.20261201-1130-ok /etc/nginx/sites-available/price
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -sI http://192.168.1.50/nothing | head -1
HTTP/1.1 404 Not Found
```

### 什么时候不该用 try_files

| 情况 | 原因 |
|---|---|
| `location` 里用 `return` 直接回答（比如 `/health`） | 不读文件，`try_files` 没有意义 |
| 第 12 章起要转给 .NET 程序的 `location /api/` | 请求要交给后端程序处理，不是在硬盘上找文件 |

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| 最长前缀 | 快递分拣：地址写"北京市海淀区中关村大街 1 号"，分拣员按最详细的那一级（中关村大街）分到对应的格子，而不是只看"北京市" |
| `=` 精确匹配 | 写着"总经理办公室"的门牌，只有找总经理的人进这个门 |
| 正则比前缀优先 | 大楼规定"凡是携带危险品的，不管去几楼，一律先到安检室"，安检规则优先于楼层指引 |
| `^~` | 某一层贴着"本层访客不经安检"，到了这一层就直接进，安检室管不到 |
| try_files | 找人：先打手机，不通打座机，再不通去他办公室找，都找不到就留言"查无此人" |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `/docs/price.csv` 没有进 `location /docs/`，而是被一个 `\.csv$` 的规则处理了（实测） | 正则优先于普通前缀 | 想让目录里的请求只归目录管，用 `location ^~ /docs/` |
| 访问 `/docs`（不带斜杠）没进 `location /docs/`（实测） | 前缀 `/docs/` 带斜杠，`/docs` 不算以它开头 | 一般不用管，nginx 找到 `docs` 目录会 301 跳转到 `/docs/`（第 7 章）；纯规则网址（比如接口）要注意前缀的写法 |
| 网站目录里的 `.env`、`.git` 能被直接下载（实测） | nginx 不会自动隐藏以点开头的文件 | 加 `location ~ /\. { deny all; }`；更根本的是别把这些文件放进网站目录 |
| 不存在的网址返回首页，状态码 200（实测） | `try_files` 最后一项写成了 `/index.html` | 普通网站写 `=404`，只有单页面应用才写 `/index.html` |
| 不存在的网址返回 500，日志 `rewrite or internal redirection cycle`（实测） | `try_files` 最后一项写的网址也不存在 | 最后一项改成 `=404`，或者确保那个文件存在 |
| `invalid variable name`（实测） | `return` 等指令的文字里写了 `$` | 文字里去掉 `$`；正则条件里的 `$` 不受影响 |

---

## 🎯 动手练习

**练习 1：加一个版本号网址**

给 `price` 网站加一个网址 `/version`，回答一行纯文本 `price-site 1.0`。要求：

- 只有 `/version` 这一个网址这样回答，`/version/`、`/version2` 都不受影响；
- 按第 6 章流程修改，改好验证通过后再做一次备份。

验收标准：

- `curl http://192.168.1.50/version` 显示 `price-site 1.0`；
- `curl -sI http://192.168.1.50/version2 | head -1` 显示 `HTTP/1.1 404 Not Found`。

**练习 2：先预测，再验证**

用 8.1 节的 `match.conf`，**先不运行**，按 8.2 节的三步，预测下面 6 个请求分别由 A–G 中哪一个处理，写在纸上。然后启动练习 nginx 逐个 `curl` 验证。

| 请求 | 你的预测 |
|---|---|
| `/docs/api` | |
| `/docs/api/` | |
| `/docs/api/data.csv` | |
| `/files/report.CSV` | |
| `/img/photo.JPG` | |
| `/index.htm` | |

验收标准：6 个全部预测正确；对预测错的，能用"三步"说清楚自己错在哪一步。

卡住了看文末参考答案。

---

## 📌 一句话总结

location 先看 =，再挑最长前缀，^~ 挡正则，否则正则按顺序优先。

## 下一章

配置初级到这里结束。下一章开始第三部分：把 React 打包出来的 `dist` 放上服务器，解决刷新页面 404 和文件权限导致的 403。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：固定的一个网址，用 `=` 精确匹配最合适，`/version2`、`/version/` 都不会命中它，仍然交给 `location /` 处理。

在 `price` 的 `location = /health { ... }` 下面加：

```nginx
    # 版本号：发布新版本时改这里，方便确认服务器上是哪个版本
    location = /version {
        default_type text/plain;
        return 200 "price-site 1.0\n";
    }
```

```bash
ubuntu@web01:~$ cp /etc/nginx/sites-available/price ~/nginx-backup/price.$(date +%Y%m%d-%H%M)
ubuntu@web01:~$ sudo nano -l /etc/nginx/sites-available/price
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl http://192.168.1.50/version
price-site 1.0
ubuntu@web01:~$ curl -sI http://192.168.1.50/version2 | head -1
HTTP/1.1 404 Not Found
ubuntu@web01:~$ cp /etc/nginx/sites-available/price ~/nginx-backup/price.$(date +%Y%m%d-%H%M)-ok
```

改好的完整文件在仓库 [`code/ch08/answers/price-version.conf`](../code/ch08/answers/price-version.conf)。

### 练习 2

实测结果：

| 请求 | 结果 | 三步分析 |
|---|---|---|
| `/docs/api` | **C** | 没有 `=`；前缀 `/docs/api/` 带斜杠对不上，最长的是 `/docs/`；没有正则对上 |
| `/docs/api/` | **D** | 最长前缀 `/docs/api/`；没有正则对上 |
| `/docs/api/data.csv` | **F** | 最长前缀是 D，但不带 `^~`；正则 F 对上，正则赢 |
| `/files/report.CSV` | **E** | 最长前缀 `/files/` 带 `^~`，不看正则（就算看，F 也区分大小写对不上 `.CSV`） |
| `/img/photo.JPG` | **G** | 最长前缀 `/`；正则 F 对不上；G 是 `~*` 不区分大小写，对上 |
| `/index.htm` | **B** | 只有 `/` 对得上；`= /` 要求完全等于 `/`，不是 |

```bash
ubuntu@web01:~$ nginx -c ~/lab/match.conf
ubuntu@web01:~$ curl http://localhost:8080/docs/api
C：/docs/
ubuntu@web01:~$ curl http://localhost:8080/docs/api/
D：/docs/api/
ubuntu@web01:~$ curl http://localhost:8080/docs/api/data.csv
F：~ 以 .csv 结尾
ubuntu@web01:~$ curl http://localhost:8080/files/report.CSV
E：^~ /files/
ubuntu@web01:~$ curl http://localhost:8080/img/photo.JPG
G：~* 以 .png/.jpg 结尾
ubuntu@web01:~$ curl http://localhost:8080/index.htm
B：/
ubuntu@web01:~$ nginx -c ~/lab/match.conf -s stop
```

最容易错的是第 1 个（以为是 D）和第 3 个（以为最长前缀 D 会赢）。
