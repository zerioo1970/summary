# 第 22 章 日志太大怎么办：限制日志大小

## 这一章解决什么问题

第 7 章说过：容器输出到屏幕的内容，Docker 都记在宿主机的一个文件里，`docker logs` 读的就是它。这个文件**默认不限大小**。nginx 每个请求记一行，后端程序每次查询记几行，一个访问量大的系统几个月下来，日志能涨到几十 GB，直到某天磁盘写满，数据库写不进数据、整个服务器出问题。

这一章先实测日志涨得有多快，然后用两种方法给日志设上限：给单个容器设，和给 Docker 设一个全局默认值。

## 开始之前

- 第 7 章：`docker logs`，日志文件路径 `docker inspect --format '{{.LogPath}}'`。
- 第 3 章：`/etc/docker/daemon.json` 的写法、`dockerd --validate`、改完要重启 Docker。
- 第 18、21 章：compose.yaml 的写法，`~/price-system`。
- 本章在主目录执行，22.4 节在 `~/price-system` 里执行。查看 `/var/lib/docker` 下的文件需要 `sudo`。

本章有 3 个新概念：**日志驱动（logging driver）**、**日志轮换（max-size / max-file）**、**全局默认值只对新容器生效**。

> 💡 本章输出是实测的。重启 Docker 的 `systemctl` 命令 ⚠️ 未实机验证（效果是实测的）。

---

## 22.1 日志涨得有多快

### 💻 动手

先看 Docker 默认用什么方式记日志：

```bash
docker info --format '默认日志驱动：{{.LoggingDriver}}'
```

```text
默认日志驱动：json-file
```

日志驱动（logging driver）决定容器的输出存到哪里、怎么存。默认的 `json-file` 是存成 JSON 格式的文本文件。

用一个不停输出的容器模拟一个“话很多”的程序：

```bash
docker run -d --name chatty alpine:3.24 sh -c 'i=0; while true; do echo "$(date +%T) 第 $i 次查询价格 P-002 凸阵探头 C5-1 耗时 12ms 用户 zhang 来源 192.168.1.20"; i=$((i+1)); done'
```

5 秒后和 10 秒后各看一次日志文件：

```bash
sudo ls -lh $(docker inspect --format '{{.LogPath}}' chatty)
```

```text
-rw-r----- 1 root root 1.9M Dec 11 10:24 /var/lib/docker/containers/c43aef3b1fa7…/c43aef3b1fa7…-json.log
-rw-r----- 1 root root 3.8M Dec 11 10:25 /var/lib/docker/containers/c43aef3b1fa7…/c43aef3b1fa7…-json.log
```

（路径里的长 ID 这里截短了。）

### 🔍 看结果

每 5 秒涨 1.9 MB。照这个速度一天就是 30 GB。这个例子当然比真实程序夸张，但道理一样：**只要程序一直在输出，文件就一直在长，Docker 不会自动清理**。

看看文件里存的是什么：

```bash
sudo head -c 300 $(docker inspect --format '{{.LogPath}}' chatty)
```

```text
{"log":"10:24:54 第 0 次查询价格 P-002 凸阵探头 C5-1 耗时 12ms 用户 zhang 来源 192.168.1.20\n","stream":"stdout","time":"2026-12-11T10:24:54.739128958Z"}
{"log":"10:24:54 第 1 次查询价格 P-002 凸阵探头 C5-1 耗时 12ms 用户 zhang 来源 192.168.1.20\n","stream":"stdout",……
```

每一行输出被包成一条 JSON：`log` 是原文，`stream` 是 stdout 还是 stderr（第 7 章的两个通道），`time` 是 Docker 记录的时间。所以文件比程序的原始输出还要大一些。

![程序输出的一行被 json-file 驱动包成一条 JSON 写进日志文件，docker logs 再读出来还原](images/ch22-json-line.png)

再看这个容器的日志配置：

```bash
docker inspect chatty --format '{{.HostConfig.LogConfig}}'
```

```text
{json-file map[]}
```

`map[]` 是空的，表示没有任何选项，也就是没有上限。

```bash
docker rm -f chatty
```

删除容器时日志文件一起删除（第 7 章），所以只要容器一直运行，日志就只增不减。

## 22.2 给单个容器设上限

### 🖼 图解

![max-size=1m、max-file=3：写满 1 MB 就轮换，最多保留 3 个文件，最旧的被删除](images/ch22-rotate.png)

### 💻 动手

```bash
docker run -d --name chatty --log-opt max-size=1m --log-opt max-file=3 alpine:3.24 sh -c 'i=0; while true; do echo "$(date +%T) 第 $i 次查询价格 P-002 凸阵探头 C5-1 耗时 12ms 用户 zhang 来源 192.168.1.20"; i=$((i+1)); done'
```

| 选项 | 意思 |
|---|---|
| `--log-opt max-size=1m` | 一个日志文件最大 1 MB，写满就换下一个文件。单位可以是 `k`、`m`、`g` |
| `--log-opt max-file=3` | 最多保留 3 个文件（包括正在写的那个），超过就删最旧的 |

10 秒后：

```bash
docker inspect chatty --format '{{.HostConfig.LogConfig}}'
sudo ls -lh $(dirname $(docker inspect --format '{{.LogPath}}' chatty)) | grep json
```

```text
{json-file map[max-file:3 max-size:1m]}
-rw-r----- 1 root root  15K Dec 11 10:25 0500ab8c80b4…-json.log
-rw-r----- 1 root root 977K Dec 11 10:25 0500ab8c80b4…-json.log.1
-rw-r----- 1 root root 977K Dec 11 10:25 0500ab8c80b4…-json.log.2
```

`dirname` 取出日志文件所在的目录，`grep json` 只看日志文件。

### 🔍 看结果

| 现象 | 说明 |
|---|---|
| 三个文件：`.log`、`.log.1`、`.log.2` | `.log` 是正在写的；写满 1 MB 后改名成 `.log.1`，原来的 `.log.1` 变成 `.log.2`，原来的 `.log.2` 被删除 |
| 现在一共不到 2 MB | 正在写的 `.log` 会继续涨到 1 MB 再轮换；无论容器运行多久，日志最多占 3 MB |

代价是旧日志被删掉了：

```bash
docker logs chatty 2>&1 | head -1
docker logs chatty 2>&1 | wc -l
```

```text
10:25:10 第 11566 次查询价格 P-002 凸阵探头 C5-1 耗时 12ms 用户 zhang 来源 192.168.1.20
11665
```

10 秒里实际输出了约 23000 行，`docker logs` 只能看到最后 11665 行，最早的一行是“第 11566 次”。**上限设多大，就是在“能回看多久的日志”和“占多少磁盘”之间做取舍**。

```bash
docker rm -f chatty
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `max-size` 规定单个日志文件多大就换新文件，`max-file` 规定最多留几个，两者相乘就是这个容器日志的最大占用 |
| 业务场景 | 价格系统的 nginx 每天几万次访问，设 `max-size=10m`、`max-file=3`，日志最多占 30 MB，出问题时能回看最近几天的访问记录 |
| 反例：什么时候不该用 | 审计、对账要求“日志必须保存半年”的场景，不能只靠这个（它会删旧日志），要把日志另外保存到文件或日志系统里，Docker 的日志只用来临时排查 |

## 22.3 给 Docker 设全局默认值

### 🖼 图解

![单个容器的 --log-opt 只管这个容器；daemon.json 的设置管之后新建的所有容器，已有容器不受影响](images/ch22-scope.png)

每个容器都记着加 `--log-opt` 太麻烦，而且总有忘记的时候。在 daemon.json 里设一个默认值：

### 💻 动手

```bash
sudo nano /etc/docker/daemon.json
```

```json
{
  "log-driver": "json-file",
  "log-opts": {
    "max-size": "10m",
    "max-file": "3"
  }
}
```

如果第 3 章已经写了 `registry-mirrors` 或 `proxies`，合在同一个 `{ }` 里，项与项之间加逗号。

检查并重启（重启命令 ⚠️ 未实机验证）：

```bash
sudo dockerd --validate --config-file /etc/docker/daemon.json
sudo systemctl restart docker
```

```text
configuration OK
```

### 🔍 看结果：只对新容器生效

实测时，改配置之前先建了一个容器 `before`，改配置、重启 Docker 之后又建了一个 `after`：

```bash
for c in before after; do echo $c $(docker inspect $c --format '{{.HostConfig.LogConfig}}'); done
```

```text
before {json-file map[]}
after {json-file map[max-file:3 max-size:10m]}
```

**日志配置是在创建容器时定下来的**。改了 daemon.json，已经存在的容器还是没有上限，必须删掉重建才会用上新配置。用 Compose 的项目，执行 `docker compose up -d --force-recreate`（强制重建所有服务的容器，数据卷不受影响）。

### 改坏一处试试：数字没加引号

```json
{
  "log-opts": {
    "max-size": "10m",
    "max-file": 3
  }
}
```

```bash
sudo dockerd --validate --config-file /etc/docker/daemon.json
```

```text
unable to configure the Docker daemon with file /etc/docker/daemon.json: invalid JSON: json: cannot unmarshal number into Go struct field Config.log-opts.max-file of type string
```

`log-opts` 里的值必须都是字符串，`3` 要写成 `"3"`。这个错误不检查就重启的话，Docker 起不来（第 3 章）。

### 另一个选择：local 驱动

Docker 还提供一个叫 `local` 的日志驱动：

```json
{
  "log-driver": "local"
}
```

| | json-file（默认） | local |
|---|---|---|
| 默认上限 | 没有 | 有：每个文件 20 MB、保留 5 个（Docker 文档给出的默认值，⚠️ 实测环境没有写满验证） |
| 存储格式 | 文本 JSON，能直接用 `cat`、`grep` 看 | 压缩过的二进制，只能用 `docker logs` 看 |
| `docker logs` | 能用 | 能用 |

实测：把 daemon.json 换成上面的内容，检查并重启 Docker 后，新建一个容器 `loc`：

```bash
docker run -d --name loc alpine:3.24 sh -c 'echo 第一行; sleep 1000'
docker inspect loc --format '{{.HostConfig.LogConfig}}'
docker logs loc
sudo ls -l /var/lib/docker/containers/$(docker inspect --format '{{.Id}}' loc)/local-logs/
```

```text
{local map[]}
第一行
total 4
-rw-r----- 1 root root 37 Dec 11 10:25 container.log
```

本教程推荐 json-file + 上限：文件是文本，`docker logs` 用不了的时候还能直接打开看，网上的资料也大多以它为准。

![json-file 加上限、local、none 三种日志驱动的比较](images/ch22-drivers.png)

### 改坏一处试试：不记日志

```bash
docker run -d --name nolog --log-driver none alpine:3.24 echo hi
docker logs nolog
```

```text
Error response from daemon: configured logging driver does not support reading
```

`none` 驱动完全不记录，出了问题就没有任何线索。除非程序自己另有完善的日志，否则不要用。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | daemon.json 里的 `log-driver` 和 `log-opts` 是所有新建容器的默认日志配置，改完要重启 Docker，已有容器要重建才生效 |
| 业务场景 | 新服务器装好 Docker 后第一件事就是在 daemon.json 里设上日志上限，以后谁在这台机器上跑容器都不会把磁盘写满 |
| 反例：什么时候不该用 | 不要指望改了全局配置就能“立刻”解决已经很大的日志：旧容器的日志文件不会变小，要重建这些容器（或者暂时 `sudo truncate -s 0 日志文件` 清空，⚠️ 未实机验证，会丢掉这些日志） |

## 22.4 Compose 里的写法

给价格系统的每个服务都设上限。为了不重复写四遍，用 YAML 的“锚点”写一次、到处引用：

```yaml
# compose.yaml 开头加：定义一份日志配置，名字叫 default-logging
x-logging: &default-logging
  driver: json-file
  options:
    max-size: "10m"
    max-file: "3"

services:
  sqlserver:
    logging: *default-logging
    restart: unless-stopped
    ……
  db-init:
    logging: *default-logging
    ……
  api:
    logging: *default-logging
    restart: unless-stopped
    ……
  web:
    logging: *default-logging
    restart: unless-stopped
    ……
```

| 写法 | 意思 |
|---|---|
| `x-logging:` | `x-` 开头的顶层项是“扩展字段”，Compose 不把它当服务，专门用来放可复用的配置 |
| `&default-logging` | YAML 锚点：给这块内容起个名字 |
| `*default-logging` | 引用这个名字，等于把那块内容原样贴在这里 |

（仓库里的完整文件是 `code/ch22/price-system/compose.yaml`。）

```bash
cd ~/price-system
nano compose.yaml
docker compose config | grep -A5 logging | head -6
docker compose up -d
docker inspect price-system-web-1 --format '{{.HostConfig.LogConfig}}'
```

实测（用一个只有 nginx 的小项目验证同样的写法）：

```text
    logging:
      driver: json-file
      options:
        max-file: "3"
        max-size: 10m
    networks:
{json-file map[max-file:3 max-size:10m]}
```

`docker compose config` 显示锚点已经展开到服务里了。改了 logging 的服务，`up -d` 会自动重建它们（第 18 章：配置变了就 Recreate）。

![x-logging 定义一次日志配置，各服务用 *default-logging 引用，config 时展开](images/ch22-yaml-anchor.png)

---

## 🧱 类比

| 东西 | 日常生活里的类比 |
|---|---|
| json-file 不设上限 | 一个从不清空的收件箱，总有一天会满 |
| max-size + max-file | 监控录像机：硬盘只存最近 3 天，新的覆盖最旧的 |
| daemon.json 的默认值 | 公司规定“所有新买的录像机都设成只存 3 天”，已经在用的老录像机要重新设置 |
| `none` 驱动 | 录像机不插硬盘，出了事什么都查不到 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 磁盘快满了，`sudo du -sh /var/lib/docker/containers` 很大 | 容器日志没有上限 | 设 max-size / max-file，并重建容器 |
| 改了 daemon.json，旧容器的日志还在涨 | 日志配置在创建容器时就定了 | 重建容器；Compose 用 `docker compose up -d --force-recreate` |
| 改 daemon.json 后 Docker 起不来 | JSON 写错，常见是 `max-file` 写成了数字 `3` | 值都写成字符串 `"3"`；改完先 `dockerd --validate` |
| 出了问题想查一周前的日志，查不到 | 日志已经被轮换删除了 | 按需要的回看时间设上限；需要长期保存的日志另外存 |
| `configured logging driver does not support reading` | 用了 `none`（或其他不支持读取的驱动） | 改回 json-file 或 local |
| 想直接打开 local 驱动的日志文件，是乱码 | local 驱动存的是压缩的二进制 | 用 `docker logs` 看 |

## 🎯 动手练习

**练习 1：算一算**

价格系统的 nginx 每天大约 5 万次访问，每次访问记一行约 200 字节的日志。按 `max-size=10m`、`max-file=3`，`docker logs` 大约能看到最近几天的日志？如果要求能回看最近 7 天，max-size 和 max-file 怎么设？

验收标准：写出计算过程和你的设置值（不用写代码）。

**练习 2：给已有的系统补上日志上限**

在 `~/price-system` 的 compose.yaml 里加上 22.4 节的日志配置，让四个服务都有上限。

验收标准：

- `docker compose up -d` 后，`docker inspect` 查 sqlserver、api、web 三个容器的 LogConfig，都是 `{json-file map[max-file:3 max-size:10m]}`；
- 数据库里的数据还在（`curl http://localhost:8080/api/products` 正常）。

卡住了看文末参考答案。

## 📌 一句话总结

日志默认不限大小，用 max-size 和 max-file 设上限，全局默认只对新建的容器生效。

## 下一章

日志可以丢，数据库可不能丢。第 23 章把数据卷备份成文件，并在新的数据卷上恢复。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：每天的日志量 = 访问次数 × 每行大小；Docker 的 json-file 还要给每行加上 `{"log":...,"stream":...,"time":...}` 的包装，22.1 节看到每行大约多了 70 字节，按每行约 270 字节算。

- 每天：50000 × 270 字节 ≈ 13.5 MB；
- `max-size=10m`、`max-file=3` 最多保留 30 MB，约 30 ÷ 13.5 ≈ 2.2 天；
- 要回看 7 天：7 × 13.5 ≈ 95 MB，设 `max-size=20m`、`max-file=5`（共 100 MB）。

文件数不宜太多也不宜太少：太少时每轮换一次就丢掉一大块；太多时目录里文件多、查起来麻烦。5 个左右比较合适。

### 练习 2

思路：顶层加 `x-logging` 锚点，每个服务加一行 `logging: *default-logging`。配置变了，`up -d` 会重建这些服务的容器，数据卷不受影响。

```bash
cd ~/price-system
nano compose.yaml
docker compose up -d
for s in sqlserver api web; do docker inspect price-system-$s-1 --format "$s {{.HostConfig.LogConfig}}"; done
curl -s http://localhost:8080/api/products | head -c 68
```

```text
sqlserver {json-file map[max-file:3 max-size:10m]}
api {json-file map[max-file:3 max-size:10m]}
web {json-file map[max-file:3 max-size:10m]}
[{"id":1,"code":"P-001","name":"彩超主机 X5","price":680000.00},
```

完整的 compose.yaml 见仓库 `code/ch22/price-system/compose.yaml`。
