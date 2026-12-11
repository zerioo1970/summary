# 第 24 章 磁盘满了：查看和清理

## 这一章解决什么问题

用了一段时间 Docker 以后，你会发现服务器的磁盘越来越满。每下载一个镜像要占几百 MB，每构建一次新版本又多几百 MB，停止的容器、构建缓存、不再用的数据卷也一直留着，Docker 不会自己删。

本书写到这一章，实测环境里 Docker 已经占了 **9.5 GB**。这一章先查清楚空间都用在哪，再按从安全到危险的顺序清理，最后写一个可以每周运行的清理脚本。清理要特别小心数据卷：删错一个，数据库就没了。

## 开始之前

- 第 5 章：`docker images`、`docker rmi`。
- 第 8 章：数据卷，有名字的卷和匿名卷的区别。
- 第 13 章：`docker build`，构建缓存。
- 第 18、20 章：`~/price-system` 的价格系统，`docker compose up -d` / `down`。
- 第 22、23 章：日志上限、备份数据卷。
- 本章在主目录执行，`~/price-system` 的命令在该目录执行。查看 `/var/lib/docker` 需要 `sudo`。

本章有 3 个新概念：**`docker system df`（空间统计）**、**可回收（RECLAIMABLE）**、**prune（批量清理）**。

> 💡 本章输出都是实测的（Docker 29.10.2）。实测时用的是 root；正文里需要 root 权限的命令（`du` 查看 `/var/lib/docker`）已经写上了 `sudo`。

---

## 24.1 空间都用在哪

### 🖼 图解

![Docker 的磁盘空间都用在哪](images/ch24-where.png)

Docker 的所有东西都存在 `/var/lib/docker` 下，分成五类：镜像、构建缓存、容器、数据卷、容器日志。

### 💻 动手

先看整块磁盘还剩多少：

```bash
df -h /
```

```text
Filesystem      Size  Used Avail Use% Mounted on
overlay         125G   41G   79G  35% /
```

（`Filesystem` 那一列在你的服务器上通常是 `/dev/sda2` 之类，实测环境是 `overlay`。）

再看 Docker 自己用了多少：

```bash
docker system df
```

```text
TYPE            TOTAL     ACTIVE    SIZE      RECLAIMABLE
Images          37        0         8.689GB   6.671GB (76%)
Containers      0         0         0B        0B
Local Volumes   1         0         159.8MB   159.8MB (100%)
Build Cache     171       0         2.716GB   1.209GB
```

用 `du` 核对一下整个目录的大小：

```bash
sudo du -sh /var/lib/docker /var/lib/docker/containerd
```

```text
9.5G	/var/lib/docker
9.4G	/var/lib/docker/containerd
```

第二行是镜像实际存放的目录（24.4 节会讲为什么是 containerd），几乎占满了整个 Docker 目录。

### 🔍 看结果

| 列 | 意思 |
|---|---|
| TYPE | 哪一类：镜像、容器、数据卷、构建缓存 |
| TOTAL | 一共有几个 |
| ACTIVE | 其中有几个正在被容器使用 |
| SIZE | 占了多少磁盘 |
| RECLAIMABLE | 可回收：没有容器在用、理论上可以删掉腾出来的空间 |

这时价格系统没在运行（`docker ps -a` 一个容器都没有），所以 ACTIVE 全是 0。镜像 37 个、8.689 GB，是最大的一块，其次是构建缓存 2.716 GB。

`docker system df` 只统计前四类，**不统计容器日志**。日志要单独查（第 22 章）：

```bash
sudo du -sh /var/lib/docker/containers
```

### 看每一项的明细：-v

加 `-v`（verbose，详细）列出每个镜像、每个数据卷各占多少：

```bash
docker system df -v | head -8
```

```text
Images space usage:

REPOSITORY                        TAG           IMAGE ID       CREATED             SIZE      SHARED SIZE   UNIQUE SIZE   CONTAINERS
price-system-api                  1.0           4603004e2d81   23 minutes ago      356MB     347.6MB       8.443MB       0
price-system-web                  1.0           07ff95c9efb4   23 minutes ago      248MB     247.8MB       331.4kB       0
price-api                         2.0           0b038a6361c3   33 minutes ago      356MB     347.6MB       8.443MB       0
price-web                         2.1           8e4c3cb99b5d   38 minutes ago      248MB     247.8MB       331kB         0
price-web                         2.0           962b0797c1f1   43 minutes ago      248MB     247.8MB       331kB         0
```

（`CREATED` 显示几十分钟前，是因为实测环境在一个多小时里把前面各章都跑了一遍。）

镜像明细里有两列要看懂：

| 列 | 意思 |
|---|---|
| SHARED SIZE | 和别的镜像共用的层的大小 |
| UNIQUE SIZE | 只属于这个镜像的大小，删掉它**真正能腾出来**的就是这么多 |

`price-web:2.0` 的 SIZE 是 248 MB，但 SHARED SIZE 是 247.8 MB：它的 nginx 底层和其他 price-web 版本、`nginx:1.30` 共用（第 5 章讲过镜像分层）。删掉这一个版本，只能腾出 UNIQUE SIZE 那 331 kB。练习 1 会实测这一点。

数据卷的明细在后面：

```bash
docker system df -v | sed -n '/Local Volumes/,/Build cache/p'
```

```text
Local Volumes space usage:

VOLUME NAME               LINKS     SIZE
price-system_mssql-data   0         159.8MB

Build cache usage: 2.716GB
```

`LINKS` 是有几个容器挂着这个卷。0 表示现在没有容器用它。价格系统停着，所以它的数据库卷 LINKS 是 0。

### 三件套

- **白话定义**：`docker system df` 是 Docker 版的“磁盘用量统计”，按镜像、容器、数据卷、构建缓存四类分别列出。
- **业务场景**：监控报警说服务器磁盘用了 90%，先 `df -h /` 确认是哪块盘，再 `docker system df` 看是不是 Docker 占的、哪一类占得最多。
- **反例**：它不统计容器日志，也不统计你自己放在主机目录里的文件（比如第 23 章的 `~/backup`）。磁盘满了但 `docker system df` 加起来不多，就要用 `du` 去查日志和其他目录。

---

## 24.2 “可回收”是怎么算的

### 🖼 图解

![RECLAIMABLE（可回收）是怎么算的](images/ch24-active.png)

### 💻 动手

把价格系统启动起来，再看一次：

```bash
cd ~/price-system
docker compose up -d
docker compose ps -a --format 'table {{.Service}}\t{{.Status}}'
docker system df
```

```text
SERVICE     STATUS
api         Up 7 seconds (healthy)
db-init     Exited (0) 7 seconds ago
sqlserver   Up 14 seconds (healthy)
web         Up 3 seconds
```

```text
TYPE            TOTAL     ACTIVE    SIZE      RECLAIMABLE
Images          38        5         8.689GB   4.454GB (51%)
Containers      8         3         8.192kB   0B (0%)
Local Volumes   3         1         158.9MB   0B (0%)
Build Cache     178       0         2.72GB    1.209GB
```

（数量比 24.1 节多，是因为实测时在这两步之间先做了后面几节的准备：几个停止的测试容器（24.3 节）、演示镜像 demo:1.0（24.4 节）、两个卷（24.3 节 MySQL 留下的匿名卷、24.6 节的 old-data）。照着本章顺序做，你看到的数字会略有不同。）

### 🔍 看结果

和 24.1 节比：

| | 系统停着 | 系统在运行 |
|---|---|---|
| 镜像 ACTIVE | 0 | 5（sqlserver、api、web 用的镜像，加上测试容器用的 alpine、nginx） |
| 镜像 RECLAIMABLE | 6.671 GB（76%） | 4.454 GB（51%） |
| 数据卷 RECLAIMABLE | 159.8 MB（100%） | 0 B |

规律是：**有容器在用的，不算可回收；没有容器在用的，都算可回收。** 停止的容器也算“在用”：db-init 已经退出了，但它的容器还在，所以它用的 SQL Server 镜像仍是 ACTIVE。

这里有一个重要的提醒：**“可回收”只说明现在没有容器用它，不说明它没用。** 价格系统停着的时候，它的数据库卷也显示 100% 可回收。这时候如果按“可回收”的意思去删，数据库就没了。24.6 节会实测这个危险。

---

## 24.3 清理停止的容器：container prune

### 🖼 图解

![各个 prune 命令删什么、不删什么](images/ch24-prune.png)

prune 的意思是“修剪”。Docker 每一类东西都有一个 prune 命令，批量删掉这一类里没在用的。这一节到 24.6 节逐个实测。

### 💻 动手

先造一些停止的容器，模拟平时测试时随手 `docker run` 没加 `--rm` 留下的：

```bash
for i in 1 2 3; do docker run alpine:3.24 echo 第$i次; done
docker run --name old-test nginx:1.30 true
# 24.6 节要用：建一个 MySQL 容器再删掉（不启动），会留下一个匿名卷
docker create --name tmp-mysql -e MYSQL_ROOT_PASSWORD=x mysql:8.4
docker rm tmp-mysql
docker ps -a --filter status=exited --format 'table {{.Names}}\t{{.Image}}\t{{.Status}}'
```

```text
NAMES                    IMAGE                                        STATUS
price-system-db-init-1   mcr.microsoft.com/mssql/server:2022-latest   Exited (0) 8 seconds ago
old-test                 nginx:1.30                                   Exited (0) About a minute ago
eloquent_mahavira        alpine:3.24                                  Exited (0) About a minute ago
elated_chatelet          alpine:3.24                                  Exited (0) About a minute ago
suspicious_lehmann       alpine:3.24                                  Exited (0) About a minute ago
```

`--filter status=exited` 只列出已经退出的容器。

不加 `-f` 执行，它会先问你：

```bash
docker container prune
```

```text
WARNING! This will remove all stopped containers.
Are you sure you want to continue? [y/N]
```

提示的意思是“将删除所有停止的容器，确定要继续吗？”。直接回车或输入 `N` 就是取消。输入 `y` 回车才真正删除。在脚本里不能等人输入，就加 `-f`（force）跳过确认：

```bash
docker container prune -f
```

```text
Deleted Containers:
50fed4e9350dd6c49d76ba58ca1a219bca2f53269e107c36a136304c6fddacf0
46865e9e02fc61e00de8d1d77b1c6287520911bb7f88c8f20e1551fc25a3cde4
a62fb9a094dd950c63d935bd86c6e42b5b9b38acedd5e4e740cf6040fa62efbb
2c6afaccd93a55f875a43eab9951109baecc5756f0e8981eafcbe739a0d8fea0
d5dddaf7f727f78371c9aa479842513be8867885fd8ac17145bec9b28a0d62eb

Total reclaimed space: 0B
```

```bash
docker ps -a --format 'table {{.Names}}\t{{.Status}}'
```

```text
NAMES                      STATUS
price-system-web-1         Up 4 seconds
price-system-api-1         Up 8 seconds (healthy)
price-system-sqlserver-1   Up 15 seconds (healthy)
```

### 🔍 看结果

- 删了 5 个容器，运行中的 3 个没动。
- `Total reclaimed space: 0B`：这几个容器几乎没往自己的文件系统里写东西，所以腾出的空间是 0。容器本身通常不大，**它们占的主要是“让镜像删不掉”**：只要有容器（哪怕是停止的）用着一个镜像，这个镜像就删不掉。所以清理镜像之前，往往先清理容器。
- **`price-system-db-init-1` 也被删了。** 它是第 19 章的一次性初始化服务，执行完就退出，按定义它就是“停止的容器”。删掉不会出问题：下次 `docker compose up -d` 时 Compose 会重新建它、再执行一次 init.sql；第 19 章的 init.sql 写成了可以重复执行（`IF DB_ID(...) IS NULL`），所以不会重复建表、插数据。如果你的初始化脚本不能重复执行，就不要随手 container prune。

### 改坏一处试试：想留着看的容器也没了

如果某个停止的容器里有你还想看的东西（比如它崩溃前的日志），container prune 会把它连同日志一起删掉，删了就找不回来。只想删特定的容器，用第 4 章的 `docker rm 名字`；只想删停了很久的，加时间条件：

```bash
docker container prune -f --filter "until=24h"
```

`until=24h` 表示只删 24 小时之前创建的。

---

## 24.4 清理镜像：rmi 和 image prune

镜像是最占地方的一类。有两种删法：**逐个删**和**批量删**。

### 逐个删旧版本

第 14 章以来，我们给 price-api 打了好多版本：

```bash
docker images price-api
```

```text
IMAGE              ID             DISK USAGE   CONTENT SIZE   EXTRA
price-api:1.0      4281fc1ff644        348MB          100MB        
price-api:1.1      cd10c5fb371b        348MB          100MB        
price-api:1.2      ec956084024f        348MB          100MB        
price-api:1.3      84353b159eb8        348MB          100MB        
price-api:1.4      d44d0932ea4d        348MB          100MB        
price-api:2.0      0b038a6361c3        356MB          102MB        
price-api:single   874470fef43f       1.31GB          359MB        
```

`docker images 名字` 只列出这个名字的镜像。确定 1.0～1.2 不再需要（第 25 章会讲：至少留一个旧版本，升级出问题时好回退），一次删掉：

```bash
docker rmi price-api:1.0 price-api:1.1 price-api:1.2
```

```text
Untagged: price-api:1.0
Deleted: sha256:4281fc1ff64449291436f0ca9e44924127f294b3c64fc4a34299f6b7d6d63c56
Untagged: price-api:1.1
Deleted: sha256:cd10c5fb371b3893259c9f448e071dc1af01b30c4cc64b620b4ffb451464dc73
Untagged: price-api:1.2
Deleted: sha256:ec956084024fa3881b9c3b8eda08f502a520d47aa77329c97d11cd92d94c9078
```

`Untagged` 是去掉这个名字，`Deleted` 是删掉镜像本身。逐个删最安全：你清楚删的是哪一个。

### 悬空镜像和 image prune

老资料里常说：用同一个名字重新构建镜像（比如又 `docker build -t demo:1.0 .` 一次），旧的那个会失去名字，变成 `<none>:<none>`，叫**悬空镜像（dangling image）**，用 `docker image prune` 清理。

我们实测一下：

```bash
mkdir -p ~/d24 && cd ~/d24
printf 'FROM alpine:3.24\nRUN echo v1 > /version.txt\n' > Dockerfile
docker build -q -t demo:1.0 .
printf 'FROM alpine:3.24\nRUN echo v2 > /version.txt\n' > Dockerfile
docker build -q -t demo:1.0 .
docker images -f dangling=true
```

```text
sha256:a4c7f6642adf2c56fc6ab9a9eadea91e32536f61aa3c5b4d2d1f2178324d3260
sha256:09bbb0b78c2df09c01e451aa463c21adf0a90ab17113db03909c103b32282e22
IMAGE   ID             DISK USAGE   CONTENT SIZE   EXTRA
```

`-q`（quiet）让 build 只输出新镜像的 ID。两次构建得到两个不同的镜像，但 `-f dangling=true`（只列悬空镜像）一个都没有：旧的 v1 镜像直接从列表里消失了。`docker image prune` 也没东西可删：

```bash
docker image prune -f
```

```text
Total reclaimed space: 0B
```

原因：Docker 29 全新安装时，默认用 containerd 管理镜像（`/var/lib/docker/containerd` 那个目录，24.1 节的 `du` 里它占了 9.4 GB）。实测在这种方式下，被顶替的旧镜像不再留在镜像列表里，空间算在构建缓存里，由 24.5 节的 `docker builder prune` 清理。

> ⚠ 如果你的 Docker 是从旧版本（28 及以前）升级上来的，可能还在用旧的存储方式（overlay2）。那种情况下重新构建会留下 `<none>` 镜像，`docker image prune` 能删掉它们。这种情况本书没有实机验证。两种情况下 `docker image prune` 都是安全的：它只删没有名字、也没有容器用的镜像。

### image prune -a：删所有没在用的镜像

加 `-a`（all）范围就大多了：

```bash
docker image prune -a
```

```text
WARNING! This will remove all images without at least one container associated to them.
Are you sure you want to continue? [y/N]
```

提示的意思是“将删除所有没有关联任何容器的镜像”。这时价格系统在运行，输入 `y`（下面用 `-f` 代替）：

```bash
docker image prune -a -f | tail -3
```

```text
deleted: sha256:18607bf17d6139450ce4798af944cffff4914c349e3f950b015091d1e3eba6bb

Total reclaimed space: 1.549GB
```

```bash
docker images
```

```text
IMAGE                                        ID             DISK USAGE   CONTENT SIZE   EXTRA
mcr.microsoft.com/mssql/server:2022-latest   aa8b3d8c1fcf       2.19GB          485MB   U    
price-system-api:1.0                         4603004e2d81        356MB          102MB   U    
price-system-web:1.0                         07ff95c9efb4        248MB         66.7MB   U    
```

```bash
docker system df
```

```text
TYPE            TOTAL     ACTIVE    SIZE      RECLAIMABLE
Images          3         3         2.797GB   0B (0%)
Containers      3         3         8.192kB   0B (0%)
Local Volumes   3         1         159.7MB   0B (0%)
Build Cache     178       0         2.72GB    2.545GB
```

### 🔍 看结果

- 只剩价格系统正在用的 3 个镜像，`EXTRA` 列的 `U` 表示 In Use（有容器在用）。镜像从 8.689 GB 降到 2.797 GB。
- 报告的 `Total reclaimed space` 是 1.549 GB，比 8.689 − 2.797 小。原因是很多镜像共用层（24.1 节的 SHARED SIZE），SIZE 相加时重复计算了，真正腾出的磁盘以这个数为准。
- **被删掉的不只是旧版本**：`nginx:1.28`、`node:24`、`mcr.microsoft.com/dotnet/sdk:10.0`（第 14 章构建 api 要用）、`mysql:8.4` 都没了。下次构建 api 时，Docker 会重新下载 sdk 镜像（1.3 GB）。这不会丢数据，只是费时间、费流量。
- 构建缓存的 RECLAIMABLE 从 1.209 GB 涨到 2.545 GB：镜像删了，原来被镜像引用的那部分缓存也变成没人用的了。

### 改坏一处试试：系统停着的时候 prune -a

如果价格系统是停着的（`docker compose down` 之后没有容器），`docker image prune -a` 会把 SQL Server、api、web 的镜像也删掉。下次 `docker compose up -d`，Compose 要重新下载 2 GB 的 SQL Server 镜像、重新构建 api 和 web；如果服务器这时不能上网，系统就起不来了。24.7 节会实测：系统停着时清理，镜像全部被删。

所以 `image prune -a` 的规矩是：**要留的系统必须是运行状态**；或者不用 `-a`，改用 `docker rmi` 逐个删。

### 三件套

- **白话定义**：image prune 批量删除镜像。不加 `-a` 只删没有名字的悬空镜像；加 `-a` 删所有没有容器在用的镜像。
- **业务场景**：一台服务器上积攒了几十个旧版本镜像，系统都在运行，用 `image prune -a` 一次清掉。
- **反例**：系统停机维护期间、服务器不能上网时，不要用 `-a`。

---

## 24.5 清理构建缓存：builder prune

第 13 章讲过，`docker build` 会把每一步的结果缓存起来，下次构建如果某一步没变就直接用缓存。缓存不会自动删，构建得越多，攒得越多。

### 💻 动手

先看构建缓存的汇总（最后 4 行）：

```bash
docker builder du | tail -4
```

```text
Shared:		175.5MB
Private:	2.545GB
Reclaimable:	2.72GB
Total:		2.72GB
```

不加 `-a`，只删没有被任何镜像引用的缓存（上面的 `Private`）：

```bash
docker builder prune -f | tail -2
```

```text
dce9gka5s1vvuu0y1oxjszekd               	true 	29.79MB   	Less than a second ago
Total:	2.545GB
```

它会列出删掉的每一条缓存（这里用 `tail -2` 只看最后一条和合计），一共删了 2.545 GB。剩下的 175.5 MB 是和镜像共用的部分（上面的 `Shared`）。加 `-a` 全部删掉：

```bash
docker builder prune -a -f | tail -2
```

```text
fa2r7wnfqoibgeq95d21ytrwd               	true 	29.84MB   	Less than a second ago
Total:	175.5MB
```

```bash
docker system df
```

```text
TYPE            TOTAL     ACTIVE    SIZE      RECLAIMABLE
Images          3         3         2.797GB   0B (0%)
Containers      3         3         8.192kB   0B (0%)
Local Volumes   3         1         159.7MB   0B (0%)
Build Cache     0         0         0B        0B
```

### 🔍 看结果

- 构建缓存清空了。代价是下次 `docker build` 每一步都要重新执行：第 14 章的 `dotnet restore`、第 15 章的 Gradle 下载依赖都要重新来一遍，第一次构建会慢几分钟。
- 运行中的系统不受影响。构建缓存只在构建时用，容器运行不需要它。
- 所以构建缓存是**最安全**的清理对象，磁盘紧张时第一个清它。

---

## 24.6 清理数据卷：volume prune（最危险）

### 💻 动手

先准备两种卷，模拟平时会留下的：

```bash
# 有名字的卷 old-data，里面写一个文件，模拟某个旧项目的数据
docker run --rm -v old-data:/data alpine:3.24 sh -c 'echo 旧项目的数据 > /data/readme.txt'
# 匿名卷：-v 只写容器里的路径、不写卷名，Docker 自动起一个随机名字（第 8 章）
docker run --name anon-demo -v /cache alpine:3.24 sh -c 'echo 临时 > /cache/a.txt'
docker rm anon-demo
docker volume ls
```

```text
DRIVER    VOLUME NAME
local     303a6f88011f64d5f3e2cc182c4c2514cf990db7346d9a850d03026ce3dbb632
local     994f78b878d01c945aee15b72c89e7a0ae24982a22cb9d3ef0e5eee8ee9098d4
local     old-data
local     price-system_mssql-data
```

（实测时 alpine 镜像在 24.4 节被 `prune -a` 删了，这里第一条命令会先自动重新下载它。）

两个长长的随机名字都是匿名卷：`303a...` 是刚才 anon-demo 留下的；`994f...` 是 24.3 节 `docker create ... mysql:8.4` 留下的，MySQL 镜像在 Dockerfile 里声明了数据目录是卷（第 11 章），没挂卷时 Docker 会自动给它建一个匿名卷，容器删了卷还在。

不加 `-a`：

```bash
docker volume prune
```

```text
WARNING! This will remove anonymous local volumes not used by at least one container.
Are you sure you want to continue? [y/N]
```

提示里说得很清楚：只删**匿名**卷（anonymous local volumes）。确认删除：

```bash
docker volume prune -f
docker volume ls
```

```text
Deleted Volumes:
303a6f88011f64d5f3e2cc182c4c2514cf990db7346d9a850d03026ce3dbb632
994f78b878d01c945aee15b72c89e7a0ae24982a22cb9d3ef0e5eee8ee9098d4

Total reclaimed space: 7B
```

```text
DRIVER    VOLUME NAME
local     old-data
local     price-system_mssql-data
```

两个匿名卷删了，两个有名字的卷都还在。

加 `-a`：

```bash
docker volume prune -a
```

```text
WARNING! This will remove all local volumes not used by at least one container.
Are you sure you want to continue? [y/N]
```

这次是 all local volumes：**所有**没被容器使用的卷，有名字的也算。

```bash
docker volume prune -a -f
docker volume ls
```

```text
Deleted Volumes:
old-data

Total reclaimed space: 19B
```

```text
DRIVER    VOLUME NAME
local     price-system_mssql-data
```

old-data 被删了。`price-system_mssql-data` 还在，只是因为价格系统正在运行，sqlserver 容器挂着它。

再去看 old-data 里的文件：

```bash
docker run --rm -v old-data:/data alpine:3.24 ls /data
```

输出是空的，什么都没有。数据已经没了；而且 `-v old-data:/data` 发现没有这个卷，就悄悄新建了一个空的（第 8 章），**不会报错**。如果这是一个数据库容器，它会以为是第一次启动，建一个全新的空库。

![卷被删除后再用同名挂载，Docker 悄悄新建空卷，数据库会以为是第一次启动](images/ch24-empty-volume.png)

### 改坏一处试试：系统停着的时候

把价格系统停掉：

```bash
cd ~/price-system
docker compose down
docker system df
```

```text
TYPE            TOTAL     ACTIVE    SIZE      RECLAIMABLE
Images          4         0         2.809GB   2.809GB (99%)
Containers      0         0         0B        0B
Local Volumes   2         0         161.3MB   161.3MB (100%)
Build Cache     0         0         0B        0B
```

（Images 是 4 个，多出的是上面重新下载的 alpine；Local Volumes 的 2 个是 `price-system_mssql-data` 和刚才 `ls` 时新建的空 old-data。）

现在数据库卷的 RECLAIMABLE 是 100%。这时如果执行 `docker volume prune -a -f`，`price-system_mssql-data` 就会和 old-data 一样被删掉，价格系统的所有数据都没了。

> ⚠ 上面这一步“删掉价格系统数据库卷”没有实际执行，结论来自前面 old-data 的实测：没有容器挂着的有名字的卷，`prune -a` 一定会删。

### 🔍 看结果

| 命令 | 删匿名卷 | 删有名字的卷 |
|---|---|---|
| `docker volume prune` | ✅ | ❌ |
| `docker volume prune -a` | ✅ | ✅（只要没有容器挂着） |

Compose 建的数据库卷（`price-system_mssql-data`）、第 11 章的 `mysql-data`、第 12 章的 `mssql-data`，都是有名字的卷。所以：

- `docker volume prune`（不加 `-a`）可以放心用，Docker 23 版以后它只删匿名卷；
- **永远不要用 `docker volume prune -a`**。要删有名字的卷，先 `docker volume ls` 看清楚，必要时先按第 23 章备份，再 `docker volume rm 卷名` 一个一个删。

### 三件套

- **白话定义**：volume prune 批量删除没有容器挂着的数据卷，默认只删匿名卷，加 `-a` 连有名字的一起删。
- **业务场景**：测试 MySQL、PostgreSQL 这类镜像时没挂卷，留下了一堆匿名卷，用 `docker volume prune` 清掉。
- **反例**：任何时候都不要用 `-a`；系统停机期间更不要做任何卷的清理。

---

## 24.7 一次全清：system prune

`docker system prune` 是前面几个 prune 的组合。先看它说要删什么：

```bash
docker system prune
```

```text
WARNING! This will remove:
  - all stopped containers
  - all networks not used by at least one container
  - all dangling images
  - unused build cache

Are you sure you want to continue? [y/N]
```

| 英文 | 意思 |
|---|---|
| all stopped containers | 所有停止的容器 |
| all networks not used by at least one container | 没有容器在用的网络（第 10 章） |
| all dangling images | 悬空镜像 |
| unused build cache | 没在用的构建缓存 |

加上 `-a` 和 `--volumes`，范围最大：

```bash
docker system prune -a --volumes
```

```text
WARNING! This will remove:
  - all stopped containers
  - all networks not used by at least one container
  - all anonymous volumes not used by at least one container
  - all images without at least one container associated to them
  - all build cache

Are you sure you want to continue? [y/N]
```

多了“没在用的匿名卷”和“所有没有容器用的镜像”“全部构建缓存”。

在价格系统**停着**的状态下（24.6 节最后已经 `down` 了），再造一个停止的容器和一个匿名卷，执行一次看看：

```bash
docker run --name stopped1 alpine:3.24 true
docker run --name anon2 -v /cache alpine:3.24 true; docker rm anon2
docker system prune -a --volumes -f
```

```text
Deleted Containers:
1d5c526426cec34af53dd434a73f877a61128d1609b681c7b90d033a56f4d32d

Deleted Volumes:
abf2760714caaed955f45697a8ead5184a25c633d34c9fec82cc30db262c92d7

Deleted Images:
untagged: alpine:3.24
deleted: sha256:f59abe656b692d901e184be3445e084786602108599d2a51d229c0f5a48c71bf
deleted: sha256:0f49f331d9212aff11b932863be4eb01cdf962969aa86dab7d1ee21ac6f5f52b
deleted: sha256:7d08e6cd44b4e0c144e32a527544890794b73795ad1e8d60bfd8578e3eccf79d
untagged: price-system-api:1.0
deleted: sha256:4603004e2d81f87c59b65cad97df44ba7ef416983fb48b86ff18349d9272b794
deleted: sha256:452e9ac65f4646e8e01a91c3c084d3fd5bafb5effb61d34944079a8eb10ef711
deleted: sha256:27bbb7d07529f67809d34dcca129f25e9bc09ca91bbbef684327f2c171a7fc09
untagged: price-system-web:1.0
deleted: sha256:07ff95c9efb458d565cb46a24d8289dd0a1649ff7fb6dce1f98ad6141865171b
deleted: sha256:f200eddc160ce23f88ff3ea96bedd491455683534a972705c5059c226f02a62f
deleted: sha256:37571bbc2c980e0c41a2f1d8949e0f5e6bc01dc0d4e70d83d20b96e26ea4ca78
untagged: mcr.microsoft.com/mssql/server:2022-latest
deleted: sha256:aa8b3d8c1fcfbc2613c30c9f47df4cdb83cca7d1af3793809be23d9268dc8aff

Total reclaimed space: 2.809GB
```

```bash
docker volume ls
docker images
sudo du -sh /var/lib/docker
```

```text
DRIVER    VOLUME NAME
local     old-data
local     price-system_mssql-data
```

```text
IMAGE   ID             DISK USAGE   CONTENT SIZE   EXTRA
```

```text
206M	/var/lib/docker
```

### 🔍 看结果

- 停止的容器、匿名卷都删了。
- **价格系统的三个镜像全没了**，因为系统停着，没有容器用它们。下次 `docker compose up -d` 要重新下载 SQL Server 镜像、重新构建 api 和 web。
- 两个有名字的卷都还在：实测 `--volumes` 也只删匿名卷，`price-system_mssql-data` 保住了。
- `/var/lib/docker` 从 9.5 GB 降到 206 MB，剩下的基本就是数据库卷。

`system prune` 省事，但删的范围大，容易连带删掉你以为会留着的东西。日常更推荐按 24.8 节的顺序，一类一类地清。

---

## 24.8 安全的清理顺序

![磁盘快满时，按这个顺序清理](images/ch24-order.png)

| 步骤 | 命令 | 删了会怎样 |
|---|---|---|
| ① 先看 | `df -h /`、`docker system df`、`sudo du -sh /var/lib/docker/containers` | 只看不删 |
| ② 构建缓存 | `docker builder prune` | 下次构建慢一点 |
| ③ 停止的容器 | `docker container prune`（或 `docker rm 名字`） | 容器里的文件和日志没了 |
| ④ 旧镜像 | `docker rmi 名字:版本`；系统在运行时可以 `docker image prune -a` | 要用时重新下载或构建 |
| ⑤ 日志 | 第 22 章：设上限，重建容器 | 旧日志被轮换掉 |
| ⑥ 数据卷 | `docker volume prune`（只删匿名卷）；有名字的卷先备份，再 `docker volume rm 卷名` | **数据永久丢失** |

每做完一步就 `docker system df` 看一次，空间够了就停下，不要一口气全做完。

---

## 🧱 类比

| 东西 | 日常生活里的类比 |
|---|---|
| 镜像 | 仓库里存的安装包，同一个软件攒了好几个版本 |
| 构建缓存 | 装修时留下的半成品材料，下次装修能省事，扔了也就是下次多花点时间 |
| 停止的容器 | 用完没收拾的工位 |
| 数据卷 | 档案柜里的合同原件，丢了就补不回来 |
| RECLAIMABLE | “这三个月没人碰过”，不等于“可以扔” |
| `volume prune -a` | 把档案室里所有“今天没人在翻”的柜子都清空 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 清理完重新 `docker compose up -d`，数据库是空的 | 系统停着时执行了 `docker volume prune -a`，数据库卷被删，Compose 新建了一个空卷 | 从第 23 章的备份恢复；以后不用 `-a`，要删卷就 `docker volume rm` 逐个删 |
| 清理后 `docker compose up -d` 开始下载几 GB 的镜像 | 系统停着时执行了 `image prune -a` 或 `system prune -a`，镜像都被删了 | 清理前先把要留的系统启动起来；或用 `docker rmi` 逐个删 |
| `docker rmi` 报 `conflict: unable to delete price-api:1.0 (must be forced) - container dd3fe68704d6 is using its referenced image` | 还有容器（包括停止的）用着这个镜像 | 先 `docker rm` 那个容器，或先 `docker container prune` |
| 删了几个旧版本镜像，空间几乎没变 | 这些版本和别的镜像共用大部分层，删掉的只是 UNIQUE SIZE 那一点 | 看 `docker system df -v` 的 UNIQUE SIZE 再决定删哪个 |
| 磁盘满，但 `docker system df` 加起来不大 | 容器日志不在统计里 | `sudo du -sh /var/lib/docker/containers`，按第 22 章限制日志 |
| `docker image prune` 总是 `Total reclaimed space: 0B` | Docker 29 默认的镜像存储方式下，重新构建不再留下悬空镜像 | 正常现象；旧层的空间用 `docker builder prune` 清理 |

## 🎯 动手练习

> 练习 1 要用到 24.4 节清理之前的镜像。如果你已经照着正文清理完了，练习 1 换成任何一个本机有好几个版本的镜像来做；练习 2 先在 `~/price-system` 里 `docker compose up -d --build` 把价格系统建起来再做。

**练习 1：只留 price-web 的两个新版本**

`docker images price-web` 有 1.0、1.1、1.2、2.0、2.1 五个版本。删掉 1.0～1.2，只留 2.0 和 2.1，并说说腾出了多少空间、为什么。

验收标准：

- `docker images price-web` 只剩 2.0 和 2.1 两行；
- 用 `docker system df` 对比删除前后 Images 的 SIZE，并解释差值为什么这么小。

**练习 2：写一个每周清理脚本**

写一个 `~/docker-clean.sh`：清理创建超过 24 小时的已停止容器、没有容器在用的镜像、构建缓存，清理前后各打印一次 `docker system df`。**不能删任何数据卷。**

验收标准：

- 在价格系统运行时执行脚本，清理后 Images 只剩价格系统在用的镜像，Build Cache 明显变小；
- 执行后 `docker volume ls` 里 `price-system_mssql-data` 还在；
- `curl -s 'http://localhost:8080/api/products?keyword=P-002'` 正常返回数据。

卡住了看文末参考答案。

## 📌 一句话总结

先 `docker system df` 看清楚，从构建缓存清起，数据卷最后动，永远不用 `volume prune -a`。

## 下一章

清理掉旧版本后，系统就只剩当前版本了。第 25 章讲怎么把 nginx、数据库和自己的程序升级到新版本，升级出问题时怎么回退，全程不丢数据。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：确认这几个版本没有容器在用，用 `docker rmi` 逐个删，删前删后各看一次 `docker system df`。

```bash
docker images price-web
docker system df | head -2
docker rmi price-web:1.0 price-web:1.1 price-web:1.2
docker images price-web
docker system df | head -2
```

删除前：

```text
TYPE            TOTAL     ACTIVE    SIZE      RECLAIMABLE
Images          37        0         8.689GB   6.671GB (76%)
```

删除后：

```text
IMAGE           ID             DISK USAGE   CONTENT SIZE   EXTRA
price-web:2.0   962b0797c1f1        248MB         66.7MB        
price-web:2.1   8e4c3cb99b5d        248MB         66.7MB        
```

```text
TYPE            TOTAL     ACTIVE    SIZE      RECLAIMABLE
Images          34        0         8.688GB   6.67GB (76%)
```

镜像少了 3 个，SIZE 只少了约 1 MB。这三个版本都是“nginx:1.30 + 几个前端文件”，nginx 那 247.8 MB 的层和 2.0、2.1、nginx:1.30 共用，删掉一个版本只能腾出它独有的 0.3 MB 左右（24.1 节 `-v` 的 UNIQUE SIZE）。所以清理旧版本镜像，主要是让列表清爽、避免误用；真正占空间的是底层镜像不同的那些（比如 sdk、gradle、node 这类构建用的大镜像）。

### 练习 2

思路：三条 prune 都只删“没在用的”，脚本在系统运行时执行，价格系统用的镜像都是 ACTIVE，不会被删；脚本里没有任何 volume 命令，所以不会删卷。

```bash
cat > ~/docker-clean.sh <<'EOF'
#!/bin/bash
# docker-clean.sh：每周清理一次 Docker 占用的磁盘（不删任何数据卷）
echo "== 清理前"; docker system df
docker container prune -f --filter "until=24h"   # 创建超过 24 小时的已停止容器
docker image prune -a -f                          # 没有容器在用的镜像
docker builder prune -f                           # 构建缓存
echo "== 清理后"; docker system df
EOF
chmod +x ~/docker-clean.sh
cd ~/price-system && docker compose up -d
~/docker-clean.sh
```

清理前后的统计（中间删除的镜像和缓存列表很长，这里省略）：

```text
== 清理前
TYPE            TOTAL     ACTIVE    SIZE      RECLAIMABLE
Images          34        3         8.688GB   4.469GB (51%)
Containers      4         3         8.192kB   0B (0%)
Local Volumes   1         1         160MB     0B (0%)
Build Cache     171       0         2.716GB   1.21GB
```

```text
== 清理后
TYPE            TOTAL     ACTIVE    SIZE      RECLAIMABLE
Images          3         3         2.797GB   0B (0%)
Containers      4         3         8.192kB   0B (0%)
Local Volumes   1         1         160MB     0B (0%)
Build Cache     17        0         175.5MB   0B
```

Containers 还是 4 个：db-init 是不到 24 小时前创建的，`--filter "until=24h"` 不删它。

```bash
docker volume ls
curl -s 'http://localhost:8080/api/products?keyword=P-002'; echo
```

```text
DRIVER    VOLUME NAME
local     price-system_mssql-data
```

```text
[{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":47000.00}]
```

数据卷还在，P-002 的价格还是第 23 章改过的 47000。

想每周自动运行，可以用第 23 章的 cron 写法，例如每周日凌晨 3 点：`0 3 * * 0 /home/你的用户名/docker-clean.sh >> /home/你的用户名/docker-clean.log 2>&1`（⚠ cron 未实机验证）。
