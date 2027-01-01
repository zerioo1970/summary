# 第 6 章 安全地修改配置：备份、检查、重新加载、回滚

> 配置初级第 3 章。

## 这一章解决什么问题

在 IIS 管理器里改设置，点"应用"马上生效；改错了，界面一般会拦住你。nginx 的配置是文本文件，改完要你自己告诉 nginx 重新读一遍。改错了它不会拦你保存，一不小心，网站就打不开了，而你可能是在下班前改的。

这一章固定一套改配置的流程，以后每一章都照着做：**备份 → 修改 → `nginx -t` 检查 → `reload` 生效 → 验证 → 有问题就回滚**。每一步都演示正确做法和做错时会发生什么。

## 开始之前

- 上一章你已经会了：配置的语法，读懂 `nginx -t` 的报错。
- 本章改的是**系统的 nginx 配置**，命令都要加 `sudo`。服务器上正在运行第 3 章的默认网站。
- 本章演示用的是默认站点 `/etc/nginx/sites-available/default`，最后会恢复原样。

本章 3 个新概念：**用 nano 改系统文件**、**`nginx -t` 和 `nginx -T`**、**`reload` 的工作方式**。

---

## 6.1 整个流程一览

```mermaid
graph TB
    A["① 备份<br/>cp 到 ~/nginx-backup"] --> B["② 修改<br/>sudo nano -l 文件"]
    B --> C{"③ sudo nginx -t<br/>通过了吗"}
    C -->|"没通过"| B
    C -->|"通过"| D["④ sudo systemctl reload nginx"]
    D --> E{"⑤ curl 验证<br/>看 error.log"}
    E -->|"不对"| F["⑥ 用备份恢复<br/>再 -t、reload"]
    E -->|"对"| G["完成"]
```

| 步骤 | 命令 | 不做会怎样 |
|---|---|---|
| ① 备份 | `cp 文件 ~/nginx-backup/文件名.日期` | 改乱了想不起原来是什么样 |
| ② 修改 | `sudo nano -l 文件` | — |
| ③ 检查 | `sudo nginx -t` | 带着错误去 reload，新配置不生效；带着错误去 restart，网站直接停掉（6.4 节） |
| ④ 生效 | `sudo systemctl reload nginx` | 文件改了，nginx 还在用旧配置 |
| ⑤ 验证 | `curl`，看 `/var/log/nginx/error.log` | `nginx -t` 通过不代表网站正常（6.5 节） |
| ⑥ 回滚 | 把备份复制回来，再 ③④ | — |

下面按顺序做一遍。演示的改动是：**把默认网站的目录从 `/var/www/html` 换成 `/var/www/ch06`**。

---

## 6.2 第①步：备份

### 💻 动手

**步骤 1**：在家目录建一个专门放备份的目录：

```bash
ubuntu@web01:~$ mkdir -p ~/nginx-backup
```

**步骤 2**：把要改的文件复制过去，文件名后面加上日期时间：

```bash
ubuntu@web01:~$ cp /etc/nginx/sites-available/default ~/nginx-backup/default.20261201-0930
ubuntu@web01:~$ ls -l ~/nginx-backup
```

实测输出：

```text
total 4
-rw-r--r-- 1 ubuntu ubuntu 2412 Dec  1 08:33 default.20261201-0930
```

> 测试环境以 root 执行，属主显示为 root。你用 ubuntu 用户执行，属主是 ubuntu。

### 🔍 为什么这样备份

| 做法 | 理由 |
|---|---|
| 放在 `~/nginx-backup`，**不放在 `/etc/nginx` 里** | 第 4 章演示过：`sites-enabled` 里的 `.bak` 文件会被读进去，导致"重复的默认站点" |
| 文件名带日期时间 `20261201-0930` | 改过好几次时，知道哪个是哪次的。日期你可以手写，也可以让系统生成：`cp 文件 ~/nginx-backup/default.$(date +%Y%m%d-%H%M)`。`$( )` 的意思是"先执行括号里的命令，把它的输出放在这里"；`date +%Y%m%d-%H%M` 输出 `20261201-0930` 这样的日期时间（`%Y` 年、`%m` 月、`%d` 日、`%H` 时、`%M` 分） |
| 读 `/etc/nginx` 下的文件不用 sudo | 这些文件所有人都能读，只是不能写 |

要改好几个文件、或者不确定会改到哪些文件时，把整个目录备份一份：

```bash
ubuntu@web01:~$ sudo cp -a /etc/nginx ~/nginx-backup/etc-nginx.20261201-0930
```

`-a` 会保留软链接和权限。⚠️ 这条命令未实机验证。

---

## 6.3 第②步：用 nano 修改

### 白话定义

nano 是 Ubuntu 自带的命令行文本编辑器，用法接近 Windows 的记事本：打开文件后直接用方向键移动、打字修改，快捷键都显示在屏幕底部。

### 💻 动手

**步骤 1**：先建好新的网站目录和首页：

```bash
ubuntu@web01:~$ sudo mkdir -p /var/www/ch06
ubuntu@web01:~$ echo '<h1>第 6 章：改过配置了</h1>' | sudo tee /var/www/ch06/index.html
<h1>第 6 章：改过配置了</h1>
```

**步骤 2**：用 nano 打开配置文件。`-l` 让每行前面显示行号，和 `nginx -t` 报错里的行号对得上：

```bash
ubuntu@web01:~$ sudo nano -l /etc/nginx/sites-available/default
```

屏幕变成这样（实测，80×24 的终端）：

```text
  GNU nano 8.7.1          /etc/nginx/sites-available/default
 1 ##
 2 # You should look at the following URL's in order to grasp a solid understan>
 3 # of Nginx configuration files in order to fully unleash the power of Nginx.
 ...（中间省略）
19 # Default server configuration
20 #
                               [ Read 91 lines ]
^G Help      ^O Write Out ^F Where Is  ^K Cut       ^T Execute   ^C Location
^X Exit      ^R Read File ^\ Replace   ^U Paste     ^J Justify   ^/ Go To Line
```

最下面两行是快捷键，`^` 表示 `Ctrl`。`[ Read 91 lines ]` 说明读了 91 行。

**步骤 3**：跳到第 41 行。底部快捷键里写的是 `^/ Go To Line`，也就是 `Ctrl+/`。在有的终端里 `Ctrl+/` 不起作用，这时按 `Ctrl+_`（`Ctrl` + `Shift` + 减号键），效果一样：两种按法发给 nano 的是同一个按键信号。底部出现：

```text
Enter line number, column number:
```

输入 `41` 回车，光标停在第 41 行：

```text
41         root /var/www/html;
```

**步骤 4**：按 `End` 键到行尾，按 5 次退格键删掉 `html;`，输入 `ch06;`。这一行变成：

```text
41         root /var/www/ch06;
```

顶部文件名后面出现 `*`，表示有未保存的修改。窗口更宽时，nano 会在顶部右边显示 `Modified` 这个词，意思一样。

**步骤 5**：保存。按 `Ctrl+O`，底部显示要保存的文件名：

```text
Write to File: /etc/nginx/sites-available/default
```

直接回车，底部显示：

```text
                               [ Wrote 91 lines ]
```

**步骤 6**：按 `Ctrl+X` 退出 nano，回到命令行。

> 以上画面由程序在 80×24 的终端里实际操作 nano 8.7.1 后截取文字得到，测试时以 root 打开文件，和 `sudo nano` 效果相同。

**步骤 7**：确认改了什么。`diff` 比较备份和现在的文件：

```bash
ubuntu@web01:~$ diff ~/nginx-backup/default.20261201-0930 /etc/nginx/sites-available/default
```

实测输出：

```text
41c41
< 	root /var/www/html;
---
> 	root /var/www/ch06;
```

`41c41` 表示第 41 行被修改（change）。`<` 是旧的，`>` 是新的。

**步骤 8**：这时访问网站，看到的还是**旧页面**：

```bash
ubuntu@web01:~$ curl -s http://192.168.1.50/ | grep title
<title>Welcome to nginx!</title>
```

改了文件，nginx 并不知道，它还在用启动时读进内存的配置。

### nano 常用快捷键

| 按键 | 作用 |
|---|---|
| `Ctrl+O` 然后回车 | 保存 |
| `Ctrl+X` | 退出。有未保存的修改时会问 `Save modified buffer?`，按 `Y` 保存、`N` 不保存、`Ctrl+C` 取消退出 |
| `Ctrl+/` 或 `Ctrl+_` | 跳到第几行 |
| `Ctrl+F` 或 `Ctrl+W` | 查找。输入要找的文字回车 |
| `Ctrl+K` | 剪切整行（也可以当删除整行用） |
| `Ctrl+U` | 粘贴 |
| `Alt+U` | 撤销 |

把教程里的一行配置粘贴进 nano：先在浏览器里选中复制，回到终端把光标移到要插入的位置，按 `Ctrl+V` 或点鼠标右键粘贴（Windows Terminal 的做法，见第 2 章"最少要会的命令"）。**不要按 nano 自己的 `Ctrl+U`**，它粘贴的是 nano 里用 `Ctrl+K` 剪切的内容，不是 Windows 剪贴板里的。⚠️ 终端里复制粘贴的行为未实机验证，不同终端程序可能不同。

### 改坏一处试试：忘了 sudo

```bash
ubuntu@web01:~$ nano -l /etc/nginx/sites-available/default
```

一打开，底部就有提示（实测）：

```text
          [ File '/etc/nginx/sites-available/default' is unwritable ]
```

如果没注意这行提示，照样修改，按 `Ctrl+O` 回车保存时（实测）：

```text
    [ Error writing /etc/nginx/sites-available/default: Permission denied ]
```

改了半天保存不了。按 `Ctrl+X`，问是否保存时按 `N` 放弃，再用 `sudo nano -l` 重新打开。**看到 `is unwritable` 就立刻退出，加上 sudo 再打开**。

### 什么时候不该在服务器上直接改

| 情况 | 更好的做法 |
|---|---|
| 改动很大，几十行 | 在 Windows 上用你熟悉的编辑器写好，`scp` 到家目录，再 `sudo cp` 覆盖。注意编辑器保存成不带 BOM 的 UTF-8（第 5 章踩坑警告） |
| 同样的改动要在好几台服务器上做 | 写成文件统一复制，不要每台手改，手改容易某台漏改 |

---

## 6.4 第③④步：nginx -t 检查，reload 生效

### 白话定义

| 命令 | 作用 |
|---|---|
| `sudo nginx -t` | 按 nginx 启动时的方式读一遍全部配置（包括 include 进来的），只检查，不启动、不影响正在运行的 nginx |
| `sudo nginx -T` | 检查，并且把**拼好的完整配置**全部打印出来 |
| `sudo systemctl reload nginx` | 让正在运行的 nginx 重新读配置，**不中断**正在进行的访问 |

### 🖼 图解：reload 时 nginx 内部发生了什么

```mermaid
graph TB
    A["sudo systemctl reload nginx"] --> B["master 进程重新读配置"]
    B -->|"新配置有错"| C["master 记录错误<br/>继续用旧配置，旧 worker 照常工作"]
    B -->|"新配置没问题"| D["master 用新配置启动新 worker"]
    D --> E["旧 worker 不再接新请求<br/>手上的请求处理完就退出"]
```

所以 reload 的好处是：**配置有错时，网站不会停**；配置没错时，访问者也感觉不到切换。

### 💻 动手

**步骤 1**：检查：

```bash
ubuntu@web01:~$ sudo nginx -t
```

实测输出：

```text
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
```

两行都出现，`syntax is ok` 和 `test is successful`，才算通过。注意它检查的是 `nginx.conf`，你改的 `default` 是被 include 进来一起检查的。

**步骤 2**：重新加载：

```bash
ubuntu@web01:~$ sudo systemctl reload nginx
```

成功时什么都不显示。

> 测试环境没有 systemd，用的是等效的 `sudo nginx -s reload`。systemd 管理 nginx 靠的是服务文件 `/usr/lib/systemd/system/nginx.service`，可以用 `cat` 打开看，里面 reload 那一行是 `ExecReload=/usr/sbin/nginx -g 'daemon on; master_process on;' -s reload`，执行的就是 `nginx -s reload`。`nginx -s reload` 成功时会显示一行 `[notice] ... signal process started`。

**步骤 3**：验证：

```bash
ubuntu@web01:~$ curl http://192.168.1.50/
<h1>第 6 章：改过配置了</h1>
```

浏览器刷新 `http://192.168.1.50`，也看到了新页面。

**步骤 4**：用 `nginx -T` 确认 nginx 读到的到底是什么。完整输出有 280 多行，先看它由哪几个文件拼成：

```bash
ubuntu@web01:~$ sudo nginx -T | grep -n '# configuration file'
```

实测输出：

```text
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
1:# configuration file /etc/nginx/nginx.conf:
87:# configuration file /etc/nginx/mime.types:
190:# configuration file /etc/nginx/sites-enabled/default:
```

`nginx -T` 在每个文件前面加一行 `# configuration file 文件名:`。这里能看出一共拼了 3 个文件。前两行是检查结果，它们走的是"错误输出"，所以 `grep` 过滤不掉。

再找出所有 `root`，看哪个生效：

```bash
ubuntu@web01:~$ sudo nginx -T 2>/dev/null | grep -n 'root '
```

实测输出：

```text
231:	root /var/www/ch06;
275:#	root /var/www/example.com;
```

`2>/dev/null` 把检查结果那两行丢掉。第 275 行带 `#`，是注释。

`nginx -T` 最有用的场合是：**你不确定某个设置写在哪个文件里、有没有被别处覆盖**。它把所有 include 都展开了，在一个地方就能搜到。完整内容可以用 `sudo nginx -T | less` 翻页查看，按 `q` 退出。

### 改坏一处试试（1）：带着错误 reload

把第 41 行的分号删掉，变成 `root /var/www/ch06`，保存。不检查，直接 reload：

```bash
ubuntu@web01:~$ sudo systemctl reload nginx
```

> 测试环境执行的是 `sudo nginx -s reload`，实测输出：
>
> ```text
> 2026/12/01 08:33:50 [emerg] 44#44: invalid number of arguments in "root" directive in /etc/nginx/sites-enabled/default:44
> ```
>
> 用 `systemctl reload` 时，屏幕上会提示 reload 失败，并让你用 `systemctl status nginx` 或 `journalctl -xeu nginx.service` 查看原因，那里能看到上面这行报错。⚠️ systemctl 的提示文字未实机验证。

再访问网站：

```bash
ubuntu@web01:~$ curl http://192.168.1.50/
<h1>第 6 章：改过配置了</h1>
```

网站**照常工作**，用的还是上一次成功加载的配置。错误配置没有生效，也没有造成损失。

注意报错的行号是 44，你改的是 41。第 5 章说过：漏分号时，nginx 读到下一条指令（第 44 行的 `index`）才发现。

### 改坏一处试试（2）：带着错误 restart

还是这个错误的文件，如果用的是 restart：

```bash
ubuntu@web01:~$ sudo systemctl restart nginx
```

restart 是"先停，再启动"。停是成功的；启动前 systemd 会先执行 `nginx -t`（服务文件 `/usr/lib/systemd/system/nginx.service` 里 `ExecStartPre` 那一行），检查失败，nginx 就**起不来了**。这时整个服务器上的所有网站都打不开，直到你修好配置再启动。

同一个有错误的配置，reload 和 restart 的结果完全不同：

```mermaid
graph TB
    A["配置文件里有错误"] --> B{"执行的是"}
    B -->|"reload"| C["master 读新配置失败<br/>旧 worker 照常工作"]
    B -->|"restart"| D["先停掉 nginx<br/>再启动时检查失败"]
    C --> E["网站正常<br/>只是新配置没生效"]
    D --> F["nginx 起不来<br/>所有网站都打不开"]
```

> ⚠️ 本段未实机验证（测试环境没有 systemd）。依据是 `/usr/lib/systemd/system/nginx.service` 里的 `ExecStartPre=/usr/sbin/nginx -t -q -g 'daemon on; master_process on;'`。

这就是流程里坚持 **`-t` 在前、`reload` 而不是 `restart`** 的原因。

### 什么时候不该用 reload

| 情况 | 原因 |
|---|---|
| nginx 根本没在运行（`systemctl status nginx` 显示 `inactive` 或 `failed`） | reload 要找正在运行的 nginx，找不到就失败。这时修好配置后用 `sudo systemctl start nginx` |
| 只改了网站文件（HTML、图片），没改配置 | 什么都不用做，nginx 每次请求都现读文件，第 3 章演示过 |

---

## 6.5 第⑤⑥步：验证和回滚

### 💻 动手：先用备份回滚

**步骤 1**：把备份复制回去：

```bash
ubuntu@web01:~$ sudo cp ~/nginx-backup/default.20261201-0930 /etc/nginx/sites-available/default
```

**步骤 2**：照样检查、reload、验证：

```bash
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -s http://192.168.1.50/ | grep title
<title>Welcome to nginx!</title>
```

欢迎页回来了，一切恢复到本章开始时的样子。**回滚也是一次修改，同样要 -t、reload、验证**。

### 改坏一处试试（3）：nginx -t 通过了，网站却不对

`nginx -t` 只检查**语法**，不检查你写的目录存不存在。把第 41 行改成一个不存在的目录 `/var/www/ch6`（少了一个 0）：

```bash
ubuntu@web01:~$ sudo nano -l /etc/nginx/sites-available/default
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -sI http://192.168.1.50/ | head -1
HTTP/1.1 404 Not Found
```

检查通过、reload 成功，网站首页却变成了 404。所以第⑤步一定要用 `curl` 或浏览器**真的访问一次**。

改回来：

```bash
ubuntu@web01:~$ sudo cp ~/nginx-backup/default.20261201-0930 /etc/nginx/sites-available/default
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' http://192.168.1.50/
200
```

`-o /dev/null` 不显示网页内容，`-w '%{http_code}\n'` 只显示状态码，检查"网站通不通"时很方便。

### 改坏一处试试（4）：reload 显示成功，新配置却没生效

还有一种情况连 reload 都不报错。下面的例子让 nginx 再多监听一个端口 8000，但 8000 已经被别的程序占用了。

**步骤 1**：先用 Ubuntu 自带的 Python 占住 8000 端口。`python3 -m http.server 8000` 会启动一个最简单的网站服务器；最后的 `&` 让它在后台运行，命令行马上回到提示符；`> /dev/null 2>&1` 把它打印的访问记录丢掉，免得刷屏：

```bash
ubuntu@web01:~$ python3 -m http.server 8000 > /dev/null 2>&1 &
[1] 2741
ubuntu@web01:~$ ss -tln | grep ':8000 '
LISTEN 0      5            0.0.0.0:8000      0.0.0.0:*
```

`[1]` 是后台任务的编号，`2741` 是进程号（你的不同）。`ss -tln` 列出正在监听的端口，能看到 8000 已被占用。

**步骤 2**：`sudo nano -l /etc/nginx/sites-available/default`，在第 22 行 `listen 80 default_server;` 下面加一行 `listen 8000;`（按 `End`、`Enter` 再输入，第 5 章讲过），保存退出，然后：

```bash
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ sudo tail -2 /var/log/nginx/error.log
2026/12/01 08:34:03 [emerg] 5#5: bind() to 0.0.0.0:8000 failed (98: Address already in use)
2026/12/01 08:34:03 [emerg] 5#5: bind() to 0.0.0.0:8000 failed (98: Address already in use)
```

> 测试环境用 `nginx -s reload` 代替 `systemctl reload`，它显示了 `signal process started`，看起来是成功的。

`tail -2 文件` 显示文件的最后 2 行（`tail -5` 就是最后 5 行），错误日志最新的内容在最后面。错误日志属于 root，所以要加 `sudo`。

`nginx -t` 不会真的去占端口，所以发现不了；reload 时 master 去占端口失败，只在 `error.log` 里记了一笔，然后**继续用旧配置**。网站还能访问，但新加的 8000 端口没有生效。

所以第⑤步除了访问网站，还要看一眼错误日志的最后几行：

```bash
ubuntu@web01:~$ sudo tail -5 /var/log/nginx/error.log
```

**步骤 3**：用备份恢复，并停掉占用 8000 端口的 Python：

```bash
ubuntu@web01:~$ sudo cp ~/nginx-backup/default.20261201-0930 /etc/nginx/sites-available/default
ubuntu@web01:~$ sudo nginx -t && sudo systemctl reload nginx
ubuntu@web01:~$ kill %1
```

`kill %1` 结束 1 号后台任务，也就是步骤 1 启动的 Python。要在启动它的同一个 ssh 窗口里执行；换了窗口就用 `kill 2741`（步骤 1 显示的进程号）。

验证这一步到底要看哪些东西，归纳成一张图：

```mermaid
graph TB
    A["reload 之后"] --> B{"curl 访问<br/>状态码和内容对吗"}
    B -->|"不对"| C["用备份回滚"]
    B -->|"对"| D{"tail error.log<br/>有新的 emerg 吗"}
    D -->|"有"| E["新配置没生效<br/>按报错修改或回滚"]
    D -->|"没有"| F["这次修改完成"]
```

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| 备份 | 改合同之前先复印一份原件，放在自己抽屉里，不放回合同柜 |
| nginx -t | 公文发出前先校对错别字，但校对不会去核实里面写的地址存不存在 |
| reload | 商店换新价签：新价签全部准备好才换，正在结账的顾客按原价结完；新价签有错就不换，照旧营业 |
| restart | 关门换价签：先关门，新价签有错就开不了门 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| nano 底部显示 `File '...' is unwritable`，保存时 `Error writing ...: Permission denied`（实测） | 打开系统文件时忘了 sudo | `Ctrl+X` 后按 `N` 放弃，用 `sudo nano -l` 重新打开 |
| 改了配置，网站没变化 | 没有 reload，nginx 还在用内存里的旧配置 | `sudo nginx -t` 通过后 `sudo systemctl reload nginx` |
| `nginx -t` 报 `open() "/run/nginx.pid" failed (13: Permission denied)`（实测） | 检查系统配置时没加 sudo | `sudo nginx -t` |
| reload 后访问一切正常，可是新加的设置没效果 | reload 时出了错（比如端口被占用），nginx 继续用旧配置，只在 error.log 里记录（实测） | reload 后执行 `sudo tail -5 /var/log/nginx/error.log` |
| 改坏配置后 restart，所有网站都打不开了 | restart 先停后启，启动前检查失败就起不来 | 永远先 `nginx -t`；日常一律用 reload |
| `nginx -t` 通过，首页却 404（实测） | `-t` 只检查语法，不检查目录和文件是否存在 | 每次 reload 后用 `curl` 实际访问一次 |

---

## 🎯 动手练习

**练习 1：完整走一遍流程，修改默认文档顺序**

默认站点的 `index` 是 `index.html index.htm index.nginx-debian.html`。按本章流程改它，让首页优先返回 `/var/www/html/home.html`：

1. 在 `/var/www/html` 里建 `home.html`，内容 `<h1>home.html 优先</h1>`；
2. 备份 → 修改 `index` 一行，把 `home.html` 放在最前面 → 检查 → reload；
3. 验证后，用备份回滚，并删掉 `home.html`。

验收标准：

- 修改后 `curl http://192.168.1.50/` 显示 `<h1>home.html 优先</h1>`；
- `diff` 备份和修改后的文件，只有 `index` 那一行不同；
- 回滚后 `curl -s http://192.168.1.50/ | grep title` 又显示 `<title>Welcome to nginx!</title>`。

**练习 2：用 nginx -T 回答问题**

不用 `cat` 打开任何文件，只用 `sudo nginx -T` 加 `grep`，回答：

1. 现在生效的配置里，`gzip` 是开还是关？
2. `access_log` 写在哪个文件的第几行（按 `nginx -T` 输出的行号）？

验收标准：每个问题给出一条命令和它的输出，并能说清输出里哪一行是答案。

卡住了看文末参考答案。

---

## 📌 一句话总结

改配置固定流程：备份、改、nginx -t、reload、访问验证，坏了就拿备份回滚。

## 下一章

流程熟了，下一章用它建自己的第一个网站：新建 `server` 块，启用它，停用默认站点。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：`index` 按顺序找文件，把 `home.html` 写在最前面，它存在就优先返回；其余步骤照本章流程。

```bash
ubuntu@web01:~$ echo '<h1>home.html 优先</h1>' | sudo tee /var/www/html/home.html
ubuntu@web01:~$ cp /etc/nginx/sites-available/default ~/nginx-backup/default.$(date +%Y%m%d-%H%M)
ubuntu@web01:~$ ls ~/nginx-backup
ubuntu@web01:~$ sudo nano -l /etc/nginx/sites-available/default
```

在 nano 里按 `Ctrl+_` 输入 `44` 回车，把第 44 行改成：

```nginx
	index home.html index.html index.htm index.nginx-debian.html;
```

`Ctrl+O` 回车保存，`Ctrl+X` 退出。然后（把下面的备份文件名换成 `ls ~/nginx-backup` 看到的那个）：

```bash
ubuntu@web01:~$ diff ~/nginx-backup/default.20261201-0930 /etc/nginx/sites-available/default
44c44
< 	index index.html index.htm index.nginx-debian.html;
---
> 	index home.html index.html index.htm index.nginx-debian.html;
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl http://192.168.1.50/
<h1>home.html 优先</h1>
```

回滚：

```bash
ubuntu@web01:~$ sudo cp ~/nginx-backup/default.20261201-0930 /etc/nginx/sites-available/default
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ sudo rm /var/www/html/home.html
ubuntu@web01:~$ curl -s http://192.168.1.50/ | grep title
<title>Welcome to nginx!</title>
```

### 练习 2

思路：`nginx -T` 把所有文件拼在一起输出，`grep -n` 显示的是在这份拼好的输出里的行号；去掉以 `#` 开头的注释行再看。

```bash
ubuntu@web01:~$ sudo nginx -T 2>/dev/null | grep -nE '^\s*gzip '
```

输出：

```text
48:	gzip on;
```

`gzip on;` 没有 `#`，所以是开的。

```bash
ubuntu@web01:~$ sudo nginx -T 2>/dev/null | grep -nE '# configuration file|^\s*access_log'
```

输出：

```text
1:# configuration file /etc/nginx/nginx.conf:
42:	access_log /var/log/nginx/access.log;
87:# configuration file /etc/nginx/mime.types:
190:# configuration file /etc/nginx/sites-enabled/default:
```

第 42 行在第 1 行（`nginx.conf` 开始）和第 87 行（`mime.types` 开始）之间，所以 `access_log` 写在 `nginx.conf` 里。`nginx -T` 第 1 行是标题，`nginx.conf` 的内容从第 2 行开始，所以它是 `nginx.conf` 的第 41 行。可以用 `grep -n access_log /etc/nginx/nginx.conf` 核对，实测输出 `41:	access_log /var/log/nginx/access.log;`。
