# 第 6 章 端口映射：让浏览器访问容器里的网站

## 这一章解决什么问题

第 4 章启动的 nginx 容器明明是 `Up` 状态，`docker ps` 也显示 `80/tcp`，可是在浏览器里打开 `http://localhost` 什么都没有。

原因是容器有自己独立的网络（和第 1 章隔离进程列表、主机名是同一个原理），容器里的 80 端口只在容器里面有效。要让外面的浏览器访问到它，得在你的 Ubuntu 上开一个端口，把访问转给容器。这件事叫端口映射。本章讲清楚映射的写法、两边的端口号各是什么意思、端口冲突了怎么办，以及怎样只让本机访问。

## 开始之前

- 上一章你已经会下载和管理镜像，本机有 `nginx:1.30`。
- 你会用 `docker run -d --name` 启动后台容器，会用 `docker rm -f` 删除。
- 本章要用 `curl` 访问网页（第 2 章安装 Docker 时已经装了）。桌面版 Ubuntu 也可以直接用 Firefox 打开地址。
- 本章命令在哪个目录执行都可以。

本章有 3 个新概念：**端口映射（-p）**、**主机端口和容器端口**、**监听地址（只让本机访问）**。

> 💡 本章输出是实测的。示例里服务器的局域网 IP 写成 `192.168.1.50`，你换成自己服务器的 IP（用 `hostname -I` 查）。

---

## 6.1 先说端口

端口（port）是一台机器上区分不同网络程序的编号，范围是 1 到 65535。一台机器的 IP 地址好比一栋楼的地址，端口就是楼里的门牌号：网页服务器一般在 80 号门（https 是 443），MySQL 在 3306，SQL Server 在 1433。

浏览器地址 `http://192.168.1.50:8080` 的意思是：去 192.168.1.50 这台机器，敲 8080 号门。不写端口时，http 默认就是 80。

## 6.2 端口映射

### 🖼 图解

![浏览器访问宿主机 8080 端口，Docker 把请求转给容器 web 的 80 端口](images/ch06-port-map.png)

### 💻 动手

```bash
docker run -d --name web -p 8080:80 nginx:1.30
docker ps
```

```text
CONTAINER ID   IMAGE        COMMAND                  CREATED        STATUS                  PORTS                                     NAMES
8777a63c3461   nginx:1.30   "/docker-entrypoint.…"   1 second ago   Up Less than a second   0.0.0.0:8080->80/tcp, [::]:8080->80/tcp   web
```

用 `curl` 访问：

```bash
curl http://localhost:8080
```

```text
<!DOCTYPE html>
<html>
<head>
<title>Welcome to nginx!</title>
<style>
html { color-scheme: light dark; }
body { width: 35em; margin: 0 auto;
font-family: Tahoma, Verdana, Arial, sans-serif; }
……（后面是网页的其余部分）
```

在浏览器里打开 `http://localhost:8080`（在服务器本机）或 `http://192.168.1.50:8080`（在局域网里的另一台电脑）：

![浏览器打开 http://localhost:8080，显示 Welcome to nginx! 页面](images/ch06-browser-nginx.png)

### 🔍 看结果

`-p 8080:80` 的格式是 **`-p 主机端口:容器端口`**：

| 部分 | 含义 |
|---|---|
| `8080`（左边） | 在你的 Ubuntu 上开的端口，浏览器访问的就是它。可以自己选，只要没被占用 |
| `80`（右边） | 容器里的程序在用的端口。**由镜像里的程序决定，不能随便写**。nginx 镜像用的是 80 |

`docker ps` 的 PORTS 列现在变成了：

```text
0.0.0.0:8080->80/tcp, [::]:8080->80/tcp
```

| 部分 | 含义 |
|---|---|
| `0.0.0.0:8080` | 在本机所有 IPv4 地址的 8080 端口上接收访问 |
| `[::]:8080` | 在本机所有 IPv6 地址的 8080 端口上接收访问 |
| `->80/tcp` | 转给容器的 80 端口，协议是 TCP |

对比第 4 章不加 `-p` 时，PORTS 列只有 `80/tcp`，前面没有箭头，说明那时没有任何主机端口转到它。

用 `docker port` 也能看映射关系：

```bash
docker port web
```

```text
80/tcp -> 0.0.0.0:8080
80/tcp -> [::]:8080
```

再用 `-I` 只看响应头：

```bash
curl -I http://localhost:8080
```

```text
HTTP/1.1 200 OK
Server: nginx/1.30.9
Date: Fri, 11 Dec 2026 07:33:03 GMT
Content-Type: text/html
Content-Length: 896
Last-Modified: Tue, 07 Apr 2026 11:37:12 GMT
Connection: keep-alive
ETag: "69d4ec68-380"
Accept-Ranges: bytes
```

`HTTP/1.1 200 OK` 表示访问成功，`Server: nginx/1.30.9` 说明回答你的正是容器里的 nginx 1.30.9。以后检查一个网站是否正常，用 `curl -I` 看第一行是最快的办法。

### 停掉容器，端口也就关了

```bash
docker stop web
curl http://localhost:8080
```

```text
web
curl: (7) Failed to connect to localhost:8080 after 0 ms: Could not connect to server
```

`Could not connect to server` 表示 8080 端口上没有程序在等待访问。容器停止后，Docker 就不再占用这个端口。

```bash
docker rm web
```

### 改坏一处试试：容器端口写错

把右边写成 8080（nginx 在容器里并没有用 8080）：

```bash
docker run -d --name web3 -p 80:8080 nginx:1.30
curl http://localhost:80
```

```text
2b60638518670a146ac07ce686dc7a832658e2102ba66c2e6edff5619765d0e3
curl: (56) Recv failure: Connection reset by peer
```

容器启动成功，`docker ps` 里也是 Up，但访问时连接被重置了。Docker 把请求转到了容器的 8080 端口，那里没有程序，连接就断了。

**规律**：`docker ps` 是 Up、端口映射也有，但访问报 `Connection reset by peer`，八成是右边的容器端口写错了。容器里的程序用哪个端口，看镜像的说明文档，或者看 `docker ps` 里不带箭头的那个端口（`docker run` 不加 `-p` 时显示的 `80/tcp`）。

![-p 80:8080 把访问转到容器的 8080，那里没有程序，所以连接被重置](images/ch06-wrong-port.png)

```bash
docker rm -f web3
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 端口映射是在宿主机上开一个端口，把访问它的请求转给容器里的某个端口，写法是 `-p 主机端口:容器端口` |
| 业务场景 | 价格查询网站在容器里用 80 端口，服务器上 80 已经被别的网站占了，就映射成 `-p 8081:80`，同事访问 `http://服务器IP:8081` |
| 反例：什么时候不该用 | 只给其他容器访问的服务（比如只给后端程序用的数据库）不需要映射到宿主机，映射了反而多开一个对外的口子。容器之间互相访问的方法在第 10 章 |

## 6.3 主机端口不能重复

### 💻 动手

上一节已经删掉了 web。先重新启动它，让它占用 8080，再启动一个也用 8080 的 web2：

```bash
docker run -d --name web -p 8080:80 nginx:1.30
docker run -d --name web2 -p 8080:80 nginx:1.30
```

```text
5d0e8c1f3a7b29e6c4f80d1b7a2e9c3f6b5d4a8e0c7f1b2d3e9a6c4f8b0d7e12
docker: Error response from daemon: failed to set up container networking: driver failed programming external connectivity on endpoint web2 (33aa035fbeceb2edfd73f367a9ec1a0efb00dbaceff52e23d6f46984e1083210): Bind for :::8080 failed: port is already allocated
```

`port is already allocated`：这个端口已经分给别的容器了。

注意：**报错了，但容器 web2 已经创建出来了**，只是没能启动。直接改端口再运行，会因为重名报 Conflict。要先删掉它：

```bash
docker rm web2
docker run -d --name web2 -p 8081:80 nginx:1.30
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8081
```

```text
web2
94d54cdf266f58b853e5f10254f7c9a23dba263608e7a20dcd991e8603c98583
200
```

`-s -o /dev/null -w '%{http_code}\n'` 的意思是：不显示进度、不显示网页内容，只打印 HTTP 状态码。200 就是成功。

### 🔍 看结果

两个容器里都是 nginx，都用**容器里的 80 端口**，这没有任何问题，因为每个容器有自己的网络。冲突的只会是**主机端口**，因为它们都在同一台 Ubuntu 上。

![两个容器都用容器里的 80 端口，主机端口必须不同](images/ch06-two-containers.png)

| | 主机端口（左） | 容器端口（右） |
|---|---|---|
| 在哪里 | 你的 Ubuntu 上 | 每个容器自己的网络里 |
| 能不能重复 | 不能，一个端口只能给一个容器 | 能，每个容器都可以用 80 |
| 由谁决定 | 你自己选 | 镜像里的程序 |

### 端口被 Docker 以外的程序占了

如果主机端口被 Ubuntu 上的其他程序（比如直接安装的 nginx、Apache）占用，报错不一样：

```text
docker: Error response from daemon: failed to set up container networking: driver failed programming external connectivity on endpoint web4 (c0bc259ab45d7510b0575926ed589fe1f2b7d26e0fd3fbabe29b34249e75496a): failed to bind host port 0.0.0.0:9000/tcp: address already in use
```

这是实测时先在 9000 端口启动了一个 Python 网页服务，再让容器映射 9000 得到的。`address already in use` 说明是别的程序占着。查是谁占的：

```bash
sudo ss -ltnp | grep ':9000'
```

`ss -ltnp` 列出所有正在监听的 TCP 端口和对应的程序，最后一列就是程序名和进程号（⚠️ 这条命令的输出未实机验证）。

### 让 Docker 随机分配主机端口

不想自己挑端口时，用大写 `-P`：

```bash
docker run -d --name rnd -P nginx:1.30
docker port rnd
```

```text
14cbc4b9dea2dfea3cc91676f47e3e1984ac2b209de5def670c367c29766e3af
80/tcp -> 0.0.0.0:32768
80/tcp -> [::]:32768
```

Docker 从 32768 起挑了一个空闲端口。每次可能不一样，所以只适合临时测试。

```bash
docker rm -f web web2 rnd
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 一个主机端口只能映射给一个容器；容器端口在各自容器里，可以重复 |
| 业务场景 | 同一台服务器上跑“价格系统测试版”和“正式版”两个 nginx 容器，测试版映射 8081，正式版映射 80 |
| 反例：什么时候不该用 | 不要为了避开冲突随手用 `-P`：重启后端口号可能变，同事收藏的地址就打不开了。长期运行的服务要固定主机端口 |

## 6.4 只让本机访问：监听地址

### 💻 动手

默认的 `-p 8080:80` 监听在 `0.0.0.0`，也就是这台机器的所有网卡，局域网里谁都能访问。先启动一个默认写法的 web，从另一个网络地址访问它：

```bash
docker run -d --name web -p 8080:80 nginx:1.30
curl -s -o /dev/null -w '%{http_code}\n' http://192.168.1.50:8080
```

```text
e41f7b9c02d5a8361f4be7c9d0a2583e6c1b7f40d9e2a5c836b1f0e7d4a92c58
200
```

第一行是 `docker run -d` 打印的容器 ID，第二行是 curl 拿到的状态码。

（实测环境的服务器地址不是 192.168.1.50，命令里换成了示例地址，结果 200 是实测的。）

有些服务只该给本机用，比如数据库只给同一台机器上的程序连。这时在端口前面加上 `127.0.0.1:`：

```bash
docker run -d --name local -p 127.0.0.1:8082:80 nginx:1.30
docker ps --format 'table {{.Names}}\t{{.Ports}}'
```

```text
NAMES     PORTS
local     127.0.0.1:8082->80/tcp
web       0.0.0.0:8080->80/tcp, [::]:8080->80/tcp
```

### 🔍 看结果

| 写法 | PORTS 列 | 谁能访问 |
|---|---|---|
| `-p 8080:80` | `0.0.0.0:8080->80/tcp, [::]:8080->80/tcp` | 本机和局域网里的所有电脑 |
| `-p 127.0.0.1:8082:80` | `127.0.0.1:8082->80/tcp` | 只有本机 |

`127.0.0.1` 是一个特殊地址，永远指向“本机自己”，从别的电脑上访问不到它。`localhost` 就是 `127.0.0.1` 的名字。

![0.0.0.0 的端口局域网能访问，127.0.0.1 的端口只有本机能访问](images/ch06-listen-addr.png)

> ⚠️ **很重要**：Ubuntu 自带的防火墙 UFW 挡不住 Docker 映射出来的端口。你用 UFW 禁止了 8080，局域网照样能访问 `-p 8080:80` 的容器。原因和解决办法在第 26 章。在那之前请记住：**不想对外开放的端口，一律加 `127.0.0.1:`**。

```bash
docker rm -f web local
```

### 🖼 图解：localhost 在容器里指的是谁

![在 Ubuntu 上 localhost 是 Ubuntu 自己，在容器里 localhost 是容器自己](images/ch06-localhost.png)

`localhost` 的意思是“我自己”，所以**在哪里说，指的就是谁**。这一点在容器里特别容易出错：

```bash
docker run -d --name web -p 8080:80 nginx:1.30
docker run --rm alpine:3.24 wget -qO- -T 3 http://localhost:8080
```

```text
wget: can't connect to remote host: Connection refused
```

`wget` 在另一个 alpine 容器里运行，它说的 localhost 是这个 alpine 容器自己，而 alpine 容器的 8080 端口上什么都没有。

如果容器里的程序确实要访问宿主机上的服务，可以给容器加一个指向宿主机的名字：

```bash
docker run --rm --add-host host.docker.internal:host-gateway alpine:3.24 wget -qO- -T 3 http://host.docker.internal:8080
```

```text
<!DOCTYPE html>
<html>
<head>
<title>Welcome to nginx!</title>
……
```

`--add-host 名字:host-gateway` 让容器里的这个名字指向宿主机（Docker 的特殊写法 `host-gateway` 会被换成宿主机在 Docker 网络里的地址 172.17.0.1）。第 3 章“容器里的代理地址不能写 127.0.0.1”也是这个原因。

不过，**容器和容器之间**互相访问不该绕道宿主机，第 10 章有更直接的办法。

```bash
docker rm -f web
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 监听地址决定从哪里来的访问会被接收：`0.0.0.0` 是所有网卡，`127.0.0.1` 是只接收本机 |
| 业务场景 | 服务器上的 MySQL 容器只给本机的价格系统用，映射成 `-p 127.0.0.1:3306:3306`，局域网里的人就连不上数据库 |
| 反例：什么时候不该用 | 要给局域网或外网访问的网站（同事要用浏览器打开）不能绑 `127.0.0.1`，否则只有服务器自己能打开 |

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| 容器端口 | 公司里某个部门的内线分机号，每个公司都可以有 8001 分机 |
| 主机端口 | 公司对外的总机号码，一个号码只能转到一个分机 |
| `-p 8080:80` | 总机设置：打 8080 的电话转到 web 公司的 80 分机 |
| `127.0.0.1` | 只能内部互打的号码，外面的人拨不进来 |
| 容器里的 localhost | 在任何一家公司里说“打给前台”，接电话的都是你自己公司的前台 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 容器 Up，浏览器打不开，`docker ps` 的 PORTS 只有 `80/tcp` | 启动时没加 `-p` | 删掉容器，加上 `-p 8080:80` 重新启动（端口映射不能给已有容器追加） |
| `curl: (56) Recv failure: Connection reset by peer` | `-p` 右边的容器端口写错了，容器里那个端口没有程序 | 查镜像文档或 `docker ps` 里程序真正的端口，nginx 是 80 |
| `Bind for :::8080 failed: port is already allocated` | 这个主机端口已经映射给另一个容器 | 换一个主机端口，或者停掉占用的那个容器。注意失败的容器已经创建了，要先 `docker rm` |
| `failed to bind host port 0.0.0.0:9000/tcp: address already in use` | 主机端口被 Docker 以外的程序占了 | `sudo ss -ltnp` 查是哪个程序，换端口或停掉它 |
| 本机能打开，局域网里的电脑打不开 | 绑定了 `127.0.0.1`，或者服务器所在的网络/云服务器安全组没放行这个端口 | 需要对外就去掉 `127.0.0.1:`；云服务器还要在控制台的安全组里放行端口 |
| UFW 里禁止了端口，外面还是能访问 | Docker 的端口映射绕过了 UFW | 不对外的端口绑定 `127.0.0.1:`，详见第 26 章 |
| 容器里访问 `localhost:端口` 报 Connection refused | 容器里的 localhost 是容器自己 | 访问宿主机用 `--add-host host.docker.internal:host-gateway`；访问其他容器见第 10 章 |

## 🎯 动手练习

**练习 1：一台机器上的三个网站**

用 `nginx:1.30` 启动三个容器 `site-a`、`site-b`、`site-c`，分别映射到主机的 8001、8002、8003 端口，其中 `site-c` 只允许本机访问。

验收标准：

- `docker ps --format 'table {{.Names}}\t{{.Ports}}'` 显示三行，`site-c` 那行是 `127.0.0.1:8003->80/tcp`；
- `curl -s -o /dev/null -w '%{http_code}\n' http://localhost:800X` 对三个端口都输出 200。

**练习 2：修好一个打不开的网站**

有人用下面这条命令启动了网站，说浏览器打不开：

```bash
docker run -d --name broken -p 8090:8090 nginx:1.30
```

不看他的命令，只用 `docker ps`、`curl` 找出原因，然后修好。

验收标准：说出 `curl` 报的是什么错、根据 `docker ps` 的哪一部分判断出原因；修好后 `curl -I http://localhost:8090` 第一行是 `HTTP/1.1 200 OK`。

卡住了看文末参考答案。

## 📌 一句话总结

`-p 主机端口:容器端口` 把访问转进容器，主机端口不能重复，不对外的加 127.0.0.1。

## 下一章

网站跑起来了，可出了问题怎么查？第 7 章进到运行中的容器里看文件，用 `docker logs` 看程序的输出。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：三个容器里都用 80，只是主机端口不同；`site-c` 在主机端口前加 `127.0.0.1:`。

```bash
docker run -d --name site-a -p 8001:80 nginx:1.30
docker run -d --name site-b -p 8002:80 nginx:1.30
docker run -d --name site-c -p 127.0.0.1:8003:80 nginx:1.30
docker ps --format 'table {{.Names}}\t{{.Ports}}'
for p in 8001 8002 8003; do curl -s -o /dev/null -w '%{http_code}\n' http://localhost:$p; done
```

```text
NAMES     PORTS
site-c    127.0.0.1:8003->80/tcp
site-b    0.0.0.0:8002->80/tcp, [::]:8002->80/tcp
site-a    0.0.0.0:8001->80/tcp, [::]:8001->80/tcp
200
200
200
```

`for p in ...; do ...; done` 是 bash 的循环，对三个端口各执行一次 `curl`。做完删掉：`docker rm -f site-a site-b site-c`。

### 练习 2

思路：先看 `curl` 的错误类型，再看 `docker ps` 的 PORTS 列。

```bash
curl -I http://localhost:8090
docker ps --filter name=broken --format '{{.Ports}}'
```

```text
curl: (56) Recv failure: Connection reset by peer
80/tcp, 0.0.0.0:8090->8090/tcp, [::]:8090->8090/tcp
```

`Connection reset by peer` 说明主机端口有映射，但容器那边没有程序接收。PORTS 列里有两样东西：一个不带箭头的 `80/tcp`，这是镜像声明的、程序真正在用的端口；还有一个映射到容器 `8090/tcp` 的箭头。两者对不上，所以右边的端口写错了，应该是 80。端口映射不能修改，只能删掉重建：

```bash
docker rm -f broken
docker run -d --name broken -p 8090:80 nginx:1.30
curl -I http://localhost:8090
```

```text
HTTP/1.1 200 OK
Server: nginx/1.30.9
……
```
