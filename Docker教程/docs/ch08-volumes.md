# 第 8 章 数据卷：删掉容器，数据还在

## 这一章解决什么问题

第 4 章说过：容器里写的文件存在容器自己的改动层里，删掉容器就没了。可是升级镜像版本、改启动参数、端口映射写错了要重建，这些操作都要先删掉旧容器。要是数据库文件也存在改动层里，每次重建，数据就全丢了。

这一章把容器里存数据的目录“接”到容器外面去。Docker 提供两种方式：Docker 自己管理的**数据卷**，和直接用主机目录的**目录挂载**。讲清它们各自适合什么场景，以及最容易踩的“空目录把镜像文件挡住”的坑。

## 开始之前

- 上一章你已经会用 `docker exec` 在容器里执行命令、用 `docker logs` 看日志。
- 你会用 `-p 8080:80` 启动 nginx 并用 `curl http://localhost:8080` 访问。
- 本章在主目录（`~`）里执行，8.3 节会在这里建一个 `price-site` 目录。

本章有 3 个新概念：**数据卷（volume）**、**目录挂载（bind mount）**、**只读挂载（:ro）**。

> 💡 本章输出是实测的。

---

## 8.1 先确认问题：重建容器，数据就丢

### 💻 动手

启动 nginx，把首页改成“今日价格”：

```bash
docker run -d --name web -p 8080:80 nginx:1.30
docker exec web sh -c 'echo "<h1>今日价格</h1>" > /usr/share/nginx/html/index.html'
curl http://localhost:8080
```

```text
<h1>今日价格</h1>
```

现在要重建容器（比如以后要升级 nginx 版本），删掉再用同样的命令启动：

```bash
docker rm -f web
docker run -d --name web -p 8080:80 nginx:1.30
curl -s http://localhost:8080 | grep title
```

```text
<title>Welcome to nginx!</title>
```

首页变回了 nginx 的欢迎页，“今日价格”丢了。如果这是一个数据库容器，丢的就是全部数据。

```bash
docker rm -f web
```

### 🖼 图解

![容器里写的数据可以放在三个地方：改动层（删容器就丢）、数据卷、目录挂载（删容器数据还在）](images/ch08-three-places.png)

解决办法是把 `/usr/share/nginx/html` 这个目录“接”到容器外面：容器往这个目录里写的东西，实际写到了容器外面，删掉容器也不受影响。新容器接上同一个地方，数据就还在。

## 8.2 数据卷：交给 Docker 管理的存储

### 💻 动手

先建一个数据卷，名字叫 `site-data`：

```bash
docker volume create site-data
docker volume ls
```

```text
site-data
DRIVER    VOLUME NAME
local     site-data
```

看看它存在哪里：

```bash
docker volume inspect site-data
```

```text
[
    {
        "CreatedAt": "2026-12-11T07:46:01Z",
        "Driver": "local",
        "Labels": null,
        "Mountpoint": "/var/lib/docker/volumes/site-data/_data",
        "Name": "site-data",
        "Options": null,
        "Scope": "local"
    }
]
```

`Mountpoint` 就是数据卷在主机上的实际目录。`Driver: local` 表示存在本机磁盘上。

启动容器时用 `-v 卷名:容器里的路径` 把它接上：

```bash
docker run -d --name web -p 8080:80 -v site-data:/usr/share/nginx/html nginx:1.30
sudo ls /var/lib/docker/volumes/site-data/_data
```

```text
50x.html
index.html
```

改首页，然后删掉容器、用同一个数据卷建一个新容器：

```bash
docker exec web sh -c 'echo "<h1>今日价格</h1>" > /usr/share/nginx/html/index.html'
curl http://localhost:8080
docker rm -f web
docker run -d --name web-new -p 8080:80 -v site-data:/usr/share/nginx/html nginx:1.30
curl http://localhost:8080
```

```text
<h1>今日价格</h1>
web
e84f83ac0001b6fd00af8552c3c42571341c87a3453759b612398a51ea1f4620
<h1>今日价格</h1>
```

### 🔍 看结果

| 现象 | 说明 |
|---|---|
| 新容器 `web-new` 里还是“今日价格” | 首页文件存在数据卷里，删容器不删数据卷 |
| 数据卷目录里一开始就有 `50x.html`、`index.html` | 刚建的卷是空的。第一次接到容器上时，Docker 把镜像里这个目录原有的文件复制了进去，见 8.4 节 |
| 查看卷目录要 `sudo` | `/var/lib/docker` 只有 root 能看。数据卷本来就是交给 Docker 管的，平时不需要直接动这个目录 |

`-v` 的格式是 **`-v 卷名:容器里的路径`**。冒号左边是名字（不以 `/` 或 `./` 开头），Docker 就知道这是数据卷。卷不存在时，`docker run` 会自动建一个，所以 `docker volume create` 这一步可以省略。

![删掉容器，数据卷还在，新容器挂上同一个卷就能看到原来的数据](images/ch08-volume-survive.png)

```bash
docker rm -f web-new
```

### 改坏一处试试

**容器在用时删数据卷：**

```bash
docker run -d --name vm -v site-data:/data alpine:3.24 sleep 100
docker volume rm site-data
```

```text
55b64838452475fbc7443da04f4b42e0071d70e7e89633a3fb7a35583547a799
Error response from daemon: remove site-data: volume is in use - [55b64838452475fbc7443da04f4b42e0071d70e7e89633a3fb7a35583547a799]
```

有容器（包括已停止的容器）在用时，不能删除数据卷，报错里列出了在用它的容器 ID。这是一层保护。删掉容器后才能删：

```bash
docker rm -f vm
docker volume rm site-data
```

```text
vm
site-data
```

> ⚠️ `docker volume rm` 删除的是真正的数据，没有回收站。删数据库的卷之前，先按第 23 章备份。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 数据卷是 Docker 在主机上帮你管理的一块存储，用 `-v 卷名:路径` 接到容器里，容器删除后数据卷和里面的数据都还在 |
| 业务场景 | MySQL 容器的数据目录接一个叫 `mysql-data` 的卷，以后升级 MySQL 版本、改启动参数重建容器，数据都不受影响（第 11 章） |
| 反例：什么时候不该用 | 你需要经常在主机上直接编辑里面的文件（比如网页、配置文件）时，数据卷的目录藏在 `/var/lib/docker` 下、要 sudo，不方便，用下一节的目录挂载 |

## 8.3 目录挂载：直接用主机上的目录

### 💻 动手

在主目录建一个 `price-site` 目录，放一个首页：

```bash
cd ~
mkdir price-site
echo '<h1>价格表（主机目录）</h1>' > price-site/index.html
ls price-site
```

```text
index.html
```

把这个目录挂到容器的网页目录上：

```bash
docker run -d --name web -p 8080:80 -v ./price-site:/usr/share/nginx/html:ro nginx:1.30
curl http://localhost:8080
```

```text
<h1>价格表（主机目录）</h1>
```

在**主机上**改文件，不用碰容器：

```bash
echo '<h1>价格表（改了一个字）</h1>' > price-site/index.html
curl http://localhost:8080
```

```text
<h1>价格表（改了一个字）</h1>
```

### 🔍 看结果

| 部分 | 含义 |
|---|---|
| `./price-site` | 冒号左边以 `./` 或 `/` 开头，Docker 就知道这是主机上的目录。`./` 表示当前目录下 |
| `/usr/share/nginx/html` | 容器里的路径 |
| `:ro` | read-only，只读。容器只能读这个目录，不能往里写 |

改了主机上的文件，容器里**马上**就是新的，因为两边是同一个目录，不存在“复制”。这正是目录挂载最适合的场景：网页文件、配置文件这种你要在主机上维护的东西。

看一下挂载情况：

```bash
docker inspect web --format '{{range .Mounts}}{{.Type}}  {{.Source}} -> {{.Destination}}  rw={{.RW}}{{println}}{{end}}'
```

```text
bind  /home/zhang/price-site -> /usr/share/nginx/html  rw=false
```

`bind` 就是目录挂载，`rw=false` 是只读。Docker 把 `./price-site` 换成了完整路径。（实测机器的主目录不是 `/home/zhang`，这里和下面 `--mount` 报错里的路径都换成了你的机器上会显示的样子。）

### 只读挂载：容器改不了

```bash
docker exec web sh -c 'echo x > /usr/share/nginx/html/a.txt'
```

```text
sh: 1: cannot create /usr/share/nginx/html/a.txt: Read-only file system
```

nginx 只需要读网页，不需要写。加上 `:ro`，就算容器里的程序被人攻破了，也改不了你的网页文件。**只给读的目录都加 `:ro`**。

数据卷也可以加 `:ro`，写法一样：`-v site-data:/usr/share/nginx/html:ro`。

```bash
docker rm -f web
```

### 改坏一处试试

**改法 1：漏写 `./`。**

```bash
docker run -d --name web -p 8080:80 -v price-site:/usr/share/nginx/html nginx:1.30
curl -s http://localhost:8080 | grep title
docker volume ls
```

```text
ce7efb19699f0d76d4255501ea6bc0094d94582438f53d9e0f6f7878f31bdfab
<title>Welcome to nginx!</title>
DRIVER    VOLUME NAME
local     price-site
```

没有报错，但显示的是 nginx 欢迎页，不是你的价格表。`price-site` 不以 `./` 或 `/` 开头，Docker 把它当成了**数据卷的名字**，新建了一个叫 `price-site` 的空卷。这是最常见的错误之一，而且不报错。

![-v 左边以 / 或 ./ 开头是目录挂载，否则是数据卷名](images/ch08-v-left.png)

```bash
docker rm -f web
docker volume rm price-site
```

**改法 2：主机目录不存在。**

```bash
docker run -d --name web -p 8080:80 -v ./no-such-dir:/usr/share/nginx/html nginx:1.30
curl -s http://localhost:8080 | grep -o '<title>.*</title>'
ls -ld no-such-dir
```

```text
a8e06291f7635e286bc6fce82dd316cf9f991f7ea8dec66d6158eec774cf26f2
<title>403 Forbidden</title>
drwxr-xr-x 2 root root 6 Dec 11 09:14 no-such-dir
```

`-v` 发现主机目录不存在，**自动建了一个空目录**（属于 root），容器正常启动，但网页目录是空的，nginx 返回 403 Forbidden（禁止访问）。日志里写得很清楚：

```bash
docker logs web 2>&1 | grep -i forbid
```

```text
2026/12/11 09:14:43 [error] 29#29: *1 directory index of "/usr/share/nginx/html/" is forbidden, client: 172.17.0.1, server: localhost, request: "GET / HTTP/1.1", host: "localhost:8080"
```

`directory index ... is forbidden`：目录里没有 index.html，nginx 又不允许列出目录内容，于是 403。

想让 Docker 在目录不存在时直接报错，用 `--mount` 写法：

```bash
docker rm -f web
docker run -d --name web -p 8080:80 --mount type=bind,source=./nosuch,target=/usr/share/nginx/html nginx:1.30
```

```text
docker: Error response from daemon: invalid mount config for type "bind": bind source path does not exist: /home/zhang/nosuch
```

`--mount` 是 `-v` 的另一种写法，参数用 `键=值` 写出来，更啰嗦但更严格。本教程主要用 `-v`，记住它会“悄悄建空目录”这一点就行。

```bash
sudo rm -rf no-such-dir
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 目录挂载是把主机上的一个目录直接接到容器里的某个路径，两边看到的是同一份文件 |
| 业务场景 | 价格系统的前端页面放在 `~/price-site`，每次发布新版只要把文件拷进这个目录，nginx 容器不用动就立刻生效 |
| 反例：什么时候不该用 | 数据库的数据目录不建议用目录挂载：数据库程序在容器里用自己的用户运行，主机目录的权限容易对不上导致启动失败（第 12 章 SQL Server 会遇到），用数据卷 Docker 会处理好权限 |

## 8.4 挂载以后，容器里原来的文件去哪了

### 🖼 图解

![空数据卷第一次挂载时会先复制镜像里的文件；空主机目录直接盖住镜像里的文件](images/ch08-cover.png)

这是两种方式最大的行为差别，用实验看清楚。

### 💻 动手

```bash
docker volume create site-data
docker run --rm -v site-data:/data alpine:3.24 ls -la /data
```

```text
total 0
drwxr-xr-x    2 root     root             6 Dec 11 09:14 .
drwxr-xr-x    1 root     root            18 Dec 11 09:14 ..
```

新建的卷是空的。接到 nginx 的网页目录上：

```bash
docker run --rm -v site-data:/usr/share/nginx/html nginx:1.30 ls /usr/share/nginx/html
docker run --rm -v site-data:/data alpine:3.24 ls /data
```

```text
50x.html
index.html
50x.html
index.html
```

第一条命令里，nginx 镜像的 `/usr/share/nginx/html` 原本有两个文件，空卷接上去时 Docker 把它们**复制进了卷**。第二条命令用 alpine 看卷里的内容，文件确实在卷里了。

目录挂载不一样：

```bash
mkdir site2
echo old > site2/keep.txt
docker run --rm -v ./site2:/usr/share/nginx/html nginx:1.30 ls /usr/share/nginx/html
```

```text
keep.txt
```

只有主机目录里的 `keep.txt`，镜像里的 `index.html`、`50x.html` 被**盖住**了（镜像里的文件还在，只是看不到）。

### 🔍 看结果

| | 数据卷 | 目录挂载 |
|---|---|---|
| 第一次挂载时卷/目录是空的 | 先把镜像里的文件复制进去 | 直接盖住，容器里看到空目录 |
| 卷/目录里已经有东西 | 用卷里的，不复制 | 用主机目录里的 |
| 文件在主机上的位置 | `/var/lib/docker/volumes/卷名/_data` | 你指定的目录 |
| 在主机上编辑文件 | 不方便，要 sudo | 方便 |
| 文件属主 | Docker 处理 | 容器里写出来的文件在主机上属于 root（或容器里那个用户的编号），你可能要 sudo 才能改 |
| 适合放 | 数据库数据、程序运行时产生的数据 | 网页文件、配置文件、要备份的上传文件 |

最后一行“文件属主”实测一下：

```bash
docker run -d --name w2 -v ./site2:/usr/share/nginx/html nginx:1.30
docker exec w2 sh -c 'echo hi > /usr/share/nginx/html/fromc.txt'
ls -l site2
```

```text
total 8
-rw-r--r-- 1 root root 3 Dec 11 09:14 fromc.txt
-rw-r--r-- 1 root root 4 Dec 11 09:14 keep.txt
```

容器里以 root 写出的 `fromc.txt`，在主机上属于 root。（实测时 `keep.txt` 也是 root 建的；在你的机器上，你自己建的 `keep.txt` 属于你。）

```bash
docker rm -f w2
docker volume rm site-data
sudo rm -rf site2
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 空数据卷第一次挂载时会复制镜像里的文件；目录挂载总是用主机目录的内容盖住容器里的同名目录 |
| 业务场景 | MySQL 镜像的数据目录里本来就有初始化需要的结构，用空数据卷接上，Docker 会处理好；你放网页的目录用目录挂载，盖住 nginx 自带的欢迎页正是你想要的 |
| 反例：什么时候不该用 | 不要把目录挂载挂到程序必需的目录上（比如 `/etc/nginx`），主机目录是空的会盖掉全部配置，程序直接起不来。要改某个配置文件，只挂那一个文件或者它所在的子目录（第 16 章） |

## 8.5 匿名卷：没起名字的数据卷

有些镜像在制作时就声明了“这个目录要放数据”（在制作镜像的 Dockerfile 里写 `VOLUME /var/lib/mysql` 这样一行，第 11 章的 MySQL 镜像就是这样），或者你只写了 `-v /data`（只有容器里的路径），Docker 会自动建一个用一长串编号当名字的卷，叫匿名卷：

```bash
docker run -d --name anon -v /data alpine:3.24 sleep 100
docker volume ls
```

```text
cc0db95b310d24a0172380190da69afed264e5f8ae33225286f75cd302082287
DRIVER    VOLUME NAME
local     b4faaea50effecec1bbace9afe8127aeec6ccecb957cd845c00a755935582856
```

匿名卷不好认，容器删了它还在，时间长了会攒一堆。删容器时加 `-v` 可以把它的匿名卷一起删掉（有名字的卷不受影响）：

```bash
docker rm -f -v anon
docker volume ls
```

```text
anon
DRIVER    VOLUME NAME
```

**建议：需要保留的数据，一律用有名字的卷**。第 11 章的 MySQL 镜像就声明了数据目录，忘了写 `-v` 会留下匿名卷。

![只写容器路径或镜像声明了 VOLUME 时产生匿名卷，docker rm -v 才会一起删除](images/ch08-anon.png)

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| 容器的改动层 | 酒店房间里的桌面，退房时打扫干净 |
| 数据卷 | 酒店前台的寄存柜，退房后东西还在，下次入住报寄存号（卷名）就能取回，但柜子在哪你不用管 |
| 目录挂载 | 自己带的行李箱，放在房间里用，退房时拎走；箱子里的东西你随时自己整理 |
| `:ro` | 只能看、不能动的展示柜 |
| 空目录盖住镜像文件 | 拿一张白纸盖在菜单上，菜单还在，但你只看到白纸 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 重建容器后数据全没了 | 数据写在容器的改动层里，没有挂卷 | 数据目录用 `-v 卷名:路径` 接到数据卷上 |
| 用了 `-v price-site:/...`，容器里看到的不是主机目录的内容 | 冒号左边没写 `./` 或 `/`，被当成了卷名，Docker 新建了一个空卷 | 主机目录写成 `./price-site` 或完整路径 `/home/zhang/price-site` |
| nginx 返回 403 Forbidden，日志里 `directory index ... is forbidden` | 挂载的主机目录是空的（或者路径写错，Docker 自动建了个空目录），盖住了镜像里的网页 | 确认主机目录路径正确、里面有 index.html |
| `volume is in use` | 有容器（包括已停止的）在用这个卷 | 先删掉容器再删卷 |
| 容器里写出来的文件，在主机上改不了，提示 Permission denied | 容器里以 root 写的，文件属于 root | 用 `sudo` 改，或者 `sudo chown -R $USER 目录` 改回属主 |
| `Read-only file system` | 挂载时加了 `:ro` | 程序确实要写，就去掉 `:ro`；只是你手工想改文件，就在主机上改 |
| `docker volume ls` 里一堆长编号的卷 | 匿名卷：镜像声明了数据目录但启动时没指定卷名 | 启动时给数据目录写上卷名；没用的用 `docker volume rm` 删掉，或删容器时加 `-v` |

## 🎯 动手练习

**练习 1：升级不丢数据**

用 `nginx:1.28` 启动容器 `shop`，网页目录接一个叫 `shop-html` 的数据卷，把首页改成 `<h1>促销价</h1>`。然后删掉容器，用 `nginx:1.30` 重新启动，接同一个卷。

验收标准：

- 重建后 `curl http://localhost:8086` 还是 `<h1>促销价</h1>`；
- `docker exec shop nginx -v` 显示 1.30.9。

**练习 2：配置文件也放在外面**

不改 nginx 镜像，让 nginx 容器使用你在主机上写的配置文件。用 `docker cp` 先把容器里的 `/etc/nginx/conf.d/default.conf` 拿出来，放到 `~/shop-conf/default.conf`，把里面的 `index  index.html index.htm;` 改成 `index  price.html;`，然后用目录挂载让 nginx 用这个配置，网页目录继续用练习 1 的数据卷。

验收标准：

- `~/shop-conf` 以只读方式挂到容器的 `/etc/nginx/conf.d`；
- 在卷里放一个 `price.html`（内容 `<h1>价格页</h1>`）后，`curl http://localhost:8086/` 显示 `<h1>价格页</h1>`。

卡住了看文末参考答案。

## 📌 一句话总结

要留的数据放容器外面：数据库用数据卷，网页和配置用目录挂载加 `:ro`。

## 下一章

数据库容器要设密码，nginx 要换端口，难道每次都要改镜像？第 9 章用环境变量在启动时传配置。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：数据在卷里，换镜像版本只是换了容器，接同一个卷数据就还在。

```bash
docker run -d --name shop -p 8086:80 -v shop-html:/usr/share/nginx/html nginx:1.28
docker exec shop sh -c 'echo "<h1>促销价</h1>" > /usr/share/nginx/html/index.html'
docker rm -f shop
docker run -d --name shop -p 8086:80 -v shop-html:/usr/share/nginx/html nginx:1.30
curl http://localhost:8086
docker exec shop nginx -v
```

```text
<h1>促销价</h1>
nginx version: nginx/1.30.9
```

### 练习 2

思路：只挂 `/etc/nginx/conf.d` 这个子目录，不要挂整个 `/etc/nginx`，否则 `nginx.conf` 等其他配置都会被盖住。配置文件是 nginx 启动时读的，换配置要重建（或重启）容器。

```bash
mkdir ~/shop-conf
docker cp shop:/etc/nginx/conf.d/default.conf ~/shop-conf/default.conf
sed -i 's/index  index.html index.htm;/index  price.html;/' ~/shop-conf/default.conf
grep index ~/shop-conf/default.conf
docker rm -f shop
docker run -d --name shop -p 8086:80 \
  -v shop-html:/usr/share/nginx/html \
  -v ~/shop-conf:/etc/nginx/conf.d:ro \
  nginx:1.30
docker exec shop sh -c 'echo "<h1>价格页</h1>" > /usr/share/nginx/html/price.html'
curl http://localhost:8086/
```

`sed -i 's/旧/新/' 文件` 直接替换文件里的文字，也可以用 nano 手工改。命令末尾的 `\` 表示“下一行接着写”，长命令这样拆开好读。`grep` 的输出里有 `index  price.html;`，最后 `curl` 输出：

```text
<h1>价格页</h1>
```

用 `docker logs shop` 会看到一行 `10-listen-on-ipv6-by-default.sh: info: can not modify /etc/nginx/conf.d/default.conf (read-only file system?)`：启动脚本想给配置加一行 IPv6 监听，但目录是只读的，于是跳过了。这只是提示，不影响使用。

`-v` 的主机路径用 `~/shop-conf` 也可以，bash 会把 `~` 换成你的主目录完整路径。做完清理：`docker rm -f shop`、`docker volume rm shop-html`、`rm -r ~/shop-conf`。
