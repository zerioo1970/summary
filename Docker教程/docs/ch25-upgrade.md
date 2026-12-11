# 第 25 章 升级镜像版本而不丢数据

## 这一章解决什么问题

系统上线以后，总会遇到要升级的时候：nginx 出了安全补丁，数据库出了新的累积更新，你自己的程序改了功能要发新版本。

升级容器和升级装在服务器上的软件很不一样。容器不“升级”，而是**用新版本的镜像建一个新容器，替换掉旧容器**。数据放在数据卷里，新容器挂上同一个卷，数据就接上了（第 8 章）。

这一章按“无状态的 nginx → 自己的程序 → 数据库”的顺序实测三种升级，每种都演示怎么回退。数据库是最需要小心的：有些升级做了就退不回去，只能靠备份。

## 开始之前

- 第 5 章：镜像标签（tag）。
- 第 8 章：数据卷。
- 第 11 章：MySQL 容器，`mysqldump`。
- 第 17、20 章：nginx 把 `/api/` 转给 api 服务。
- 第 18、20 章：`~/price-system`，`docker compose build`、`up -d`。
- 第 23 章：备份数据库。
- 25.2 节在 `~/u25` 目录执行，25.3、25.4 节在 `~/price-system` 执行。
- 如果你照着第 24 章把镜像清理光了，本章用到的 nginx:1.28、nginx:1.30 会重新下载，价格系统的 api、web 镜像要先 `docker compose up -d --build` 重新构建；你看到的镜像 ID、下载过程会和书里不同。

本章有 3 个新概念：**固定版本的标签**、**滚动替换容器（改标签 → up -d）**、**数据库的升级和降级**。

> 💡 本章输出都是实测的（Docker 29.10.2、Compose v5.8.1）。SQL Server 只实测了“把 `2022-latest` 换成固定标签”，没有实测跨 CU 升级，相关部分有标注。

---

## 25.1 先把版本号写死

### 🖼 图解

![同一个镜像，三种标签：会不会自己变](images/ch25-tags.png)

### 💻 动手

镜像里的环境变量记着 nginx 的版本号，用 `docker image inspect` 可以查：

```bash
docker image inspect nginx:1.28 --format '{{.Config.Env}}' | tr ' ' '\n' | grep NGINX_VERSION
docker image inspect nginx:1.30 --format '{{index .Config.Env 1}}'
```

```text
NGINX_VERSION=1.28.3
NGINX_VERSION=1.30.9
```

`--format '{{.Config.Env}}'` 输出所有环境变量，`tr ' ' '\n'` 把空格换成换行，`grep` 找出版本号那一行；第二条的 `{{index .Config.Env 1}}` 直接取第 2 个环境变量（从 0 开始数），nginx 镜像里第 2 个正好是 NGINX_VERSION。

再看看 `latest` 是什么：

```bash
docker pull nginx:latest
docker image inspect nginx:latest --format '{{index .Config.Env 1}}'
```

```text
NGINX_VERSION=1.31.11
```

### 🔍 看结果

- `nginx:1.30` 现在指向 1.30.9。nginx 官方发布 1.30.10 时，会把 `1.30` 这个标签挪过去。所以 `1.30` 会变，但只在 1.30.x 里变（修 bug、安全补丁）。
- `nginx:latest` 是 1.31.11。nginx 的单数版本号（1.31）是 mainline（开发线），双数（1.30）才是 stable（稳定线）。**latest 不等于稳定版**，它只是“发布者最近指定的那一个”。
- 不写标签（`image: nginx`）就是 `latest`。

所以 compose.yaml 和 Dockerfile 里的版本号要写清楚，前面各章一直是这么做的：`nginx:1.30`、`mysql:8.4`、`mcr.microsoft.com/dotnet/aspnet:10.0`。需要“任何时候重新部署都一模一样”，就写到最后一级：`nginx:1.30.9`。

### 三件套

- **白话定义**：标签是镜像的名字，发布者可以把它挪到新镜像上；写到越细的一级，越不容易变。
- **业务场景**：你在测试机上用 `nginx:1.30` 测好了，三个月后在新服务器上部署，拉到的是 1.30.x 的新补丁版，行为基本一致。
- **反例**：`latest` 和不写标签。今天部署和下个月部署可能是两个大版本，出了问题都不知道是哪次变的。

---

## 25.2 升级无状态的容器：nginx

无状态，是说容器里没有要保留的数据。网页文件放在主机目录里挂进去，容器随时可以删了重建。

### 🖼 图解

![升级的五个步骤](images/ch25-flow.png)

### 💻 动手

先用旧版本 nginx:1.28 发布一个页面：

```bash
mkdir -p ~/u25/html && cd ~/u25
echo '<h1>价格查询</h1>' > html/index.html
docker run -d --name site -p 8081:80 -v ./html:/usr/share/nginx/html:ro nginx:1.28
curl -sI http://localhost:8081 | grep -i server
```

```text
35e0b6bf12ea9f2566db0c498a4eafd7a8aa1234d299d159ff221f7b50c59153
Server: nginx/1.28.3
```

`curl -sI` 只取响应头，nginx 会在 `Server` 头里报自己的版本号，正好用来确认版本。

升级到 1.30。第一步，先把新镜像拉下来（拉镜像的时候旧容器照常服务，不影响访问）：

```bash
docker pull nginx:1.30
```

```text
...
Status: Image is up to date for nginx:1.30
docker.io/library/nginx:1.30
```

（实测机器上前面各章已经下载过，所以显示 `Image is up to date`，是最新的；第 24 章清理过的话，这里会重新下载。）

第二步，删掉旧容器，用**同样的参数**、新的标签建一个新容器：

```bash
docker rm -f site
docker run -d --name site -p 8081:80 -v ./html:/usr/share/nginx/html:ro nginx:1.30
curl -sI http://localhost:8081 | grep -i server
curl -s http://localhost:8081
```

```text
site
d8aaa2becb78f6aeb42c005d0c94d4082d0b487b0159e0222964d7ff00d5c080
Server: nginx/1.30.9
<h1>价格查询</h1>
```

版本变成了 1.30.9，页面内容不变，因为网页文件在主机的 `html` 目录里，不在容器里。

### 回退

假设 1.30 有问题，退回 1.28：同样的命令，标签改回去。

```bash
docker rm -f site && docker run -d --name site -p 8081:80 -v ./html:/usr/share/nginx/html:ro nginx:1.28
curl -sI http://localhost:8081 | grep -i server
```

```text
site
6a0f3d9e1c84b27a5e9d0c3f1b8a6e2d7c4f9b0a3e5d1c8b2f7a4e6d9c0b3a5e
Server: nginx/1.28.3
```

回退之所以这么快，是因为 `nginx:1.28` 的镜像还在本机。**升级后不要马上删掉旧版本的镜像**，等新版本稳定运行一段时间再按第 24 章清理。

### 🔍 看结果

- 升级 = 拉新镜像 + 删旧容器 + 用同样的参数建新容器。
- 从 `docker rm -f` 到新容器起来，大约有一两秒访问不了。对内部系统通常可以接受，挑没人用的时候做。
- `docker run` 的参数要和原来一模一样，手工敲容易漏（比如漏了 `-v` 或 `--restart`）。这正是用 Compose 的好处：参数都写在文件里，升级只改一个标签。

---

## 25.3 升级自己的程序：api 从 1.0 到 1.1

### 💻 动手

价格系统运行着，先看现在的版本：

```bash
cd ~/price-system
docker compose up -d
docker images 'price-system-*'
```

```text
IMAGE                  ID             DISK USAGE   CONTENT SIZE   EXTRA
price-system-api:1.0   4603004e2d81        356MB          102MB   U    
price-system-web:1.0   07ff95c9efb4        248MB         66.7MB   U    
```

**第 1 步：改代码。** 给 `/api/health` 的返回结果加一个版本号，方便确认升级成功。打开 `api/Program.cs`，在 `status = "ok",` 下面加一行：

```csharp
// 片段：api/Program.cs（/api/health 返回的对象）
    return new
    {
        status = "ok",
        version = "1.1",
        machine = Environment.MachineName,
        db = dbServer,
        time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
    };
```

**第 2 步：改标签。** 打开 compose.yaml，把 api 服务的 `image: price-system-api:1.0` 改成：

```yaml
    image: price-system-api:1.1
```

为什么要换新标签，不直接用 1.0 重新构建？如果新构建的镜像还叫 1.0，旧的 1.0 就被顶替了（第 24 章：Docker 29 下旧镜像直接没了），想回退也没有旧镜像可用。

确认改好了：

```bash
grep -n 'version' api/Program.cs; grep -n 'image: price-system-api' compose.yaml
```

```text
19:        version = "1.1",
45:    image: price-system-api:1.1
```

**第 3 步：构建。**

```bash
docker compose build api
docker images 'price-system-*'
```

```text
...
#17 resolving provenance for metadata file
#17 DONE 0.0s
 Image price-system-api:1.1 Built 
```

```text
IMAGE                  ID             DISK USAGE   CONTENT SIZE   EXTRA
price-system-api:1.0   4603004e2d81        356MB          102MB   U    
price-system-api:1.1   0238a67db4e1        356MB          102MB        
price-system-web:1.0   07ff95c9efb4        248MB         66.7MB   U    
```

1.1 建好了，1.0 还在而且还在用（`U`）。到这一步为止，正在运行的系统一点都没受影响。

**第 4 步：替换容器。**

```bash
docker compose up -d
```

```text
 Container price-system-web-1 Running 
 Container price-system-sqlserver-1 Running 
 Container price-system-api-1 Recreate 
 Container price-system-api-1 Recreated 
 Container price-system-sqlserver-1 Waiting 
 Container price-system-sqlserver-1 Healthy 
 Container price-system-db-init-1 Starting 
 Container price-system-db-init-1 Started 
 Container price-system-db-init-1 Waiting 
 Container price-system-db-init-1 Exited 
 Container price-system-api-1 Starting 
 Container price-system-api-1 Started 
 Container price-system-api-1 Waiting 
 Container price-system-api-1 Healthy 
```

**第 5 步：验证。**

```bash
docker compose ps --format 'table {{.Service}}\t{{.Image}}\t{{.Status}}'
curl -s http://localhost:8080/api/health; echo
curl -s 'http://localhost:8080/api/products?keyword=P-002'; echo
```

```text
SERVICE     IMAGE                                        STATUS
api         price-system-api:1.1                         Up 3 seconds (healthy)
sqlserver   mcr.microsoft.com/mssql/server:2022-latest   Up 23 seconds (healthy)
web         price-system-web:1.0                         Up 13 seconds
```

```text
{"status":"ok","version":"1.1","machine":"ed3ceb384bab","db":"sqlserver","time":"2026-12-11 18:55:42"}
```

```text
[{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":47000.00}]
```

### 🔍 看结果

- `up -d` 只重建了 api（`Recreate`），sqlserver 和 web 是 `Running`，没动。Compose 比较每个服务现在的配置和容器创建时的配置，只有 api 的 image 变了（第 18 章）。
- db-init 又执行了一次（`Started` → `Exited`）。api 依赖它（第 19 章的 `service_completed_successfully`），Compose 每次启动 api 前都会再跑一遍；init.sql 可以重复执行，所以没关系。
- 返回结果里有了 `"version":"1.1"`，P-002 的价格还是第 23 章改过的 47000：数据库没动，数据都在。

### 回退

把 compose.yaml 里的标签改回 `price-system-api:1.0`，再 `up -d`：

```bash
docker compose up -d
curl -s http://localhost:8080/api/health; echo
```

```text
 Container price-system-web-1 Running 
 Container price-system-sqlserver-1 Running 
 Container price-system-api-1 Recreate 
 Container price-system-api-1 Recreated 
 ...（和上面一样，省略）
 Container price-system-api-1 Healthy 
```

```text
{"status":"ok","machine":"e4c0097e9a06","db":"sqlserver","time":"2026-12-11 18:55:48"}
```

没有 `version` 了，退回了 1.0。`price-system-api:1.0` 镜像已经存在，Compose 直接用它，不会重新构建。确认没问题后，再把标签改回 1.1、`up -d`，回到新版本。

> 注意：标签改回 1.0 时，`api/Program.cs` 里还是 1.1 的代码。如果这时执行 `docker compose build api` 或 `up -d --build`，会用 1.1 的代码构建出一个叫 1.0 的镜像，把真正的 1.0 顶替掉。回退时**不要加 `--build`**。代码的版本要靠 Git 管理（打标签、切分支），这已经超出本书范围。

![回退时不加 --build 直接用旧镜像；加了 --build 会用新代码构建出“1.0”，顶替真正的旧版本](images/ch25-no-build.png)

### 改坏一处试试：只重建了 api，页面却报 502

![为什么只重建 api，nginx 却报 502](images/ch25-502.png)

上面的实测一切正常，是因为新 api 容器碰巧分到了和旧容器一样的 IP。我们故意让它分到一个新 IP：先停掉 api，让一个临时容器占住它原来的 IP，再重建 api。

```bash
docker inspect price-system-api-1 --format '{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}'
docker compose stop api
docker run -d --name squat --network price-system_default alpine:3.24 sleep 1000
docker inspect squat --format '{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}'
docker compose up -d --force-recreate api
docker inspect price-system-api-1 --format '{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}'
```

```text
172.18.0.3
```

```text
172.18.0.3
```

```text
172.18.0.5
```

（中间几条命令的输出省略。）api 原来是 172.18.0.3，现在 squat 占了这个 IP，新的 api 是 172.18.0.5。`--force-recreate` 表示即使配置没变也重建容器。

```bash
curl -s -i http://localhost:8080/api/health | head -1
docker compose logs web 2>&1 | grep error | tail -1
```

```text
HTTP/1.1 502 Bad Gateway
```

```text
web-1  | 2026/12/11 10:58:11 [error] 31#31: *1 connect() failed (111: Connection refused) while connecting to upstream, client: 172.18.0.1, server: _, request: "GET /api/health HTTP/1.1", upstream: "http://172.18.0.3:8080/api/health", host: "localhost:8080"
```

nginx 日志里写着 `upstream: "http://172.18.0.3:8080"`：它还在连旧 IP。原因是第 20 章的 `proxy_pass http://api:8080;` 里的 `api` 这个名字（第 17 章讲过同样的现象），nginx 只在启动时解析一次，之后一直用解析到的 IP。重启 nginx 让它重新解析：

```bash
docker compose restart web
sleep 2
curl -s http://localhost:8080/api/health; echo
docker rm -f squat
```

```text
 Container price-system-web-1 Restarting 
 Container price-system-web-1 Started 
{"status":"ok","version":"1.1","machine":"9887b0fbb6c1","db":"sqlserver","time":"2026-12-11 19:00:15"}
```

恢复了。所以**重建后端以后，顺手 `docker compose restart web`**，即使这次没出 502，也能避免下次碰上。

---

## 25.4 升级数据库

### 🖼 图解

![数据库升级：能不能退回去，看跨了多大的版本](images/ch25-db.png)

数据库升级和前两种不一样：新版本的数据库启动时，会**改写**数据卷里的数据文件，把它们升级成新格式。改完以后旧版本还能不能读，取决于跨了多大的版本。

我们用 MySQL 实测（镜像小、启动快），SQL Server 的规则是同样的思路。

### 补丁版本：8.4.11 → 8.4.13

用 8.4.11 建一个库，放两行数据：

```bash
cd ~/u25 && mkdir -p backup
docker run -d --name mysql -e MYSQL_ROOT_PASSWORD='Root#2026' -e MYSQL_DATABASE=pricedemo \
  -v mysql25:/var/lib/mysql mysql:8.4.11
# 等 20 秒左右，MySQL 初始化完成
docker exec mysql mysql -uroot -p'Root#2026' pricedemo -e "CREATE TABLE products(code VARCHAR(20) PRIMARY KEY, name VARCHAR(50), price DECIMAL(10,2)); INSERT INTO products VALUES ('P-001','彩超主机 X5',680000),('P-002','凸阵探头 C5-1',45000);"
docker exec mysql mysql -uroot -p'Root#2026' -N -e 'SELECT VERSION(); SELECT COUNT(*) FROM pricedemo.products'
```

```text
8.4.11
2
```

`-N` 表示不输出列名。（mysql 命令会提示 `Using a password on the command line interface can be insecure.`，以下输出都省略这一行。）

**升级前先备份**（第 11 章的 mysqldump）：

```bash
docker exec mysql sh -c 'mysqldump -uroot -p"$MYSQL_ROOT_PASSWORD" --databases pricedemo' > backup/pricedemo-8.4.11.sql
ls -l backup
```

```text
total 4
-rw-r--r-- 1 zhang zhang 2261 Dec 11 10:49 pricedemo-8.4.11.sql
```

`--databases pricedemo` 会在备份文件里带上 `CREATE DATABASE` 语句，恢复时不用先建库。

换成 8.4.13，挂同一个卷：

```bash
docker stop mysql && docker rm mysql
docker run -d --name mysql -e MYSQL_ROOT_PASSWORD='Root#2026' -v mysql25:/var/lib/mysql mysql:8.4.13
docker exec mysql mysql -uroot -p'Root#2026' -N -e 'SELECT VERSION(); SELECT code,price FROM pricedemo.products'
docker logs mysql 2>&1 | grep -i -E 'upgrad|ready for connections'
```

```text
8.4.13
P-001	680000.00
P-002	45000.00
```

```text
2026-12-11T10:49:43.381228Z 4 [System] [MY-013381] [Server] Server upgrade from '80411' to '80413' started.
2026-12-11T10:49:50.838344Z 4 [System] [MY-013381] [Server] Server upgrade from '80411' to '80413' completed.
2026-12-11T10:49:51.070443Z 0 [System] [MY-011323] [Server] X Plugin ready for connections. Bind-address: '::' port: 33060, socket: /var/run/mysqld/mysqlx.sock
2026-12-11T10:49:51.070491Z 0 [System] [MY-010931] [Server] /usr/sbin/mysqld: ready for connections. Version: '8.4.13'  socket: '/var/run/mysqld/mysqld.sock'  port: 3306  MySQL Community Server - GPL.
```

日志里的 `Server upgrade from '80411' to '80413'` 就是 MySQL 在改写数据文件，用了 7 秒。数据都在。

再退回 8.4.11 试试：

```bash
docker stop mysql && docker rm mysql
docker run -d --name mysql -e MYSQL_ROOT_PASSWORD='Root#2026' -v mysql25:/var/lib/mysql mysql:8.4.11
docker exec mysql mysql -uroot -p'Root#2026' -N -e 'SELECT VERSION(); SELECT COUNT(*) FROM pricedemo.products'
docker logs mysql 2>&1 | grep -i downgrad
```

```text
8.4.11
2
```

```text
2026-12-11T10:49:55.765279Z 4 [System] [MY-014064] [Server] Server downgrade from '80413' to '80411' started.
2026-12-11T10:49:57.145617Z 4 [System] [MY-014064] [Server] Server downgrade from '80413' to '80411' completed.
```

8.4 这个长期支持版（LTS）里，补丁版本之间可以升也可以降。

### 大版本：8.4 → 9.7

```bash
docker stop mysql && docker rm mysql
docker run -d --name mysql -e MYSQL_ROOT_PASSWORD='Root#2026' -v mysql25:/var/lib/mysql mysql:9.7
docker exec mysql mysql -uroot -p'Root#2026' -N -e 'SELECT VERSION(); SELECT COUNT(*) FROM pricedemo.products'
```

```text
9.7.4
2
```

升级也成功了。现在假设 9.7 和你的程序不兼容，要退回 8.4.13：

```bash
docker stop mysql && docker rm mysql
docker run -d --name mysql -e MYSQL_ROOT_PASSWORD='Root#2026' -v mysql25:/var/lib/mysql mysql:8.4.13
sleep 25
docker ps -a --filter name=mysql --format '{{.Names}} {{.Status}}'
docker logs mysql 2>&1 | grep ERROR
```

```text
mysql Exited (1) 23 seconds ago
```

```text
2026-12-11T10:52:38.675388Z 1 [ERROR] [MY-014061] [InnoDB] Invalid MySQL server downgrade: Cannot downgrade from 90704 to 80413. Downgrade is only permitted between patch releases.
2026-12-11T10:52:38.990159Z 1 [ERROR] [MY-010334] [Server] Failed to initialize DD Storage Engine
2026-12-11T10:52:38.990356Z 0 [ERROR] [MY-010020] [Server] Data Dictionary initialization failed.
2026-12-11T10:52:38.990385Z 0 [ERROR] [MY-010119] [Server] Aborting
```

`Cannot downgrade from 90704 to 80413. Downgrade is only permitted between patch releases.`：不能从 9.7.4 降到 8.4.13，只允许在补丁版本之间降级。**数据卷已经被 9.7 改写，8.4 读不了了。**

### 从备份恢复

这时唯一的办法是用升级前的备份：新建一个空卷，用 8.4.13 启动，导入备份文件。

```bash
docker rm -f mysql
docker volume rm mysql25 && docker volume create mysql25
docker run -d --name mysql -e MYSQL_ROOT_PASSWORD='Root#2026' -v mysql25:/var/lib/mysql mysql:8.4.13
# 等 20 秒左右初始化完成
docker exec -i mysql sh -c 'mysql -uroot -p"$MYSQL_ROOT_PASSWORD"' < backup/pricedemo-8.4.11.sql
docker exec mysql mysql -uroot -p'Root#2026' -N -e 'SELECT VERSION(); SELECT code,price FROM pricedemo.products'
```

```text
8.4.13
P-001	680000.00
P-002	45000.00
```

数据回来了。`docker exec -i` 只保留 `-it` 里的 `-i`（第 4 章：保持输入通道打开），不要 `-t`（终端）：`<` 把主机上的备份文件当作输入，交给容器里的 mysql 命令执行。

> ⚠ 实际工作中，删掉被 9.7 改写过的卷之前，最好先按第 23 章把它也打包留一份，万一备份文件有问题还有退路。演示里省略了这一步。

用完清理：

```bash
docker rm -f mysql && docker volume rm mysql25
```

### SQL Server：先把 2022-latest 固定下来

价格系统的 compose.yaml 用的是 `mcr.microsoft.com/mssql/server:2022-latest`。`2022-latest` 会随着微软发布新的累积更新（CU）而变。哪天你在新服务器上 `docker compose up -d`，拉到的就可能是另一个 CU。先查清楚现在用的是哪个版本：

```bash
cd ~/price-system
docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' \
  -h -1 -Q 'SET NOCOUNT ON; SELECT @@VERSION' | head -1
```

```text
Microsoft SQL Server 2022 (RTM-CU28-GDR) (KB5133578) - 16.0.4335.5 (X64) 
```

`-h -1` 表示不输出列标题。现在是 CU28 加一个安全补丁（GDR）。微软镜像对应的固定标签是 `2022-CU28-GDR1-ubuntu-22.04`（标签列表在微软镜像仓库的页面上查）。拉下来看看：

```bash
docker pull mcr.microsoft.com/mssql/server:2022-CU28-GDR1-ubuntu-22.04
docker images mcr.microsoft.com/mssql/server
```

```text
Digest: sha256:aa8b3d8c1fcfbc2613c30c9f47df4cdb83cca7d1af3793809be23d9268dc8aff
Status: Downloaded newer image for mcr.microsoft.com/mssql/server:2022-CU28-GDR1-ubuntu-22.04
mcr.microsoft.com/mssql/server:2022-CU28-GDR1-ubuntu-22.04
```

```text
IMAGE                                                        ID             DISK USAGE   CONTENT SIZE   EXTRA
mcr.microsoft.com/mssql/server:2022-CU28-GDR1-ubuntu-22.04   aa8b3d8c1fcf       2.19GB          485MB   U    
mcr.microsoft.com/mssql/server:2022-latest                   aa8b3d8c1fcf       2.19GB          485MB   U    
```

两个标签的 ID 都是 `aa8b3d8c1fcf`，是同一个镜像，几乎没有下载任何东西。把 compose.yaml 里 sqlserver 和 db-init 两处的 `2022-latest` 都换成固定标签：

```bash
sed -i 's#mssql/server:2022-latest#mssql/server:2022-CU28-GDR1-ubuntu-22.04#' compose.yaml
grep -n 'image:' compose.yaml
```

```text
14:    image: mcr.microsoft.com/mssql/server:2022-CU28-GDR1-ubuntu-22.04
33:    image: mcr.microsoft.com/mssql/server:2022-CU28-GDR1-ubuntu-22.04
45:    image: price-system-api:1.1
62:    image: price-system-web:1.0
```

`sed -i 's#旧#新#'` 直接在文件里替换（用 `#` 当分隔符，因为内容里有 `/`）。然后：

```bash
docker compose pull sqlserver db-init
docker compose up -d
```

```text
 Image mcr.microsoft.com/mssql/server:2022-CU28-GDR1-ubuntu-22.04 Pulling 
 Image mcr.microsoft.com/mssql/server:2022-CU28-GDR1-ubuntu-22.04 Pulled 
```

```text
 Container price-system-api-1 Running 
 Container price-system-web-1 Running 
 Container price-system-sqlserver-1 Recreate 
 Container price-system-sqlserver-1 Recreated 
 Container price-system-db-init-1 Recreate 
 Container price-system-db-init-1 Recreated 
 Container price-system-sqlserver-1 Starting 
 Container price-system-sqlserver-1 Started 
 Container price-system-sqlserver-1 Waiting 
 Container price-system-sqlserver-1 Healthy 
 Container price-system-db-init-1 Starting 
 Container price-system-db-init-1 Started 
 Container price-system-db-init-1 Waiting 
 Container price-system-db-init-1 Exited 
 Container price-system-api-1 Waiting 
 Container price-system-api-1 Healthy 
```

```bash
docker compose ps --format 'table {{.Service}}\t{{.Image}}\t{{.Status}}'
curl -s 'http://localhost:8080/api/products?keyword=P-002'; echo
```

```text
SERVICE     IMAGE                                                        STATUS
api         price-system-api:1.1                                         Up 11 seconds (healthy)
sqlserver   mcr.microsoft.com/mssql/server:2022-CU28-GDR1-ubuntu-22.04   Up 6 seconds (healthy)
web         price-system-web:1.0                                         Up 11 seconds
```

```text
[{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":47000.00}]
```

`docker compose pull 服务名` 只拉指定服务的镜像。镜像名变了，Compose 重建了 sqlserver（和用同一镜像的 db-init），数据卷不动，数据都在。api 没有重建，它的数据库连接断开后会自动重连，查询照常。

本章修改后的 compose.yaml 见仓库 `code/ch25/price-system/compose.yaml`。

### SQL Server 以后升级到新的 CU

以后微软发布了新的 CU，比如 CU29，步骤和 MySQL 一样：

1. 按第 23 章用 `BACKUP DATABASE` 备份，把 .bak 拷到容器外；
2. 把两处标签改成新 CU 的标签；
3. `docker compose pull sqlserver db-init`，`docker compose up -d`；
4. `docker compose logs sqlserver` 看启动日志，`SELECT @@VERSION` 确认版本，`curl` 确认接口正常。

> ⚠ 跨 CU 升级本书没有实机验证。SQL Server 启动时会对系统库执行升级脚本，退回旧 CU 是否可行微软没有保证；跨大版本（比如 2022 → 2025）则一定退不回去：新版本升级过的数据库不能在旧版本上打开。所以和 MySQL 一样，**把升级前的备份当作唯一可靠的退路**，大版本升级先在测试环境用备份试一遍。

---

## 🧱 类比

| 东西 | 日常生活里的类比 |
|---|---|
| `latest` 标签 | “给我来一份今天的招牌菜”，每天可能都不一样 |
| `1.30` / `1.30.9` | “来一份宫保鸡丁” / “来一份 3 月 1 日那锅宫保鸡丁” |
| 改标签 + `up -d` | 换一台新机器顶上，原料（数据卷）原样搬过去 |
| 留着旧镜像 | 旧机器先别扔，新机器出问题马上换回来 |
| 数据库大版本升级 | 把文件存成新版 Office 格式，旧版 Office 打不开了，只能找升级前的备份 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 过了一段时间重新部署，程序行为变了 | 用了 `latest` 或没写标签，拉到了新的大版本 | compose.yaml 和 Dockerfile 里写明版本号 |
| 想回退，但旧版本的镜像没了 | 新版本用了同一个标签构建，把旧镜像顶替了；或升级后马上清理了旧镜像 | 每个版本用新标签；稳定运行一段时间后再清理 |
| 重建 api 后，页面接口报 502，nginx 日志里 upstream 是旧 IP | nginx 启动时解析一次 `api` 的 IP，之后不再更新 | `docker compose restart web` |
| 数据库换回旧版本后起不来：`Cannot downgrade from 90704 to 80413` | 大版本升级改写了数据文件，旧版本读不了 | 用升级前的备份恢复到新卷；升级前一定先备份 |
| 回退时 `up -d --build` 后，“旧版本”里却是新代码 | 用当前（新）代码构建出了旧标签的镜像 | 回退时不加 `--build`，直接用已有的旧镜像 |

## 🎯 动手练习

**练习 1：把 api 再升级到 1.2**

照 25.3 节的五个步骤，把 `/api/health` 里的版本号改成 `"1.2"`，镜像标签改成 `price-system-api:1.2`，只重建 api，然后重启 web。

验收标准：

- `curl -s http://localhost:8080/api/health` 里有 `"version":"1.2"`；
- `docker images price-system-api` 里 1.0、1.1、1.2 都在，1.2 标着 `U`；
- `curl -s 'http://localhost:8080/api/products?keyword=P-002'` 价格还是 47000。

**练习 2：把 web 的基础镜像换成 nginx:1.30-alpine**

第 5 章讲过 `nginx:1.30-alpine`：基于 Alpine 的精简版，比 `nginx:1.30` 小很多。把 `web/Dockerfile` 第 2 阶段的 `FROM nginx:1.30` 换成 `FROM nginx:1.30-alpine`，标签改成 `price-system-web:1.1`，升级 web。

验收标准：

- `curl -sI http://localhost:8080` 的 `Server` 是 `nginx/1.30.9`，页面和接口都正常；
- `docker images price-system-web` 里 1.1 比 1.0 小。

卡住了看文末参考答案。

## 📌 一句话总结

写死版本号，每次升级用新标签，先备份再改标签 `up -d`；数据库大版本升级退不回去，只能靠备份。

## 下一章

系统升级好了，还有一个隐患没处理：Docker 发布的端口不受 Ubuntu 防火墙 UFW 的控制。第 26 章实测这个问题，并给出两种挡住外部访问的办法。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：改代码、改标签、`build api`、`up -d api` 只动 api，最后 `restart web` 防止 502。

```bash
cd ~/price-system
sed -i 's/version = "1.1"/version = "1.2"/' api/Program.cs
sed -i 's/image: price-system-api:1.1/image: price-system-api:1.2/' compose.yaml
docker compose build api
docker compose up -d api
docker compose restart web
curl -s http://localhost:8080/api/health; echo
docker images price-system-api
curl -s 'http://localhost:8080/api/products?keyword=P-002'; echo
```

```text
{"status":"ok","version":"1.2","machine":"8ab75f8b1d8b","db":"sqlserver","time":"2026-12-11 19:04:28"}
```

```text
IMAGE                  ID             DISK USAGE   CONTENT SIZE   EXTRA
price-system-api:1.0   4603004e2d81        356MB          102MB        
price-system-api:1.1   0238a67db4e1        356MB          102MB        
price-system-api:1.2   095873505b37        356MB          102MB   U    
```

```text
[{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":47000.00}]
```

`docker compose up -d api` 写了服务名，只处理 api 和它依赖的服务（sqlserver、db-init），web 不会被重建。

### 练习 2

思路：改的是 Dockerfile 的基础镜像，同样要换新标签，回退时才有 1.0 可用。第 1 阶段（node 构建）没变，用的是构建缓存，很快。

```bash
cd ~/price-system
sed -i 's/^FROM nginx:1.30$/FROM nginx:1.30-alpine/' web/Dockerfile
sed -i 's/image: price-system-web:1.0/image: price-system-web:1.1/' compose.yaml
grep -n '^FROM' web/Dockerfile
docker compose build web
docker compose up -d web
curl -sI http://localhost:8080 | grep -i server
curl -s 'http://localhost:8080/api/products?keyword=P-002'; echo
docker images price-system-web
```

```text
3:FROM node:24 AS build
15:FROM nginx:1.30-alpine
```

```text
Server: nginx/1.30.9
```

```text
[{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":47000.00}]
```

```text
IMAGE                  ID             DISK USAGE   CONTENT SIZE   EXTRA
price-system-web:1.0   07ff95c9efb4        248MB         66.7MB        
price-system-web:1.1   cf0bea5b62f4        100MB         28.6MB   U    
```

镜像从 248 MB 降到 100 MB。nginx 版本还是 1.30.9，配置文件 `default.conf` 在两种镜像里位置一样，不用改。
