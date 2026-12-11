# 第 9 章 环境变量：不改镜像就能改配置

## 这一章解决什么问题

同一个 MySQL 镜像，测试环境的 root 密码和正式环境的不一样；同一个价格系统镜像，连的数据库地址在每家医院都不一样；nginx 日志里的时间比北京时间晚 8 小时，想改成北京时间。总不能为每种情况各做一个镜像。

Docker 的办法是：镜像里的程序从**环境变量**读配置，你在 `docker run` 时把值传进去。这一章讲怎么传、一次传一批、镜像里本来带了哪些变量，以及一个真实的例子：用环境变量生成 nginx 的配置文件。

## 开始之前

- 上一章你已经会用目录挂载（`-v ./目录:容器路径:ro`），9.4 节会用到。
- 本章在主目录（`~`）里执行，会在这里建 `app.env` 文件和 `tpl` 目录。

本章有 3 个新概念：**环境变量（-e）**、**环境变量文件（--env-file）**、**镜像自带的环境变量**。

> 💡 本章输出是实测的。

---

## 9.1 环境变量是什么

环境变量（environment variable）是操作系统给每个进程准备的一组“名字=值”。程序启动时可以读取它们，按值决定自己的行为。你在 Ubuntu 里其实天天在用：

```bash
echo $HOME
echo $USER
```

`HOME`、`USER` 就是环境变量，`$名字` 取它的值。

容器里的主程序也是进程，也有环境变量。Docker 允许你在启动容器时**往里面放环境变量**，这就是“不改镜像改配置”的原理：镜像里的程序写死“读 `MYSQL_ROOT_PASSWORD` 这个变量当密码”，值由你启动时决定。

### 🖼 图解

![环境变量来自镜像预设和启动时 -e 传入，同名时 -e 覆盖镜像预设，容器主程序启动时读取](images/ch09-env-flow.png)

## 9.2 用 -e 传一个变量

### 💻 动手

```bash
docker run --rm -e PRICE_LEVEL=批发价 alpine:3.24 sh -c 'echo 当前价格等级：$PRICE_LEVEL'
```

```text
当前价格等级：批发价
```

不传时：

```bash
docker run --rm alpine:3.24 sh -c 'echo 当前价格等级：$PRICE_LEVEL'
```

```text
当前价格等级：
```

### 🔍 看结果

| 部分 | 含义 |
|---|---|
| `-e PRICE_LEVEL=批发价` | 在容器里设一个环境变量，名字 `PRICE_LEVEL`，值“批发价”。`=` 两边不能有空格 |
| `sh -c '...'` | 在容器里用 sh 执行引号里的命令 |
| 单引号 `'...'` | 让 `$PRICE_LEVEL` 原样传进容器，由**容器里的** sh 来取值。用双引号的话，`$PRICE_LEVEL` 会先被你主机上的 bash 取值（主机上没有这个变量，就成了空的） |

![双引号时 $变量 在主机上被替换，单引号时由容器里的 sh 取值](images/ch09-quotes.png)

不传时变量不存在，取到的是空字符串，程序不会报错。所以**变量名拼错了也不会有任何提示**，只是不起作用。

传多个就写多个 `-e`。看看容器里一共有哪些环境变量：

```bash
docker run --rm -e PRICE_LEVEL=批发价 -e TAX_RATE=0.13 alpine:3.24 env
```

```text
PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin
HOSTNAME=276b50dac675
PRICE_LEVEL=批发价
TAX_RATE=0.13
HOME=/root
```

`env` 列出所有环境变量。除了你传的两个，还有 `PATH`、`HOSTNAME`、`HOME`：`PATH` 来自镜像，`HOSTNAME` 是 Docker 设的（容器 ID），`HOME` 是系统给的。

### 一个实用的变量：TZ 时区

第 7 章看到 nginx 日志的时间比北京时间晚 8 小时。容器默认用 UTC 时间，大多数程序读 `TZ` 变量决定时区：

```bash
docker run --rm nginx:1.30 date
docker run --rm -e TZ=Asia/Shanghai nginx:1.30 date
```

```text
Fri Dec 11 09:17:14 UTC 2026
Fri Dec 11 17:17:15 CST 2026
```

加了 `TZ=Asia/Shanghai` 以后变成了 CST（中国标准时间），差了 8 小时。nginx 的访问日志也跟着变了：

```bash
docker run -d --name web -p 8080:80 -e TZ=Asia/Shanghai nginx:1.30
curl -s -o /dev/null http://localhost:8080
docker logs web 2>&1 | tail -1
```

```text
172.17.0.1 - - [11/Dec/2026:17:17:22 +0800] "GET / HTTP/1.1" 200 896 "-" "curl/8.21.0" "-"
```

时区标记从 `+0000` 变成了 `+0800`。

在运行中的容器里查某个变量的值：

```bash
docker exec web printenv TZ
docker rm -f web
```

```text
Asia/Shanghai
web
```

### 改坏一处试试：镜像里没有时区数据

```bash
docker run --rm -e TZ=Asia/Shanghai alpine:3.24 date
docker run --rm -e TZ=Asia/Shanghai ubuntu:26.04 date
```

```text
Fri Dec 11 09:17:16 UTC 2026
Fri Dec 11 09:17:17 UTC 2026
```

同样的 `TZ`，alpine 和 ubuntu 镜像都还是 UTC。原因是这两个镜像为了小，没有装时区数据（`/usr/share/zoneinfo` 里的文件），程序拿到 `TZ=Asia/Shanghai` 却找不到对应的时区规则，只好用 UTC。nginx 镜像装了：

```bash
docker run --rm nginx:1.30 ls /usr/share/zoneinfo/Asia/Shanghai
```

```text
/usr/share/zoneinfo/Asia/Shanghai
```

这说明了环境变量的本质：**它只是把一个值交给程序，起不起作用、怎么起作用，全看镜像里的程序**。一个变量有没有用，要看镜像的说明文档。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `-e 名字=值` 在启动容器时设置一个环境变量，容器里的程序读它来决定自己的行为 |
| 业务场景 | 同一个 MySQL 镜像，测试服务器 `-e MYSQL_ROOT_PASSWORD=Test#1`，正式服务器用另一个密码，镜像一个字都不用改（第 11 章） |
| 反例：什么时候不该用 | 大段的配置（几十行的 nginx 配置、一个完整的 SQL 脚本）不适合塞进环境变量，用目录挂载把文件挂进去；镜像的程序没写读某个变量，你传了也没用 |

## 9.3 用 --env-file 一次传一批

变量多了，命令行会很长，而且密码会留在命令历史里（按上箭头就能看到）。把它们写进一个文件：

### 💻 动手

```bash
cd ~
nano app.env
```

```text
# 价格系统的配置（# 开头是注释）
PRICE_LEVEL=零售价
TAX_RATE=0.13
DB_HOST=192.168.1.20
DB_PASSWORD=Abc#123
```

```bash
docker run --rm --env-file app.env alpine:3.24 env | grep -E 'PRICE|TAX|DB'
```

```text
PRICE_LEVEL=零售价
TAX_RATE=0.13
DB_HOST=192.168.1.20
DB_PASSWORD=Abc#123
```

### 🔍 看结果

env 文件的规则很简单，但和你可能熟悉的写法不一样：

| 规则 | 说明 |
|---|---|
| 一行一个 `名字=值` | `=` 两边不能有空格 |
| `#` 开头的行是注释 | 值中间的 `#` 不算注释，`Abc#123` 原样保留 |
| **值不要加引号** | 引号会被当成值的一部分，见下面的“改坏一处” |
| 空行会被忽略 | |

还可以只写名字、不写值，表示“用主机上同名变量的值”：

```bash
export TAX_RATE=0.09
docker run --rm -e TAX_RATE alpine:3.24 sh -c 'echo $TAX_RATE'
```

```text
0.09
```

`-e TAX_RATE` 没有 `=`，Docker 就去主机的环境变量里找 `TAX_RATE`，把它的值传进去。

### 保护好 env 文件

env 文件里常有密码，限制只有你能读：

```bash
chmod 600 app.env
ls -l app.env
```

```text
-rw------- 1 zhang zhang 124 Dec 11 07:47 app.env
```

`600` 表示只有文件主人可读写，其他用户什么都不能做。如果你用 Git 管理部署文件，别把 env 文件提交上去。

### 改坏一处试试

**改法 1：值加了引号。**

```text
PRICE_LEVEL="零售价"
```

```bash
docker run --rm --env-file q.env alpine:3.24 sh -c 'echo [$PRICE_LEVEL]'
```

```text
["零售价"]
```

引号成了值的一部分。程序拿到的是带引号的 `"零售价"`，如果它是数据库密码，就会登录失败。对比命令行里的写法：

```bash
docker run --rm -e PRICE_LEVEL="零售价" alpine:3.24 sh -c 'echo [$PRICE_LEVEL]'
```

```text
[零售价]
```

命令行里的引号是给 bash 看的，bash 处理完才交给 Docker，所以没问题。**命令行里可以加引号，env 文件里不要加**。

![命令行里的引号被 bash 去掉，env 文件里的引号会成为值的一部分](images/ch09-envfile-quotes.png)

**改法 2：`=` 两边加了空格。**

```text
TAX_RATE = 0.13
```

```text
docker: --env-file: invalid env file (bad.env): variable 'TAX_RATE ' contains whitespaces
```

Docker 直接拒绝启动，说变量名 `TAX_RATE `（带空格）里有空白字符。

**改法 3：命令行里的值有空格但没加引号。**

```bash
docker run --rm -e PRICE_LEVEL=批发 价 alpine:3.24 env
```

```text
docker: invalid reference format
```

bash 按空格切开，`-e PRICE_LEVEL=批发` 是一个参数，`价` 被当成了镜像名，镜像名不能是中文，于是报 `invalid reference format`（镜像名格式不对）。值里有空格时整个用引号括起来：`-e 'PRICE_LEVEL=批发 价'`。

**改法 4：`-e` 写在了镜像名后面。**

```bash
docker run --rm alpine:3.24 -e A=1 env
```

```text
docker: Error response from daemon: failed to create task for container: failed to create shim task: OCI runtime create failed: runc create failed: unable to start container process: error during container init: exec: "-e": executable file not found in $PATH
```

**镜像名后面的所有内容都是要在容器里运行的命令**，Docker 把 `-e` 当成了命令去找，自然找不到。`docker run` 的参数一律写在镜像名前面。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `--env-file 文件` 把文件里每行的 `名字=值` 都作为环境变量传进容器，值不加引号 |
| 业务场景 | 每家医院的服务器上放一份 `app.env`，写着那家医院的数据库地址和密码，部署命令完全相同，换医院只换这个文件 |
| 反例：什么时候不该用 | 只有一两个不敏感的变量时（比如 `TZ`），直接 `-e` 更直观，不必多维护一个文件 |

## 9.4 镜像自带的环境变量

### 💻 动手

镜像在制作时也可以设环境变量。看 nginx 镜像带了哪些：

```bash
docker image inspect nginx:1.30 --format '{{range .Config.Env}}{{println .}}{{end}}'
```

```text
PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin
NGINX_VERSION=1.30.9
NJS_VERSION=1.0.2
NJS_RELEASE=1~trixie
ACME_VERSION=0.4.2
PKG_RELEASE=1~trixie
DYNPKG_RELEASE=1~trixie
```

`--format` 里的 `{{range .Config.Env}}{{println .}}{{end}}` 意思是“把 Env 列表里的每一项单独打印一行”，照抄即可。

用 `-e` 设一个同名变量会怎样：

```bash
docker run --rm -e NGINX_VERSION=9.9 nginx:1.30 sh -c 'echo $NGINX_VERSION; nginx -v'
```

```text
9.9
nginx version: nginx/1.30.9
```

### 🔍 看结果

| 现象 | 说明 |
|---|---|
| `echo` 出来是 9.9 | `-e` 覆盖了镜像里的同名变量 |
| `nginx -v` 还是 1.30.9 | `NGINX_VERSION` 只是镜像制作者留下的一条记录，nginx 程序本身不读它。改了它，程序不会变 |

所以镜像里的变量有两种：一种是给程序读的配置（比如官方文档里列出的 `MYSQL_ROOT_PASSWORD`），另一种只是记录信息。**能用哪些变量，以镜像的官方文档为准**，在 Docker Hub 的镜像页面上一般都有“Environment Variables”一节。

### 一个真实的例子：用环境变量生成 nginx 配置

nginx 官方镜像提供了一个功能：把配置模板放进容器的 `/etc/nginx/templates` 目录，启动时它会把模板里的 `${变量名}` 替换成环境变量的值，生成正式的配置文件。

### 🖼 图解

![主机上的模板挂到 /etc/nginx/templates，启动脚本用环境变量替换后生成 /etc/nginx/conf.d/default.conf](images/ch09-template.png)

在主目录建模板：

```bash
cd ~
mkdir tpl
nano tpl/default.conf.template
```

```nginx
server {
    listen ${SITE_PORT};
    location / {
        default_type text/plain;
        return 200 "这是 ${SITE_NAME}\n";
    }
}
```

这段配置的意思是：在 `SITE_PORT` 端口等待访问，任何请求都直接返回一行文字 `这是 SITE_NAME 的值`（`return 200 "..."` 是 nginx 直接返回内容的写法，`default_type text/plain` 表示返回纯文本）。第 16 章会细讲 nginx 配置，这里只要看懂 `${...}` 的位置。

启动，把模板目录只读挂进去，用 `-e` 传两个值：

```bash
docker run -d --name web -p 8080:8000 \
  -e SITE_PORT=8000 -e SITE_NAME=价格查询站 \
  -v ./tpl:/etc/nginx/templates:ro \
  nginx:1.30
curl http://localhost:8080
```

```text
这是 价格查询站
```

看生成出来的配置文件，以及启动日志：

```bash
docker exec web cat /etc/nginx/conf.d/default.conf
docker logs web 2>&1 | grep envsubst
```

```text
server {
    listen 8000;
    location / {
        default_type text/plain;
        return 200 "这是 价格查询站\n";
    }
}
/docker-entrypoint.sh: Launching /docker-entrypoint.d/20-envsubst-on-templates.sh
20-envsubst-on-templates.sh: Running envsubst on /etc/nginx/templates/default.conf.template to /etc/nginx/conf.d/default.conf
```

### 🔍 看结果

| 现象 | 说明 |
|---|---|
| 配置里的 `${SITE_PORT}` 变成了 `8000` | 启动脚本 `20-envsubst-on-templates.sh` 做了替换（envsubst 是一个“把文字里的 `${变量}` 换成值”的小工具） |
| 模板文件名是 `default.conf.template` | 生成的文件名去掉 `.template`，放到 `/etc/nginx/conf.d/` |
| `-p 8080:8000` 右边是 8000 | nginx 现在在容器里的 8000 端口等待访问（第 6 章：容器端口由程序决定，这里由你传的变量决定） |

看看容器的全部环境变量，你传的两个在最前面，镜像自带的在后面：

```bash
docker inspect web --format '{{range .Config.Env}}{{println .}}{{end}}'
```

```text
SITE_PORT=8000
SITE_NAME=价格查询站
PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin
NGINX_VERSION=1.30.9
NJS_VERSION=1.0.2
NJS_RELEASE=1~trixie
ACME_VERSION=0.4.2
PKG_RELEASE=1~trixie
DYNPKG_RELEASE=1~trixie
```

> ⚠️ `docker inspect` 能看到容器的所有环境变量，**包括密码**。有 docker 权限的人都能看到（这也是第 2 章说 docker 组等于 root 的原因之一）。

### 改坏一处试试：想改值，restart 不行

把 `SITE_NAME` 改成别的，只能删掉容器、用新值重新 `docker run`。`docker restart web` 会用原来的值重启，因为**环境变量是在创建容器时定下来的**，之后就跟着容器走了。

```bash
docker rm -f web
docker run -d --name web -p 8080:8000 -e SITE_PORT=8000 -e SITE_NAME=批发价查询站 -v ./tpl:/etc/nginx/templates:ro nginx:1.30
curl http://localhost:8080
docker rm -f web
```

```text
web
……（容器 ID）
这是 批发价查询站
web
```

![环境变量在创建容器时确定，restart 不会读新值，要删掉重建](images/ch09-restart.png)

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 镜像在制作时可以预设环境变量，`-e` 同名变量会覆盖它；有些镜像（如 nginx）会在启动时用环境变量生成配置文件 |
| 业务场景 | 测试服务器和正式服务器用同一份 nginx 配置模板，只是端口和站点名不同，用 `-e` 区分，模板只维护一份 |
| 反例：什么时候不该用 | 不要以为改了 `NGINX_VERSION` 这种“记录性”变量就能改变程序的行为；配置模板很复杂、变量只有一两个时，直接为每个环境写一份配置文件挂进去反而更清楚 |

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| 环境变量 | 外卖订单上的备注：“不要辣”“送到前台”。厨房按同一份菜谱做，看备注调整 |
| 镜像自带的变量 | 菜谱上印好的默认做法：“中辣” |
| `-e` 覆盖 | 备注写了“微辣”，就按微辣做 |
| env 文件 | 常用备注存成模板，每次下单直接选 |
| 镜像没装时区数据 | 备注写了“加香菜”，可店里根本没有香菜，只能照常做 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 传了变量，程序完全没反应 | 变量名拼错了，或者这个镜像的程序根本不读这个变量 | 对照镜像官方文档核对变量名；`docker exec 容器 printenv 名字` 确认传进去了 |
| env 文件里的密码登录不上 | 值加了引号，引号成了密码的一部分 | env 文件里的值不加引号 |
| `variable 'TAX_RATE ' contains whitespaces` | env 文件里 `=` 两边有空格 | 写成 `TAX_RATE=0.13` |
| `invalid reference format` | 命令行里值带空格没加引号，后半截被当成了镜像名 | 整个用引号：`-e 'NAME=a b'` |
| `exec: "-e": executable file not found` | `-e` 写在了镜像名后面 | `docker run` 的参数都放在镜像名前面 |
| `-e TZ=Asia/Shanghai` 了，时间还是 UTC | 镜像里没有时区数据（alpine、ubuntu 等精简镜像） | 换带时区数据的镜像；或者把主机的时区数据挂进去 `-v /usr/share/zoneinfo:/usr/share/zoneinfo:ro`，TZ 照样设（⚠️ 未实机验证） |
| 改了 env 文件，`docker restart` 后没生效 | 环境变量在创建容器时就定了 | 删掉容器，重新 `docker run`（第 18 章的 Compose 会让这件事简单很多） |
| `sh -c "echo $X"` 输出空 | 用了双引号，`$X` 在主机上就被取值了 | 改成单引号 `sh -c 'echo $X'` |

## 🎯 动手练习

**练习 1：按环境切换配置**

在主目录准备两个文件 `test.env` 和 `prod.env`，内容分别是 `SITE_NAME=测试站`、`SITE_NAME=正式站`，两个文件里都有 `SITE_PORT=8000` 和 `TZ=Asia/Shanghai`。用 9.4 节的模板，分别用两个文件启动 `web-test`（主机端口 8091）和 `web-prod`（主机端口 8092）。

验收标准：

- `curl http://localhost:8091` 输出 `这是 测试站`，`curl http://localhost:8092` 输出 `这是 正式站`；
- 访问后 `docker logs web-prod 2>&1 | tail -1` 的时间带 `+0800`。

**练习 2：找出一个镜像支持哪些变量**

不看任何文档，只用命令查出 `mysql:8.4` 镜像自带了哪些环境变量，并说出其中哪个变量记录了 MySQL 的版本号。

验收标准：列出变量，并指出版本号变量的名字和值。

卡住了看文末参考答案。

## 📌 一句话总结

环境变量在启动时把配置交给容器里的程序，起不起作用看镜像，改值要重建容器。

## 下一章

价格系统的程序容器要连数据库容器，`localhost` 在容器里又不行。第 10 章建一个自定义网络，让容器之间用名字互相访问。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：两个容器用同一个模板目录，只是 `--env-file` 不同；`TZ` 一起放在文件里。

```bash
cd ~
printf 'SITE_NAME=测试站\nSITE_PORT=8000\nTZ=Asia/Shanghai\n' > test.env
printf 'SITE_NAME=正式站\nSITE_PORT=8000\nTZ=Asia/Shanghai\n' > prod.env
docker run -d --name web-test -p 8091:8000 --env-file test.env -v ./tpl:/etc/nginx/templates:ro nginx:1.30
docker run -d --name web-prod -p 8092:8000 --env-file prod.env -v ./tpl:/etc/nginx/templates:ro nginx:1.30
curl http://localhost:8091
curl http://localhost:8092
docker logs web-prod 2>&1 | tail -1
```

`printf` 里的 `\n` 是换行，一条命令写出三行的文件，也可以用 nano 手工写。实测输出：

```text
这是 测试站
这是 正式站
172.17.0.1 - - [11/Dec/2026:17:19:10 +0800] "GET / HTTP/1.1" 200 17 "-" "curl/8.21.0" "-"
```

做完清理：`docker rm -f web-test web-prod`。

### 练习 2

思路：镜像自带的变量在镜像配置的 `Config.Env` 里，和 9.4 节查 nginx 的方法一样。

```bash
docker image inspect mysql:8.4 --format '{{range .Config.Env}}{{println .}}{{end}}'
```

镜像不在本机时先 `docker pull mysql:8.4`（约 250 MB）。实测输出：

```text
PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin
GOSU_VERSION=1.19
MYSQL_MAJOR=8.4
MYSQL_VERSION=8.4.13.1-1.el9
MYSQL_SHELL_VERSION=8.4.10-1.el9
```

`MYSQL_VERSION=8.4.13.1-1.el9` 就是版本号变量（`el9` 表示这个镜像基于 Oracle Linux 9 制作）。注意：`MYSQL_ROOT_PASSWORD` 这类**你需要传的**变量不会出现在这里，因为镜像没有给它们设默认值，它们只写在镜像的说明文档里。这正是“能用哪些变量要看文档”的原因。
