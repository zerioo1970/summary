# 第 5 章 管理镜像：下载、标签、删除

## 这一章解决什么问题

上一章已经用到了 `hello-world`、`ubuntu:26.04`、`nginx:1.30` 三个镜像。镜像名后面那个冒号后的部分（`26.04`、`1.30`）是什么？不写会怎样？网上教程都写 `docker run nginx`，为什么本教程坚持写版本号？镜像越下越多，磁盘会不会被占满，怎么删？服务器不能上网，镜像怎么拷过去？

这一章把镜像本身讲清楚：怎么命名、怎么存放、怎么删除、怎么带到另一台机器上。

## 开始之前

- 上一章你已经会启动、停止、删除容器，知道容器是用镜像创建的。
- 本章命令在你的主目录（`~`）里执行，5.5 节会在这里生成镜像文件。

本章有 3 个新概念：**镜像标签（tag）**、**镜像分层（layer）**、**镜像的导出和导入（save/load）**。

> 💡 本章输出是实测的。镜像大小、ID、版本号是 2026 年 12 月的值，你下载时可能已经更新。

---

## 5.1 看看本机有哪些镜像

### 💻 动手

```bash
docker images
```

```text
IMAGE                ID             DISK USAGE   CONTENT SIZE   EXTRA
alpine:3.24          f59abe656b69       25.9MB         8.22MB
hello-world:latest   8c1bdbe92e92       21.8kB         9.49kB
nginx:1.28           146adea4768b        237MB         65.8MB
nginx:1.28-alpine    a8b39bd9cf0f       91.9MB         26.9MB
nginx:1.29           1881968aff6f        237MB         65.8MB
nginx:1.30           088bc2f2861b        251MB         69.5MB
ubuntu:26.04         a8417def3fc3        160MB         45.9MB
```

（这是在 5.2 节下载了 `nginx:1.28` 和 `nginx:1.28-alpine` 之后的样子。`nginx:1.29` 是实测时之前留下的，你那里没有这一行。）

### 🔍 看结果

| 列 | 含义 |
|---|---|
| IMAGE | 镜像名和标签，冒号前是名字，冒号后是标签 |
| ID | 镜像的编号，显示前 12 位。两个名字指向同一个 ID，说明是同一个镜像 |
| DISK USAGE | 这个镜像在磁盘上实际占的空间（解压后） |
| CONTENT SIZE | 下载时的大小（压缩后）。下载要多久看这一列 |
| EXTRA | 附加信息，比如这个镜像是否正在被容器使用 |

> 旧版 Docker（28 及以前）的 `docker images` 是另一种表格，列名是 `REPOSITORY  TAG  IMAGE ID  CREATED  SIZE`。网上很多资料还是旧格式，看到不一样不用奇怪。想要旧格式可以加 `--format`，5.2 节有例子。

## 5.2 标签：同一个镜像名下的不同版本

### 🖼 图解

![完整镜像名 docker.io/library/nginx:1.30-alpine 拆成仓库地址、镜像名、标签三段](images/ch05-image-name.png)

标签（tag）是镜像名冒号后面的部分，用来区分同一个软件的不同版本、不同变体。`nginx` 这个镜像名下有几百个标签，常见的规律：

| 标签 | 含义 |
|---|---|
| `1.30` | nginx 1.30 系列的最新修补版（实测是 1.30.9） |
| `1.30.9` | 精确到一个版本 |
| `1.30-alpine` | 1.30 系列，基于 Alpine 做的精简版，体积小很多 |
| `1.30-trixie` | 1.30 系列，基于 Debian 13（代号 trixie）做的版本，就是不带后缀的默认版本 |
| `latest` | 维护者指定的“最新版”，**不写标签时默认用它** |

不同镜像的标签规律不一样，以镜像在 Docker Hub 页面上的说明为准。

### 💻 动手：下载指定标签

```bash
docker pull nginx:1.28
```

```text
1.28: Pulling from library/nginx
5435b2dcdf5c: Pull complete
f176d5d8a1c1: Pull complete
6a7080264fc9: Pull complete
39a24e95a1e9: Pull complete
400f8ac367e0: Pull complete
63ef37274310: Pull complete
4744f2344932: Pull complete
docker.io/library/nginx:1.28
```

`docker pull` 只下载不运行。`docker run` 发现本地没有镜像时也会自动下载，效果一样。再执行一次：

```bash
docker pull nginx:1.28
```

```text
1.28: Pulling from library/nginx
Status: Image is up to date for nginx:1.28
docker.io/library/nginx:1.28
```

本地已经是最新的，不会重复下载。

再下载一个 Alpine 版本：

```bash
docker pull nginx:1.28-alpine
```

对比 5.1 节的表：`nginx:1.28` 占 237 MB，`nginx:1.28-alpine` 只占 91.9 MB。两者里面的 nginx 是同一个版本，差别在于底下的系统文件：默认版本带着一套 Debian，Alpine 版只带最少的文件。

| 选默认版（Debian） | 选 Alpine 版 |
|---|---|
| 进容器排查问题时有 `bash` 等常用命令 | 体积小，下载快 |
| 和你熟悉的 Ubuntu 用法接近（apt） | 只有 `sh`，装软件用 `apk`，有的程序在 Alpine 上运行不正常 |

本教程大部分时候用默认版，因为新手进容器排查时少碰壁。

### 不同标签里真的是不同版本

```bash
docker run --rm nginx:1.28 nginx -v
docker run --rm nginx:1.30 nginx -v
docker run --rm nginx:latest nginx -v
```

每条命令前面会先打印几行 `/docker-entrypoint.sh: ...` 的启动信息（这是 nginx 镜像的启动脚本输出的，第 7 章会看到），最后一行是版本：

```text
nginx version: nginx/1.28.3
nginx version: nginx/1.30.9
nginx version: nginx/1.31.11
```

`docker run 镜像 命令` 的意思是：用这个镜像启动容器，但不运行默认的主程序，改为运行你给的命令（镜像自带的启动脚本仍会先执行，再由它去运行你的命令）。这里运行 `nginx -v` 查版本，查完容器就结束了，`--rm` 让它自动删除。

### 🖼 图解：为什么不要用 latest

![今天 latest 是 1.31.11，三个月后可能是别的版本；写明 1.30 或 1.30.9 则结果固定](images/ch05-latest.png)

`latest` 只是一个普通的标签名，**并不代表“永远最新”这种特殊含义**，它指向哪个版本由镜像维护者决定，而且会变。实测时 `nginx:latest` 是 1.31.11，它是 nginx 的开发版系列（nginx 的版本号第二位是奇数的是开发版，偶数的是稳定版）。

所以本教程的约定是：**镜像一律写明版本号**。

| 写法 | 什么时候用 |
|---|---|
| `nginx:1.30`（写到第二位） | 日常使用。会拿到 1.30 系列的安全修补，又不会突然跳到 1.32 |
| `nginx:1.30.9`（写到第三位） | 要求“部署出来的东西和测试时一模一样”的正式环境 |
| `nginx` 或 `nginx:latest` | 只在临时试一下时用 |

### 给镜像起个别名：docker tag

```bash
docker tag nginx:1.28 my-nginx:stable
docker images --format 'table {{.Repository}}\t{{.Tag}}\t{{.ID}}\t{{.Size}}'
```

```text
REPOSITORY    TAG           IMAGE ID       SIZE
nginx         1.30          088bc2f2861b   251MB
nginx         latest        de707b1306d4   252MB
nginx         1.29          1881968aff6f   237MB
my-nginx      stable        146adea4768b   237MB
nginx         1.28          146adea4768b   237MB
nginx         1.28-alpine   a8b39bd9cf0f   91.9MB
alpine        3.24          f59abe656b69   25.9MB
hello-world   latest        8c1bdbe92e92   21.8kB
ubuntu        26.04         a8417def3fc3   160MB
```

这里用 `--format` 输出成旧版 Docker 的表格样式。注意 `my-nginx:stable` 和 `nginx:1.28` 的 IMAGE ID 都是 `146adea4768b`：**`docker tag` 不复制镜像，只是多加一个名字**，所以不占额外空间。第 13 章做自己的镜像时，会用它给镜像加版本号。

![docker tag 只是多加一个名字，两个名字指向同一个镜像 ID](images/ch05-tag.png)

删掉这个别名：

```bash
docker rmi my-nginx:stable
```

```text
Untagged: my-nginx:stable
```

`Untagged` 表示只是去掉了这个名字。镜像本身还在，因为 `nginx:1.28` 还指向它。

### 改坏一处试试

**标签写成不存在的版本：**

```bash
docker pull nginx:1.99
```

```text
Error response from daemon: failed to resolve reference "docker.io/library/nginx:1.99": docker.io/library/nginx:1.99: not found
```

**镜像名拼错**（`ngnix`）：

```bash
docker pull ngnix:1.28
```

```text
Error response from daemon: pull access denied for ngnix, repository does not exist or may require 'docker login'
```

两种报错要分清：`not found` 是镜像名对了、标签不存在；`pull access denied ... repository does not exist` 是镜像名本身不存在（或者是需要登录的私有镜像）。看到后者先检查拼写。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 标签是镜像名冒号后面的版本名，同一个镜像名下用不同标签区分版本和变体，不写就是 `latest` |
| 业务场景 | 生产服务器的价格系统固定用 `nginx:1.30`，半年后重新部署，拿到的还是 1.30 系列，不会因为 nginx 发布了新的大版本而出意外 |
| 反例：什么时候不该用 | 不要用 `latest` 部署正式系统；也不要把标签当成“镜像内容永远不变”的保证，`1.30` 这种标签会随着修补版更新而指向新的镜像，要绝对不变就写到第三位 |

## 5.3 镜像是一层一层的

### 🖼 图解

![alpine:3.24 和 nginx:1.30-alpine 共用最底下的 Alpine 层，下载时显示 Already exists](images/ch05-layers.png)

镜像不是一个大文件，而是**好几层文件叠在一起**。每一层记录一次改动：第一层是系统文件，第二层装了 nginx，第三层加了启动脚本……容器运行时看到的是所有层叠在一起的结果，再加上第 4 章说的容器自己的改动层。

### 💻 动手

本机已经有 `alpine:3.24`（第 3 章下载的）。现在下载 `nginx:1.30-alpine`：

```bash
docker pull nginx:1.30-alpine
```

```text
1.30-alpine: Pulling from library/nginx
881fc932939e: Already exists
5f0600ea5adb: Pull complete
ef7bd89cd7e7: Pull complete
bc6d69485e49: Pull complete
4f92eff53a2d: Pull complete
c189d51be3ff: Pull complete
e38ccb9e5447: Pull complete
39a3c6f8fe82: Pull complete
Digest: sha256:f0727776f9401cbf050049551a438f4a5343b007220b14c9432af54a0bb9a849
Status: Downloaded newer image for nginx:1.30-alpine
docker.io/library/nginx:1.30-alpine
```

看每一层是怎么来的：

```bash
docker history alpine:3.24
```

```text
IMAGE          CREATED       CREATED BY                                      SIZE      COMMENT
f59abe656b69   5 weeks ago   CMD ["/bin/sh"]                                 0B        buildkit.dockerfile.v0
<missing>      5 weeks ago   ADD alpine-minirootfs-3.24.4-x86_64.tar.gz /…   8.73MB    buildkit.dockerfile.v0
```

```bash
docker history nginx:1.30-alpine --format 'table {{.CreatedBy}}\t{{.Size}}'
```

```text
CREATED BY                                      SIZE
RUN /bin/sh -c set -x     && apkArch="$(cat …   50.9MB
ENV ACME_VERSION=0.4.2                          0B
……（中间几行是设置环境变量、启动脚本的步骤）
RUN /bin/sh -c set -x     && addgroup -g 101…   11.6MB
ENV NGINX_VERSION=1.30.9                        0B
LABEL maintainer=NGINX Docker Maintainers <d…   0B
CMD ["/bin/sh"]                                 0B
ADD alpine-minirootfs-3.24.4-x86_64.tar.gz /…   8.73MB
```

### 🔍 看结果

| 现象 | 说明 |
|---|---|
| `881fc932939e: Already exists` | 这一层本地已经有了，不用下载。它就是 `alpine:3.24` 的那一层 |
| `docker history` 从下往上读 | 最下面是第一步，越往上越晚 |
| 两个镜像最下面都是 `ADD alpine-minirootfs-3.24.4-x86_64.tar.gz` | 就是第 1 章你手工下载的那个文件包。nginx 的 Alpine 版是在它上面一层层加出来的 |
| 很多行大小是 `0B` | 这些步骤只改了配置（比如环境变量、默认命令），没有增加文件 |

分层带来两个好处：

1. **相同的层只下载一次、只存一份**。服务器上十个镜像都基于同一个 Debian，Debian 那一层只占一份空间。
2. **第 13 章自己做镜像时，没变的层不用重新构建**，构建很快。

### 改坏一处试试：镜像的 CPU 架构

第 1 章说过容器不能换 CPU 架构。同一个镜像名、同一个标签，Docker Hub 上其实存了好几个架构的版本，`docker pull` 会自动选和你机器一样的。强制要一个 ARM 版本试试：

```bash
docker run --rm --platform linux/arm64 alpine:3.24 uname -m
```

```text
Unable to find image 'alpine:3.24' locally
3.24: Pulling from library/alpine
b90627b8f429: Pull complete
Digest: sha256:f59abe656b692d901e184be3445e084786602108599d2a51d229c0f5a48c71bf
Status: Image is up to date for alpine:3.24
exec /bin/uname: exec format error
```

前两行的 `Unable to find image ... locally` 不是说本机没有 alpine:3.24，而是**没有它的 ARM 版本**，所以 Docker 去下载了 ARM 版的那一层（`b90627b8f429`）。最后的 `exec format error` 和第 1 章一样：ARM 的程序在 x86_64 的 CPU 上跑不起来。不加 `--platform` 就会用本机架构的版本：

```bash
docker run --rm alpine:3.24 uname -m
```

```text
x86_64
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 镜像由多层文件叠成，每层是一次改动，多个镜像共用的层只下载、只存一份 |
| 业务场景 | 服务器上的 .NET 程序和 nginx 镜像都基于 Debian，下载第二个时 Debian 层显示 Already exists，部署更快、占的磁盘更少 |
| 反例：什么时候不该用 | 不要指望靠“分层共享”节省空间而随便下载各种不同基础的镜像：基础系统不同（Debian、Alpine、Ubuntu）的镜像之间没有可共用的层 |

## 5.4 删除镜像

### 💻 动手

先用一个镜像启动容器，再试着删除这个镜像：

```bash
docker run -d --name keep nginx:1.28-alpine
docker rmi nginx:1.28-alpine
```

```text
bddc632a553557c0fc5890e84bc2c0fe6595ab53dc6a313606cd76bd91daa2b3
Error response from daemon: conflict: unable to delete nginx:1.28-alpine (must be forced) - container bddc632a5535 is using its referenced image a8b39bd9cf0f
```

**有容器（哪怕是已停止的容器）在用这个镜像时，不能删除镜像**。报错里写了是哪个容器在用。先删容器，再删镜像：

```bash
docker rm -f keep
docker rmi nginx:1.28-alpine
```

```text
keep
Untagged: nginx:1.28-alpine
Deleted: sha256:a8b39bd9cf0f83869a2162827a0caf6137ddf759d50a171451b335cecc87d236
```

### 🔍 看结果

| 输出 | 含义 |
|---|---|
| `Untagged: nginx:1.28-alpine` | 去掉了这个名字 |
| `Deleted: sha256:a8b39...` | 这个镜像已经没有任何名字指向它了，于是真正删除了它的文件 |

对比 5.2 节删除 `my-nginx:stable` 时只有 `Untagged` 没有 `Deleted`：那时还有 `nginx:1.28` 指向同一个镜像，所以文件没删。

![docker rmi 先去掉名字，没有其他名字和容器引用时才真正删除文件](images/ch05-rmi.png)

### 看看镜像一共占了多少空间

```bash
docker system df
```

```text
TYPE            TOTAL     ACTIVE    SIZE      RECLAIMABLE
Images          6         0         1.021GB   904.6MB (88%)
Containers      0         0         0B        0B
Local Volumes   0         0         0B        0B
Build Cache     0         0         0B        0B
```

（实测时这台机器上只剩 6 个镜像、没有容器。你照着做到这里，镜像会多一两个，第 4 章的 web 容器也还在，数字会不同，看懂各列的意思就行。）

| 列 | 含义 |
|---|---|
| TOTAL | 一共几个 |
| ACTIVE | 正在被容器使用的有几个 |
| SIZE | 一共占多少空间 |
| RECLAIMABLE | 能腾出来多少空间（没被使用的部分） |

第 24 章“磁盘满了”会详细讲怎么清理，这里先知道用这条命令看。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `docker rmi` 删除镜像名；当一个镜像没有任何名字、也没有容器在用时，它的文件才真正被删除 |
| 业务场景 | 价格系统升级到新版本镜像后，旧版本镜像占着几百 MB，确认不再回退后用 `docker rmi` 删掉 |
| 反例：什么时候不该用 | 刚升级完不要急着删旧镜像，新版本出问题时要靠它回退（第 25 章）。确认运行稳定几天后再删 |

## 5.5 导出和导入：给不能上网的服务器带镜像

第 3 章最后提到：加速地址和代理都没有时，可以在能上网的机器上把镜像存成文件，拷过去再导入。

### 💻 动手

在**能上网的机器**上，主目录里执行：

```bash
docker save -o nginx-1.30-alpine.tar nginx:1.30-alpine
ls -lh nginx-1.30-alpine.tar
```

```text
-rw------- 1 zhang zhang 29M Dec 11 09:07 nginx-1.30-alpine.tar
```

`docker save` 把镜像的所有层和配置打包成一个 tar 文件，`-o` 指定文件名。文件大小和 `docker images` 里的 CONTENT SIZE（29.4 MB）差不多。

用 U 盘、`scp` 或者共享文件夹把这个文件拷到目标服务器，然后在**目标服务器**上执行：

```bash
docker load -i nginx-1.30-alpine.tar
docker images nginx
```

```text
Loaded image: nginx:1.30-alpine
IMAGE               ID             DISK USAGE   CONTENT SIZE   EXTRA
nginx:1.30          088bc2f2861b        251MB         69.5MB
nginx:1.30-alpine   f0727776f940        101MB         29.4MB
```

（实测时为了演示，是在同一台机器上先删掉镜像再导入的；那时 nginx 只剩这两个标签。你本机如果还有 1.28、latest 等，列表里会多几行。）

`Loaded image:` 后面就是导入的镜像名和标签，和原来一模一样，ID 也相同，直接就能 `docker run`。

![在能上网的机器上 docker save，拷到内网服务器上 docker load](images/ch05-save-load.png)

### 想让文件小一点

```bash
docker save nginx:1.30-alpine | gzip > nginx-1.30-alpine.tar.gz
ls -lh nginx-1.30-alpine.tar.gz
```

```text
-rw-r--r-- 1 zhang zhang 28M Dec 11 09:07 nginx-1.30-alpine.tar.gz
```

不写 `-o` 时，`docker save` 把内容输出到屏幕，`|` 把它交给 `gzip` 压缩。这个镜像里的层本来就是压缩过的，所以只小了 1 MB；对自己构建的、没压缩过的镜像效果会明显一些。`docker load -i` 能直接读 `.tar.gz`，不用先解压。

### 改坏一处试试

在 x86_64 的电脑上导出，拷到一台 ARM 服务器（比如华为鲲鹏、树莓派）上导入，`docker load` 能成功，但 `docker run` 会报和 5.3 节一样的 `exec format error`。导出前要用 `--platform` 下载目标服务器架构的版本，导出时也写上同样的 `--platform`：`docker pull --platform linux/arm64 nginx:1.30-alpine`，再 `docker save --platform linux/arm64 -o nginx-arm64.tar nginx:1.30-alpine`。（⚠️ 跨机器拷贝和 ARM 服务器上的运行未实机验证，`exec format error` 本身已在 5.3 节实测。）

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `docker save` 把镜像打包成一个文件，`docker load` 把文件还原成镜像，名字、标签、ID 都不变 |
| 业务场景 | 医院内网的服务器不能上外网，在公司电脑上下载好 MySQL 和价格系统的镜像，存成文件刻盘或用 U 盘带进去导入 |
| 反例：什么时候不该用 | 能访问镜像仓库时不要用它分发镜像：文件要手工拷贝，版本多了容易搞混。公司内部服务器多时，应该搭一个内部镜像仓库 |

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| 镜像名 + 标签 | 商品名 + 型号，`nginx:1.30` 好比“彩超主机 X5（2026 款）” |
| `latest` | 店员口中的“最新款”，今天和明年指的不是同一台 |
| `docker tag` | 给同一份文件建一个快捷方式，文件本身没有复制 |
| 镜像分层 | 精装修房的施工记录：毛坯 → 水电 → 墙面 → 家具。同一个小区的房子共用同一份毛坯图纸 |
| `docker save` / `docker load` | 把整套安装包刻成光盘带到另一个地方安装 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 同一条 `docker run nginx` 在两台服务器上跑出不同的版本 | 没写标签，用的是 `latest`，两台机器下载的时间不同 | 写明版本号，如 `nginx:1.30` |
| `... not found` | 标签不存在 | 去 Docker Hub 的镜像页面查有哪些标签 |
| `pull access denied for ngnix, repository does not exist` | 镜像名拼错了，或者是需要登录的私有镜像 | 检查拼写 |
| `unable to delete ... (must be forced) - container ... is using its referenced image` | 还有容器（包括已停止的）在用这个镜像 | 先 `docker rm` 那个容器，再删镜像 |
| `docker rmi` 只显示 `Untagged`，磁盘空间没变 | 还有别的标签指向同一个镜像 | 用 `docker images` 看同一个 ID 还有哪些名字，一起删掉 |
| 导入的镜像运行时报 `exec format error` | 导出的镜像架构和目标服务器的 CPU 不一样 | 导出前用 `--platform` 下载目标架构的版本 |
| `docker images` 的列和网上教程不一样 | Docker 29 换了默认的显示格式 | 正常现象；想要旧格式就用 `--format` |

## 🎯 动手练习

**练习 1：查清一个镜像的底细**

下载 `nginx:1.30-alpine3.24` 这个标签，回答：

1. 它和 `nginx:1.30-alpine` 是不是同一个镜像？
2. 它里面的 nginx 是什么版本？
3. 它的最底层是从哪个文件来的？

验收标准：三个问题都用命令查出了答案，第 1 题给出两个镜像的 ID 作为依据。

**练习 2：模拟一次离线部署**

把 `nginx:1.30` 导出成 `~/nginx-1.30.tar.gz`（压缩），然后删掉本机的 `nginx:1.30` 镜像，再从文件导入，最后用它启动一个后台容器。

验收标准：

- 删除后 `docker images nginx:1.30` 只有表头；
- 导入时输出 `Loaded image: nginx:1.30`；
- `docker ps` 里能看到用 `nginx:1.30` 启动的容器是 Up 状态。

卡住了看文末参考答案。

## 📌 一句话总结

镜像写明版本号，层能共享，删镜像先删容器，离线时用 save/load。

## 下一章

上一章启动的 nginx 容器，浏览器还打不开。第 6 章用端口映射把容器里的网站开放出来。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：ID 相同就是同一个镜像；版本用 `nginx -v` 查；最底层用 `docker history` 看最下面一行。

```bash
docker pull nginx:1.30-alpine3.24
docker images nginx --format 'table {{.Repository}}:{{.Tag}}\t{{.ID}}'
docker run --rm nginx:1.30-alpine3.24 nginx -v
docker history nginx:1.30-alpine3.24 | tail -1
```

实测输出：

```text
REPOSITORY:TAG          IMAGE ID
nginx:1.30-alpine       f0727776f940
nginx:1.30-alpine3.24   f0727776f940
nginx:1.30              088bc2f2861b
```

1. 两个标签的 IMAGE ID 都是 `f0727776f940`，是同一个镜像。`1.30-alpine` 指“1.30 系列、用当前的 Alpine”，`1.30-alpine3.24` 把 Alpine 的版本也写死了。
2. `nginx -v` 的最后一行是 `nginx version: nginx/1.30.9`。
3. `docker history` 的最后一行是 `ADD alpine-minirootfs-3.24.4-x86_64.tar.gz /…`，就是 Alpine 3.24.4 的根目录文件包。

### 练习 2

思路：`save | gzip` 导出压缩文件；有容器在用时不能删镜像，所以先确认没有容器用 `nginx:1.30`；`load -i` 能直接读 `.tar.gz`。

```bash
cd ~
docker save nginx:1.30 | gzip > nginx-1.30.tar.gz
ls -lh nginx-1.30.tar.gz
docker ps -a --filter ancestor=nginx:1.30
docker rmi nginx:1.30
docker images nginx:1.30
docker load -i nginx-1.30.tar.gz
docker run -d --name offline-web nginx:1.30
docker ps
```

`--filter ancestor=nginx:1.30` 列出用这个镜像创建的容器，有的话先 `docker rm -f` 删掉，否则 `docker rmi` 会报 conflict。导入时最后一行是 `Loaded image: nginx:1.30`。做完可以删掉容器：`docker rm -f offline-web`。
