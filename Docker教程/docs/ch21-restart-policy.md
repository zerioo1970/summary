# 第 21 章 自动重启和开机自启

## 这一章解决什么问题

价格系统在服务器上跑得好好的，周末机房停电又来电，周一同事说网站打不开了：服务器开机了，Docker 也起来了，可容器都是 `Exited`。或者程序半夜因为一个没处理的异常崩溃退出，一直到第二天早上才有人发现。

在 Windows 上，你会把程序注册成 Windows 服务，设置“自动启动”和“失败后重新启动服务”。Docker 里对应的设置叫**重启策略**。这一章把四种策略的区别实测清楚，并给第 20 章的价格系统加上它。

## 开始之前

- 第 4 章：容器的状态、退出码、`docker stop`。
- 第 18、20 章：compose.yaml 的写法、`~/price-system` 项目。
- 本章前半部分在任意目录执行，21.3 节在 `~/price-system` 里执行。

本章有 3 个新概念：**重启策略（--restart）**、**Docker 服务的开机自启**、**手工停止对重启策略的影响**。

> 💡 本章输出是实测的。实测环境没有 systemd，“服务器重启”是用重启 Docker 守护进程（dockerd）来模拟的，对容器来说效果相同；`systemctl` 相关的命令标注了“⚠️ 未实机验证”。

---

## 21.1 程序崩溃时：四种策略的区别

### 🖼 图解

![no、on-failure、always、unless-stopped 四种重启策略在程序崩溃、手工停止、服务器重启时的行为](images/ch21-policies.png)

### 💻 动手

用 alpine 模拟一个“启动 2 秒后出错退出”的程序，分别用三种策略启动：

```bash
docker run -d --name crash-no alpine:3.24 sh -c 'echo 启动了; sleep 2; echo 出错退出; exit 1'
docker run -d --name crash-of --restart on-failure:3 alpine:3.24 sh -c 'echo 启动了; sleep 2; echo 出错退出; exit 1'
docker run -d --name crash-al --restart always alpine:3.24 sh -c 'echo 启动了; sleep 2; echo 出错退出; exit 1'
```

等 25 秒左右：

```bash
docker ps -a --format 'table {{.Names}}\t{{.Status}}'
```

```text
NAMES      STATUS
crash-al   Restarting (1) 1 second ago
crash-of   Exited (1) 14 seconds ago
crash-no   Exited (1) 23 seconds ago
```

看每个容器被重启了多少次：

```bash
for c in crash-no crash-of crash-al; do echo $c $(docker inspect $c --format 'RestartCount={{.RestartCount}} 策略={{.HostConfig.RestartPolicy.Name}}'); done
```

```text
crash-no RestartCount=0 策略=no
crash-of RestartCount=3 策略=on-failure
crash-al RestartCount=7 策略=always
```

### 🔍 看结果

| 容器 | 策略 | 结果 |
|---|---|---|
| crash-no | 不写（默认 `no`） | 退出一次就停了，再也不管 |
| crash-of | `on-failure:3` | 失败退出后重启，最多 3 次，第 4 次失败后停下 |
| crash-al | `always` | 一直重启，25 秒里已经重启了 7 次，STATUS 显示 `Restarting` |

crash-of 的日志里能看到 4 轮输出（第一次运行 + 3 次重启）：

```bash
docker logs crash-of
```

```text
启动了
出错退出
启动了
出错退出
启动了
出错退出
启动了
出错退出
```

**重启不会清空容器**：日志、容器里写的文件都还在，只是主程序重新运行了一次。

自动重启时（`always`、`on-failure`、`unless-stopped` 都一样），每次重启之间的等待时间会越来越长（从 100 毫秒开始翻倍，最长 1 分钟），避免一个起不来的程序把 CPU 占满。

![每次自动重启前的等待时间从 100 毫秒开始翻倍，最长 1 分钟](images/ch21-backoff.png)

`on-failure` 只管“失败”，退出码是 0 的正常结束不会重启：

```bash
docker run -d --name ok-of --restart on-failure alpine:3.24 sh -c 'echo 正常结束; exit 0'
sleep 3
docker ps -a --filter name=ok-of --format '{{.Status}}'
```

```text
Exited (0) 3 seconds ago
```

### 改坏一处试试：配置写错的程序配了 always

```bash
docker run -d --name bad --restart always nginx:1.30 nginx -g 'daemon off; bad_directive on;'
sleep 20
docker ps -a --filter name=bad --format '{{.Status}}'
docker inspect bad --format 'RestartCount={{.RestartCount}}'
docker logs bad 2>&1 | tail -1
```

```text
Restarting (1) 3 seconds ago
RestartCount=8
nginx: [emerg] unknown directive "bad_directive" in command line
```

配置错了，重启多少次都起不来，只会一直 `Restarting`。**重启策略只能对付“偶发”的崩溃，解决不了每次都会出现的错误**。看到 `Restarting`，第一件事就是 `docker logs` 找原因。

```bash
docker rm -f crash-no crash-of crash-al ok-of bad
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 重启策略告诉 Docker：容器的主程序退出以后，要不要、在什么条件下自动重新运行它 |
| 业务场景 | 后端程序偶尔因为数据库短暂断开而异常退出，配了重启策略，几秒后自动恢复，用户只觉得卡了一下 |
| 反例：什么时候不该用 | 一次性任务（第 19 章的 db-init、执行完就该结束的脚本）不要配 `always`，否则它做完又被重新执行，没完没了 |

## 21.2 服务器重启以后

### 🖼 图解

![服务器开机后 systemd 启动 Docker，Docker 按重启策略启动 always 和 unless-stopped 的容器](images/ch21-boot.png)

### 第一步：确认 Docker 本身会开机自启（⚠️ 本段未实机验证）

容器能不能自己回来，前提是 Docker 自己开机就启动了。第 2 章用 apt 安装时已经设置好了，确认一下：

```bash
systemctl is-enabled docker
```

输出 `enabled` 就对了。如果是 `disabled`，执行：

```bash
sudo systemctl enable docker
```

### 第二步：用四个 nginx 容器做实验

```bash
docker run -d --name web-no -p 8081:80 nginx:1.30
docker run -d --name web-always --restart always -p 8082:80 nginx:1.30
docker run -d --name web-unless --restart unless-stopped -p 8083:80 nginx:1.30
docker run -d --name web-unless2 --restart unless-stopped -p 8084:80 nginx:1.30
```

其中两个手工停掉：

```bash
docker stop web-always web-unless2
docker ps -a --format 'table {{.Names}}\t{{.Status}}'
```

```text
NAMES         STATUS
web-unless2   Exited (0) 1 second ago
web-unless    Up 6 seconds
web-always    Exited (0) 1 second ago
web-no        Up 7 seconds
```

然后重启服务器（`sudo reboot`）。实测用重启 Docker 来模拟，开机后再看：

```bash
docker ps -a --format 'table {{.Names}}\t{{.Status}}'
```

```text
NAMES         STATUS
web-unless2   Exited (0) 12 seconds ago
web-unless    Up 5 seconds
web-always    Up 5 seconds
web-no        Exited (0) 10 seconds ago
```

### 🔍 看结果

| 容器 | 策略 | 关机前 | 开机后 |
|---|---|---|---|
| web-no | no | 运行中 | **停了**，重启前在运行也没用 |
| web-always | always | 被你 `docker stop` 了 | **又运行了** |
| web-unless | unless-stopped | 运行中 | 运行 |
| web-unless2 | unless-stopped | 被你 `docker stop` 了 | **还停着** |

`always` 和 `unless-stopped` 唯一的区别就在第 2 行和第 4 行：**你手工停掉的容器，服务器重启后要不要回来**。

| 情况 | 应该选 |
|---|---|
| 一直要运行的业务服务（网站、后端、数据库） | `unless-stopped`：你停它一定有原因（比如在维护），重启后不该自作主张地起来 |
| 无论如何都必须运行的基础服务（比如监控探针） | `always` |

### 先运行着的容器，改重启策略

已经在运行的容器不用删掉重建，用 `docker update` 直接改：

```bash
docker update --restart unless-stopped web-no
docker inspect web-no --format '{{.HostConfig.RestartPolicy.Name}}'
```

```text
web-no
unless-stopped
```

### 改坏一处试试：docker kill 也算手工停止

从宿主机直接杀掉容器里的进程（模拟程序崩溃、或者被系统因为内存不够强制结束）。先新建两个正在运行的容器，一个不设重启策略，一个设 `always`：

```bash
docker run -d --name k-no nginx:1.30
docker run -d --name k-always --restart always nginx:1.30
sudo kill -9 $(docker inspect --format '{{.State.Pid}}' k-always)
sudo kill -9 $(docker inspect --format '{{.State.Pid}}' k-no)
sleep 3
docker ps -a --filter name=k- --format 'table {{.Names}}\t{{.Status}}'
docker inspect k-always --format 'RestartCount={{.RestartCount}}'
```

```text
NAMES      STATUS
k-always   Up 2 seconds
k-no       Exited (137) 2 seconds ago
RestartCount=1
```

（前两行 `docker run` 打印的容器 ID 省略了。）`docker inspect --format '{{.State.Pid}}'` 查出容器主程序在宿主机上的进程号，杀宿主机上的进程要 `sudo`。被杀掉的 k-always 自动回来了，RestartCount 变成 1；k-no 停在 `Exited (137)`（137 = 128 + 9，表示被信号 9，也就是 SIGKILL 杀掉）。

> ⚠ 容器没在运行时，`.State.Pid` 是 `0`。`sudo kill -9 0` 会杀掉你当前终端里的所有进程。执行前先用 `docker ps` 确认容器是 Up 状态。

但如果用 `docker kill`：

```bash
docker kill k-always
sleep 3
docker ps -a --filter name=k-always --format '{{.Status}}'
```

```text
k-always
Exited (137) 3 seconds ago
```

没有重启。`docker stop` 和 `docker kill` 都是“你通过 Docker 主动停的”，重启策略不会和你作对。

![从宿主机杀进程算程序自己退出，会按策略重启；docker stop/kill 算手工停止，不重启](images/ch21-kill-vs-stop.png)

> 在容器**里面**执行 `kill -9 1` 是杀不掉主程序的：Linux 不允许同一个隔离环境里的进程用 SIGKILL 杀它的 1 号进程。所以要模拟崩溃，得像上面这样从宿主机上杀。

```bash
docker rm -f web-no web-always web-unless web-unless2 k-no k-always
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `unless-stopped`：崩溃了自动重启，服务器重启后自动启动，但你手工停掉的就一直停着 |
| 业务场景 | 机房停电恢复后，价格系统的三个服务（sqlserver、api、web）自己回来，不用人去机房；而你为了维护手工停掉的测试容器不会跟着冒出来 |
| 反例：什么时候不该用 | 不要以为有了重启策略就不需要关注服务状态：程序如果每次都崩，它会一直在 Restarting 里循环，网站照样打不开。要定期看 `docker ps`，或者配监控 |

## 21.3 Compose 里的写法

compose.yaml 里每个服务加一行 `restart:`，值和 `--restart` 一样。给第 20 章的价格系统加上（db-init 是一次性任务，**不要加**）：

```yaml
services:
  sqlserver:
    restart: unless-stopped
    image: mcr.microsoft.com/mssql/server:2022-latest
    ……

  api:
    restart: unless-stopped
    build: ./api
    ……

  web:
    restart: unless-stopped
    build: ./web
    ……
```

（`restart:` 放在服务下面的哪一行都可以，这里为了醒目放在第一行。仓库里的完整文件是 `code/ch21/price-system/compose.yaml`。）

```bash
cd ~/price-system
nano compose.yaml
docker compose up -d
docker compose ps -a --format 'table {{.Service}}\t{{.Status}}'
```

```text
SERVICE     STATUS
api         Up 6 seconds (healthy)
db-init     Exited (0) 6 seconds ago
sqlserver   Up 13 seconds (healthy)
web         Up 2 seconds
```

模拟服务器重启后（等 25 秒）：

```text
SERVICE     STATUS
api         Up 27 seconds (healthy)
db-init     Exited (0) 40 seconds ago
sqlserver   Up 27 seconds (healthy)
web         Up 27 seconds
```

```bash
curl http://localhost:8080/api/health
```

```text
{"status":"ok","machine":"c202c8891936","db":"sqlserver","time":"2026-12-11 18:22:10"}
```

三个服务都回来了，db-init 没有再次执行（它的 STATUS 时间比其他服务早，还是上次退出的那个状态）。

### 🔍 看结果：开机时没有启动顺序

注意上面三个服务都是“Up 27 seconds”，**是同时启动的**。`depends_on` 只在你执行 `docker compose up` 时起作用；服务器重启时是 Docker 按重启策略把容器拉起来，Compose 不参与，也就不管先后顺序。

这对我们的系统没有影响，因为：

| 服务 | 为什么不怕同时启动 |
|---|---|
| api | 每次请求才连数据库（19.1 节的写法），启动时不连。SQL Server 还没准备好的那十几秒里，请求会失败，之后就正常了 |
| web | nginx 启动时要解析 `api` 这个名字，只要 api 容器存在（哪怕还在启动中）就能解析成功 |

如果你的程序**启动时**就必须连上数据库、连不上就退出，那么配上重启策略后，它会失败几次、自动重启，直到数据库准备好为止。这也是重启策略的一个用途。

![docker compose up 按 depends_on 顺序启动；服务器开机时 Docker 同时启动所有容器](images/ch21-boot-order.png)

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | compose.yaml 里每个服务的 `restart: unless-stopped` 等于 `docker run --restart unless-stopped` |
| 业务场景 | 给价格系统的 sqlserver、api、web 都加上，服务器重启后整套系统自动恢复 |
| 反例：什么时候不该用 | db-init 这类一次性任务不要加；开发机上临时试验的项目也不必加，否则开机就占着端口和内存 |

---

## 🧱 类比

| 东西 | 日常生活里的类比 |
|---|---|
| `no` | 普通台灯：断电后来电，开关还是关着 |
| `on-failure:3` | 洗衣机报错后自动重试三次，还不行就停下等人 |
| `always` | 冰箱：来电就工作，你拔了插头它当然停，但只要重新通电它总会运行 |
| `unless-stopped` | 带“记忆”的空调：停电前开着，来电自动开；停电前你关了，来电也保持关 |
| Docker 开机自启 | 配电箱的总闸：总闸不合上，屋里所有电器都不会工作 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 服务器重启后所有容器都是 Exited | 容器没设重启策略（默认 `no`） | `docker update --restart unless-stopped 容器名`；Compose 里加 `restart: unless-stopped` |
| 设了重启策略，重启后容器还是没回来 | Docker 本身没有开机自启 | `sudo systemctl enable docker`（⚠️ 未实机验证） |
| 容器一直是 `Restarting (1) ...` | 程序每次启动都出错，重启解决不了 | `docker logs` 找原因，修好配置；排查期间可以 `docker update --restart no` 先停掉循环 |
| 手工停掉做维护的容器，服务器重启后又起来了 | 用了 `always` | 改用 `unless-stopped` |
| db-init 每次开机都执行一遍，或者一直在重启 | 一次性任务加了重启策略 | 一次性任务不要设 restart |
| 服务器重启后后端报连不上数据库，过一会儿自己好了 | 开机时 Docker 同时启动所有容器，不按 depends_on 的顺序 | 程序要能容忍数据库暂时不可用（每次请求再连，或者启动失败后由重启策略重试） |
| 想模拟崩溃，在容器里 `kill -9 1` 没反应 | 容器里不能用 SIGKILL 杀 1 号进程 | 从宿主机 `sudo kill -9 $(docker inspect --format '{{.State.Pid}}' 容器名)` |

## 🎯 动手练习

**练习 1：给已有的容器补上重启策略**

找出本机上所有正在运行、但重启策略是 `no` 的容器，把它们改成 `unless-stopped`，不能删除重建。

验收标准：

- 用一条命令列出所有容器的名字和重启策略；
- 修改后，再执行一遍这条命令：原来策略是 `no` 的运行中容器变成 `unless-stopped`，其他容器的策略不变；
- 没有删除、重建任何容器。

**练习 2：让程序崩溃后自动恢复，但不要无限重试**

用 `alpine:3.24` 启动一个名叫 `job` 的容器，主程序是 `sh -c 'echo 运行; sleep 1; exit 2'`。要求：失败后自动重试，但最多重试 5 次。

验收标准：

- 15 秒后 `docker inspect job --format '{{.RestartCount}}'` 输出 5；
- `docker ps -a` 里 job 的 STATUS 是 `Exited (2) ...`；
- `docker logs job` 里有 6 行“运行”。

卡住了看文末参考答案。

## 📌 一句话总结

业务容器一律 `restart: unless-stopped`，并确认 Docker 开机自启，停电重启后系统自己回来。

## 下一章

容器的日志默认不限大小，访问量大的网站几个月就能写满磁盘。第 22 章给日志设上限。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：`docker inspect` 的 `HostConfig.RestartPolicy.Name` 就是重启策略；`docker ps -q` 列出正在运行的容器 ID；对每个容器判断策略是不是 `no`，是就 `docker update`。

```bash
docker inspect --format '{{.Name}} {{.State.Status}} {{.HostConfig.RestartPolicy.Name}}' $(docker ps -aq)
for c in $(docker ps -q); do
  if [ "$(docker inspect --format '{{.HostConfig.RestartPolicy.Name}}' $c)" = "no" ]; then
    docker update --restart unless-stopped $c
  fi
done
docker inspect --format '{{.Name}} {{.State.Status}} {{.HostConfig.RestartPolicy.Name}}' $(docker ps -aq)
```

实测（三个演示容器：a1 运行中、策略 no；a2 运行中、策略 always；a3 已停止）：

```text
/a3 exited no
/a2 running always
/a1 running no
2bee07645f42
/a3 exited no
/a2 running always
/a1 running unless-stopped
```

`$(docker ps -aq)` 把所有容器的 ID 作为参数交给 `docker inspect`。`for` 循环只处理正在运行的容器，`docker update` 打印出它改了的那个（a1 的 ID）。a2 原来就是 always，没有动；a3 已停止，也没有动。`docker update` 不重建容器，所以容器的 ID 不变。

### 练习 2

思路：`on-failure:5` 表示失败后最多重试 5 次，加上第一次运行一共 6 次；退出码 2 是失败。

```bash
docker run -d --name job --restart on-failure:5 alpine:3.24 sh -c 'echo 运行; sleep 1; exit 2'
sleep 15
docker inspect job --format '{{.RestartCount}}'
docker ps -a --filter name=job --format '{{.Status}}'
docker logs job | grep -c 运行
docker rm job
```

```text
5
Exited (2) 2 seconds ago
6
```

（重启间隔逐次翻倍，5 次重试 15 秒内一般能完成；没完成就多等几秒。）
