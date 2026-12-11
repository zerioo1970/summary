# 第 11 章 用容器跑 MySQL 8.4

## 这一章解决什么问题

在 Ubuntu 上直接安装 MySQL，要加软件源、改配置文件、设 root 密码、建库建用户，卸载时还删不干净。想同时装两个版本就更麻烦。用容器跑 MySQL，一条 `docker run` 就能得到一个带着库、表、示例数据的 MySQL，删掉也干干净净。

但数据库和 nginx 不同：它有密码、有要永久保存的数据、启动要花几秒钟初始化、建表脚本要在第一次启动时执行。前面几章学的环境变量、数据卷、网络、端口映射，在这一章全部用上。

## 开始之前

- 第 8 章：数据卷 `-v 卷名:路径`、目录挂载 `-v ./目录:路径:ro`。
- 第 9 章：环境变量 `-e`。
- 第 10 章：自定义网络，容器之间用名字访问。
- 本章在主目录下新建 `mysql-demo` 目录，命令都在这个目录里执行：

```bash
mkdir -p ~/mysql-demo/init
cd ~/mysql-demo
```

本章有 3 个新概念：**MySQL 镜像的初始化环境变量**、**初始化脚本目录（docker-entrypoint-initdb.d）**、**从容器外连接数据库**。

> 💡 本章输出是实测的，MySQL 版本 8.4.13。镜像约 250 MB（解压后约 1.1 GB），第一次下载要一点时间。

---

## 11.1 不给密码，MySQL 起不来

### 💻 动手

```bash
docker pull mysql:8.4
docker run -d --name mysql84 mysql:8.4
docker ps -a --filter name=mysql84 --format '{{.Status}}'
```

等 3 秒左右再执行最后一条：

```text
Exited (1) 2 seconds ago
```

容器启动后马上退出了，退出码 1（出错）。第 7 章说过，容器起不来先看日志：

```bash
docker logs mysql84
```

```text
2026-12-11 07:50:39+00:00 [Note] [Entrypoint]: Entrypoint script for MySQL Server 8.4.13.1-1.el9 started.
2026-12-11 07:50:39+00:00 [Note] [Entrypoint]: Switching to dedicated user 'mysql'
2026-12-11 07:50:39+00:00 [Note] [Entrypoint]: Entrypoint script for MySQL Server 8.4.13.1-1.el9 started.
2026-12-11 07:50:39+00:00 [ERROR] [Entrypoint]: Database is uninitialized and password option is not specified
    You need to specify one of the following as an environment variable:
    - MYSQL_ROOT_PASSWORD
    - MYSQL_ALLOW_EMPTY_PASSWORD
    - MYSQL_RANDOM_ROOT_PASSWORD
```

### 🔍 看结果

日志写得很清楚：数据库还没初始化（uninitialized），也没给密码选项，你必须设下面三个环境变量之一。

| 变量 | 效果 | 用不用 |
|---|---|---|
| `MYSQL_ROOT_PASSWORD` | 设定 root 密码 | 本教程用这个 |
| `MYSQL_ALLOW_EMPTY_PASSWORD` | root 不要密码 | 不要用，谁都能连 |
| `MYSQL_RANDOM_ROOT_PASSWORD` | 随机生成一个，打印在日志里 | 可以，但要记得去日志里抄 |

`Switching to dedicated user 'mysql'` 说明 MySQL 不以 root 运行，而是用镜像里的 mysql 用户，这是安全的做法。

```bash
docker rm mysql84
```

## 11.2 带初始化地启动 MySQL

### 🖼 图解

![docker run 启动 MySQL 时 -e、-v、--network、-p 各自的作用](images/ch11-mysql-parts.png)

### 准备建表脚本

在 `~/mysql-demo/init/` 下建一个 SQL 文件（仓库里的 `code/ch11/init/01-schema.sql`）：

```bash
nano init/01-schema.sql
```

```sql
-- init/01-schema.sql：只在数据卷第一次初始化时执行
CREATE TABLE products (
  id    INT PRIMARY KEY AUTO_INCREMENT,
  code  VARCHAR(20)   NOT NULL UNIQUE,
  name  VARCHAR(100)  NOT NULL,
  price DECIMAL(10,2) NOT NULL
);

INSERT INTO products (code, name, price) VALUES
  ('P-001', '彩超主机 X5',   680000.00),
  ('P-002', '凸阵探头 C5-1',  45000.00),
  ('P-003', '耦合剂 250ml',      18.50);
```

脚本里没有 `CREATE DATABASE` 和 `USE`，因为下面会用 `MYSQL_DATABASE` 让镜像先建好库，然后**在这个库里**执行脚本。

### 💻 动手

```bash
docker network create price-net
docker run -d --name mysql84 \
  --network price-net \
  -e MYSQL_ROOT_PASSWORD='Root#2026' \
  -e MYSQL_DATABASE=pricedb \
  -e MYSQL_USER=price \
  -e MYSQL_PASSWORD='Price#2026' \
  -e TZ=Asia/Shanghai \
  -v mysql-data:/var/lib/mysql \
  -v ./init:/docker-entrypoint-initdb.d:ro \
  -p 127.0.0.1:3306:3306 \
  mysql:8.4
```

密码里有 `#`，用单引号括起来，防止 bash 误解（`#` 在 bash 里可能被当成注释开头）。

| 参数 | 作用 |
|---|---|
| `MYSQL_ROOT_PASSWORD` | root 的密码 |
| `MYSQL_DATABASE=pricedb` | 第一次启动时建一个叫 pricedb 的库 |
| `MYSQL_USER` / `MYSQL_PASSWORD` | 第一次启动时建一个普通用户 price，并给它 pricedb 的全部权限 |
| `-v mysql-data:/var/lib/mysql` | MySQL 的数据目录接到数据卷，删容器不丢数据 |
| `-v ./init:/docker-entrypoint-initdb.d:ro` | 建表脚本目录，只读挂进去 |
| `-p 127.0.0.1:3306:3306` | 只让本机的工具连接（11.4 节）；只给其他容器用时可以不加 |

### 改坏一处试试：刚启动就去连

启动后马上执行查询：

```bash
docker exec mysql84 mysql -uprice -p'Price#2026' pricedb -e 'SELECT 1'
```

```text
mysql: [Warning] Using a password on the command line interface can be insecure.
ERROR 2002 (HY000): Can't connect to local MySQL server through socket '/var/run/mysqld/mysqld.sock' (2)
```

容器已经是 Up 了，但 MySQL 还在初始化，没有开始接受连接。**容器 Up 不等于数据库可以用**。这一点在第 19 章用 Compose 同时启动程序和数据库时非常关键。

第一行 `[Warning]` 是提醒你“在命令行里写密码不安全”（别人用 `ps` 能看到），学习时可以忽略，11.3 节有不在命令行写密码的方法。

### 看初始化过程

等十几秒，看日志里的关键行：

```bash
docker logs mysql84 2>&1 | grep -E 'Entrypoint|mysqld: ready for connections'
```

```text
2026-12-11 15:50:42+08:00 [Note] [Entrypoint]: Entrypoint script for MySQL Server 8.4.13.1-1.el9 started.
2026-12-11 15:50:43+08:00 [Note] [Entrypoint]: Switching to dedicated user 'mysql'
2026-12-11 15:50:43+08:00 [Note] [Entrypoint]: Entrypoint script for MySQL Server 8.4.13.1-1.el9 started.
2026-12-11 15:50:43+08:00 [Note] [Entrypoint]: Initializing database files
2026-12-11 15:50:48+08:00 [Note] [Entrypoint]: Database files initialized
2026-12-11 15:50:48+08:00 [Note] [Entrypoint]: Starting temporary server
2026-12-11T07:50:49.645600Z 0 [System] [MY-010931] [Server] /usr/sbin/mysqld: ready for connections. Version: '8.4.13'  socket: '/var/run/mysqld/mysqld.sock'  port: 0  MySQL Community Server - GPL.
2026-12-11 15:50:49+08:00 [Note] [Entrypoint]: Temporary server started.
2026-12-11 15:50:50+08:00 [Note] [Entrypoint]: Creating database pricedb
2026-12-11 15:50:50+08:00 [Note] [Entrypoint]: Creating user price
2026-12-11 15:50:50+08:00 [Note] [Entrypoint]: Giving user price access to schema pricedb
2026-12-11 15:50:51+08:00 [Note] [Entrypoint]: /usr/local/bin/docker-entrypoint.sh: running /docker-entrypoint-initdb.d/01-schema.sql
2026-12-11 15:50:51+08:00 [Note] [Entrypoint]: Stopping temporary server
2026-12-11 15:50:52+08:00 [Note] [Entrypoint]: Temporary server stopped
2026-12-11 15:50:52+08:00 [Note] [Entrypoint]: MySQL init process done. Ready for start up.
2026-12-11T07:50:52.753942Z 0 [System] [MY-010931] [Server] /usr/sbin/mysqld: ready for connections. Version: '8.4.13'  socket: '/var/run/mysqld/mysqld.sock'  port: 3306  MySQL Community Server - GPL.
```

### 🔍 看结果

按时间顺序，镜像的启动脚本做了这些事：

| 步骤 | 日志 |
|---|---|
| 1. 初始化数据文件（用了 5 秒） | `Initializing database files` → `Database files initialized` |
| 2. 启动一个**临时**的 MySQL，只能本地连接（`port: 0` 表示不开网络端口） | `Starting temporary server` |
| 3. 按环境变量建库、建用户、授权 | `Creating database pricedb`、`Creating user price` |
| 4. 执行初始化脚本目录里的文件 | `running /docker-entrypoint-initdb.d/01-schema.sql` |
| 5. 停掉临时 MySQL，用正式配置重新启动 | `MySQL init process done` |
| 6. 开始接受连接，端口 3306 | 最后一行 `ready for connections ... port: 3306` |

所以判断“能不能用了”，看**最后一行带 `port: 3306` 的 `ready for connections`**。前面那条 `port: 0` 的是临时服务器，还不能用。

![MySQL 第一次启动的六步：初始化数据文件、临时服务器、建库建用户、执行脚本、停临时服务器、正式启动](images/ch11-init-steps.png)

`+08:00` 是 `TZ=Asia/Shanghai` 的效果。不过 MySQL 自己的 `[System]` 日志（带 `Z` 结尾的时间）默认用 UTC，这由 MySQL 的 `log_timestamps` 设置控制，和容器的 TZ 无关。

grep 里写 `mysqld: ready for connections` 而不是只写 `ready for connections`，是因为 MySQL 8.4 还会打印一行 `X Plugin ready for connections`（另一个端口 33060 的插件），那一行不代表数据库能用。

初始化脚本的规则：

| 规则 | 说明 |
|---|---|
| 支持的文件 | 常用的有 `.sql`、`.sql.gz`（压缩的 SQL）、`.sh`（shell 脚本）；`.sql.bz2`、`.sql.xz`、`.sql.zst` 也可以 |
| 执行顺序 | 按文件名的字母顺序，所以文件名前面加 `01-`、`02-` 控制先后 |
| 在哪个库执行 | 设了 `MYSQL_DATABASE` 就在那个库里执行 |
| 什么时候执行 | **只在数据目录是空的时候**，见 11.3 节 |

### 查数据

```bash
docker exec mysql84 mysql -uprice -p'Price#2026' pricedb --table -e 'SELECT * FROM products'
```

```text
mysql: [Warning] Using a password on the command line interface can be insecure.
+----+-------+-------------------+-----------+
| id | code  | name              | price     |
+----+-------+-------------------+-----------+
|  1 | P-001 | 彩超主机 X5   | 680000.00 |
|  2 | P-002 | 凸阵探头 C5-1 |  45000.00 |
|  3 | P-003 | 耦合剂 250ml   |     18.50 |
+----+-------+-------------------+-----------+
```

`--table` 让输出带边框。中文一个字占两个英文字符的宽度，mysql 命令行按字节算宽度，所以中文行的边框对不齐，这是显示问题，数据没问题。

看看字符集、时区和版本：

```bash
docker exec mysql84 mysql -uroot -p'Root#2026' -e 'SELECT @@version, @@character_set_server, @@collation_server, @@time_zone, NOW()'
```

```text
@@version	@@character_set_server	@@collation_server	@@time_zone	NOW()
8.4.13	utf8mb4	utf8mb4_0900_ai_ci	SYSTEM	2026-12-11 15:50:53
```

MySQL 8.4 默认字符集就是 `utf8mb4`，中文、表情符号都能存，不用像 5.7 那样手工改配置。`@@time_zone` 是 `SYSTEM`（跟随容器的系统时区），`NOW()` 显示的是北京时间。

### 进入 MySQL 命令行交互操作

```bash
docker exec -it mysql84 mysql -uprice -p pricedb
```

`-p` 后面不写密码，会提示你输入（输入时不显示），这样密码不会留在命令历史里：

```text
Enter password:
Welcome to the MySQL monitor.  Commands end with ; or \g.
Your MySQL connection id is 8
Server version: 8.4.13 MySQL Community Server - GPL
……
mysql> SHOW TABLES;
+-------------------+
| Tables_in_pricedb |
+-------------------+
| products          |
+-------------------+
1 row in set (0.00 sec)

mysql> INSERT INTO products (code, name, price) VALUES ('P-004', 'Probe L12-3', 52000);
Query OK, 1 row affected (0.01 sec)

mysql> SELECT code, name FROM products;
+-------+-------------------+
| code  | name              |
+-------+-------------------+
| P-001 | 彩超主机 X5   |
| P-002 | 凸阵探头 C5-1 |
| P-003 | 耦合剂 250ml   |
| P-004 | Probe L12-3       |
+-------+-------------------+
4 rows in set (0.00 sec)

mysql> exit
Bye
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | MySQL 官方镜像在第一次启动时，按 `MYSQL_*` 环境变量设密码、建库、建用户，再执行 `/docker-entrypoint-initdb.d/` 里的脚本 |
| 业务场景 | 给新同事准备开发环境：把建表和示例数据脚本放进 init 目录，他执行一条 `docker run`，就有一个和你一模一样的价格库 |
| 反例：什么时候不该用 | 不要用初始化脚本做“升级表结构”这类事，它只在空库时执行一次。已经在用的数据库，改结构要连上去手工执行（或用程序的迁移工具） |

## 11.3 初始化只发生一次

### 🖼 图解

![第一次启动时数据卷是空的，执行初始化；以后卷里有数据，直接启动，不再执行脚本](images/ch11-init-once.png)

### 💻 动手

删掉容器（数据卷保留），换一套参数重新启动：不写 `MYSQL_DATABASE` 等变量，root 密码也故意不改：

```bash
docker rm -f mysql84
docker volume ls
```

```text
mysql84
DRIVER    VOLUME NAME
local     fe28238efa941844f1ed32907fd05d3adb269b0642e7b28b3d76b3f2022a66e3
local     mysql-data
```

长编号的那个是 11.1 节第一次失败启动时留下的匿名卷（第 8 章 8.5 节）：MySQL 镜像声明了 `/var/lib/mysql` 是数据目录，那次没写 `-v`，Docker 就自动建了它。可以删掉：`docker volume rm fe28238efa94...`（用你那里显示的编号）。

```bash
docker run -d --name mysql84 --network price-net \
  -e MYSQL_ROOT_PASSWORD='Root#2026' -e TZ=Asia/Shanghai \
  -v mysql-data:/var/lib/mysql \
  -v ./init:/docker-entrypoint-initdb.d:ro \
  -p 127.0.0.1:3306:3306 \
  mysql:8.4
```

等几秒：

```bash
docker logs mysql84 2>&1 | grep -E 'Initializing|mysqld: ready for connections'
docker exec mysql84 mysql -uprice -p'Price#2026' pricedb -e 'SELECT code, name FROM products'
```

```text
2026-12-11T07:50:56.746689Z 0 [System] [MY-010931] [Server] /usr/sbin/mysqld: ready for connections. Version: '8.4.13'  socket: '/var/run/mysqld/mysqld.sock'  port: 3306  MySQL Community Server - GPL.
mysql: [Warning] Using a password on the command line interface can be insecure.
code	name
P-001	彩超主机 X5
P-002	凸阵探头 C5-1
P-003	耦合剂 250ml
```

（这是没有执行交互操作那一节时的实测结果，所以只有 3 行。你如果做了上一节的 INSERT，会看到 4 行。）

### 🔍 看结果

| 现象 | 说明 |
|---|---|
| 日志里没有 `Initializing`、没有 `running /docker-entrypoint-initdb.d/...` | 数据卷里已经有数据了，启动脚本跳过了整个初始化 |
| 没写 `MYSQL_USER`，price 用户照样能登录 | 用户和库早就存在卷里了 |
| 数据还在 | 第 8 章的数据卷起作用了 |

反过来说：**数据卷里有数据以后，改 `MYSQL_ROOT_PASSWORD` 不会改掉 root 的真实密码**，往 init 目录里加新脚本也不会执行。实测在 init 目录加了一个插入数据的 `02-more.sql` 后 `docker restart mysql84`，表里还是 3 行。要改密码，连进去执行 `ALTER USER`。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | MySQL 镜像只在数据卷为空时初始化，之后启动都直接用卷里的数据，`MYSQL_*` 变量和初始化脚本不再起作用 |
| 业务场景 | 升级容器、改端口、加参数重建容器，都不会把库重新初始化、冲掉已有数据 |
| 反例：什么时候不该用 | 想“重来一遍”时不要指望改变量就行，只能删数据卷（`docker volume rm mysql-data`），而这会删掉所有数据，删之前先备份（第 23 章） |

## 11.4 从容器外面连接 MySQL

### 从同一网络的其他容器连接

程序容器和 mysql84 在同一个网络里，用容器名连接（第 10 章）。这里用一个临时的 mysql 客户端容器模拟“程序”：

```bash
docker run --rm --network price-net mysql:8.4 mysql -h mysql84 -uprice -p'Price#2026' pricedb -e 'SELECT code, name, price FROM products'
```

```text
mysql: [Warning] Using a password on the command line interface can be insecure.
code	name	price
P-001	彩超主机 X5	680000.00
P-002	凸阵探头 C5-1	45000.00
P-003	耦合剂 250ml	18.50
```

`-h mysql84` 就是连接地址。以后你的 .NET 或 Spring Boot 程序在同一网络里，连接串里的服务器地址也写 `mysql84`，端口 3306。

### 从宿主机或 Windows 上的工具连接

看一下端口映射：

```bash
docker ps --format 'table {{.Names}}\t{{.Ports}}'
```

```text
NAMES     PORTS
mysql84   127.0.0.1:3306->3306/tcp, 33060/tcp
```

`127.0.0.1:3306->3306/tcp` 表示只有服务器本机能通过 3306 连接。`33060/tcp` 是 MySQL 的另一个协议（X 协议）端口，没有映射，用不到。

![同一网络的容器用 mysql84:3306 连接，宿主机上的工具通过 127.0.0.1:3306 的端口映射连接](images/ch11-connect-paths.png)

从 Windows 电脑上用 MySQL Workbench、Navicat、DBeaver 等工具连接，有两种做法：

| 做法 | 映射写法 | 工具里怎么填 | 安全性 |
|---|---|---|---|
| ssh 隧道（推荐） | 保持 `-p 127.0.0.1:3306:3306` | 工具的 SSH 选项里填服务器 IP 和 Ubuntu 账号，数据库地址填 `127.0.0.1:3306` | 数据库端口不对外，只开 ssh |
| 直接连 | 改成 `-p 3306:3306` | 地址填服务器 IP，端口 3306 | 局域网里谁都能尝试连，密码要够强 |

（⚠️ Windows 上图形工具的连接操作未实机验证。📷 截图占位 ch11-01：在 DBeaver 里配置 SSH 隧道连接。）

![Windows 上的工具经过 ssh 隧道连到服务器本机的 127.0.0.1:3306](images/ch11-ssh-tunnel.png)

用户名填 `price`、密码 `Price#2026`、数据库 `pricedb`。不建议用 root 远程连接。

### 改坏一处试试

**密码错误：**

```bash
docker exec mysql84 mysql -uprice -pWrong pricedb -e 'select 1'
```

```text
mysql: [Warning] Using a password on the command line interface can be insecure.
ERROR 1045 (28000): Access denied for user 'price'@'localhost' (using password: YES)
```

`1045 Access denied` 是用户名或密码不对。`'price'@'localhost'` 里的 localhost 指的是“从 MySQL 自己的容器里连”。

**端口被占用：** 宿主机已经有一个 MySQL 映射了 3306，再起一个也映射 3306：

```bash
docker run -d --name mysql-b -e MYSQL_ROOT_PASSWORD=x -p 3306:3306 mysql:8.4
```

```text
docker: Error response from daemon: failed to set up container networking: driver failed programming external connectivity on endpoint mysql-b (0a4eba96eb8a3d92405f09d6a4fde9a30b506dc00e8369a5681f30a18865dcc9): Bind for 0.0.0.0:3306 failed: port is already allocated
```

和第 6 章一样。第二个 MySQL 改成 `-p 127.0.0.1:3307:3306`，容器里还是 3306，宿主机用 3307。这就是本章开头说的“两个版本同时跑”：比如再起一个 `mysql:5.7` 映射到 3307，两个互不干扰。

```bash
docker rm -f mysql-b
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 同一网络里的程序用“容器名:3306”连接 MySQL；宿主机和外部工具通过 `-p` 映射的端口连接 |
| 业务场景 | 程序容器连 `mysql84:3306`；你自己在 Windows 上用 DBeaver 走 ssh 隧道查数据，数据库端口始终不对局域网开放 |
| 反例：什么时候不该用 | 不要为了图方便把数据库映射成 `-p 3306:3306` 放在有公网 IP 的服务器上，数据库端口会被全网扫描。确实要远程连，用 ssh 隧道 |

## 11.5 停止和导出

**停止**：MySQL 能正确处理 `docker stop` 的退出信号，会把数据写完再退出：

```bash
docker stop mysql84
docker logs mysql84 2>&1 | tail -3
```

```text
mysql84
2026-12-11T09:22:14.534342Z 0 [System] [MY-013172] [Server] Received SHUTDOWN from user <via user signal>. Shutting down mysqld (Version: 8.4.13).
2026-12-11T09:22:16.032645Z 0 [System] [MY-010910] [Server] /usr/sbin/mysqld: Shutdown complete (mysqld 8.4.13)  MySQL Community Server - GPL.
2026-12-11T09:22:16.032661Z 0 [System] [MY-015016] [Server] MySQL Server - end.
```

`Shutdown complete` 说明是正常关闭的。这就是第 4 章说要先 `stop` 再 `rm`、少用 `rm -f` 的原因。

**导出数据**（SQL 格式，第 23 章会细讲备份）：

```bash
docker start mysql84
docker exec mysql84 mysqldump -uroot -p'Root#2026' --databases pricedb > pricedb.sql
ls -lh pricedb.sql
```

```text
mysqldump: [Warning] Using a password on the command line interface can be insecure.
-rw-r--r-- 1 zhang zhang 2.4K Dec 11 09:22 pricedb.sql
```

`mysqldump` 在容器里运行，`>` 在宿主机上执行，所以导出的文件直接落在宿主机的当前目录。

（`docker start` 后要等几秒 MySQL 就绪，再执行 mysqldump。）

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| MySQL 镜像 | 一台出厂设置的保险柜 |
| `MYSQL_ROOT_PASSWORD` | 第一次开箱时设的管理员密码，设完以后改说明书上的密码没用，要用管理员身份进去改 |
| 初始化脚本目录 | 开箱时附带的“首次使用向导”，只在全新的柜子上运行一次 |
| 数据卷 | 柜子里真正放东西的抽屉，换一台同型号的柜子，把抽屉插进去，东西都在 |
| `ready for connections ... port: 3306` | 柜子亮起绿灯，可以开始存取了 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 容器马上 Exited (1)，日志 `Database is uninitialized and password option is not specified` | 没设 `MYSQL_ROOT_PASSWORD` | 加 `-e MYSQL_ROOT_PASSWORD='...'` |
| `ERROR 2002 (HY000): Can't connect to local MySQL server through socket` | MySQL 还在初始化，没准备好 | 看日志，等到最后一行 `ready for connections ... port: 3306` |
| 改了 `MYSQL_ROOT_PASSWORD` 重建容器，新密码登录不上 | 数据卷里已有数据，环境变量不再起作用，root 还是旧密码 | 用旧密码登录后把两个 root 账号都改掉：`ALTER USER 'root'@'localhost' IDENTIFIED BY '新密码'; ALTER USER 'root'@'%' IDENTIFIED BY '新密码';`（镜像建了这两个 root，`docker exec` 里连的是 localhost 那个） |
| init 目录里的脚本没执行，表不存在 | 数据卷不是空的（之前初始化过），或者脚本扩展名不是 `.sql`/`.sql.gz`/`.sh` | 确认是全新的卷；学习环境可以删卷重来 |
| 初始化脚本报错，容器退出 | 脚本里 SQL 有语法错误，初始化中断 | `docker logs` 看错误行，改好脚本后**删掉数据卷**再启动（初始化失败的卷是半成品） |
| `docker volume ls` 里多了一个长编号的卷 | 某次启动 MySQL 没写 `-v`，产生了匿名卷 | 每次都写 `-v mysql-data:/var/lib/mysql`；没用的匿名卷删掉 |
| `Bind for 0.0.0.0:3306 failed: port is already allocated` | 宿主机 3306 已被另一个容器映射 | 换宿主机端口，如 `-p 127.0.0.1:3307:3306` |
| 密码里有 `#`、`$`、`!` 等符号，登录总是失败 | 没加引号，bash 把这些符号当成了特殊字符 | 密码用单引号括起来：`-e MYSQL_ROOT_PASSWORD='Root#2026'` |

## 🎯 动手练习

**练习 1：同时跑两个 MySQL**

保持 mysql84 运行（映射在 3306），再启动一个 `mysql-test`：同样用 `mysql:8.4`，数据卷用 `mysql-test-data`，库名 `testdb`，宿主机端口 3307 且只允许本机访问。

验收标准：

- `docker ps --format 'table {{.Names}}\t{{.Ports}}'` 显示两个 MySQL，端口里分别有 `127.0.0.1:3306->3306/tcp` 和 `127.0.0.1:3307->3306/tcp`（和 `33060/tcp` 的先后顺序不固定）；
- `docker exec mysql-test mysql -uroot -p'你的密码' -e 'SHOW DATABASES'` 里有 `testdb`，没有 `pricedb`。

**练习 2：加一张表，并证明它只在新卷上自动创建**

在 `~/mysql-demo/init/` 里新增 `02-category.sql`，建一张 `categories(id INT PRIMARY KEY, name VARCHAR(50))` 表并插入“主机”“探头”“耗材”三行。

验收标准：

- 重启已有的 mysql84，`SHOW TABLES` 里**没有** categories；
- 用一个新的数据卷 `mysql-data2` 启动另一个容器 `mysql84b`（宿主机端口 3308），`SHOW TABLES` 里**有** categories 和 products 两张表，categories 有 3 行。

卡住了看文末参考答案。

## 📌 一句话总结

MySQL 容器用 `-e` 设密码建库、init 目录建表、数据卷存数据，初始化只发生在空卷上。

## 下一章

第 12 章用同样的思路跑 SQL Server 2022，它对内存和密码的要求更严，还要从 Windows 上用 SSMS 连进去。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：容器名、数据卷名、宿主机端口三样不能和第一个重复；容器里的端口都是 3306。

```bash
docker run -d --name mysql-test \
  -e MYSQL_ROOT_PASSWORD='Test#2026' \
  -e MYSQL_DATABASE=testdb \
  -v mysql-test-data:/var/lib/mysql \
  -p 127.0.0.1:3307:3306 \
  mysql:8.4
docker ps --format 'table {{.Names}}\t{{.Ports}}'
```

等十几秒初始化完成：

```bash
docker exec mysql-test mysql -uroot -p'Test#2026' -e 'SHOW DATABASES'
```

```text
NAMES        PORTS
mysql-test   33060/tcp, 127.0.0.1:3307->3306/tcp
mysql84      127.0.0.1:3306->3306/tcp, 33060/tcp
Database
information_schema
mysql
performance_schema
sys
testdb
```

### 练习 2

思路：已初始化的卷不会再执行脚本；新卷会按文件名顺序执行 01、02 两个脚本。

```bash
cat > init/02-category.sql <<'EOF'
-- init/02-category.sql
CREATE TABLE categories (
  id   INT PRIMARY KEY,
  name VARCHAR(50) NOT NULL
);
INSERT INTO categories VALUES (1, '主机'), (2, '探头'), (3, '耗材');
EOF
docker restart mysql84
```

等几秒后：

```bash
docker exec mysql84 mysql -uprice -p'Price#2026' pricedb -e 'SHOW TABLES'
```

只有 `products`。再用新卷启动：

```bash
docker run -d --name mysql84b \
  -e MYSQL_ROOT_PASSWORD='Root#2026' -e MYSQL_DATABASE=pricedb \
  -e MYSQL_USER=price -e MYSQL_PASSWORD='Price#2026' \
  -v mysql-data2:/var/lib/mysql \
  -v ./init:/docker-entrypoint-initdb.d:ro \
  -p 127.0.0.1:3308:3306 \
  mysql:8.4
```

等初始化完成（日志出现 `MySQL init process done`）后：

```bash
docker exec mysql84b mysql -uprice -p'Price#2026' pricedb -e 'SHOW TABLES; SELECT COUNT(*) FROM categories'
```

```text
Tables_in_pricedb
categories
products
COUNT(*)
3
```

`cat > 文件 <<'EOF' ... EOF` 是不用编辑器、直接把多行内容写进文件的写法，`EOF` 之间的内容原样写入。做完清理：`docker rm -f mysql-test mysql84b`，`docker volume rm mysql-test-data mysql-data2`。
