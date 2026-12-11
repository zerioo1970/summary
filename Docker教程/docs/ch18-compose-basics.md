# 第 18 章 Compose 入门：用一个文件启动服务

## 这一章解决什么问题

第 17 章启动价格系统要按顺序敲这些命令：建网络、构建两个镜像、先启动后端、再启动 nginx，每条命令都带着一长串参数。过几天再来部署，你还记得 nginx 要接 `price-net`、端口是 `8080:80`、后端要设 `TZ` 吗？换一个同事来做呢？

Docker Compose 把这些都写进一个 `compose.yaml` 文件：有哪些服务、用什么镜像、怎么构建、映射什么端口、谁先启动。之后一条 `docker compose up -d` 就能把整套系统建起来，一条 `docker compose down` 全部删掉。这个文件还可以和代码放在一起管理，等于一份“永远不会过时的部署文档”。

## 开始之前

- 第 14 章的 `~/PriceApi`（.NET 后端，含 `USER $APP_UID` 的 Dockerfile 和 `.dockerignore`）。
- 第 17 章的 `~/price-web`（从 `/api/products` 读数据的前端，nginx 配置里 `proxy_pass http://price-api:8080`）。
- Compose 插件在第 2 章已经装好：`docker compose version` 显示 `Docker Compose version v5.8.1`。
- 本章新建 `~/price-stack` 目录放 compose.yaml（仓库里是 `code/ch18/price-stack/`），命令都在这个目录里执行。三个目录并列：

```text
~/
├── PriceApi/       第 14 章
├── price-web/      第 17 章
└── price-stack/    本章：只放 compose.yaml
```

先把上一章手工启动的容器删掉，避免端口冲突：

```bash
docker rm -f web price-api price-boot
mkdir ~/price-stack
cd ~/price-stack
```

本章有 3 个新概念：**compose.yaml（服务的写法）**、**Compose 项目与它自动建的网络**、**up / down 等 Compose 命令**。

> 💡 本章输出是实测的，Docker Compose v5.8.1。

---

## 18.1 第一个 compose.yaml

### 🖼 图解

![第 17 章的手工命令和 compose.yaml 的写法一一对应](images/ch18-map.png)

### 💻 动手

```bash
nano compose.yaml
```

```yaml
# compose.yaml：价格系统 = 后端（.NET）+ 前端（nginx）
# 在 ~/price-stack 目录里执行 docker compose up -d
services:
  # 服务名 price-api 就是其他容器访问它时用的名字（nginx 配置里写的就是它）
  price-api:
    build: ../PriceApi          # 用 ../PriceApi 目录里的 Dockerfile 构建
    image: price-api:1.2        # 构建出来的镜像叫这个名字
    environment:
      TZ: Asia/Shanghai

  web:
    build: ../price-web
    image: price-web:2.0
    ports:
      - "8080:80"               # 等同于 docker run -p 8080:80
    depends_on:
      - price-api               # 先启动 price-api，再启动 web
```

### YAML 的写法规则

compose.yaml 用的是 YAML 格式。只需要记住四条：

| 规则 | 例子 |
|---|---|
| **用空格缩进表示层级，不能用 Tab**。同一层的缩进必须对齐 | `services:` 下面的 `price-api:` 缩进 2 格，它下面的 `build:` 缩进 4 格 |
| `名字: 值`，冒号后面要有一个空格 | `TZ: Asia/Shanghai` |
| 列表的每一项以 `- ` 开头 | `ports:` 下面的 `- "8080:80"` |
| `#` 后面是注释 | |

端口 `"8080:80"` 加了引号：YAML 会把某些“数字:数字”的写法当成六十进制的数（比如 `22:22`），加引号让它保持原样。端口映射**一律加引号**。

### 每一项的意思

| 项 | 意思 | 对应的 docker 命令 |
|---|---|---|
| `services:` | 下面列出这个项目里的所有服务 | |
| `price-api:`、`web:` | 服务名。**服务名就是网络里的名字**，其他服务用它访问这个服务 | `--name`（容器名另有规则，见 18.2） |
| `build: ../PriceApi` | 构建上下文的路径，相对于 compose.yaml 所在目录 | `docker build ../PriceApi` |
| `image: price-api:1.2` | 有 build 时，表示构建出来的镜像叫这个名字；没有 build 时，表示直接用这个镜像 | `-t price-api:1.2` |
| `environment:` | 环境变量，每行 `名字: 值` | `-e TZ=Asia/Shanghai` |
| `ports:` | 端口映射列表 | `-p 8080:80` |
| `depends_on:` | 依赖哪些服务，Compose 会先启动它们 | （手工时靠你记住顺序） |

没写网络：Compose 会自动给这个项目建一个网络，所有服务都接在上面（18.2 节）。

### 让 Compose 帮你检查文件

```bash
docker compose config
```

```text
name: price-stack
services:
  price-api:
    environment:
      TZ: Asia/Shanghai
    image: price-api:1.2
    networks:
      default: null
    build:
      context: /home/zhang/PriceApi
      dockerfile: Dockerfile
  web:
    image: price-web:2.0
    networks:
      default: null
    build:
      context: /home/zhang/price-web
      dockerfile: Dockerfile
    depends_on:
      price-api:
        condition: service_started
        required: true
    ports:
      - mode: ingress
        target: 80
        published: "8080"
        protocol: tcp
networks:
  default:
    name: price-stack_default
```

（实测机器的主目录不是 `/home/zhang`，`context` 那两行换成了你的机器上会显示的路径。）

`docker compose config` 把文件补全成完整的形式输出：相对路径变成了完整路径，`depends_on` 补上了默认的 `condition: service_started`（第 19 章会改它），端口写成了 `target`（容器端口）和 `published`（主机端口），还多出了一个名叫 `price-stack_default` 的网络。文件有错时，它会报出错误（见“改坏一处”）。

## 18.2 docker compose up

### 💻 动手

```bash
docker compose up -d
```

```text
 Image price-api:1.2 Pulling
 Image price-web:2.0 Pulling
 Image price-web:2.0 pull access denied for price-web, repository does not exist or may require 'docker login'
 Image price-api:1.2 pull access denied for price-api, repository does not exist or may require 'docker login'
 Image price-web:2.0 Building
 Image price-api:1.2 Building
……（两个镜像的构建过程，和 docker build 的输出一样）
 Image price-api:1.2 Built
 Image price-web:2.0 Built
 Network price-stack_default Creating
 Network price-stack_default Created
 Container price-stack-price-api-1 Creating
 Container price-stack-price-api-1 Created
 Container price-stack-web-1 Creating
 Container price-stack-web-1 Created
 Container price-stack-price-api-1 Starting
 Container price-stack-price-api-1 Started
 Container price-stack-web-1 Starting
 Container price-stack-web-1 Started
```

（实测时第 14、17 章构建过的同名镜像已经删掉了。如果你本机已经有 `price-api:1.2` 和 `price-web:2.0`，Compose 会直接用它们，不会构建，见 18.4 节。注意 `~/PriceApi` 里现在是第 14 章练习加过接口的代码（第 17 章用的 1.3），这里构建出来的镜像名却是 1.2，名字和内容对不上；本章只是为了演示 Compose，不影响结果。第 25 章会讲为什么每个版本都要用新的标签。）

### 🔍 看结果

| 输出 | 含义 |
|---|---|
| `Pulling` → `pull access denied` | 本地没有这个镜像，Compose 先试着从 Docker Hub 下载。`price-api` 是你自己的镜像名，Docker Hub 上没有，所以失败。**这两行是正常现象**，接下来它就会用 build 构建 |
| `Building` → `Built` | 按 `build:` 构建镜像，两个服务同时构建 |
| `Network price-stack_default Created` | 自动建的网络，名字是“项目名_default” |
| `Container price-stack-price-api-1 Created` | 容器名是“项目名-服务名-编号” |
| price-api 先 `Started`，web 后 `Started` | `depends_on` 的效果 |

![目录名就是项目名，决定网络名和容器名；服务名在网络里可以当作主机名](images/ch18-names.png)

**项目名**默认就是 compose.yaml 所在目录的名字 `price-stack`。网络名、容器名都以它开头，所以同一台机器上两个不同目录里的 compose.yaml 不会互相干扰。

看状态：

```bash
docker compose ps
```

```text
NAME                      IMAGE           COMMAND                  SERVICE     CREATED        STATUS                  PORTS
price-stack-price-api-1   price-api:1.2   "dotnet PriceApi.dll"    price-api   1 second ago   Up Less than a second   8080/tcp
price-stack-web-1         price-web:2.0   "/docker-entrypoint.…"   web         1 second ago   Up Less than a second   0.0.0.0:8080->80/tcp, [::]:8080->80/tcp
```

和 `docker ps` 相比，多了一列 SERVICE（服务名），而且只显示**这个项目**的容器。用普通的 docker 命令也能看到它们：

```bash
docker ps --format 'table {{.Names}}\t{{.Image}}\t{{.Networks}}'
docker network ls --filter name=price
```

```text
NAMES                     IMAGE           NETWORKS
price-stack-web-1         price-web:2.0   price-stack_default
price-stack-price-api-1   price-api:1.2   price-stack_default
NETWORK ID     NAME                  DRIVER    SCOPE
ea0f83e33018   price-stack_default   bridge    local
```

Compose 没有发明新东西，它只是替你执行了 `docker network create`、`docker build`、`docker run`。

访问：

```bash
curl http://localhost:8080/api/health
```

```text
{"status":"ok","machine":"0f6369a31b5b","dotnet":"10.0.16","time":"2026-12-11 18:00:29"}
```

nginx 配置里写的是 `proxy_pass http://price-api:8080`，容器名虽然是 `price-stack-price-api-1`，但在 Compose 的网络里，**服务名 `price-api` 也能解析到它**，所以第 17 章的前端镜像不用改一个字。`time` 是北京时间，`environment` 里的 `TZ` 起作用了。

### 改坏一处试试：去掉 depends_on

先 `docker compose down` 把整套服务拆掉（服务都在运行时，nginx 能找到后端，看不出问题），再把 compose.yaml 里 web 的 `depends_on` 两行删掉，执行 `docker compose up -d`，等 2 秒：

```bash
docker compose ps -a --format '{{.Service}} {{.Status}}'
docker compose logs web 2>&1 | grep 'host not found'
```

```text
price-api Up 2 seconds
web Exited (1) 2 seconds ago
……[emerg] 1#1: host not found in upstream "price-api" in /etc/nginx/conf.d/default.conf:11
```

没有 depends_on，Compose 会同时启动两个容器，nginx 抢先启动时 price-api 还没在网络上登记，就是第 17 章见过的 `host not found in upstream`。实测连续试了 3 次，3 次都是 web 先退出。**有启动先后要求的服务，一定要写 depends_on**。

改回来以后 `docker compose up -d`，Compose 会把退出的 web 重新创建、启动。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | compose.yaml 列出一个项目里的所有服务（镜像、构建、环境变量、端口、依赖），`docker compose up -d` 按它建网络、构建镜像、按顺序启动容器 |
| 业务场景 | 把 compose.yaml 和价格系统的代码放在一起，新同事拿到代码执行 `docker compose up -d`，十几秒后整套系统就在他机器上跑起来了 |
| 反例：什么时候不该用 | 只有一个容器、参数也很简单时（比如临时跑一个 MySQL 试一下），`docker run` 一条命令更直接；Compose 只管一台机器，要把服务分布在很多台服务器上自动调度，是 Kubernetes 这类工具的事 |

## 18.3 Compose 的日常命令

### 🖼 图解

![up 创建或更新，stop/start 只停启，ps/logs/exec 查看，down 删除容器和网络](images/ch18-commands.png)

**所有 Compose 命令都要在 compose.yaml 所在的目录里执行**。换一个目录：

```bash
cd /tmp
docker compose ps
```

```text
no configuration file provided: not found
```

回到 `~/price-stack` 继续。

### 看日志、进容器：用服务名

```bash
docker compose logs --tail 3
```

```text
price-api-1  |       Executed endpoint 'HTTP: GET /api/health'
price-api-1  | info: Microsoft.AspNetCore.Hosting.Diagnostics[2]
price-api-1  |       Request finished HTTP/1.1 GET http://localhost/api/health - 200 - application/json;+charset=utf-8 76.3235ms
web-1        | 2026/12/11 10:00:29 [notice] 1#1: start worker process 34
web-1        | 2026/12/11 10:00:29 [notice] 1#1: start worker process 35
web-1        | 172.18.0.1 - - [11/Dec/2026:10:00:29 +0000] "GET /api/health HTTP/1.1" 200 99 "-" "curl/8.21.0" "-"
```

不写服务名就是所有服务的日志，每行前面标着是哪个服务的。只看一个服务：

```bash
docker compose logs --tail 2 price-api
docker compose exec price-api id
```

```text
price-api-1  | info: Microsoft.AspNetCore.Hosting.Diagnostics[2]
price-api-1  |       Request finished HTTP/1.1 GET http://localhost/api/health - 200 - application/json;+charset=utf-8 76.3235ms
uid=1654(app) gid=1654(app) groups=1654(app)
```

`logs` 的 `--tail`、`-f` 等参数和第 7 章 `docker logs` 一样。`docker compose exec 服务名 命令` 相当于 `docker exec`，不过写服务名就行，不用记容器全名。

### 停止和启动

```bash
docker compose stop
docker compose ps -a
docker compose start
```

```text
 Container price-stack-web-1 Stopping
 Container price-stack-web-1 Stopped
 Container price-stack-price-api-1 Stopping
 Container price-stack-price-api-1 Stopped
NAME                      IMAGE           COMMAND                  SERVICE     CREATED         STATUS                              PORTS
price-stack-price-api-1   price-api:1.2   "dotnet PriceApi.dll"    price-api   3 seconds ago   Exited (0) Less than a second ago
price-stack-web-1         price-web:2.0   "/docker-entrypoint.…"   web         3 seconds ago   Exited (0) 1 second ago
 Container price-stack-price-api-1 Starting
 Container price-stack-price-api-1 Started
 Container price-stack-web-1 Starting
 Container price-stack-web-1 Started
```

停止时先停 web、再停 price-api，启动时反过来，都按 depends_on 的顺序。

### 改了 compose.yaml：再 up 一次

```bash
docker compose up -d
```

```text
 Container price-stack-web-1 Running
 Container price-stack-price-api-1 Running
```

什么都没改，再 up 一次，Compose 发现都在运行且配置一样，什么都不做（`Running`）。**`up -d` 可以放心地反复执行**。

把 web 的端口改成 `"8090:80"`，再 up：

```bash
sed -i 's/"8080:80"/"8090:80"/' compose.yaml
docker compose up -d
docker compose ps --format 'table {{.Service}}\t{{.Ports}}\t{{.Status}}'
```

```text
 Container price-stack-price-api-1 Running
 Container price-stack-web-1 Recreate
 Container price-stack-web-1 Recreated
 Container price-stack-web-1 Starting
 Container price-stack-web-1 Started
SERVICE     PORTS                                     STATUS
price-api   8080/tcp                                  Up 2 seconds
web         0.0.0.0:8090->80/tcp, [::]:8090->80/tcp   Up Less than a second
```

只有配置变了的 web 被重建（Recreate），price-api 不受影响。第 6 章说过端口映射不能改、只能删掉重建，Compose 自动替你做了。

![docker compose up -d 对比文件和正在运行的容器，只重建配置变了的服务](images/ch18-reconcile.png)

（做完把端口改回 `"8080:80"` 再 `docker compose up -d`。）

### 全部删除

```bash
docker compose down
```

```text
 Container price-stack-web-1 Stopping
 Container price-stack-web-1 Stopped
 Container price-stack-web-1 Removing
 Container price-stack-web-1 Removed
 Container price-stack-price-api-1 Stopping
 Container price-stack-price-api-1 Stopped
 Container price-stack-price-api-1 Removing
 Container price-stack-price-api-1 Removed
 Network price-stack_default Removing
 Network price-stack_default Removed
```

容器和网络都删了，**镜像保留**（`docker images` 里 `price-api:1.2`、`price-web:2.0` 还在），下次 up 不用重新构建。如果项目里有数据卷，`down` 也会保留它；加 `-v` 才会删除数据卷，第 19 章有数据库时要特别小心这一点。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `up -d` 让实际情况和 compose.yaml 一致（缺的建、变的重建、没变的不动），`down` 删除容器和网络，`ps`/`logs`/`exec` 按服务名操作 |
| 业务场景 | 改了 compose.yaml 里的一个环境变量，执行 `docker compose up -d`，只有那个服务被重建，其他服务不中断 |
| 反例：什么时候不该用 | 不要在 Compose 管理的容器上用 `docker rm -f` 这类命令手工删改，下次 up 时 Compose 会按文件重建，手工改的东西全部白费；要改就改 compose.yaml |

## 18.4 代码改了，镜像不会自动重新构建

改了 `~/PriceApi` 里的代码，执行 `docker compose up -d`，结果还是旧版本：因为 `price-api:1.2` 这个镜像已经存在，Compose 直接用它。要重新构建，加 `--build`：

![up 时本地已有镜像就直接用，没有才拉取，拉不到再构建；改了代码要加 --build](images/ch18-build-when.png)

```bash
docker compose up -d --build
```

```text
 Image price-web:2.0 Built
 Image price-api:1.2 Built
 Network price-stack_default Created
 Container price-stack-price-api-1 Created
 Container price-stack-web-1 Created
 Container price-stack-price-api-1 Started
 Container price-stack-web-1 Started
```

（这是 `down` 之后执行的，所以容器是新建的 Created；容器已经存在且镜像变了时，显示 Recreate。）构建时照样用第 13 章的缓存，代码没变的服务很快就完成。

> 更新了后端以后，nginx 可能还在用旧的 IP（第 17 章 17.5 节）。用 Compose 时执行 `docker compose restart web`，或者 `docker compose exec web nginx -s reload`。

## 18.5 YAML 写错了会怎样

**缩进不对齐**（web 下面的 `image:` 少缩进了 1 格）：

```bash
docker compose up -d
```

```text
yaml: line 13: did not find expected key
```

**环境变量用了 `=`**（`environment:` 下面写成了 `TZ=Asia/Shanghai`）：

```bash
docker compose config
```

```text
validating /home/zhang/price-stack/compose.yaml: services.price-api.environment must be a mapping
```

`environment` 有两种写法，不能混用：

```yaml
    # 写法一：名字: 值（本教程用这种）
    environment:
      TZ: Asia/Shanghai

    # 写法二：列表，每项是 名字=值
    environment:
      - TZ=Asia/Shanghai
```

“改坏”的那种是在写法一的格式里塞了写法二的内容，Compose 不认。报错会写明是哪个服务的哪个字段（`services.xxx.environment`），照着去看就行。

---

## 🧱 类比

| 东西 | 日常生活里的类比 |
|---|---|
| compose.yaml | 一份宴席菜单：几道菜、每道菜怎么做、先上哪道 |
| `docker compose up -d` | 把菜单交给厨房：没做的做，已经上桌且没改的不动，改了做法的重做 |
| `depends_on` | “汤要在凉菜之后上” |
| 项目名 | 包间号，不同包间的菜不会上错 |
| `docker compose down` | 撤席，桌子收拾干净，但仓库里的食材（镜像）和存酒（数据卷）还在 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `no configuration file provided: not found` | 不在 compose.yaml 所在目录 | `cd` 到那个目录，或者用 `docker compose -f 路径/compose.yaml ...` |
| `up` 时出现 `pull access denied for price-api` | 自己的镜像名在 Docker Hub 上不存在，Compose 先试下载 | 正常现象，后面会接着构建；不想看到可以在服务里加 `pull_policy: build` |
| web `Exited (1)`，日志 `host not found in upstream` | 没写 depends_on，nginx 比后端先启动 | 给 web 加 `depends_on: [price-api]` |
| 改了代码，`up -d` 后还是旧版本 | 镜像已经存在，Compose 不会自动重新构建 | `docker compose up -d --build` |
| `yaml: line N: did not find expected key` | 缩进没对齐，或者用了 Tab | 用空格缩进，同一层严格对齐；用 `docker compose config` 检查 |
| `services.xxx.environment must be a mapping` | environment 的两种写法混用了 | 统一用 `名字: 值` |
| 端口映射没有按预期生效 | 端口没加引号，YAML 把它解析成了别的东西 | 端口一律写成 `"8080:80"` |
| 同一台机器上另一个项目的服务连不上这个项目的服务 | 每个项目有自己的网络，互相隔离 | 正常设计，一套系统放在一个 compose.yaml 里；确实要跨项目互通，可以用 Compose 的外部网络（`networks` 里的 `external: true`），本教程不展开 |

## 🎯 动手练习

**练习 1：把 Spring Boot 也加进来**

在 compose.yaml 里加一个服务 `price-boot`，用第 15 章的 `~/price-boot` 构建，镜像名 `price-boot:1.2`。nginx 镜像换成第 17 章练习 1 做出的 `price-web:2.1`（它有 `/boot-api/` 规则），web 依赖两个后端。

验收标准：

- `docker compose up -d` 后 `docker compose ps` 有三个服务，只有 web 映射了端口；
- `curl http://localhost:8080/boot-api/health` 返回带 `java` 字段的结果。

**练习 2：同一台机器跑两套**

复制一份 `~/price-stack` 到 `~/price-stack-test`，只改 web 的主机端口为 8081，在新目录里 `docker compose up -d`。

验收标准：

- `docker ps` 里能看到两套容器，名字分别以 `price-stack-` 和 `price-stack-test-` 开头；
- `docker network ls` 里有两个网络；
- `curl http://localhost:8080/api/health` 和 `curl http://localhost:8081/api/health` 的 `machine` 不同。

卡住了看文末参考答案。

## 📌 一句话总结

compose.yaml 写清服务、端口和依赖，`up -d` 建起来、`down` 拆掉，服务名就是网络里的名字。

## 下一章

现在后端的数据还在内存里。第 19 章加入 SQL Server，用健康检查保证数据库真正可用了，程序才启动。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：多一个服务就多一段；web 的 depends_on 是列表，写两项。

```yaml
# compose.yaml：.NET + Spring Boot + nginx（第 18 章练习 1）
services:
  price-api:
    build: ../PriceApi
    image: price-api:1.2
    environment:
      TZ: Asia/Shanghai

  price-boot:
    build: ../price-boot
    image: price-boot:1.2
    environment:
      TZ: Asia/Shanghai

  web:
    image: price-web:2.1          # 第 17 章练习 1 构建好的镜像，这里不写 build
    ports:
      - "8080:80"
    depends_on:
      - price-api
      - price-boot
```

```bash
docker compose up -d
docker compose ps --format 'table {{.Service}}\t{{.Ports}}'
sleep 5
curl http://localhost:8080/boot-api/health
```

```text
SERVICE      PORTS
price-api    8080/tcp
price-boot   8080/tcp
web          0.0.0.0:8080->80/tcp, [::]:8080->80/tcp
{"machine":"……","status":"ok","java":"21.0.13.1","time":"……"}
```

Spring Boot 启动要一两秒，第一次访问如果是 502，等几秒再试。

### 练习 2

思路：项目名来自目录名，目录不同，网络和容器名就不同；只有主机端口要错开。

```bash
docker compose -f ~/price-stack/compose.yaml down
cp -r ~/price-stack ~/price-stack-test
cd ~/price-stack-test
sed -i 's/"8080:80"/"8081:80"/' compose.yaml
docker compose up -d
cd ~/price-stack
docker compose up -d
docker ps --format '{{.Names}}'
docker network ls --filter name=price-stack
curl http://localhost:8080/api/health
curl http://localhost:8081/api/health
```

`build: ../PriceApi` 是相对路径，`~/price-stack-test` 和 `~/price-stack` 在同一层，所以照样能找到 `~/PriceApi`。做完在 `~/price-stack-test` 里 `docker compose down`。
