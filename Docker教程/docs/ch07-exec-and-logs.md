# 第 7 章 进入容器、查看日志

## 这一章解决什么问题

网站跑在容器里，有一天同事说“有个页面打不开”。以前程序直接装在服务器上，你会去翻日志文件、看看网页文件在不在、配置写得对不对。现在程序在容器里，日志在哪？怎么进去看文件？想把配置文件拿出来看看，或者临时放一个文件进去，怎么做？

这一章讲排查容器问题最常用的三件工具：`docker logs` 看程序输出，`docker exec` 进到容器里执行命令，`docker cp` 在容器和主机之间复制文件。

## 开始之前

- 上一章你已经会用 `-p` 映射端口，能用 `curl http://localhost:8080` 访问容器里的 nginx。
- 本章在主目录（`~`）执行，7.3 节会在这里生成和读取文件。

本章有 3 个新概念：**容器日志（docker logs）**、**在容器里执行命令（docker exec）**、**复制文件（docker cp）**。

> 💡 本章输出是实测的。时间、容器 ID、nginx 的进程号每次都不一样。

---

## 7.1 docker logs：看程序说了什么

### 🖼 图解

![容器主程序输出到屏幕的内容被 Docker 记录到宿主机的日志文件里，docker logs 把它显示出来](images/ch07-logs.png)

容器里的主程序在后台运行，它输出到“屏幕”上的内容你看不到。Docker 把这些输出都记了下来，`docker logs` 就是把它们显示出来。

### 💻 动手

```bash
docker run -d --name web -p 8080:80 nginx:1.30
docker logs web
```

```text
/docker-entrypoint.sh: /docker-entrypoint.d/ is not empty, will attempt to perform configuration
/docker-entrypoint.sh: Looking for shell scripts in /docker-entrypoint.d/
/docker-entrypoint.sh: Launching /docker-entrypoint.d/10-listen-on-ipv6-by-default.sh
10-listen-on-ipv6-by-default.sh: info: Getting the checksum of /etc/nginx/conf.d/default.conf
10-listen-on-ipv6-by-default.sh: info: Enabled listen on IPv6 in /etc/nginx/conf.d/default.conf
/docker-entrypoint.sh: Sourcing /docker-entrypoint.d/15-local-resolvers.envsh
/docker-entrypoint.sh: Launching /docker-entrypoint.d/20-envsubst-on-templates.sh
/docker-entrypoint.sh: Launching /docker-entrypoint.d/30-tune-worker-processes.sh
/docker-entrypoint.sh: Configuration complete; ready for start up
2026/12/11 07:35:57 [notice] 1#1: using the "epoll" event method
2026/12/11 07:35:57 [notice] 1#1: nginx/1.30.9
2026/12/11 07:35:57 [notice] 1#1: built by gcc 14.2.0 (Debian 14.2.0-19)
2026/12/11 07:35:57 [notice] 1#1: OS: Linux 6.1.190-237.442.amzn2023.x86_64
2026/12/11 07:35:57 [notice] 1#1: getrlimit(RLIMIT_NOFILE): 65536:65536
2026/12/11 07:35:57 [notice] 1#1: start worker processes
2026/12/11 07:35:57 [notice] 1#1: start worker process 29
2026/12/11 07:35:57 [notice] 1#1: start worker process 30
……（每个 CPU 核心一个 worker process）
```

### 🔍 看结果

| 部分 | 内容 |
|---|---|
| `/docker-entrypoint.sh: ...` 开头的行 | nginx 镜像的启动脚本在准备配置。最后一行 `Configuration complete; ready for start up` 表示准备完了 |
| `[notice] ... nginx/1.30.9` | nginx 自己的启动信息，版本 1.30.9 |
| `OS: Linux 6.1.190-...` | 内核版本，就是宿主机的内核（第 1 章的共享内核）。你那里会显示 Ubuntu 的内核版本 |
| `start worker process` | nginx 启动了几个工作进程，数量等于 CPU 核心数 |

**容器启动失败时，第一件事就是看 `docker logs`**。第 11 章 MySQL 不设密码启动失败，原因就写在日志里。

### 常用的几个参数

先访问两次，一次正常，一次访问一个不存在的页面：

```bash
curl -s -o /dev/null http://localhost:8080/
curl -s -o /dev/null http://localhost:8080/price.html
docker logs --tail 3 web
```

```text
172.17.0.1 - - [11/Dec/2026:07:47:24 +0000] "GET / HTTP/1.1" 200 896 "-" "curl/8.21.0" "-"
172.17.0.1 - - [11/Dec/2026:07:47:24 +0000] "GET /price.html HTTP/1.1" 404 153 "-" "curl/8.21.0" "-"
2026/12/11 07:47:24 [error] 32#32: *4 open() "/usr/share/nginx/html/price.html" failed (2: No such file or directory), client: 172.17.0.1, server: localhost, request: "GET /price.html HTTP/1.1", host: "localhost:8080"
```

每次访问 nginx 都记一行访问日志：

| 部分 | 含义 |
|---|---|
| `172.17.0.1` | 访问者的 IP。从宿主机访问时，容器看到的是 Docker 网桥的地址 172.17.0.1 |
| `[11/Dec/2026:07:47:24 +0000]` | 时间。`+0000` 是 UTC 时间，比北京时间晚 8 小时，第 9 章讲怎么改时区 |
| `"GET /price.html HTTP/1.1"` | 请求了哪个页面 |
| `200` / `404` | 状态码：200 成功，404 找不到 |
| `[error] ... No such file or directory` | 错误日志：nginx 去 `/usr/share/nginx/html/price.html` 找文件没找到，这正是 404 的原因 |

日志的顺序偶尔会和实际发生的顺序差一点，因为访问日志和错误日志是两条不同的输出通道，Docker 分别记录。

| 参数 | 作用 | 例子 |
|---|---|---|
| `--tail N` | 只看最后 N 行 | `docker logs --tail 50 web` |
| `-f` | 持续显示新的日志（follow），按 `Ctrl + C` 退出 | `docker logs -f web` |
| `--since 时间` | 只看某个时间之后的 | `--since 5m`（最近 5 分钟）、`--since 2026-12-11T08:00:00` |
| `-t` | 每行前面加上 Docker 记录的时间 | `docker logs -t --tail 2 web` |

`-f` 最常用：开着它，然后在浏览器里操作，一边点一边看日志出来。实测用 `--tail 0`（不显示旧日志）加 `-f`，然后访问两次：

```bash
docker logs -f --tail 0 web
```

```text
172.17.0.1 - - [11/Dec/2026:09:12:44 +0000] "GET / HTTP/1.1" 200 896 "-" "curl/8.21.0" "-"
2026/12/11 09:12:44 [error] 30#30: *2 open() "/usr/share/nginx/html/abc" failed (2: No such file or directory), client: 172.17.0.1, server: localhost, request: "GET /abc HTTP/1.1", host: "localhost:8080"
172.17.0.1 - - [11/Dec/2026:09:12:44 +0000] "GET /abc HTTP/1.1" 404 153 "-" "curl/8.21.0" "-"
```

命令不会自己结束，按 `Ctrl + C` 回到提示符。

### 用 grep 过滤日志

日志多了，用 `grep` 只看关心的行。注意要加 `2>&1`：

```bash
docker logs web 2>&1 | grep ' 404 '
```

```text
172.17.0.1 - - [11/Dec/2026:07:47:24 +0000] "GET /price.html HTTP/1.1" 404 153 "-" "curl/8.21.0" "-"
172.17.0.1 - - [11/Dec/2026:09:12:44 +0000] "GET /abc HTTP/1.1" 404 153 "-" "curl/8.21.0" "-"
```

前面访问过的两个不存在的地址都找出来了。

为什么要 `2>&1`：程序的输出分两个通道，标准输出（stdout，编号 1）和标准错误（stderr，编号 2），`docker logs` 也原样分两个通道输出，而 `|` 只把 stdout 交给 `grep`。nginx 的启动信息和错误日志走的是 stderr，不加 `2>&1` 就 grep 不到它们。`2>&1` 的意思是“把 2 号通道合并到 1 号”。实测这个容器的日志里，stdout 有 11 行、stderr 有 15 行。

![docker logs 分 stdout 和 stderr 两个通道输出，管道只传 stdout，2>&1 把两者合并](images/ch07-stdout-stderr.png)

### 日志存在哪里

```bash
docker inspect web --format '{{.LogPath}}'
```

```text
/var/lib/docker/containers/4f6d1c984ab958ee1c21ac556b14035bfb67846188ec7ee2298456f83053f5dd/4f6d1c984ab958ee1c21ac556b14035bfb67846188ec7ee2298456f83053f5dd-json.log
```

`docker inspect` 显示容器的全部详细信息，内容很长，`--format` 只取其中一项。日志文件在宿主机的 `/var/lib/docker` 下，**默认不限大小**，网站访问量大时会越来越大，第 22 章解决。

### 改坏一处试试

删掉容器后再看日志：

```bash
docker rm -f web
docker logs web
```

```text
web
Error response from daemon: No such container: web
```

**日志跟着容器一起删除了**。容器出了问题，先 `docker logs` 把日志看完（或者存下来：`docker logs web > web.log 2>&1`），再删容器重建。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `docker logs` 显示容器主程序输出到屏幕上的所有内容，Docker 会一直记录，容器删除时一起删除 |
| 业务场景 | 同事说价格页打不开，你执行 `docker logs --tail 50 web`，看到一行 404 和 `No such file`，马上知道是网页文件没放进去 |
| 反例：什么时候不该用 | 程序把日志写进容器里的文件（不输出到屏幕）时，`docker logs` 看不到它们，要用下一节的 `docker exec` 进去看文件；日志需要长期保存、多台服务器汇总查询时，`docker logs` 不够用，要用专门的日志系统 |

## 7.2 docker exec：在运行中的容器里执行命令

### 🖼 图解

![docker exec 在运行中的容器里新开一个进程，和主程序共享文件和网络，exit 只结束这个进程](images/ch07-exec.png)

### 💻 动手：执行一条命令

```bash
docker run -d --name web -p 8080:80 nginx:1.30
docker exec web ls /usr/share/nginx/html
```

```text
50x.html
index.html
```

格式是 `docker exec 容器名 命令`。上一节 404 的原因确认了：网页目录里只有 `50x.html` 和 `index.html`，没有 `price.html`。

再看看 nginx 的配置，`grep -v` 去掉注释和空行：

```bash
docker exec web cat /etc/nginx/conf.d/default.conf | grep -v '^\s*#' | grep -v '^\s*$'
```

```text
server {
    listen       80;
    listen  [::]:80;
    server_name  localhost;
    location / {
        root   /usr/share/nginx/html;
        index  index.html index.htm;
    }
    error_page   500 502 503 504  /50x.html;
    location = /50x.html {
        root   /usr/share/nginx/html;
    }
}
```

这就是 nginx 在容器里的配置：在 80 端口等待访问（第 6 章映射的就是它），网页从 `/usr/share/nginx/html` 目录取。第 16 章会自己写这个文件。

> `|` 后面的 `grep` 是在**宿主机**上运行的，`docker exec` 只负责运行 `cat`。

![docker exec 在容器里执行命令，输出传回主机，管道后面的命令在主机上运行](images/ch07-exec-pipe.png)

### 💻 动手：进到容器里操作

需要连续执行好几条命令时，开一个 bash 进去：

```bash
docker exec -it web bash
```

提示符变成 `root@容器ID:/#`，依次输入：

```text
root@a3932733f553:/# pwd
/
root@a3932733f553:/# ls /etc/nginx
conf.d		mime.types  nginx.conf	 uwsgi_params
fastcgi_params	modules     scgi_params
root@a3932733f553:/# echo "<h1>价格表</h1>" > /usr/share/nginx/html/price.html
root@a3932733f553:/# nginx -v
nginx version: nginx/1.30.9
root@a3932733f553:/# exit
exit
```

回到宿主机，刚才那个 404 的页面现在能打开了：

```bash
curl http://localhost:8080/price.html
docker ps --filter name=web --format '{{.Names}} {{.Status}}'
```

```text
<h1>价格表</h1>
web Up 9 seconds
```

### 🔍 看结果

| 现象 | 说明 |
|---|---|
| `exit` 以后容器还是 Up | 你退出的是 exec 开的那个 bash，主程序 nginx 没受影响。对比第 4 章：`docker run -it ... bash` 里 bash 是主程序，exit 就停了 |
| 容器里写的文件，浏览器马上能访问 | exec 进去的 bash 和 nginx 在同一个容器里，看到的是同一套文件 |
| `-it` 的作用和 `docker run -it` 一样 | 要进去交互操作就加，只执行一条命令就不用 |

> ⚠️ 用 `docker exec` 在容器里改文件只适合排查和临时验证。这个改动在容器的改动层里，容器一删就没了（第 4 章）。要长期保留的网页文件，用第 8 章的方法放在容器外面。

### 容器里的命令很少

镜像为了小，只装了程序运行必须的东西，很多你熟悉的命令都没有：

```bash
docker exec web vim /etc/nginx/nginx.conf
docker exec web ps
```

```text
OCI runtime exec failed: exec failed: unable to start container process: exec: "vim": executable file not found in $PATH
OCI runtime exec failed: exec failed: unable to start container process: exec: "ps": executable file not found in $PATH
```

`executable file not found in $PATH` 就是“容器里没有这个命令”。替代办法：

| 想做的事 | 替代办法 |
|---|---|
| 看容器里有哪些进程 | 在宿主机上用 `docker top 容器名` |
| 编辑配置文件 | 用 `docker cp` 拿出来，在宿主机上改好再放回去（7.3 节）；更好的做法是第 8 章的目录挂载 |
| 临时需要某个工具 | 默认版（Debian）镜像可以 `apt update && apt install -y 工具名`，但容器删了就没了 |

```bash
docker top web
```

```text
UID                 PID                 PPID                C                   STIME               TTY                 TIME                CMD
root                714                 690                 4                   07:45               ?                   00:00:00            nginx: master process nginx -g daemon off;
101                 781                 714                 0                   07:45               ?                   00:00:00            nginx: worker process
101                 782                 714                 0                   07:45               ?                   00:00:00            nginx: worker process
……
```

`docker top` 显示的进程号是**宿主机上的进程号**，不是容器里的。UID 101 是 nginx 镜像里的 nginx 用户，worker 进程用它运行，比 root 安全。

### 改坏一处试试

**Alpine 镜像里没有 bash：**

```bash
docker run -d --name alp alpine:3.24 sleep 1000
docker exec -it alp bash
```

```text
OCI runtime exec failed: exec failed: unable to start container process: exec: "bash": executable file not found in $PATH
```

Alpine 只有 `sh`，改成 `docker exec -it alp sh` 就能进去，提示符是 `/ #`。以后进一个不熟悉的容器，先试 `bash`，不行就用 `sh`。

**容器停止时不能 exec：**

```bash
docker stop web
docker exec web ls
```

```text
web
Error response from daemon: container a3932733f553fb2c82bf55f6e788702238815c5ab91777b13aeeee9bb559e3b4 is not running
```

exec 是在**运行中的**容器里开新进程。容器一启动就退出、根本进不去时，只能靠 `docker logs` 找原因。

```bash
docker rm -f alp
docker start web
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `docker exec` 在一个正在运行的容器里再执行一条命令，加 `-it` 就能进去交互操作 |
| 业务场景 | 价格页显示错乱，`docker exec -it web bash` 进去看网页目录里的文件版本对不对、配置写得对不对 |
| 反例：什么时候不该用 | 不要把 exec 进去改文件、装软件当成正式的修改方式，容器重建就全没了。正式修改要改镜像（第 13 章）或者放在容器外面（第 8 章） |

## 7.3 docker cp：在主机和容器之间复制文件

### 💻 动手

把容器里的配置文件复制出来：

```bash
docker cp web:/etc/nginx/conf.d/default.conf ./default.conf
ls -l default.conf
```

```text
-rw-r--r-- 1 zhang zhang 1093 Dec 11 07:47 default.conf
```

把主机上的文件复制进容器：

```bash
echo '<h1>从主机复制进来</h1>' > hello.html
docker cp hello.html web:/usr/share/nginx/html/
curl http://localhost:8080/hello.html
```

```text
<h1>从主机复制进来</h1>
```

### 🔍 看结果

| 写法 | 方向 |
|---|---|
| `docker cp 容器名:容器里的路径 主机路径` | 容器 → 主机 |
| `docker cp 主机路径 容器名:容器里的路径` | 主机 → 容器 |

谁在冒号的哪一边，就是从哪里到哪里。容器里的路径建议写从 `/` 开始的完整路径，不容易出错。`docker cp` 对停止的容器也能用，这是它比 exec 方便的地方：容器起不来时，可以把里面的配置文件拷出来看。

![docker cp 冒号前写容器名的一边就是容器](images/ch07-cp.png)

### 改坏一处试试

把容器名后面的冒号漏掉：

```bash
docker cp web/etc/nginx/conf.d/default.conf ./x.conf
```

```text
must specify at least one container source
```

两边都没有冒号，Docker 认为两个都是主机路径，而 `docker cp` 至少要有一边是容器（container source）。看到这句话就去检查冒号。

清理：

```bash
docker rm -f web
rm -f default.conf hello.html
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `docker cp` 在主机和容器之间复制文件或目录，格式和 `scp` 相似，冒号前面写容器名 |
| 业务场景 | 想看看官方镜像里默认的 nginx 配置是怎么写的，`docker cp` 拷出来当作自己写配置的起点（第 8 章练习 2 就这样做） |
| 反例：什么时候不该用 | 不要用 cp 往容器里放需要长期保留的文件，和 exec 改文件一样，容器重建就没了 |

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| `docker logs` | 机器自带的运行记录仪，开机后说的每句话都录下来了；机器报废时记录仪一起扔掉 |
| `docker logs -f` | 一直盯着记录仪的实时画面 |
| `docker exec -it` | 拿钥匙进到正在营业的店铺里查看，你出来了店照常营业 |
| `docker cp` | 从店铺的窗口递进递出东西，不用进门 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `docker logs web \| grep xxx` 找不到明明有的内容 | 那行日志在 stderr，`\|` 只传 stdout | 写成 `docker logs web 2>&1 \| grep xxx` |
| `docker logs -f` 一直不结束 | `-f` 本来就是持续跟踪 | 按 `Ctrl + C` 退出 |
| `docker exec web cat /var/log/nginx/access.log` 一直不结束，没有输出 | 官方 nginx 镜像里这个文件是指向 `/dev/stdout` 的链接，不是普通文件 | nginx 的访问日志直接用 `docker logs` 看；用 `docker exec web ls -l /var/log/nginx` 可以看到链接关系 |
| `exec: "bash": executable file not found in $PATH` | 镜像里没有 bash（比如 Alpine） | 改用 `sh` |
| `exec: "vim"`（或 `ps`、`ping`）`: executable file not found` | 镜像里没装这个命令 | 用 `docker cp` 拿出来改；进程用 `docker top` 看 |
| `container ... is not running` | 容器停止了，不能 exec | 先 `docker start`；起不来就看 `docker logs` |
| 删了容器以后想查日志，`No such container` | 日志随容器一起删除了 | 删除前先 `docker logs 容器名 > 文件 2>&1` 保存 |
| `cannot attach stdin to a TTY-enabled container because stdin is not a terminal` | 在脚本或定时任务里用了 `-it`，那里没有终端 | 脚本里去掉 `-it`，直接 `docker exec 容器名 命令` |

## 🎯 动手练习

**练习 1：找出 404 的原因**

启动一个 nginx:1.30 容器 `shop`，映射到 8085 端口。用 `curl` 访问 `/report.html`，然后**只用 `docker logs`** 找出 nginx 去哪个路径找这个文件。再用 `docker exec` 在那个路径创建这个文件，让访问变成 200。

验收标准：

- 能指出日志里哪一行说明了 nginx 找文件的路径；
- 最后 `curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8085/report.html` 输出 200；
- `docker logs shop 2>&1 | grep report` 能看到一次 404 和一次 200。

**练习 2：改 nginx 的默认首页**

不进入容器（不用 `exec -it`），把 `shop` 容器的首页改成显示“价格查询系统”。

验收标准：`curl http://localhost:8085/` 输出 `<h1>价格查询系统</h1>`。

卡住了看文末参考答案。

## 📌 一句话总结

出问题先 `docker logs`，要看文件用 `docker exec`，拷文件用 `docker cp`。

## 下一章

本章在容器里改的文件，容器一删就没了。第 8 章用数据卷和目录挂载，让数据活得比容器长。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：404 时 nginx 会在错误日志里写出它找的完整路径；错误日志走 stderr，grep 前要 `2>&1`。

```bash
docker run -d --name shop -p 8085:80 nginx:1.30
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8085/report.html
docker logs shop 2>&1 | grep report
```

```text
404
2026/12/11 ... [error] ... open() "/usr/share/nginx/html/report.html" failed (2: No such file or directory), ...
172.17.0.1 - - [...] "GET /report.html HTTP/1.1" 404 153 "-" "curl/8.21.0" "-"
```

`open() "/usr/share/nginx/html/report.html" failed` 这一行说明了路径。在那里创建文件：

```bash
docker exec shop sh -c 'echo "<h1>报表</h1>" > /usr/share/nginx/html/report.html'
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8085/report.html
docker logs shop 2>&1 | grep report
```

`sh -c '...'` 让整段命令（包括 `>` 重定向）都在容器里执行。如果写成 `docker exec shop echo ... > 路径`，`>` 会在宿主机上执行，文件就写到宿主机上去了。最后一次 `grep` 能看到 404 和 200 各一行。

### 练习 2

思路：不进容器改文件，就在主机上写好，用 `docker cp` 覆盖容器里的 `index.html`。

```bash
echo '<h1>价格查询系统</h1>' > index.html
docker cp index.html shop:/usr/share/nginx/html/index.html
curl http://localhost:8085/
```

```text
<h1>价格查询系统</h1>
```

做完清理：`docker rm -f shop`，`rm index.html`。
