# 第 3 章 镜像拉不下来怎么办：镜像加速和代理设置

## 这一章解决什么问题

在国内执行 `docker pull` 或 `docker run`，经常卡在 `Pulling from library/...` 不动，几十秒后报超时。原因是镜像默认从 Docker Hub 下载，而国内访问 Docker Hub 很不稳定。

解决办法有两种：让 Docker 先去国内的**镜像加速地址**下载，或者让 Docker 通过**代理**去访问 Docker Hub。这两种配置都很短，难点在于：配置写错了 Docker 起不来；配置没生效时 Docker 又不会报错，只是悄悄变慢。这一章除了教你怎么配，更要教你**怎么确认配置真的生效了**。

## 开始之前

- 上一章你已经装好了 Docker Engine，知道 `docker` 客户端把请求交给后台的 dockerd，下载镜像是 dockerd 做的。
- 本章要改 `/etc/docker/daemon.json`，需要 `sudo`。
- 本章用到的文本编辑器是 `nano`（Ubuntu 自带）。不熟悉的话，记住三个键：`Ctrl + O` 回车是保存，`Ctrl + X` 是退出，方向键移动光标。

本章有 3 个新概念：**镜像仓库与加速地址（registry-mirrors）**、**dockerd 的代理**、**容器里的代理**。

> 💡 本章的输出是实测的。实测机器在国外，国内的加速地址连不上，正好用来演示“加速地址失效时会发生什么”。重启 Docker 用的 `systemctl` 命令在实测环境里无法执行（⚠️ 未实机验证），重启后的效果是实测的。

---

## 3.1 镜像从哪里来

### 镜像仓库

第 2 章的 `hello-world` 是从 **Docker Hub** 下载的。Docker Hub 是 Docker 公司运营的公共镜像仓库（registry，指专门存放镜像、供人下载的服务器），nginx、MySQL、Ubuntu 这些官方镜像都在上面。

你写 `docker pull nginx:1.30`，Docker 会自动补全成完整地址：

```text
docker.io/library/nginx:1.30
```

| 部分 | 含义 |
|---|---|
| `docker.io` | 仓库地址，就是 Docker Hub |
| `library` | 官方镜像都放在 `library` 下面 |
| `nginx:1.30` | 镜像名和标签（第 5 章细讲） |

镜像名前面不写仓库地址时，默认就是 `docker.io`。有些镜像不在 Docker Hub 上，比如第 12 章的 SQL Server 在微软自己的仓库 `mcr.microsoft.com` 上，这时镜像名里必须写出仓库地址。

### 加速地址是什么

镜像加速地址（registry mirror）是一台**缓存了 Docker Hub 镜像的服务器**，通常架在国内。配置以后，dockerd 下载 Docker Hub 上的镜像时，会先去加速地址拿。

### 🖼 图解

![配置加速地址后，dockerd 先试加速地址，连不上再自动退回 Docker Hub](images/ch03-mirror-flow.png)

这张图里最关键的是最后一步：**加速地址连不上时，dockerd 不会报错，而是自动退回 Docker Hub**。这个设计让配置写错了也不至于完全不能用，但也带来一个麻烦：你会以为加速已经生效了。

> ⚠️ 加速地址只对 Docker Hub 上的镜像起作用。`mcr.microsoft.com`、`ghcr.io` 等其他仓库的镜像不走加速地址。

## 3.2 配置加速地址

![配置加速地址的五步：准备地址、编辑 daemon.json、检查、重启、确认](images/ch03-config-flow.png)

### 第 1 步：准备一个加速地址

国内能用的加速地址变化很快。近几年，好几家知名的公共加速地址已经停止服务（比如 `registry.docker-cn.com`、`hub-mirror.c.163.com`），新的地址也可能随时变化。所以本章不保证某个地址一定可用，你需要自己准备：

| 来源 | 说明 |
|---|---|
| 云服务商 | 阿里云、腾讯云、华为云等在控制台的“容器镜像服务”里提供加速地址。⚠️ 是否对云服务器以外的机器开放，以服务商当前说明为准 |
| 公司内部 | 很多公司自己搭了镜像仓库或加速服务，问运维要地址 |
| 公开的加速服务 | 搜索“Docker 镜像加速”能找到，但随时可能失效，用之前先按 3.3 节测试 |

拿到的地址一般长这样：`https://xxxx.mirror.aliyuncs.com`、`https://docker.m.daocloud.io`。下面用 `https://docker.m.daocloud.io` 作为例子演示写法，你换成自己的地址。

### 第 2 步：编辑 daemon.json

dockerd 的配置文件是 `/etc/docker/daemon.json`。刚装好的 Docker **没有这个文件**，要自己创建：

```bash
ls -l /etc/docker
```

```text
total 0
```

目录是空的。用 nano 创建文件：

```bash
sudo nano /etc/docker/daemon.json
```

输入下面的内容，保存退出：

```json
{
  "registry-mirrors": ["https://docker.m.daocloud.io"]
}
```

写法要点：

| 要点 | 说明 |
|---|---|
| 整个文件是一个 JSON 对象 | 外面一对 `{ }` |
| `registry-mirrors` 是一个列表 | 用 `[ ]`，可以写多个地址，用逗号隔开，按顺序尝试 |
| 地址必须带 `https://` | 不带会让 Docker 起不来，见“改坏一处” |
| 最后一项后面不能有逗号 | JSON 不允许多余的逗号 |

### 第 3 步：检查文件写对没有

改完先别急着重启，用 dockerd 自带的检查功能看一下：

```bash
sudo dockerd --validate --config-file /etc/docker/daemon.json
```

```text
configuration OK
```

看到 `configuration OK` 再进行下一步。

### 第 4 步：重启 Docker，让配置生效

daemon.json 是 dockerd 启动时读的，改完必须重启（⚠️ 本段未实机验证）：

```bash
sudo systemctl restart docker
```

没有输出就是成功。重启 Docker 会停掉所有正在运行的容器；没设重启策略的容器不会自己恢复，要手工 `docker start`（第 21 章讲怎么让它们自动回来）。所以在正式服务器上要挑合适的时间做。

### 第 5 步：确认配置被读进去了

```bash
docker info | grep -A2 'Registry Mirrors'
```

```text
 Registry Mirrors:
  https://docker.m.daocloud.io/
 Live Restore Enabled: false
```

`Registry Mirrors:` 下面出现了你的地址，说明 dockerd 已经读到配置。第三行 `Live Restore Enabled` 是下一项配置，和加速无关。

### 改坏一处试试

**改法 1：最后多一个逗号。**

```json
{
  "registry-mirrors": ["https://docker.m.daocloud.io"],
}
```

```bash
sudo dockerd --validate --config-file /etc/docker/daemon.json
```

```text
unable to configure the Docker daemon with file /etc/docker/daemon.json: invalid JSON: invalid character '}' looking for beginning of object key string
```

如果没检查就直接重启，**Docker 会起不来**，所有容器都跟着停掉。用 `sudo systemctl status docker` 能看到启动失败；用 `sudo journalctl -u docker -n 20` 能看到上面这条错误信息（⚠️ 这两条命令未实机验证，错误信息本身是实测的）。

**改法 2：地址漏写 `https://`。**

```json
{
  "registry-mirrors": ["docker.m.daocloud.io"]
}
```

```text
unable to configure the Docker daemon with file /etc/docker/daemon.json: merged configuration validation from file and command line flags failed: invalid mirror: no scheme specified for "docker.m.daocloud.io": must use either 'https://' or 'http://'
```

报错说得很清楚：没有写协议（scheme），必须用 `https://` 或 `http://`。

**改法 3：地址写成一个不存在的域名。**

```json
{
  "registry-mirrors": ["https://mirror.invalid.example"]
}
```

```text
configuration OK
```

检查通过了，重启也正常，`docker pull` 也能成功下载。**这就是最容易被骗的地方**：检查只看格式，不看地址能不能用；地址不能用时，dockerd 默默退回了 Docker Hub。下一节教你怎么发现这种情况。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 加速地址是国内缓存 Docker Hub 镜像的服务器，配在 daemon.json 的 `registry-mirrors` 里，dockerd 下载时先去那里拿 |
| 业务场景 | 公司服务器在国内，每次部署要下载 MySQL、nginx 镜像，配上公司或云服务商的加速地址，从几分钟超时变成十几秒下完 |
| 反例：什么时候不该用 | 服务器在国外或者访问 Docker Hub 本来就快，不用配；用的镜像不在 Docker Hub 上（比如 SQL Server），配了也没用，要用代理或者在能下载的机器上导出（第 5 章） |

## 3.3 确认加速真的生效了

`docker info` 只能证明“配置读进去了”，不能证明“加速地址能用”。要确认后者，看两样东西：**下载用了多久**，以及 **dockerd 的日志里有没有退回 Docker Hub**。

### 💻 动手

先删掉本地的镜像，再计时下载：

```bash
docker rmi alpine:3.24
time docker pull alpine:3.24
```

（如果你本机还没下载过 alpine:3.24，第一条会报 `No such image`，忽略即可。）

实测（加速地址 `docker.m.daocloud.io` 在实测机器上连不上）：

```text
3.24: Pulling from library/alpine
881fc932939e: Pull complete
Digest: sha256:f59abe656b692d901e184be3445e084786602108599d2a51d229c0f5a48c71bf
Status: Downloaded newer image for alpine:3.24
docker.io/library/alpine:3.24

real	0m45.870s
```

一个 3 MB 多的镜像用了 45 秒，明显不对。去 dockerd 的日志里找原因（⚠️ `journalctl` 命令未实机验证，日志内容是实测的）：

```bash
sudo journalctl -u docker --since "5 min ago" | grep "trying next host"
```

```text
level=info msg="trying next host" error="failed to do request: Head \"https://docker.m.daocloud.io/v2/library/alpine/manifests/3.24?ns=docker.io\": net/http: TLS handshake timeout" host=docker.m.daocloud.io
```

### 🔍 看结果

| 日志里的内容 | 含义 |
|---|---|
| `trying next host` | 这个地址不行，换下一个。列表里的加速地址都试完了，最后一个是 Docker Hub |
| `host=docker.m.daocloud.io` | 失败的是哪个加速地址 |
| `TLS handshake timeout` | 连接超时，说明这个地址从你的机器上连不上 |

换成一个在实测机器上能连上的加速地址 `https://docker.1ms.run`，同样操作：

```text
real	0m6.709s
```

日志里没有 `trying next host`，说明是从加速地址下载的。

**判断方法总结**：

| 现象 | 结论 |
|---|---|
| `docker info` 里没有 `Registry Mirrors` | 配置没读进去：文件路径不对，或者改完没重启 |
| 有 `Registry Mirrors`，日志里有 `trying next host` | 加速地址连不上，退回了 Docker Hub，换一个地址 |
| 有 `Registry Mirrors`，日志里没有 `trying next host`，下载很快 | 加速生效了 |

![判断加速是否生效：先看 docker info，再看下载时间和日志](images/ch03-mirror-check.png)

## 3.4 dockerd 的代理

如果你有能访问外网的代理（公司的出口代理，或者你自己电脑上的代理软件），可以让 dockerd 通过代理直接访问 Docker Hub。这样不依赖加速地址，而且 `mcr.microsoft.com` 等其他仓库也能用。

### 🖼 图解

![代理要设在两个地方：dockerd 的代理管下载镜像，容器里的代理管容器里的程序上网](images/ch03-proxy-two-places.png)

很多人配了代理以后发现“镜像能下载了，构建镜像时 apt 还是连不上”，就是因为没分清这两个地方。本节先讲左边，下一节讲右边。

### 💻 动手

假设代理地址是 `http://127.0.0.1:7890`（你换成自己的；代理在局域网另一台机器上就写那台机器的 IP）。编辑 daemon.json：

```bash
sudo nano /etc/docker/daemon.json
```

```json
{
  "proxies": {
    "http-proxy": "http://127.0.0.1:7890",
    "https-proxy": "http://127.0.0.1:7890",
    "no-proxy": "localhost,127.0.0.1,192.168.0.0/16"
  }
}
```

| 项 | 含义 |
|---|---|
| `http-proxy` | 访问 `http://` 地址时用的代理 |
| `https-proxy` | 访问 `https://` 地址时用的代理。Docker Hub 是 https，所以这一项最重要。注意值通常还是 `http://...` 开头，这是指“和代理之间用 http 协议”，大多数代理软件都是这样 |
| `no-proxy` | 这些地址不走代理，直接连。写上本机和公司内网网段，访问内网的镜像仓库就不会绕到代理上 |

如果你已经配了 `registry-mirrors`，两项可以写在同一个文件里，用逗号隔开：

```json
{
  "registry-mirrors": ["https://docker.m.daocloud.io"],
  "proxies": {
    "http-proxy": "http://127.0.0.1:7890",
    "https-proxy": "http://127.0.0.1:7890",
    "no-proxy": "localhost,127.0.0.1,192.168.0.0/16"
  }
}
```

检查、重启、确认（重启命令 ⚠️ 未实机验证）：

```bash
sudo dockerd --validate --config-file /etc/docker/daemon.json
sudo systemctl restart docker
docker info | grep -E 'HTTP Proxy|HTTPS Proxy|No Proxy'
```

```text
configuration OK
 HTTP Proxy: http://127.0.0.1:7890
 HTTPS Proxy: http://127.0.0.1:7890
 No Proxy: localhost,127.0.0.1,192.168.0.0/16
```

然后删掉本地的 alpine，再下载一次（本地已有的镜像不会重新下载，也就看不出有没有走代理）：

```bash
docker rmi alpine:3.24
docker pull alpine:3.24
```

```text
Untagged: alpine:3.24
Deleted: sha256:f59abe656b692d901e184be3445e084786602108599d2a51d229c0f5a48c71bf
3.24: Pulling from library/alpine
881fc932939e: Pull complete
Digest: sha256:f59abe656b692d901e184be3445e084786602108599d2a51d229c0f5a48c71bf
Status: Downloaded newer image for alpine:3.24
docker.io/library/alpine:3.24
```

### 🔍 看结果

实测时在代理程序上记下了 dockerd 发来的每个连接请求：

```text
CONNECT auth.docker.io:443 HTTP/1.1
CONNECT docker-images-prod.s3.dualstack.us-east-1.amazonaws.com:443 HTTP/1.1
CONNECT registry-1.docker.io:443 HTTP/1.1
```

可以看到下载一个镜像要访问三个地址：`auth.docker.io`（登录认证）、`registry-1.docker.io`（查镜像信息）、Amazon 的存储服务器（下载镜像文件本体）。它们都走了代理。这也解释了为什么有时“能打开 Docker Hub 网页但下载不了镜像”：下载要访问的不止一个地址。

![dockerd 通过代理访问 auth.docker.io、registry-1.docker.io 和 Amazon S3 三个地址](images/ch03-proxy-hosts.png)

### 改坏一处试试

**把代理程序关掉**（或者端口写错），再下载：

```text
Error response from daemon: failed to resolve reference "docker.io/library/alpine:3.24": failed to do request: Head "https://registry-1.docker.io/v2/library/alpine/manifests/3.24": proxyconnect tcp: dial tcp 127.0.0.1:7890: connect: connection refused
```

`proxyconnect` 开头的错误都是“连不上代理”，和 Docker Hub 无关。看到它就去检查代理程序有没有在运行、地址端口写对没有。

注意和加速地址的区别：**加速地址失败会自动退回 Docker Hub，代理失败直接报错**。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | dockerd 的代理写在 daemon.json 的 `proxies` 里，dockerd 下载镜像时通过它访问外网 |
| 业务场景 | 公司服务器只能通过出口代理上网，要下载 Docker Hub 和微软仓库的镜像，在 daemon.json 里配上公司代理 |
| 反例：什么时候不该用 | 有可用的加速地址、只用 Docker Hub 镜像时，加速地址更简单；代理只是临时用一下，下完记得删掉配置，否则代理一关所有下载都报 `proxyconnect` |

## 3.5 容器里的代理

dockerd 的代理**只管 dockerd 自己**。容器里的程序上网，不会经过它：

```bash
docker run --rm alpine:3.24 sh -c 'env | grep -i proxy; echo [没有输出就是容器里没有代理]'
```

```text
[没有输出就是容器里没有代理]
```

所以如果容器里要 `apt install`、`curl` 外网地址，或者第 13 章以后构建镜像时要下载依赖，而你的网络必须走代理，就要另外配置。

### 💻 动手

这个配置写在**你自己的**客户端配置文件 `~/.docker/config.json` 里（不用 sudo）：

```bash
mkdir -p ~/.docker
nano ~/.docker/config.json
```

```json
{
  "proxies": {
    "default": {
      "httpProxy": "http://192.168.1.10:7890",
      "httpsProxy": "http://192.168.1.10:7890",
      "noProxy": "localhost,127.0.0.1"
    }
  }
}
```

注意这里的键名和 daemon.json 不一样：是 `httpProxy`（驼峰写法），外面还多一层 `default`。

这里的地址**不能写 `127.0.0.1`**。容器里的 `127.0.0.1` 指的是容器自己，不是你的 Ubuntu（第 6 章会细讲）。代理在 Ubuntu 本机上时，要写 Ubuntu 的局域网 IP，并且代理软件要允许局域网连接；代理在另一台机器上就写那台机器的 IP。上面例子里的 `192.168.1.10` 是代理所在机器的 IP。

不用重启 Docker，新启动的容器直接生效：

```bash
docker run --rm alpine:3.24 sh -c 'env | grep -i proxy | sort'
```

```text
HTTPS_PROXY=http://192.168.1.10:7890
HTTP_PROXY=http://192.168.1.10:7890
NO_PROXY=localhost,127.0.0.1
http_proxy=http://192.168.1.10:7890
https_proxy=http://192.168.1.10:7890
no_proxy=localhost,127.0.0.1
```

### 🔍 看结果

Docker 的做法很简单：启动容器时，把代理地址作为**环境变量**（第 9 章细讲）塞进容器。大小写两套都塞，因为有的程序认大写、有的认小写。容器里的 apt、curl、pip、npm 等工具都会读这些变量。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `~/.docker/config.json` 里的 `proxies` 会在启动容器和构建镜像时，自动给容器加上代理环境变量 |
| 业务场景 | 第 15 章构建 Spring Boot 镜像时，Gradle 要从国外下载依赖，公司网络只能走代理，配上这一项构建就能顺利进行 |
| 反例：什么时候不该用 | 正式运行的程序容器一般不需要上外网，给它们也加上代理反而可能让它访问内网数据库时绕到代理上。临时构建完，可以把这一段删掉 |

## 3.6 实在拉不下来：换个思路

加速地址和代理都没有时，还有一个办法：在一台能下载的机器上把镜像**导出成文件**，拷贝过去再**导入**。命令是 `docker save` 和 `docker load`，第 5 章讲镜像管理时会实际操作。

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| Docker Hub | 远在外地的总仓库 |
| 镜像加速地址 | 本地的分销点，有货就直接拿，没货它也不告诉你，你只能自己再跑一趟总仓库（所以会变慢） |
| dockerd 的代理 | 帮仓库管理员跑腿去总仓库进货的快递员，只管进货 |
| 容器里的代理 | 发给每个员工的出门通行证，只有拿着它的员工自己出门办事才用得上 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 改完 daemon.json 重启 Docker，Docker 起不来，所有容器都停了 | 文件格式错误，常见的是多了逗号、少了引号、用了中文引号 | 先用 `sudo dockerd --validate --config-file /etc/docker/daemon.json` 检查，改对后再重启 |
| `invalid mirror: no scheme specified` | 加速地址漏写了 `https://` | 地址写完整，比如 `https://docker.m.daocloud.io` |
| 配了加速地址，`docker info` 也有显示，但下载还是很慢 | 加速地址连不上，dockerd 默默退回了 Docker Hub | 看日志里有没有 `trying next host`，换一个能用的地址 |
| 改了 daemon.json，`docker info` 里看不到新配置 | 改完没有重启 Docker，或者文件放错了位置（必须是 `/etc/docker/daemon.json`） | `sudo systemctl restart docker`，再用 `docker info` 确认 |
| `proxyconnect tcp: dial tcp 127.0.0.1:7890: connect: connection refused` | 代理程序没运行，或者地址、端口写错了 | 检查代理程序；不用代理了就把 `proxies` 那段删掉并重启 |
| 镜像能下载了，但容器里或构建镜像时 `apt update` 还是连不上 | 只配了 dockerd 的代理，没配容器里的代理 | 按 3.5 节配置 `~/.docker/config.json` |
| 配了容器代理，容器里还是连不上，代理地址写的是 `127.0.0.1` | 容器里的 `127.0.0.1` 是容器自己 | 改成代理所在机器的局域网 IP |

## 🎯 动手练习

**练习 1：用两个加速地址**

在 daemon.json 里配置两个加速地址（第一个故意写一个不存在的地址 `https://mirror.invalid.example`，第二个写你能用的地址）。

验收标准：

- `dockerd --validate` 输出 `configuration OK`；
- `docker info` 的 `Registry Mirrors:` 下面显示两个地址，顺序和你写的一样；
- 删掉 `alpine:3.24` 后重新下载能成功，并且在日志里能看到第一个地址的 `trying next host`。

**练习 2：恢复原状**

把本章所有配置撤掉，让 Docker 回到刚安装时的状态。

验收标准：

- `docker info | grep -E 'Registry Mirrors|HTTP Proxy'` 没有任何输出；
- `docker run --rm alpine:3.24 env | grep -i proxy` 没有任何输出；
- `docker run --rm hello-world` 仍然能正常运行。

卡住了看文末参考答案。

## 📌 一句话总结

加速和代理写在 daemon.json，改前检查、改后重启，再看日志确认真的生效。

## 下一章

镜像能下载了，第 4 章正式开始用容器：启动、查看、停止、删除，并弄清容器停了以后去了哪里。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：`registry-mirrors` 是列表，按顺序尝试，第一个失败就试第二个，日志里会留下第一个失败的记录。

```bash
sudo nano /etc/docker/daemon.json
```

```json
{
  "registry-mirrors": [
    "https://mirror.invalid.example",
    "https://docker.m.daocloud.io"
  ]
}
```

第二个地址换成你能用的。然后：

```bash
sudo dockerd --validate --config-file /etc/docker/daemon.json
sudo systemctl restart docker
docker info | grep -A3 'Registry Mirrors'
docker rmi alpine:3.24
docker pull alpine:3.24
sudo journalctl -u docker --since "5 min ago" | grep "trying next host"
```

`docker info` 的输出：

```text
 Registry Mirrors:
  https://mirror.invalid.example/
  https://docker.m.daocloud.io/
 Live Restore Enabled: false
```

日志里第一个地址的失败记录（实测）：

```text
level=info msg="trying next host" error="failed to do request: Head \"https://mirror.invalid.example/v2/library/alpine/manifests/3.24?ns=docker.io\": dial tcp: lookup mirror.invalid.example on 8.8.8.8:53: no such host" host=mirror.invalid.example
```

`no such host` 表示域名不存在。`on 8.8.8.8:53` 是实测机器用的 DNS 服务器，你那里会显示你的 DNS 地址。

### 练习 2

思路：daemon.json 是 dockerd 的配置，删掉后要重启；`~/.docker/config.json` 是客户端配置，删掉代理那段后对新容器立刻生效。

```bash
sudo rm /etc/docker/daemon.json
sudo systemctl restart docker
rm ~/.docker/config.json
docker info | grep -E 'Registry Mirrors|HTTP Proxy'
docker run --rm alpine:3.24 env | grep -i proxy
docker run --rm hello-world
```

前两条 `grep` 没有任何输出，`hello-world` 正常输出 `Hello from Docker!`。

> 如果 `~/.docker/config.json` 里除了 `proxies` 还有别的内容（比如执行过 `docker login` 登录镜像仓库后，这里会保存登录信息），不要删整个文件，只删掉 `"proxies": {...}` 那一段。
