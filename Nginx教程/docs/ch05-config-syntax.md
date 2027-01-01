# 第 5 章 配置的语法：指令、块、上下文和继承

> 配置初级第 2 章。

## 这一章解决什么问题

nginx 的配置文件看起来很简单，一行一句、末尾一个分号。但新手改配置时最常遇到的情况是：`nginx -t` 报错了，报错信息是英文，行号对不上，不知道错在哪；或者设置写进去了，不报错也不生效。

这两类问题的根源都在语法规则上：一句话怎么写才算完整；它能写在哪一层；写在外层的设置，里层能不能用到。这一章用一个**和系统 nginx 完全分开的练习环境**把这些规则一条条试出来，包括故意写错 11 种常见错误，看 nginx 怎么报。

## 开始之前

- 上一章你已经知道：nginx 只读 `nginx.conf`，网站配置用 `include` 拼进来；配置分 main、events、http、server 几层。
- 本章在服务器的家目录里练习，**不碰 `/etc/nginx`，不需要 sudo，不影响正在运行的网站**。
- 需要用第 2 章的方法从 Windows 上传文件。

本章 3 个新概念：**指令和块**、**上下文（指令能写在哪一层）**、**继承（外层的设置里层也能用）**。

---

## 5.1 搭一个自己的练习环境

### 为什么不直接改 /etc/nginx

改系统配置要 sudo，写错了还可能影响正在运行的网站。nginx 允许用 `-c 文件` 指定**另一个配置文件**启动一个独立的 nginx。只要这个配置里的端口、日志、进程号文件都和系统 nginx 不冲突，两个 nginx 就能同时运行、互不干扰。

| | 系统的 nginx | 练习用的 nginx |
|---|---|---|
| 配置文件 | `/etc/nginx/nginx.conf` | `~/lab/lab.conf` |
| 谁来运行 | root 启动（systemctl） | 你自己（ubuntu 用户），不加 sudo |
| 端口 | 80 | 8080、8081（普通用户只能用 1024 以上的端口） |
| 日志、进程号文件 | `/var/log/nginx/`、`/run/nginx.pid` | 都放在 `~/lab/` 里 |
| 外面能不能访问 | 能 | 按第 3 章开了 ufw 的话不能（只放行了 22 和 80）；我们也不需要从外面访问，只在服务器上用 `curl` 看 |

```mermaid
graph TB
    A["同一台服务器"] --> B["系统的 nginx<br/>root 启动，端口 80<br/>配置 /etc/nginx/nginx.conf"]
    A --> C["练习用的 nginx<br/>ubuntu 启动，端口 8080<br/>配置 ~/lab/lab.conf"]
    B --> D["继续给浏览器提供网站<br/>练习时不受影响"]
    C --> E["只在服务器上<br/>用 curl 访问"]
```

两个 nginx 是两组独立的进程，端口、配置文件、日志、进程号文件全都不同，所以互不影响。练习时写错、停掉的都是右边那个。

### 💻 动手

**步骤 1**：在 Windows 上准备文件。在 `D:\nginx-study` 下建文件夹 `ch05`，用记事本新建 `lab.conf`，内容如下。保存时"编码"选 **UTF-8**，不要选"带有 BOM 的 UTF-8"（原因见踩坑警告）：

```nginx
# /home/ubuntu/lab/lab.conf：练习用的独立配置，和系统的 nginx 互不影响
pid /home/ubuntu/lab/nginx.pid;           # 记录进程号的文件，放在自己家目录
error_log /home/ubuntu/lab/error.log;     # 错误日志也放在家目录

events {
}

http {
    access_log /home/ubuntu/lab/access.log;

    server {
        listen 8080;                       # 普通用户只能用 1024 以上的端口
        return 200 "hello from lab\n";     # 不读文件，直接回答一行文字
    }
}
```

在同一个文件夹里再用记事本建两个文件 `site.conf` 和 `broken.conf`，内容分别在 5.4 节和本章练习 1 里，现在先建好（同样保存为 UTF-8）。三个文件在仓库 [`code/ch05/`](../code/ch05/) 里都有。建好后 `D:\nginx-study\ch05` 里应该正好是这 3 个文件：

```text
D:\nginx-study\ch05
├── broken.conf
├── lab.conf
└── site.conf
```

**步骤 2**：上传。服务器上还没有 `~/lab`，所以目标写 `~/lab`，scp 会把 `ch05` 文件夹复制过去并命名为 `lab`（第 2 章 2.2 节的规则）：

```powershell
PS D:\nginx-study> scp -r ch05 ubuntu@192.168.1.50:~/lab
```

**步骤 3**：登录服务器，确认 3 个文件都在，再检查配置：

```bash
ubuntu@web01:~$ ls ~/lab
broken.conf  lab.conf  site.conf
```

```bash
ubuntu@web01:~$ nginx -t -c ~/lab/lab.conf
```

实测输出：

```text
nginx: the configuration file /home/ubuntu/lab/lab.conf syntax is ok
nginx: configuration file /home/ubuntu/lab/lab.conf test is successful
```

**步骤 4**：启动练习用的 nginx，访问它，再停掉它：

```bash
ubuntu@web01:~$ nginx -c ~/lab/lab.conf
ubuntu@web01:~$ curl http://localhost:8080
hello from lab
ubuntu@web01:~$ nginx -c ~/lab/lab.conf -s stop
2026/12/01 08:32:34 [notice] 12#12: signal process started
```

最后一行是 nginx 说"停止信号已发出"，不是错误。

### 🔍 拆解运行结果

| 命令 | 含义 |
|---|---|
| `nginx -t -c 文件` | 只检查这个配置文件，不启动 |
| `nginx -c 文件` | 用这个配置文件启动一个 nginx，启动后命令立即返回，nginx 在后台运行 |
| `nginx -c 文件 -s stop` | 停止**用这个配置文件启动的**那个 nginx。nginx 从配置里的 `pid` 文件找到它的进程号 |

`-s stop` 必须带上同一个 `-c`。不带的话，nginx 会去读 `/etc/nginx/nginx.conf`，找系统 nginx 的进程号文件，普通用户没权限，会报错。

`return 200 "文字";` 让 nginx 不去找文件，直接回答一段文字。练习时用它，一眼就能看出请求被谁处理了。

### 改坏一处试试：不带 -c 检查

```bash
ubuntu@web01:~$ nginx -t
```

实测输出：

```text
2026/12/01 08:32:34 [warn] 14#14: the "user" directive makes sense only if the master process runs with super-user privileges, ignored in /etc/nginx/nginx.conf:1
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
2026/12/01 08:32:34 [emerg] 14#14: open() "/run/nginx.pid" failed (13: Permission denied)
nginx: configuration file /etc/nginx/nginx.conf test failed
```

不带 `-c` 检查的是系统配置。普通用户打不开 `/run/nginx.pid`，所以报 `test failed`，但配置本身没问题。**检查系统配置要用 `sudo nginx -t`**，第 6 章起都这样做。

---

## 5.2 指令和块

### 白话定义

配置文件只由两种东西组成：

| 名称 | 英文 | 样子 | 例子 |
|---|---|---|---|
| 指令 | directive | `名字 参数1 参数2 ...;`，**以分号结尾** | `listen 8080;` |
| 块 | block | `名字 参数 { 里面是指令或块 }`，**以花括号结束，后面不加分号** | `server { ... }`、`location /docs/ { ... }` |

另外三条规则：

| 规则 | 例子 |
|---|---|
| `#` 后面到行尾是注释 | `listen 8080;  # 这是注释` |
| 参数之间用空格分开，空格和换行的数量随意 | `listen   8080 ;` 也对，但别这样写 |
| 参数里有空格、`;`、`{`、`}` 或 `#` 时，用引号括起来 | `return 200 "hello; world";` |

### 💻 动手：故意写错，看 nginx 怎么报

这些错误文件不用下载，你自己在服务器上复制一份再改。下面每个例子都**只改 `lab.conf` 里的一处**。

**步骤 1**：复制一份练习用的文件：

```bash
ubuntu@web01:~$ cp ~/lab/lab.conf ~/lab/try.conf
ubuntu@web01:~$ nano ~/lab/try.conf
```

nano 的用法下一章细讲，这里只要会这几下：

| 要做的事 | 按键 |
|---|---|
| 移动光标 | 方向键；`Home` 到行首，`End` 到行尾 |
| 删掉一个字符 | `Backspace` 删光标前面的，`Delete` 删光标所在的 |
| 插入新的一行 | 把光标移到上一行的**行尾**（按 `End`），按 `Enter`，新的一行就出现在下面，直接打字 |
| 保存 | `Ctrl+O`，底部问文件名时直接按 `Enter` |
| 退出 | `Ctrl+X` |

比如表格第 7 条"再加一行一样的 `listen 8080;`"：把光标移到 `listen 8080;` 这一行，按 `End`，按 `Enter`，输入 `listen 8080;`，再 `Ctrl+O`、`Enter`、`Ctrl+X`。缩进空格多几个少几个都没关系。

**步骤 2**：按下表每次只改一处，保存后执行 `nginx -t -c ~/lab/try.conf`，看报错。看完把文件改回来（或者重新 `cp` 一份），再试下一个。

下面的报错都是实测输出（每条报错前面的日期时间和进程号省略了，后面的 `nginx: configuration file ... test failed` 那一行也省略了）：

| # | 怎么改 | 报错 | 怎么看懂 |
|---|---|---|---|
| 1 | `listen 8080;` 去掉分号 | `invalid parameter "return" in /home/ubuntu/lab/try.conf:13` | 没有分号，nginx 把下一行的 `return` 也当成了 `listen` 的参数。**报错行号是下一行（13），错误在上一行（12）** |
| 2 | `listen` 拼成 `listn` | `unknown directive "listn" in ...:12` | 不认识的指令名，几乎都是拼错了 |
| 3 | 在 `events { }` 里加一行 `listen 8080;` | `"listen" directive is not allowed here in ...:6` | 指令写错了层，5.3 节讲 |
| 4 | 删掉 `server` 块的 `}` | `unexpected end of file, expecting "}" in ...:15` | 读到文件末尾还缺 `}`。行号是**文件最后一行**，要自己往上找哪个块没关 |
| 5 | 在 `access_log ...;` 后面多加一行 `}` | `"server" directive is not allowed here in ...:12` | 多出的 `}` 提前关掉了 `http`，后面的 `server` 就跑到了 main 层。报的是 `server` 不对，其实是前面多了 `}` |
| 6 | `listen 8080;` 改成 `listen;` | `invalid number of arguments in "listen" directive in ...:12` | 参数个数不对 |
| 7 | 再加一行一样的 `listen 8080;` | `a duplicate listen 0.0.0.0:8080 in ...:13` | 同一个端口写了两次 |
| 8 | `"hello from lab\n"` 去掉后面的引号 | `unexpected end of file, expecting ";" or "}" in ...:16` | 引号没关，nginx 把后面整个文件都当成了文字 |
| 9 | 在 `http {` 前面加一行 `server { listen 8081; }` | `"server" directive is not allowed here in ...:8` | `server` 只能写在 `http` 里 |
| 10 | 在 `http` 里加 `client_max_body_size 10MB;` | `"client_max_body_size" directive invalid value in ...:10` | 大小单位只能写 `k`、`m`、`g`（大小写都行），不能写 `MB` |
| 11 | `listen 8080;` 的分号换成中文全角 `；` | `host not found in "8080；" of the "listen" directive in ...:13` | 全角分号不算分号，被当成了参数的一部分。中文输入法下最容易出这个错 |

> 测试时每种错误用了一个单独的文件，表里的文件名已经换成你用的 `try.conf`，行号和报错文字都是实测的。

### 🔍 拆解：怎么读一条 nginx 报错

以第 1 条为例：

```text
2026/12/01 08:33:11 [emerg] 7#7: invalid parameter "return" in /home/ubuntu/lab/try.conf:13
```

| 部分 | 含义 |
|---|---|
| `2026/12/01 08:33:11` | 时间（服务器时区，这里是 UTC） |
| `[emerg]` | 级别。emerg 是最严重的一级，表示配置用不了 |
| `7#7` | 进程号，不用管 |
| `invalid parameter "return"` | **错在哪**：参数 `return` 不对 |
| `in .../try.conf:13` | **在哪个文件第几行**。冒号后面是行号 |

读报错的顺序：**先看文件名和行号，再看引号里的词**。如果那一行看起来没问题，就看**上一行**有没有漏分号、有没有多或少花括号（第 1、4、5、8 条都是这种情况）。

```mermaid
graph TB
    A["nginx -t 报错"] --> B["看 in 后面的<br/>文件名和行号"]
    B --> C["nano -l 打开文件<br/>找到那一行"]
    C --> D{"这一行本身<br/>看得出错吗"}
    D -->|"看得出"| E["改这一行"]
    D -->|"看不出"| F["往上看：漏分号<br/>多或少了花括号<br/>引号没关"]
    E --> G["再 nginx -t<br/>直到 successful"]
    F --> G
```

`nano -l` 会在每行前面显示行号，第 6 章细讲。

### 改坏一处试试：一次有好几处错误

nginx 遇到第一个错误就停止，**一次只报一个**。改好一个，再 `nginx -t`，才会看到下一个。本章练习 1 就是这种情况。

### 什么时候不该靠"改一下试试"

上面的表格是为了认识报错。真正维护服务器时，不要在系统配置上反复"改一下 reload 看看"。正确做法是先 `nginx -t`，通过了再 reload（第 6 章）。

---

## 5.3 上下文：每个指令只能写在规定的层

### 白话定义

上下文（context）就是"一条指令写在哪个块里"。nginx 的每条指令都规定了自己能出现在哪些上下文里，写错层就报 5.2 节第 3、9 条那样的 `directive is not allowed here`。

### 🖼 图解

```mermaid
graph TB
    A["main<br/>user、worker_processes、pid、error_log"] --> B["events<br/>worker_connections"]
    A --> C["http<br/>include mime.types、access_log、gzip、root、index"]
    C --> D["server<br/>listen、server_name、root、index、return"]
    D --> E["location<br/>root、index、return、try_files"]
```

### 常用指令能写在哪

| 指令 | main | events | http | server | location | 默认值 |
|---|---|---|---|---|---|---|
| `worker_processes` | ✅ | | | | | `1`（Ubuntu 的 `nginx.conf` 改成了 `auto`） |
| `worker_connections` | | ✅ | | | | `512`（Ubuntu 改成了 `768`） |
| `listen` | | | | ✅ | | `*:80`（root 运行时） |
| `server_name` | | | | ✅ | | `""`（空） |
| `root` | | | ✅ | ✅ | ✅ | `html` |
| `index` | | | ✅ | ✅ | ✅ | `index.html` |
| `access_log` | | | ✅ | ✅ | ✅ | `logs/access.log combined` |
| `error_log` | ✅ | | ✅ | ✅ | ✅ | `logs/error.log error` |
| `return` | | | | ✅ | ✅ | 无 |
| `try_files` | | | | | ✅ | 无（`server` 里也能写，但通常写在 `location` 里） |
| `include` | ✅ | ✅ | ✅ | ✅ | ✅ | 无（哪里都能写） |

这张表的"能写在哪""默认值"来自 nginx 官方文档每条指令说明里的 `Context:` 和 `Default:` 两项。以后遇到新指令，查官方文档 `https://nginx.org/en/docs/` 里那条指令，看这两项就知道它能写在哪、不写时是什么值。

> `root` 的默认值 `html` 是相对路径，相对于编译 nginx 时定的"安装前缀"（prefix）。用下面的命令查看（实测）：
>
> ```bash
> ubuntu@web01:~$ nginx -V 2>&1 | tr ' ' '\n' | grep -- '--prefix'
> --prefix=/usr/share/nginx
> ```
>
> `nginx -V` 打印编译参数，它把结果写到"错误输出"而不是普通输出，`2>&1` 把错误输出也接到管道里；`tr ' ' '\n'` 把空格换成换行，一个参数一行；`grep -- '--prefix'` 里的 `--` 告诉 grep"后面不是选项"，否则 grep 会把 `--prefix` 当成自己的参数。所以 `root` 的默认值是 `/usr/share/nginx/html`。Ubuntu 的默认站点写了 `root /var/www/html;`，用不到这个默认值。

### 💻 动手

5.2 节表格第 3 条、第 9 条已经试过两次"写错层"。再验证一次 `root` 能写在 `http`、`server`、`location` 三层。把 `try.conf` 的 `http` 块改成下面这样（三处各加一行 `root /tmp;`，`location` 块第 8 章细讲，这里照抄）：

```nginx
http {
    access_log /home/ubuntu/lab/access.log;
    root /tmp;                             # http 层

    server {
        listen 8080;
        root /tmp;                         # server 层
        location / {
            root /tmp;                     # location 层
        }
    }
}
```

实测：

```bash
ubuntu@web01:~$ nginx -t -c ~/lab/try.conf
nginx: the configuration file /home/ubuntu/lab/try.conf syntax is ok
nginx: configuration file /home/ubuntu/lab/try.conf test is successful
```

三层都通过。再把一行 `root /tmp;` 加进 `events { }` 里，就报 `"root" directive is not allowed here`，和表格一致。做完重新 `cp ~/lab/lab.conf ~/lab/try.conf` 恢复。

### 什么时候会被"上下文"坑

| 情况 | 结果 |
|---|---|
| 网上抄来一段配置，没注意它原本是写在 `http` 里的，粘进了 `server` 或 `location` | 某些指令只能在 `http` 层（比如第 18 章限流用的 `limit_req_zone`），会直接报错 |
| 在 `sites-available` 的网站文件最外层（不在 `server` 块里）写了 `root`、`index` | 不报错！因为网站文件是被 `include` 拼进 `http` 块的，最外层就是 `http` 层，会影响**所有网站**。网站自己的设置一定写在 `server { }` 里面 |

第二条是"上下文 + include"一起造成的，很隐蔽，记住：**被拼进来的文件，最外层的上下文就是 `include` 那一行所在的块**。

---

## 5.4 继承：外层写一次，里层都能用

### 白话定义

能写在多层的指令（比如 `root`、`index`），写在外层时，**里面每一层没有写同一条指令的，都沿用外层的值**；里层自己写了，就用自己的，外层的对它不再起作用。这叫继承（inheritance）。

### 🖼 图解

```mermaid
graph TB
    A["http<br/>root /home/ubuntu/lab/html/a"] --> B["server 8080<br/>没写 root<br/>→ 用 a"]
    A --> C["server 8081<br/>root /home/ubuntu/lab/html/b<br/>→ 用 b，不管外层"]
```

### 💻 动手

**步骤 1**：建两套网页文件。每个文件只有一行，直接在服务器上用 `echo` 写入（`>` 表示把内容写进文件，这些文件在你的家目录里，不需要 sudo）：

```bash
ubuntu@web01:~$ mkdir -p ~/lab/html/a ~/lab/html/b
ubuntu@web01:~$ echo '<h1>站点 A</h1>' > ~/lab/html/a/index.html
ubuntu@web01:~$ echo 'h1 { color: red; }' > ~/lab/html/a/style.css
ubuntu@web01:~$ echo '<h1>站点 B</h1>' > ~/lab/html/b/index.html
ubuntu@web01:~$ echo '<h1>B 的 home.html</h1>' > ~/lab/html/b/home.html
ubuntu@web01:~$ echo 'h1 { color: blue; }' > ~/lab/html/b/style.css
```

**步骤 2**：看一下 5.1 节上传的 `site.conf`，内容应该是：

```nginx
# /home/ubuntu/lab/site.conf：演示"外层写一次，里层都能用"
pid /home/ubuntu/lab/nginx.pid;
error_log /home/ubuntu/lab/error.log;

events {
}

http {
    access_log /home/ubuntu/lab/access.log;
    root /home/ubuntu/lab/html/a;          # 写在 http 层：下面所有 server 默认都用它

    server {
        listen 8080;                       # 没写 root，沿用 http 层的 /home/ubuntu/lab/html/a
    }

    server {
        listen 8081;
        root /home/ubuntu/lab/html/b;      # 自己写了 root，就用自己的，外层的不再起作用
        index home.html;                   # 访问 / 时找 home.html
    }
}
```

**步骤 3**：启动并访问：

```bash
ubuntu@web01:~$ nginx -c ~/lab/site.conf
ubuntu@web01:~$ curl http://localhost:8080/
<h1>站点 A</h1>
ubuntu@web01:~$ curl http://localhost:8081/
<h1>B 的 home.html</h1>
ubuntu@web01:~$ curl http://localhost:8081/index.html
<h1>站点 B</h1>
```

### 🔍 拆解运行结果

| 访问 | 用的 root | 用的 index | 结果 |
|---|---|---|---|
| 8080 的 `/` | 继承 http 层的 `a` | 没写，用默认值 `index.html` | `a/index.html` |
| 8081 的 `/` | 自己的 `b` | 自己的 `home.html` | `b/home.html` |
| 8081 的 `/index.html` | 自己的 `b` | 不涉及，直接要了文件名 | `b/index.html` |

8081 写了 `index home.html;` 之后，默认的 `index.html` 就不再参与。`index` 是"整体替换"，不是"在默认值后面追加"。

### 改坏一处试试：漏掉 mime.types

练习配置没有 `include /etc/nginx/mime.types;`。看看样式表的类型：

```bash
ubuntu@web01:~$ curl -sI http://localhost:8080/style.css
```

实测输出：

```text
HTTP/1.1 200 OK
Server: nginx/1.28.3
Date: Tue, 01 Dec 2026 08:33:21 GMT
Content-Type: text/plain
Content-Length: 19
Last-Modified: Tue, 01 Dec 2026 08:33:21 GMT
Connection: keep-alive
ETag: "6b0e8651-13"
Accept-Ranges: bytes
```

`Content-Type: text/plain`：没有对照表，nginx 不知道 `.css` 是样式表，用了 `default_type` 的默认值 `text/plain`。浏览器拿到这样的 CSS 不会使用它，页面就没有样式。

> 注意 `Server: nginx/1.28.3` 后面没有 `(Ubuntu)`。系统配置里写了 `server_tokens build;`，练习配置没写，用的是默认值 `on`。这又是一个"不写就用默认值"的例子。

停掉 nginx，在 `site.conf` 的 `http` 块里 `access_log` 上面加一行：

```nginx
    include /etc/nginx/mime.types;
```

重新启动再看：

```bash
ubuntu@web01:~$ nginx -c ~/lab/site.conf -s stop
ubuntu@web01:~$ nano ~/lab/site.conf
ubuntu@web01:~$ nginx -c ~/lab/site.conf
ubuntu@web01:~$ curl -sI http://localhost:8080/style.css | grep Content-Type
Content-Type: text/css
```

`include` 写在 `http` 层，两个 `server` 都继承了它。这就是第 4 章说"`mime.types` 在 `nginx.conf` 里写一次，所有网站都能用"的原因。

做完停掉练习用的 nginx：

```bash
ubuntu@web01:~$ nginx -c ~/lab/site.conf -s stop
```

### 什么时候不该把设置写在外层

| 情况 | 原因 |
|---|---|
| 只有一个网站需要的设置（比如它自己的网站目录） | 写在它自己的 `server` 里。写在 `http` 层会被所有网站继承，别的网站没写 `root` 时会悄悄用上它 |
| 想在外层写一部分、里层再"补充"几条 | 很多指令（`index`、第 17 章的 `add_header`、`proxy_set_header`）在里层一写，外层的**同名指令全部失效**，不会合并。第 17 章专门讲这个陷阱 |

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| 指令和分号 | 一条条规章，每条以句号结束；少了句号，下一条会被读成这一条的一部分 |
| 块和上下文 | 公司制度分"集团—分公司—部门"三级，"部门考勤时间"只能写在部门制度里，写到集团制度里就不对 |
| 继承 | 集团规定 9 点上班，各部门没另外规定就照集团的；某部门规定 8 点半，这个部门就按 8 点半，集团的规定对它不再起作用 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 报错行号那一行看着完全没问题 | 漏分号、多或少花括号、引号没关，错误都在**前面**，nginx 读到后面才发现（5.2 节第 1、4、5、8 条，实测） | 从报错行往上看，先查上一行末尾的分号 |
| `host not found in "8080；"`（实测） | 用了中文输入法的全角分号 `；` | 切换到英文输入法重新输入分号。改配置前先切到英文输入法 |
| 用记事本写的配置，`nginx -t` 报第 1 行或第 2 行 `unknown directive`，引号里的字前面像是多了看不见的字符（实测：`unknown directive "#"`） | 记事本保存成了"带有 BOM 的 UTF-8"，文件开头多了 3 个看不见的字节 | 记事本"另存为"时编码选 **UTF-8**（不带 BOM）。Windows 的换行符（CRLF）nginx 能正常识别，不用处理（实测） |
| `client_max_body_size 10MB` 报 `invalid value`（实测） | 单位只能写 `k`/`m`/`g`，不能带 `B` | 写成 `10m` |
| 在网站文件的最外层写了 `root`，结果别的网站也变了 | 网站文件被 include 进 `http` 块，最外层就是 `http` 层，会被所有网站继承 | 网站自己的设置都写进 `server { }` 里 |

---

## 🎯 动手练习

**练习 1：修好一个有 3 处错误的配置**

5.1 节已经把 `broken.conf` 传到了 `~/lab/`，内容如下：

```nginx
# /home/ubuntu/lab/broken.conf：练习 1，这个文件里有 3 处错误
pid /home/ubuntu/lab/nginx.pid;
error_log /home/ubuntu/lab/error.log;

events {
    root /home/ubuntu/lab/html/a;
}

http {
    access_log /home/ubuntu/lab/access.log

    server {
        lisen 8080;
        return 200 "fixed\n";
    }
}
```

先别肉眼找错。只靠反复执行 `nginx -t -c ~/lab/broken.conf`，按报错一个一个改。

验收标准：

- 记下每次 `nginx -t` 的报错（应该一共报 3 次）；
- 最后 `nginx -t -c ~/lab/broken.conf` 显示 `test is successful`；
- 用它启动后 `curl http://localhost:8080` 显示 `fixed`，然后停掉它。

**练习 2：把 mime.types 只给一个 server**

把 `site.conf` 里的 `include /etc/nginx/mime.types;` 从 `http` 层挪到 `listen 8080` 那个 `server` 里面。

验收标准：

- `curl -sI http://localhost:8080/style.css` 显示 `Content-Type: text/css`；
- `curl -sI http://localhost:8081/style.css` 显示 `Content-Type: text/plain`；
- 能用"继承"解释为什么两个结果不一样。

卡住了看文末参考答案。

---

## 📌 一句话总结

指令以分号结尾、只能写在规定层；外层写了，里层没写就沿用。

## 下一章

语法清楚了，下一章回到系统配置：用 nano 修改、`nginx -t` 检查、`reload` 生效，以及改坏了怎么恢复。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：nginx 一次只报一个错，按顺序改，每改一处检查一次。

第 1 次检查（实测输出）：

```text
2026/12/01 08:37:42 [emerg] 6#6: "root" directive is not allowed here in /home/ubuntu/lab/broken.conf:6
```

`root` 不能写在 `events` 里。这个练习不需要它，删掉第 6 行。

第 2 次检查：

```text
2026/12/01 08:37:42 [emerg] 9#9: directive "access_log" is not terminated by ";" in /home/ubuntu/lab/broken.conf:11
```

`access_log` 那一行少了分号。这次报错和 5.2 节第 1 条的写法不同：漏分号的下一行是 `server {` 这种块的开头时，nginx 会直接说"某某指令没有以分号结束"。给 `access_log ...` 行尾加上 `;`。

第 3 次检查：

```text
2026/12/01 08:37:42 [emerg] 12#12: unknown directive "lisen" in /home/ubuntu/lab/broken.conf:12
```

`lisen` 拼错了，改成 `listen`。

第 4 次检查和运行：

```bash
ubuntu@web01:~$ nginx -t -c ~/lab/broken.conf
nginx: the configuration file /home/ubuntu/lab/broken.conf syntax is ok
nginx: configuration file /home/ubuntu/lab/broken.conf test is successful
ubuntu@web01:~$ nginx -c ~/lab/broken.conf
ubuntu@web01:~$ curl http://localhost:8080/
fixed
ubuntu@web01:~$ nginx -c ~/lab/broken.conf -s stop
```

改好的文件（仓库里是 [`code/ch05/answers/fixed.conf`](../code/ch05/answers/fixed.conf)）：

```nginx
# /home/ubuntu/lab/broken.conf：练习 1 改好以后的样子
pid /home/ubuntu/lab/nginx.pid;
error_log /home/ubuntu/lab/error.log;

events {
}

http {
    access_log /home/ubuntu/lab/access.log;

    server {
        listen 8080;
        return 200 "fixed\n";
    }
}
```

### 练习 2

思路：写在 `server` 里的设置只有这个 `server` 能继承，旁边的 `server` 看不到。

```nginx
# /home/ubuntu/lab/site.conf：练习 2，include 只写在 8080 这个 server 里
pid /home/ubuntu/lab/nginx.pid;
error_log /home/ubuntu/lab/error.log;

events {
}

http {
    access_log /home/ubuntu/lab/access.log;
    root /home/ubuntu/lab/html/a;

    server {
        listen 8080;
        include /etc/nginx/mime.types;     # 只对 8080 生效
    }

    server {
        listen 8081;
        root /home/ubuntu/lab/html/b;
        index home.html;
    }
}
```

```bash
ubuntu@web01:~$ nginx -t -c ~/lab/site.conf
ubuntu@web01:~$ nginx -c ~/lab/site.conf
ubuntu@web01:~$ curl -sI http://localhost:8080/style.css | grep Content-Type
Content-Type: text/css
ubuntu@web01:~$ curl -sI http://localhost:8081/style.css | grep Content-Type
Content-Type: text/plain
ubuntu@web01:~$ nginx -c ~/lab/site.conf -s stop
```

仓库里这个答案是 [`code/ch05/answers/site-answer2.conf`](../code/ch05/answers/site-answer2.conf)。8081 的 `server` 不在 8080 的 `server` 里面，两者是平级的，所以 8081 继承不到 8080 里的 `include`，只能继承 `http` 层的设置，而 `http` 层已经没有对照表了。
