# 第 4 章 运行第一个容器：启动、查看、停止、删除

## 这一章解决什么问题

第 2 章你跑了 `hello-world`，屏幕上出了一段话就结束了。接下来马上会遇到一串问题：这个容器现在还在不在？为什么 `docker ps` 里看不到它？我想让一个网站一直在后台运行，该怎么启动？停掉以后还能不能再启动？在容器里写的文件去哪了？同名容器为什么建不了？

这一章把容器从“启动”到“删除”的整个过程走一遍，每一步都用命令看清楚容器处在什么状态。

## 开始之前

- 上一章你已经配好了镜像下载（加速地址或代理），`docker run hello-world` 能正常运行。
- 你已经加进了 docker 组，本章的命令都不加 `sudo`。
- 本章命令在哪个目录执行都可以。

本章有 3 个新概念：**容器的状态（运行中、已停止、已删除）**、**前台运行和后台运行**、**容器名**。

> 💡 本章输出是实测的。容器 ID、自动生成的容器名、时间每次都不一样，你看到的和这里不同是正常的。

---

## 4.1 容器的一生：先看全貌

### 🖼 图解

![容器的状态：镜像 → docker run → 运行中 → docker stop → 已停止 → docker rm → 已删除](images/ch04-lifecycle.png)

记住两个关键点：

1. **容器停止不等于删除**。停止的容器还保留着它的文件改动和配置，可以重新启动。
2. **容器什么时候停止，由它的主程序决定**。主程序（启动容器时运行的那个程序）一结束，容器就停止。这一点和虚拟机完全不同：虚拟机里没有程序在运行也照样开着，容器没有主程序就停了。

下面用命令一个状态一个状态地看。

## 4.2 hello-world 跑完以后去哪了

### 💻 动手

```bash
docker run hello-world
```

（输出和第 2 章相同，最后是 `Hello from Docker!` 那一段，这里不再重复。）

看一下正在运行的容器：

```bash
docker ps
```

```text
CONTAINER ID   IMAGE     COMMAND   CREATED   STATUS    PORTS     NAMES
```

一个都没有。加上 `-a`（all，全部）再看：

```bash
docker ps -a
```

```text
CONTAINER ID   IMAGE         COMMAND    CREATED        STATUS                              PORTS     NAMES
47fbffefd8b4   hello-world   "/hello"   1 second ago   Exited (0) Less than a second ago             determined_elgamal
```

### 🔍 看结果

| 列 | 这一行的值 | 含义 |
|---|---|---|
| CONTAINER ID | `47fbffefd8b4` | 容器的编号，完整的有 64 个字符，这里只显示前 12 个。操作容器时用前几位就够，只要不和别的容器重复 |
| IMAGE | `hello-world` | 用哪个镜像创建的 |
| COMMAND | `"/hello"` | 主程序。hello-world 镜像的主程序就是一个叫 `/hello` 的小程序 |
| CREATED | `1 second ago` | 什么时候创建的 |
| STATUS | `Exited (0) Less than a second ago` | 已停止，退出码是 0（表示正常结束），停止于不到 1 秒前 |
| PORTS | 空 | 端口映射，第 6 章讲 |
| NAMES | `determined_elgamal` | 容器名。你没起名字，Docker 随机生成了一个（形容词 + 一位科学家的姓） |

`/hello` 打印完那段话就结束了，所以容器也就停了。它没有被删除，还占着一条记录。

![docker ps 只列出运行中的容器，docker ps -a 连已停止的也列出](images/ch04-ps-a.png)

> 退出码（exit code）：程序结束时交给系统的一个数字。0 表示正常结束，非 0 表示出了问题。后面排查“容器为什么停了”时，第一眼就看这个数字。

## 4.3 前台运行：进到容器里操作

### 🖼 图解

![前台运行 -it 适合进去做试验，后台运行 -d 适合网站和数据库这种一直运行的服务](images/ch04-fg-bg.png)

### 💻 动手

启动一个 Ubuntu 26.04 容器，并进到它的 bash 里：

```bash
docker run -it --name u1 ubuntu:26.04 bash
```

| 部分 | 含义 |
|---|---|
| `-i` | interactive，保持输入通道打开，你敲的字能送进容器 |
| `-t` | tty，给容器分配一个终端，才有提示符、能正常显示 |
| `-it` | 两个合在一起写，进容器操作时总是一起用 |
| `--name u1` | 给容器起名叫 u1 |
| `ubuntu:26.04` | 用哪个镜像 |
| `bash` | 主程序：在容器里运行 bash |

本地没有 `ubuntu:26.04` 镜像时会先下载，然后提示符变成 `root@一串编号:/#`，说明你已经在容器里了。依次输入下面几条命令：

```text
root@cb67c95298d5:/# cat /etc/os-release | head -2
PRETTY_NAME="Ubuntu 26.04.1 LTS"
NAME="Ubuntu"
root@cb67c95298d5:/# hostname
cb67c95298d5
root@cb67c95298d5:/# echo 价格表 > /root/note.txt
root@cb67c95298d5:/# ls /root
note.txt
root@cb67c95298d5:/# exit
exit
```

退出后回到你的 Ubuntu。看容器的状态：

```bash
docker ps -a
```

```text
CONTAINER ID   IMAGE          COMMAND    CREATED         STATUS                              PORTS     NAMES
cb67c95298d5   ubuntu:26.04   "bash"     1 second ago    Exited (0) Less than a second ago             u1
47fbffefd8b4   hello-world    "/hello"   2 seconds ago   Exited (0) 1 second ago                       determined_elgamal
```

### 🔍 看结果

| 现象 | 说明 |
|---|---|
| 容器的主机名是 `cb67c95298d5` | Docker 默认用容器 ID 的前 12 位作主机名，和第 1 章 `--uts` 隔离主机名是同一件事 |
| 提示符是 `root@` | 容器里默认是 root 用户。它在宿主机上也是 root（UID 0），只是 Docker 限制了它能做的事，而且它只看得到容器自己的文件，所以不能随便动你的 Ubuntu（但也不是完全无害，第 8 章会说） |
| `exit` 后容器变成 `Exited (0)` | 你退出的 bash 就是主程序，主程序结束，容器就停止了 |
| NAMES 是 `u1` | 你用 `--name` 起的名字，以后操作这个容器可以直接写 u1 |

### 容器停了，文件还在吗

```bash
docker start u1
docker exec u1 cat /root/note.txt
```

```text
u1
价格表
```

`docker start` 让停止的容器重新运行（它会再次运行 bash）。`docker exec` 是在运行中的容器里再执行一条命令，第 7 章细讲。结果说明：**停止的容器保留了它的文件改动**。

停止并删除它：

```bash
docker stop u1
docker rm u1
```

```text
u1
u1
```

这两条命令成功时只回显容器名。

### 删了容器，再用同一个镜像新建一个

```bash
docker run -it --name u2 ubuntu:26.04 bash
```

```text
root@9528ddb3e18e:/# cat /root/note.txt
cat: /root/note.txt: No such file or directory
root@9528ddb3e18e:/# exit
exit
```

新容器 u2 里没有那个文件。

### 🖼 图解

![一个镜像可以启动多个容器，每个容器有自己的改动层，互不影响](images/ch04-image-container.png)

这就是第 1 章练习 2 留下的问题的答案：**镜像是只读的，容器在里面做的改动存在容器自己的“改动层”里**。删掉容器，改动层一起删掉；新容器从干净的镜像开始。

这个特点决定了一条规则：**重要数据不能只存在容器里**。数据库文件、上传的附件要放到容器外面，第 8 章讲怎么做。

```bash
docker rm u2
```

### 改坏一处试试

**去掉 `-it`**，直接 `docker run ubuntu:26.04`：

```bash
docker run ubuntu:26.04
docker ps -a --format 'table {{.Names}}\t{{.Status}}\t{{.Command}}'
```

```text
NAMES               STATUS                              COMMAND
modest_heisenberg   Exited (0) Less than a second ago   "/bin/bash"
```

没有任何提示，容器就已经停了。原因：`ubuntu:26.04` 镜像的默认主程序是 `/bin/bash`，但没有 `-it` 时 bash 没有输入可读，立刻就结束了。所以**进容器操作一定要加 `-it`**。

`--format 'table ...'` 用来只显示你关心的列，列名写在 `{{.列名}}` 里。列多看不清时很好用。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 前台运行（`-it`）是把终端连到容器的主程序上，你直接在里面操作，退出主程序容器就停 |
| 业务场景 | 想试试某个 Ubuntu 版本里的命令、装个软件看看效果，又不想弄脏自己的系统，开一个容器进去试，试完删掉 |
| 反例：什么时候不该用 | 网站、数据库这种要一直运行的服务不能用前台运行：你一关终端，程序就停了。要用下一节的后台运行 |

## 4.4 后台运行：让网站一直跑着

### 💻 动手

nginx 是一个网页服务器（web server，接收浏览器请求、返回网页的程序）。用它的官方镜像启动一个后台容器：

```bash
docker run -d --name web nginx:1.30
```

```text
Unable to find image 'nginx:1.30' locally
1.30: Pulling from library/nginx
……（下载过程）
31179dd366203abe84ae745cf08875a25fe3ddfb872b285a76c390c13aca5888
```

`-d` 是 detach（分离），容器在后台运行，终端只打印出完整的容器 ID（64 个字符），马上回到提示符。

```bash
docker ps
```

```text
CONTAINER ID   IMAGE        COMMAND                  CREATED                  STATUS                  PORTS     NAMES
31179dd36620   nginx:1.30   "/docker-entrypoint.…"   Less than a second ago   Up Less than a second   80/tcp    web
```

### 🔍 看结果

| 列 | 值 | 含义 |
|---|---|---|
| COMMAND | `"/docker-entrypoint.…"` | nginx 镜像的主程序是一个启动脚本，它准备好配置后启动 nginx。太长被截断了，末尾显示 `…` |
| STATUS | `Up Less than a second` | Up 表示运行中，后面是已经运行了多久 |
| PORTS | `80/tcp` | 容器里的 nginx 在 80 端口等待访问。现在还只是容器里的端口，从外面访问不到，第 6 章解决 |

nginx 的主程序会一直运行、等待请求，所以这个容器不会自己停。

### 停止、启动、删除

```bash
docker stop web
docker ps -a --filter name=web
```

```text
web
CONTAINER ID   IMAGE        COMMAND                  CREATED        STATUS                              PORTS     NAMES
31179dd36620   nginx:1.30   "/docker-entrypoint.…"   1 second ago   Exited (0) Less than a second ago             web
```

`--filter name=web` 表示只显示名字里带 web 的容器。

```bash
docker start web
docker rm web
```

```text
web
Error response from daemon: cannot remove container "web": container is running: stop the container before removing or force remove
```

**运行中的容器不能直接删除**，要先 `stop` 再 `rm`，或者用 `-f` 强制删除：

```bash
docker rm -f web
```

```text
web
```

`rm -f` 会直接强制结束容器里的程序。对数据库这种程序，强制结束可能造成数据没写完，所以平时要养成先 `docker stop` 再 `docker rm` 的习惯，`-f` 只在确认没关系时用。

### 为什么 docker stop 有时要等 10 秒

```bash
time docker stop $(docker run -d ubuntu:26.04 sleep 1000)
```

```text
6c81e432582258de23201d6d241f4ea4fb4d7fa91c86c1061e2d3e5a06215424

real	0m11.045s
```

这条命令用 `$( )` 把“启动一个运行 `sleep 1000` 的容器”的输出（容器 ID）直接交给 `docker stop`，再用 `time` 计时。结果停了 11 秒。

`docker stop` 的过程是：

1. 先给主程序发一个“请你退出”的信号（默认是 SIGTERM；镜像也可以另外指定，比如 nginx 镜像用的是 SIGQUIT），让它有机会把数据写完、正常退出；
2. 等 10 秒；
3. 还没退出，就强制结束（SIGKILL）。

![docker stop 先发退出信号，等 10 秒，还没退出就发 SIGKILL](images/ch04-stop-steps.png)

nginx、MySQL 收到第 1 步的信号会正常退出，所以停得很快。`sleep` 作为容器的主程序时不理会这个信号，只能等满 10 秒被强制结束。以后你自己的程序如果每次 stop 都要等 10 秒，说明它没有处理退出信号。

等待时间可以改，比如 `docker stop -t 30 容器名` 等 30 秒，给数据库更多时间收尾。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 后台运行（`-d`）让容器在后台一直运行，终端立刻还给你，容器直到主程序结束或你 `docker stop` 才停 |
| 业务场景 | 把价格查询网站、MySQL 数据库放在后台容器里，关掉 ssh 连接它们照样在服务器上运行 |
| 反例：什么时候不该用 | 主程序会马上结束的命令（比如 `echo`、`hello-world`），用 `-d` 也只是在后台瞬间结束，看不到输出，这时直接前台运行 |

## 4.5 容器名：方便，但不能重复

### 💻 动手

```bash
docker run -d --name web nginx:1.30
docker run -d --name web nginx:1.30
```

```text
9b2e51c07d4a3f86e1d0c5a7b94f2e63d18a0c7f5b2e94d61a3c8f07e5d2b194
docker: Error response from daemon: Conflict. The container name "/web" is already in use by container "9b2e51c07d4a3f86e1d0c5a7b94f2e63d18a0c7f5b2e94d61a3c8f07e5d2b194". You have to remove (or rename) that container to be able to reuse that name.
```

### 🔍 看结果

第二条命令失败了：**同一台机器上容器名不能重复**，哪怕前一个已经停止了也不行，因为停止的容器还在。要么先删掉旧的，要么换个名字。

| 不起名字 | 起名字（`--name`） |
|---|---|
| Docker 随机生成，比如 `sad_gagarin` | 自己定，比如 `web`、`mysql84` |
| 每次都不一样，要先 `docker ps` 查 | 固定，写进脚本、文档里都不用改 |
| 不会冲突 | 重复会报 Conflict |

建议：**一直运行的服务都起名字**，临时用一下的容器配合 `--rm`。

![--name 适合长期运行的服务，--rm 适合临时容器](images/ch04-name-rm.png)

### 用完自动删除：--rm

```bash
docker run --rm ubuntu:26.04 echo 用完就删
docker ps -a | grep 用完就删
```

```text
用完就删
```

第一行是容器输出的。第二条命令在所有容器（包括停止的）里找命令是 `echo 用完就删` 的那个，结果什么都没找到：用 `--rm` 启动的容器，主程序结束后自动删除了。

### 一次清理所有已停止的容器

练习时会留下很多停止的容器，一个个 `rm` 很麻烦：

```bash
docker container prune -f
```

```text
Deleted Containers:
6c81e432582258de23201d6d241f4ea4fb4d7fa91c86c1061e2d3e5a06215424
200cc3d048365c9e8a2a908c386fdf8a10290c9a776810804b99d78d86e47899
47fbffefd8b40c21051b67032ff3656455b4793bc95e02e44a939e2ec2ea8b53

Total reclaimed space: 0B
```

`prune` 意思是修剪，删除所有已停止的容器：这里删掉的是计时用的 sleep 容器（`6c81...`）、没加 `-it` 的 ubuntu 容器（`modest_heisenberg`）和最早的 hello-world 容器（`47fb...`）。正在运行的 web 不受影响。`-f` 表示不再询问确认。

> ⚠️ 正式服务器上要小心：有些容器是你故意停着的（比如暂时不用、以后还要启动），`prune` 会把它们一起删掉。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 容器名是你给容器起的固定名字，以后所有命令都可以用它代替容器 ID，同一台机器上不能重名 |
| 业务场景 | 服务器上的数据库容器固定叫 `mysql84`，同事看文档执行 `docker logs mysql84` 就能查日志，不用先查 ID |
| 反例：什么时候不该用 | 临时容器不要起固定名字，否则下次再运行同一条命令就会报 Conflict，用 `--rm` 不起名字更省事 |

## 4.6 本章命令汇总

| 命令 | 作用 |
|---|---|
| `docker run 镜像` | 创建并启动容器（本地没有镜像会先下载） |
| `docker run -it 镜像 bash` | 前台运行，进入容器里的 bash |
| `docker run -d --name 名字 镜像` | 后台运行，并起名字 |
| `docker run --rm 镜像 命令` | 运行完自动删除 |
| `docker ps` / `docker ps -a` | 列出运行中的容器 / 全部容器 |
| `docker stop 名字` / `docker start 名字` | 停止 / 重新启动 |
| `docker rm 名字` / `docker rm -f 名字` | 删除已停止的容器 / 强制删除运行中的容器 |
| `docker container prune -f` | 删除所有已停止的容器 |

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| 镜像 | 一份 Word 模板文件，只读 |
| 容器 | 用模板新建出来的文档，你在里面怎么改都不影响模板 |
| 停止的容器 | 写了一半、保存后关掉的文档，还能再打开接着写 |
| 删除容器 | 把这份文档扔进回收站并清空，里面写的内容就没了 |
| 容器名 | 文档的文件名，同一个文件夹里不能重名 |

这个类比有一处不准：文档关掉时 Word 还开着，而容器的“开着”完全取决于主程序，主程序一结束容器就停。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `docker run ubuntu:26.04` 没有任何反应，`docker ps` 里也看不到 | 主程序 bash 没有终端可用，立刻结束了，容器已经停止 | 要进容器操作就加 `-it`：`docker run -it ubuntu:26.04 bash` |
| `docker ps` 里找不到刚才运行过的容器 | 容器已经停止了，`docker ps` 只显示运行中的 | 用 `docker ps -a` |
| `Conflict. The container name "/web" is already in use` | 同名的容器已经存在（可能是停止状态） | `docker rm web` 删掉旧的，或者换个名字 |
| `cannot remove container "web": container is running` | 运行中的容器不能直接删 | 先 `docker stop web` 再 `docker rm web`，或者 `docker rm -f web` |
| 在容器里改的文件、装的软件，重新 `docker run` 以后都没了 | `docker run` 每次都新建一个容器，新容器从干净的镜像开始 | 想接着用原来的容器就 `docker start` 它；重要数据放到容器外面（第 8 章） |
| `docker stop` 每次都要等 10 秒 | 主程序不处理退出信号，被等到超时后强制结束 | 正常现象；自己写的程序要处理 SIGTERM 信号，第 14 章的 .NET 程序默认就会处理 |

## 🎯 动手练习

**练习 1：容器的一生**

用 nginx:1.30 镜像在后台启动一个名叫 `price-web` 的容器，然后依次让它进入：运行中 → 已停止 → 运行中 → 已删除。每一步都用命令确认状态。

验收标准：

- 每次状态变化后，`docker ps -a --filter name=price-web` 的 STATUS 列分别是 `Up ...`、`Exited (0) ...`、`Up ...`；
- 最后一步之后，同一条命令只剩表头。

**练习 2：同一个镜像，两个容器**

用 `ubuntu:26.04` 启动两个后台容器 `box1`、`box2`，主程序用 `sleep 1000` 让它们一直运行。在 box1 里创建文件 `/tmp/a.txt`，然后分别检查两个容器里有没有这个文件。

验收标准：

- `docker ps` 里同时看到 box1 和 box2 都是 Up；
- box1 里 `ls /tmp` 能看到 `a.txt`，box2 里看不到；
- 最后把两个容器都删掉。

卡住了看文末参考答案。

## 📌 一句话总结

容器随主程序运行和停止，停止后还在，删除后改动全没，服务用 `-d --name` 启动。

## 下一章

本章已经下载了 hello-world、ubuntu、nginx 好几个镜像。第 5 章讲镜像本身：标签是什么、为什么不要用 latest、怎么删掉不用的镜像。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：`run -d` 进入运行中，`stop` 进入已停止，`start` 回到运行中，`stop` + `rm` 删除。每步后用同一条 `docker ps -a --filter` 看状态。

```bash
docker run -d --name price-web nginx:1.30
docker ps -a --filter name=price-web
docker stop price-web
docker ps -a --filter name=price-web
docker start price-web
docker ps -a --filter name=price-web
docker stop price-web
docker rm price-web
docker ps -a --filter name=price-web
```

STATUS 列依次是 `Up Less than a second`、`Exited (0) ...`、`Up ...`，最后一次只剩表头：

```text
CONTAINER ID   IMAGE     COMMAND   CREATED   STATUS    PORTS     NAMES
```

### 练习 2

思路：`sleep 1000` 是一个会运行 1000 秒的主程序，让容器保持运行；`docker exec` 在运行中的容器里执行命令。两个容器各有自己的改动层，所以 box2 看不到 box1 的文件。

```bash
docker run -d --name box1 ubuntu:26.04 sleep 1000
docker run -d --name box2 ubuntu:26.04 sleep 1000
docker ps
docker exec box1 touch /tmp/a.txt
docker exec box1 ls /tmp
docker exec box2 ls /tmp
docker rm -f box1 box2
```

`docker exec box1 ls /tmp` 输出 `a.txt`，`docker exec box2 ls /tmp` 没有输出。最后一条用 `-f` 是因为 `sleep` 不处理退出信号，用 `stop` 要各等 10 秒。`docker rm` 后面可以一次写多个容器名。
