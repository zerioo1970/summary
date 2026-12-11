# 第 2 章 在 Ubuntu 26.04 上安装 Docker Engine

## 这一章解决什么问题

第 1 章你手工做了一个容器：下载文件包、解开、敲一长串 `unshare` 参数。真正用的时候不会这样做，而是装一套叫 Docker Engine 的软件，让它替你完成这些步骤。

在 Ubuntu 上装 Docker，网上能搜到好几种装法：`apt install docker.io`、`snap install docker`、一键脚本、官方软件源。装法一混用，就会出现“装了两个 Docker”“版本对不上”“命令找不到”。这一章只用一种装法，也就是 Docker 官方文档推荐的官方 apt 软件源，每一步都讲清楚在做什么。装完以后再把自己加进 docker 用户组，这样以后敲 `docker` 命令不用每次都加 `sudo`。

## 开始之前

- 上一章你已经知道：容器是被隔离起来的进程，镜像是一包文件，容器共用宿主机的内核。
- 一台能上网的 Ubuntu 26.04，你的账号能用 `sudo`。
- 本章所有命令都在终端里执行，在哪个目录执行都可以。

本章有 3 个新概念：**Docker Engine 的组成**、**官方 apt 软件源**、**docker 用户组**。

> 💡 本章的 `apt` 输出在一台全新的 Ubuntu 26.04.1 上实测，Docker 的版本号是 2026 年 12 月实测时的版本，你安装时可能更新。
> 实测环境没有 systemd，所以凡是 `systemctl` 命令的输出都标了“⚠️ 未实机验证”。

---

## 2.1 Docker Engine 由哪几部分组成

### 🖼 图解

![敲一条 docker 命令，背后经过 docker 客户端、dockerd、containerd、runc 四个程序](images/ch02-engine-parts.png)

Docker Engine 不是一个程序，而是几个程序配合工作：

| 程序 | 作用 | 什么时候在运行 |
|---|---|---|
| `docker` | 客户端（client）。你在终端里敲的就是它，它只负责把你的请求发给 dockerd | 你敲命令时运行，命令结束就退出 |
| `dockerd` | 守护进程（daemon，指在后台一直运行、等待请求的服务程序）。镜像下载、容器启停、网络、数据卷都归它管 | 开机后由 systemd 启动，一直在后台 |
| `containerd` | 管理容器的生命周期，dockerd 通过 `/run/containerd/containerd.sock` 指挥它 | 开机后由 systemd 作为独立的服务 `containerd.service` 启动，一直在后台 |
| `runc` | 真正创建容器的程序，做的事就是第 1 章的 `unshare`：隔离进程、换根目录 | 每次启动容器时运行一下 |

这种“前台一个小命令，后台一个服务”的结构叫客户端/服务器（client/server）结构。你用过的 SQL Server 就是这样：SSMS 是客户端，真正干活的是后台的 SQL Server 服务。

记住这个结构有两个用处：

1. 出了问题先分清是哪一端。比如报错 `failed to connect to the docker API at unix:///var/run/docker.sock`，意思是客户端找不到后台服务，那要查的是 dockerd 有没有在运行，而不是你的命令写错了。
2. 客户端和 dockerd 之间通过一个特殊文件 `/var/run/docker.sock` 通信，这个文件叫套接字（socket）。**谁能读写这个文件，谁就能指挥 dockerd**。2.5 节的 docker 用户组就是围绕这个文件展开的。

## 2.2 用哪个软件源：Ubuntu 自带的还是 Docker 官方的

### 🖼 图解

![Ubuntu 自己的软件源提供 docker.io，Docker 官方软件源提供 docker-ce；官方源需要钥匙文件和地址文件](images/ch02-apt-repo.png)

Ubuntu 26.04 自己的软件源里就有 Docker，包名叫 `docker.io`。先看 Ubuntu 源里的版本（实测）：

```bash
apt policy docker.io
```

```text
docker.io:
  Installed: (none)
  Candidate: 29.1.3-0ubuntu4.1
  Version table:
```

而 Docker 官方源里的版本是 `29.10.2`（2.3 节会看到）。

| 对比 | Ubuntu 源 `docker.io` | Docker 官方源 `docker-ce` |
|---|---|---|
| 谁打包 | Ubuntu | Docker 公司 |
| 版本 | 跟着 Ubuntu 的节奏更新，较旧 | 跟着 Docker 发布，最新 |
| Compose 插件包名 | 不同 | `docker-compose-plugin`，和官方文档一致 |
| 适合 | 不在意版本、不想加软件源 | 跟着官方文档学习和部署（本教程） |

本教程用官方源，理由是：官方文档、报错信息、网上的新资料都以官方版本为准，你照着查资料时不会因为版本差异对不上。

**两个源只能选一个**。同时装 `docker.io` 和 `docker-ce` 会互相冲突。所以安装前先确认系统里没有装过别的 Docker：

```bash
apt list --installed 2>/dev/null | grep -E "^(docker|containerd|runc|podman)"
```

实测一台全新的 Ubuntu 26.04，这条命令**没有任何输出**，说明是干净的。如果你看到 `docker.io`、`containerd`、`runc`、`podman-docker` 之类的行，先按官方文档卸载它们：

```bash
sudo apt remove docker.io docker-compose docker-compose-v2 docker-doc podman-docker containerd runc
```

> 卸载不会删除 `/var/lib/docker` 里的镜像和容器数据。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 软件源（repository）是 apt 下载软件的地址。官方 apt 软件源就是 Docker 公司自己维护的下载地址 |
| 业务场景 | 公司几台服务器都按官方源装，版本统一，出问题照着官方文档查，不用先搞清楚“我这台是哪个版本” |
| 反例：什么时候不该用 | 服务器完全不能访问外网，又有现成的内网软件源只提供 `docker.io`，这时用内网源里的版本更省事，不必为了版本新去打通外网 |

## 2.3 安装：按官方文档一步一步来

官方安装分两大步：先把官方软件源加进 apt，再用 apt 安装。每条命令下面都写了它在做什么、执行后应该看到什么。

![官方源安装的 7 步：装工具、下载钥匙、写软件源、apt update、安装、查版本、跑 hello-world](images/ch02-install-steps.png)

### 第 1 步：更新软件列表，安装两个工具

```bash
sudo apt update
sudo apt install ca-certificates curl
```

- `ca-certificates`：证书，用来访问 `https://` 地址。
- `curl`：下载工具，下一步用它下载钥匙文件。

Ubuntu 26.04 一般已经装了这两个，输出里会说已经是最新版本，这是正常的。

### 第 2 步：下载 Docker 的钥匙文件

```bash
sudo install -m 0755 -d /etc/apt/keyrings
sudo curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
sudo chmod a+r /etc/apt/keyrings/docker.asc
ls -l /etc/apt/keyrings/docker.asc
```

```text
-rw-r--r-- 1 root root 3817 Dec 11 07:30 /etc/apt/keyrings/docker.asc
```

| 命令 | 作用 |
|---|---|
| `install -m 0755 -d /etc/apt/keyrings` | 建目录 `/etc/apt/keyrings`，权限 0755（所有人可读）。目录已存在也不会报错 |
| `curl -fsSL ... -o docker.asc` | 下载 Docker 的公钥。`-f` 出错时不保存错误页面，`-sS` 不显示进度但显示错误，`-L` 跟随跳转 |
| `chmod a+r` | 让所有用户都能读这个文件，apt 才能用它验证 |

这个文件是“钥匙”：apt 用它验证下载的软件包确实是 Docker 公司签名发布的，没有被人篡改。看到文件大小 3817 字节左右就说明下载成功了。

### 第 3 步：写入软件源地址

下面是**一整条命令**，从 `sudo tee` 到最后一行 `EOF`，整段复制粘贴后按回车：

```bash
sudo tee /etc/apt/sources.list.d/docker.sources <<EOF
Types: deb
URIs: https://download.docker.com/linux/ubuntu
Suites: $(. /etc/os-release && echo "${UBUNTU_CODENAME:-$VERSION_CODENAME}")
Components: stable
Architectures: $(dpkg --print-architecture)
Signed-By: /etc/apt/keyrings/docker.asc
EOF
```

`tee` 会把写进文件的内容同时显示出来。实测输出：

```text
Types: deb
URIs: https://download.docker.com/linux/ubuntu
Suites: resolute
Components: stable
Architectures: amd64
Signed-By: /etc/apt/keyrings/docker.asc
```

| 行 | 含义 |
|---|---|
| `URIs:` | 下载地址 |
| `Suites: resolute` | Ubuntu 26.04 的代号是 Resolute Raccoon，`$(...)` 自动从 `/etc/os-release` 里取出 `resolute` |
| `Components: stable` | 只用稳定版 |
| `Architectures: amd64` | `$(dpkg --print-architecture)` 自动填入 CPU 架构，普通 PC 和服务器是 `amd64` |
| `Signed-By:` | 用第 2 步下载的钥匙验证 |

**看结果时重点核对 `Suites: resolute` 这一行**。如果这里是空的，或者是别的代号，说明你的系统不是 Ubuntu 26.04。

### 第 4 步：让 apt 读取新的软件源

```bash
sudo apt update
```

实测输出：

```text
Hit:1 http://security.ubuntu.com/ubuntu resolute-security InRelease
Hit:2 http://archive.ubuntu.com/ubuntu resolute InRelease
Hit:3 http://archive.ubuntu.com/ubuntu resolute-updates InRelease
Hit:4 http://archive.ubuntu.com/ubuntu resolute-backports InRelease
Get:5 https://download.docker.com/linux/ubuntu resolute InRelease [32.5 kB]
Get:6 https://download.docker.com/linux/ubuntu resolute/stable amd64 Packages [43.2 kB]
Fetched 75.7 kB in 1s (86.6 kB/s)
Reading package lists...
Building dependency tree...
Reading state information...
19 packages can be upgraded. Run 'apt list --upgradable' to see them.
```

**看到带 `download.docker.com` 的 `Get:5`、`Get:6` 两行，就说明官方源加好了**。

可以看一下官方源里有哪些版本：

```bash
apt list --all-versions docker-ce
```

```text
Listing...
docker-ce/resolute 5:29.10.2-1~ubuntu.26.04~resolute amd64
docker-ce/resolute 5:29.10.1-1~ubuntu.26.04~resolute amd64
docker-ce/resolute 5:29.10.0-1~ubuntu.26.04~resolute amd64
```

最上面一行是最新版。版本号里的 `5:` 是 Debian 软件包的版本前缀，可以不管；`29.10.2` 才是 Docker 的版本。

### 第 5 步：安装 Docker

```bash
sudo apt install docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
```

apt 会先列出要装的包，问你是否继续，输入 `y` 回车。实测输出的开头部分：

```text
Installing:
  containerd.io         docker-ce      docker-compose-plugin
  docker-buildx-plugin  docker-ce-cli

Installing dependencies:
  apparmor                   libedit2                 libsystemd-shared
  ……（中间是依赖包列表，以及 Suggested packages、Recommended packages 两段建议安装的包）

Summary:
  Upgrading: 0, Installing: 45, Removing: 0, Not Upgrading: 19
  Download size: 104 MB
  Space needed: 413 MB / 89.1 GB available

Continue? [Y/n]
```

在一台最精简的 Ubuntu 上一共装了 45 个包、下载约 104 MB。桌面版或服务器版已经自带了其中很多依赖，你那里要装的包会少一些。

5 个包分别是什么，对照 2.1 节的图：

| 包 | 内容 |
|---|---|
| `docker-ce` | dockerd 守护进程（ce 是 Community Edition，社区版，免费） |
| `docker-ce-cli` | `docker` 客户端命令 |
| `containerd.io` | containerd 和 runc |
| `docker-buildx-plugin` | 构建镜像用的插件，第 13 章用 |
| `docker-compose-plugin` | `docker compose` 命令，第 18 章用 |

### 第 6 步：确认装好了

```bash
docker --version
docker compose version
docker buildx version
```

```text
Docker version 29.10.2, build 57d3ebd
Docker Compose version v5.8.1
github.com/docker/buildx v0.39.1 334b63fe2bb0f0e89a8fd067704a0d113f57ec25
```

再确认后台服务在运行（⚠️ 本段未实机验证）：

```bash
sudo systemctl status docker
```

在输出里找到 `Active: active (running)` 这一行就说明 dockerd 已经在运行。按 `q` 退出。

apt 安装时已经把 Docker 设成开机自动启动，不需要再做什么。可以用下面这条命令确认，输出 `enabled` 就对了（⚠️ 本段未实机验证）：

```bash
systemctl is-enabled docker
```

### 第 7 步：跑第一个容器

```bash
sudo docker run hello-world
```

```text
Unable to find image 'hello-world:latest' locally
latest: Pulling from library/hello-world
4f55086f7dd0: Pull complete
Digest: sha256:8c1bdbe92e92a6c632bd8ece95b3547a40c7607df1e44fd91f649a030a4abdd1
Status: Downloaded newer image for hello-world:latest

Hello from Docker!
This message shows that your installation appears to be working correctly.

To generate this message, Docker took the following steps:
 1. The Docker client contacted the Docker daemon.
 2. The Docker daemon pulled the "hello-world" image from the Docker Hub.
    (amd64)
 3. The Docker daemon created a new container from that image which runs the
    executable that produces the output you are currently reading.
 4. The Docker daemon streamed that output to the Docker client, which sent it
    to your terminal.
……（后面几行是推荐链接）
```

看到 `Hello from Docker!` 就说明安装成功了。

> 如果卡在 `Pulling from library/hello-world` 很久，最后报超时，是因为国内访问 Docker Hub 不稳定。先跳到第 3 章配置镜像加速，再回来执行这一步。

### 🔍 看结果

`hello-world` 输出里那 4 步，正好对应 2.1 节的图：

| 输出里的步骤 | 实际发生了什么 |
|---|---|
| 1. The Docker client contacted the Docker daemon | 你敲的 `docker` 客户端通过 `/var/run/docker.sock` 联系上了 dockerd |
| 2. The Docker daemon pulled the "hello-world" image | dockerd 发现本机没有这个镜像（`Unable to find image ... locally`），去 Docker Hub 下载 |
| 3. created a new container from that image | dockerd 交给 containerd 和 runc，用镜像创建了一个容器，运行里面的程序 |
| 4. streamed that output to the Docker client | 容器里程序的输出被送回客户端，显示在你的终端上 |

Docker Hub 是 Docker 官方的公共镜像仓库（registry，存放镜像的服务器），`docker run` 默认从这里下载镜像。第 3 章和第 5 章会再讲它。

### 改坏一处试试

**改法 1：跳过第 2 步，不下载钥匙。** 在一台新机器上只做第 3 步写地址，然后 `apt update`：

```text
Err:1 https://download.docker.com/linux/ubuntu resolute InRelease
  The following signatures couldn't be verified because the public key is not available: NO_PUBKEY 7EA0A9C3F273FCD8
Error: The repository 'https://download.docker.com/linux/ubuntu resolute InRelease' is not signed.
```

`NO_PUBKEY` 意思是“没有公钥”：apt 拿到了官方源的数据，但没法验证是不是 Docker 公司发布的，于是拒绝使用。回去执行第 2 步，再 `apt update` 就好了。

**改法 2：加完源不执行 `apt update`，直接安装。** 或者第 4 步报了错没注意到：

```text
Error: Package 'docker-ce' has no installation candidate
```

意思是“找不到可以安装的 docker-ce”。apt 只认识 `apt update` 时读到的软件列表，没更新就不知道官方源里有 `docker-ce`。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | Docker Engine = `docker` 客户端 + 后台的 dockerd 服务 + containerd + runc，客户端通过 `/var/run/docker.sock` 指挥 dockerd |
| 业务场景 | 新服务器到手，按本节 7 步装好，`hello-world` 能跑，就可以开始部署数据库和程序 |
| 反例：什么时候不该用 | 只是在 Windows 电脑上临时学习、不打算碰 Linux 服务器，装 Docker Desktop 更省事。本教程面向 Ubuntu，所以不讲 Docker Desktop |

## 2.4 不加 sudo 会怎样

上一节 `docker run` 前面加了 `sudo`。去掉试试：

```bash
docker ps
```

```text
permission denied while trying to connect to the docker API at unix:///var/run/docker.sock
```

这句话的意思是：**客户端没有权限连接 `/var/run/docker.sock`**。看一下这个文件的权限：

```bash
ls -l /var/run/docker.sock
```

```text
srw-rw---- 1 root docker 0 Dec 11 07:31 /var/run/docker.sock
```

| 部分 | 含义 |
|---|---|
| 开头的 `s` | 这是一个套接字文件 |
| `rw-rw----` | 属主可读写，属组可读写，其他人什么都不能做 |
| `root docker` | 属主是 root，属组是 docker |

所以只有两种人能用它：root（加 `sudo` 就是以 root 身份运行），以及 **docker 组里的用户**。

![docker 客户端通过 docker.sock 指挥 dockerd，只有 root 和 docker 组能读写这个文件](images/ch02-sock.png)

## 2.5 把自己加进 docker 用户组

### 💻 动手

安装时 apt 已经建好了 docker 组：

```bash
getent group docker
```

```text
docker:x:994:
```

最后一个冒号后面是空的，说明组里还没有人。把当前用户加进去：

```bash
sudo usermod -aG docker $USER
```

| 部分 | 含义 |
|---|---|
| `usermod` | 修改用户属性 |
| `-aG docker` | `-G` 设置附加组，`-a` 表示追加（append）。**`-a` 不能漏**，漏了会把你从其他组（包括 sudo 组）里移出来 |
| `$USER` | 当前登录的用户名，比如 `zhang` |

这条命令执行后没有输出。看一下效果：

```bash
id zhang
```

```text
uid=1001(zhang) gid=1001(zhang) groups=1001(zhang),27(sudo),994(docker)
```

`groups=` 里出现了 `994(docker)`，说明已经加进去了。你看到的 uid 和组号可能不同，只要有 `(docker)` 就对。

**但是现在马上敲 `docker ps` 还是会报 permission denied**。原因是：一个用户属于哪些组，是在登录那一刻确定的，已经打开的终端不会自动更新。让它生效有两种办法：

![usermod 加组后，已打开的终端不会更新，要重新登录或 newgrp](images/ch02-relogin.png)

| 办法 | 做法 | 效果范围 |
|---|---|---|
| 注销重新登录（推荐） | 桌面版点右上角注销再登录；ssh 登录的退出后重新连接 | 之后所有终端都生效 |
| 临时生效 | 在当前终端执行 `newgrp docker` | 只对这一个终端生效 |

重新登录后：

```bash
docker ps
```

```text
CONTAINER ID   IMAGE     COMMAND   CREATED   STATUS    PORTS     NAMES
```

只有表头、没有报错，就说明不用 `sudo` 也能用了。表头下面没有行，是因为现在没有正在运行的容器，第 4 章细讲这个表。

### 🔍 看结果

我们没有改 `/var/run/docker.sock` 的权限，只是让你成为了属组 docker 的成员，所以你有了读写权限。这是 Linux 管理权限的常规做法：**不改文件，改人所在的组**。

### 改坏一处试试

把用户加进组后，**不重新登录**，直接在原来的终端里敲 `docker ps`，还会看到和 2.4 节一样的报错：

```text
permission denied while trying to connect to the docker API at unix:///var/run/docker.sock
```

这时执行 `id`（不带用户名），会发现输出里还没有 `docker`。`id zhang` 查的是系统里记录的组，`id` 查的是当前这个终端的组，两个可能不一样。

### ⚠️ 安全提醒：docker 组等于 root 权限

能指挥 dockerd，就能让它启动一个容器，把宿主机的根目录 `/` 挂进容器里随便改。所以 **docker 组里的用户实际上相当于有 root 权限**。

| 做法 | 是否推荐 |
|---|---|
| 自己的学习机、只有你一个人用的服务器，把自己加进 docker 组 | 可以 |
| 多人共用的服务器，把所有开发人员都加进 docker 组 | 不推荐。只加真正负责部署的人 |
| 给一个网站程序的运行账号加 docker 组 | 不要这样做，网站被攻破就等于整台服务器被攻破 |

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | docker 组是能读写 `/var/run/docker.sock` 的用户组，组里的人敲 `docker` 不用加 `sudo` |
| 业务场景 | 你每天要在服务器上看日志、重启容器几十次，每次都输 `sudo` 和密码很烦，加进 docker 组后直接敲命令 |
| 反例：什么时候不该用 | 不能把权限分给不该有 root 权限的人。只偶尔用一下 Docker 的账号，继续用 `sudo docker ...` 更安全 |

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| `docker` 客户端 | 餐馆的点菜单，你在上面写要什么 |
| dockerd | 后厨，真正做菜的地方，一直开着 |
| `/var/run/docker.sock` | 厨房的传菜窗口，点菜单从这里递进去 |
| docker 用户组 | 允许往传菜窗口递单子的服务员名单，不在名单上的人递进去，后厨不接 |
| 官方 apt 软件源 + 钥匙文件 | 指定的供货商和他家的防伪标签，标签对不上的货不收 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `permission denied while trying to connect to the docker API at unix:///var/run/docker.sock` | 当前用户不在 docker 组里，或者加了组但还没重新登录 | 执行 2.5 节的 `usermod`，然后注销重新登录；临时可以先加 `sudo` |
| `apt update` 报 `NO_PUBKEY 7EA0A9C3F273FCD8` 和 `is not signed` | 没下载钥匙文件，或者钥匙文件路径和 `Signed-By:` 写的不一样 | 重新执行第 2 步，核对 `/etc/apt/keyrings/docker.asc` 存在 |
| `Error: Package 'docker-ce' has no installation candidate` | 加完软件源没有执行 `apt update`，或者 `apt update` 时官方源报错被忽略了 | 执行 `sudo apt update`，确认输出里有 `download.docker.com` 的 `Get` 行 |
| `failed to connect to the docker API at unix:///var/run/docker.sock; check if the path is correct and if the daemon is running` | 后台的 dockerd 没在运行（比如刚装完还没启动，或者启动失败） | `sudo systemctl start docker`，再用 `sudo systemctl status docker` 看状态（⚠️ 未实机验证） |
| 用 `usermod -G docker`（漏了 `-a`）后，`sudo` 用不了了 | `-G` 不带 `-a` 会把附加组整体替换成 docker，你被移出了 sudo 组 | 用其他有 sudo 权限的账号，或者进恢复模式，执行 `usermod -aG sudo 你的用户名` 加回去 |
| `sudo docker run hello-world` 卡在下载，最后超时 | 国内访问 Docker Hub 不稳定 | 看第 3 章，配置镜像加速或代理 |

## 🎯 动手练习

**练习 1：查清楚你装的是什么**

不看本章内容，用命令回答这三个问题：

1. 你装的 Docker 客户端和 Compose 插件分别是什么版本？
2. 你装的 `docker-ce` 软件包版本号是什么（带 `ubuntu.26.04~resolute` 的那种完整版本号）？
3. 你的软件源文件里，`Suites:` 是什么？

验收标准：三个问题都用命令查出了答案，版本号和本章实测值格式相同（数字可以不同）。

**练习 2：给另一个用户开通 docker 权限**

新建一个用户 `deploy`，让他不用 `sudo` 就能执行 `docker ps`。

验收标准：

- `id deploy` 的输出里有 `(docker)`；
- 用 `sudo -iu deploy` 切换成 deploy 用户后，执行 `docker ps` 只输出表头、不报 permission denied。

卡住了看文末参考答案。

## 📌 一句话总结

用官方 apt 源装 Docker，把自己加进 docker 组并重新登录，就能直接用 docker 命令。

## 下一章

国内经常连不上 Docker Hub，`docker run` 卡在下载。第 3 章配置镜像加速和代理，并学会判断配置到底有没有生效。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：客户端版本用 `docker` 自己的命令查；软件包版本用 apt/dpkg 查；软件源内容直接看文件。

```bash
docker --version
docker compose version
dpkg -l docker-ce | tail -1
grep Suites /etc/apt/sources.list.d/docker.sources
```

实测输出：

```text
Docker version 29.10.2, build 57d3ebd
Docker Compose version v5.8.1
ii  docker-ce             5:29.10.2-1~ubuntu.26.04~resolute amd64        Docker: the open-
Suites: resolute
```

`dpkg -l` 那一行开头的 `ii` 表示“要求安装、已经安装”，是正常状态。

### 练习 2

思路：先建用户，再用 `usermod -aG` 加进 docker 组。`sudo -iu deploy` 相当于以 deploy 身份重新登录，所以组会立刻生效。

```bash
sudo adduser deploy
sudo usermod -aG docker deploy
id deploy
sudo -iu deploy
docker ps
exit
```

`adduser` 会让你设置密码、填写姓名等信息，姓名那几项直接回车跳过即可。`id deploy` 的输出里有 `(docker)`，`docker ps` 只显示表头（⚠️ `sudo -iu` 这一步在实测环境里无法执行，未实机验证；用 deploy 的身份连接 docker.sock 已实测）：

```text
CONTAINER ID   IMAGE     COMMAND   CREATED   STATUS    PORTS     NAMES
```

`exit` 回到你自己的用户。
