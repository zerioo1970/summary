# 第 12 章 用容器跑 SQL Server 2022，并从 Windows 用 SSMS 连接

## 这一章解决什么问题

SQL Server 早就能在 Linux 上运行了，微软也提供了官方容器镜像。用容器跑，不用在 Ubuntu 上加微软的软件源、装一堆依赖，测试环境要几个实例就起几个容器。

但 SQL Server 比 MySQL 挑剔：镜像不在 Docker Hub 上、要明确同意许可协议、sa 密码必须够复杂、对内存有最低要求、目录权限也有讲究，任何一项不满足，容器都是启动几秒后就退出。这一章把这些坑逐个踩一遍，然后建库建表，最后从你熟悉的 SSMS 连进去。

## 开始之前

- 上一章你已经用容器跑过 MySQL，知道 `-e` 传密码、`-v` 存数据、`--network` 让程序连接、`-p 127.0.0.1:` 只给本机。
- 服务器至少要有 **2 GB 可用内存**（微软的最低要求）。
- 本章在主目录下新建 `mssql-demo` 目录，命令都在这里执行：

```bash
mkdir -p ~/mssql-demo
cd ~/mssql-demo
```

本章有 3 个新概念：**SQL Server 镜像的启动条件（许可、密码、内存）**、**容器里的 sqlcmd**、**非 root 用户与目录权限**。

> 💡 本章输出是实测的，版本是 SQL Server 2022 CU28（16.0.4335.5）。
> 从 Windows 用 SSMS 连接的部分无法在实测环境里操作，标了“⚠️ 未实机验证”，给出了要填的每一项。

---

## 12.1 下载镜像

```bash
docker pull mcr.microsoft.com/mssql/server:2022-latest
docker images mcr.microsoft.com/mssql/server
```

```text
mcr.microsoft.com/mssql/server:2022-latest
IMAGE                                        ID             DISK USAGE   CONTENT SIZE   EXTRA
mcr.microsoft.com/mssql/server:2022-latest   aa8b3d8c1fcf       2.19GB          485MB
```

| 要点 | 说明 |
|---|---|
| 镜像名以 `mcr.microsoft.com/` 开头 | 在微软自己的仓库（Microsoft Container Registry），不在 Docker Hub。第 3 章的加速地址对它**不起作用**，国内慢的话要用代理，或者在能下载的机器上 `docker save`（第 5 章） |
| 标签 `2022-latest` | SQL Server 2022 的最新累积更新（CU）。要固定版本，可以用 `2022-CU28-GDR1-ubuntu-22.04` 这种标签（以微软镜像页面上的标签列表为准，第 25 章实测） |
| 下载 485 MB，解压后 2.19 GB | 比 MySQL 大一倍，下载要耐心 |

## 12.2 SQL Server 的三道门槛

### 🖼 图解

![SQL Server 容器的四个不同点：微软仓库、同意许可、密码复杂度、以 uid 10001 运行](images/ch12-mssql-parts.png)

上图是 SQL Server 容器和 MySQL 容器不一样的四个地方：微软仓库在 12.1 节讲过，uid 10001 在 12.6 节讲。这一节先讲启动时必须过的三道门槛：许可、密码、内存。

### 门槛 1：同意许可协议

```bash
docker run -d --name sql2022 -e MSSQL_SA_PASSWORD='Sa#Price2026' mcr.microsoft.com/mssql/server:2022-latest
docker logs sql2022
```

```text
SQL Server 2022 will run as non-root by default.
This container is running as user mssql.
To learn more visit https://go.microsoft.com/fwlink/?linkid=2099216.
The SQL Server End-User License Agreement (EULA) must be accepted before SQL
Server can start. The license terms for this product can be downloaded from
http://go.microsoft.com/fwlink/?LinkId=746388.

You can accept the EULA by specifying the --accept-eula command line option,
……
```

没有同意最终用户许可协议（EULA），SQL Server 拒绝启动。容器里的做法是加 `-e ACCEPT_EULA=Y`。

```bash
docker rm -f sql2022
```

### 门槛 2：sa 密码必须够复杂

```bash
docker run -d --name sql2022 -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD=123456 mcr.microsoft.com/mssql/server:2022-latest
```

等 15 秒左右：

```bash
docker ps -a --filter name=sql2022 --format '{{.Status}}'
docker logs sql2022 2>&1 | tail -4
```

```text
Exited (255) 9 seconds ago
2026-12-11 07:58:13.99 spid47s     Starting up database 'msdb'.
2026-12-11 07:58:13.99 spid36s     ERROR: Unable to set system administrator password: Password validation failed. The password does not meet SQL Server password policy requirements because it is too short. The password must be at least 8 characters..
2026-12-11 07:58:13.99 spid36s     An error occurred during server setup. See previous errors for more information.
2026-12-11 07:58:13.99 spid36s     SQL Trace was stopped due to server shutdown. Trace ID = '1'. This is an informational message only; no user action is required.
```


**这个坑特别隐蔽**：容器先是 `Up`，SQL Server 开始启动，十几秒后设置 sa 密码时才失败退出。所以启动 SQL Server 后，一定要等十几秒再看一次状态。

sa 密码规则（SQL Server 的密码策略）：

| 规则 | 例子 |
|---|---|
| 至少 8 个字符 | `123456` 不行 |
| 大写字母、小写字母、数字、符号，四类里至少有三类 | `Sa#Price2026` 有大写、小写、符号、数字，可以 |
| 不能包含登录名（登录名至少 3 个字符时才检查，`sa` 只有 2 个字符，所以 `Sa#Price2026` 没问题） | 另外别用 `Password1` 这类常见密码，容易被猜中 |

```bash
docker rm -f sql2022
```

### 门槛 3：内存

微软要求 SQL Server 至少 2 GB 内存。服务器（或者给 Ubuntu 虚拟机分配的）内存不够 2 GB 时，容器会启动失败，日志里提示内存不足（⚠️ 实测机器内存充足，内存不足的现象未实机验证）。

可以在启动日志里确认 SQL Server 看到了多少内存（12.3 节启动后执行）：

```text
2026-12-11 17:26:13.23 Server      Detected 25248 MB of RAM, 24993 MB of available memory, 24993 MB of available page file. This is an informational message; no user action is required.
```

SQL Server 默认会尽量多地占用内存做缓存，测试机上和其他程序抢内存时，可以在连上之后用 `sp_configure 'max server memory'` 限制它（和你在 Windows 上设置“最大服务器内存”是同一个选项）。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | SQL Server 镜像要 `ACCEPT_EULA=Y`、一个符合复杂度规则的 `MSSQL_SA_PASSWORD`、至少 2 GB 内存，缺一样就启动失败 |
| 业务场景 | 测试服务器上给每个开发分支起一个 SQL Server 容器做联调，参数写成固定的命令，谁执行都一次成功 |
| 反例：什么时候不该用 | 正式生产库要用 SQL Server Agent 作业、Always On 可用性组、Windows 身份验证等功能时，先确认 Linux 版是否支持；对 SQL Server 的许可证有要求的正式环境，`MSSQL_PID` 要设成你购买的版本，不能随便用 Developer 版 |

## 12.3 正式启动

### 💻 动手

```bash
docker network create price-net
docker run -d --name sql2022 --hostname sql2022 \
  --network price-net \
  -e ACCEPT_EULA=Y \
  -e MSSQL_SA_PASSWORD='Sa#Price2026' \
  -e MSSQL_PID=Developer \
  -e TZ=Asia/Shanghai \
  -v mssql-data:/var/opt/mssql \
  -p 1433:1433 \
  mcr.microsoft.com/mssql/server:2022-latest
```

第 11 章已经建过 `price-net` 的话，第一行会报 `network with name price-net already exists`，忽略即可。

| 参数 | 作用 |
|---|---|
| `--hostname sql2022` | 容器的主机名。SQL Server 用它作为服务器名（`@@SERVERNAME`），不设的话是一串容器 ID |
| `MSSQL_PID=Developer` | 版本。Developer（开发版，功能全、免费、不能用于生产）是默认值；还可以是 `Express`（免费、有容量限制）、`Standard`、`Enterprise`（要有许可证） |
| `-v mssql-data:/var/opt/mssql` | SQL Server 的数据、日志、证书都在 `/var/opt/mssql` 下 |
| `-p 1433:1433` | SQL Server 默认端口 1433。这次不绑定 127.0.0.1，因为要从 Windows 上用 SSMS 连接（12.5 节），只在内网里这样做 |

### 判断什么时候能用

SQL Server 启动比 MySQL 慢一点。看日志里这两行：

```bash
docker logs sql2022 2>&1 | grep -E 'ready for client connections|Recovery is complete'
```

```text
2026-12-11 17:26:15.32 spid38s     SQL Server is now ready for client connections. This is an informational message; no user action is required.
2026-12-11 17:26:17.10 spid28s     Recovery is complete. This is an informational message only. No user action is required.
```

| 日志 | 含义 |
|---|---|
| `SQL Server is now ready for client connections` | 可以接受连接了 |
| `Recovery is complete` | 所有数据库都恢复完、可以访问了。**看到这一行再去建库最稳妥** |

时间是 `17:26`（北京时间），因为设了 `TZ`。启动日志的版本行：

```text
2026-12-11 17:26:09.84 Server      Microsoft SQL Server 2022 (RTM-CU28-GDR) (KB5133578) - 16.0.4335.5 (X64)
```

### 🔍 看结果：它以谁的身份运行

日志第一段就说了：

```text
SQL Server 2022 will run as non-root by default.
This container is running as user mssql.
```

```bash
docker exec sql2022 id
docker exec sql2022 ls /var/opt/mssql
```

```text
uid=10001(mssql) gid=10001(mssql) groups=10001(mssql)
data
log
secrets
```

SQL Server 在容器里用 `mssql` 用户（编号 10001）运行，不是 root。这是安全的做法，但会带来一个目录挂载的坑，12.6 节讲。

## 12.4 用容器里自带的 sqlcmd

镜像里带了 SQL Server 的命令行工具 `sqlcmd`，位置是 `/opt/mssql-tools18/bin/sqlcmd`。

### 💻 动手

```bash
docker exec sql2022 /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P 'Sa#Price2026' -Q 'SELECT @@VERSION'
```

```text
Sqlcmd: Error: Microsoft ODBC Driver 18 for SQL Server : SSL Provider: [error:0A000086:SSL routines::certificate verify failed:self-signed certificate].
Sqlcmd: Error: Microsoft ODBC Driver 18 for SQL Server : Client unable to establish connection. For solutions related to encryption errors, see https://go.microsoft.com/fwlink/?linkid=2226722.
```

连接失败：`certificate verify failed: self-signed certificate`。ODBC Driver 18 默认要求加密连接并验证服务器证书，而容器里的 SQL Server 用的是自己生成的证书（自签名，不是权威机构颁发的），验证通不过。加 `-C`（Trust Server Certificate，信任服务器证书）：

![ODBC Driver 18 默认验证证书，容器里的 SQL Server 用自签名证书，加 -C 表示信任它](images/ch12-sqlcmd-C.png)

```bash
docker exec sql2022 /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -Q 'SET NOCOUNT ON; SELECT @@VERSION'
```

```text
----------------------------------------------------------------------------------------------------
Microsoft SQL Server 2022 (RTM-CU28-GDR) (KB5133578) - 16.0.4335.5 (X64)
	Dec  2 2026 22:26:39
	Copyright (C) 2022 Microsoft Corporation
	Developer Edition (64-bit) on Linux (Ubuntu 22.04.5 LTS) <X64>
```

`on Linux (Ubuntu 22.04.5 LTS)`：镜像本身是基于 Ubuntu 22.04 制作的，和你的宿主机是 Ubuntu 26.04 没有冲突（共用的只是内核，第 1 章）。

| sqlcmd 参数 | 含义 |
|---|---|
| `-S localhost` | 服务器。在 sql2022 容器里执行，localhost 就是它自己 |
| `-U sa -P '...'` | 登录名和密码 |
| `-C` | 信任服务器证书 |
| `-Q '...'` | 执行这句 SQL 后退出 |
| `-W` | 去掉列值后面多余的空格，输出更紧凑 |
| `-i 文件` | 执行一个 SQL 脚本文件 |
| `-d 库名` | 连接后先切换到这个库 |

看看版本和默认排序规则：

```bash
docker exec sql2022 /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -W -Q "SET NOCOUNT ON; SELECT SERVERPROPERTY('Edition') AS Edition, SERVERPROPERTY('ProductVersion') AS Ver, SERVERPROPERTY('Collation') AS Coll"
```

```text
Edition Ver Coll
------- --- ----
Developer Edition (64-bit) 16.0.4335.5 SQL_Latin1_General_CP1_CI_AS
```

**服务器默认排序规则是 `SQL_Latin1_General_CP1_CI_AS`**，不是你在中文 Windows 上装 SQL Server 时常见的 `Chinese_PRC_CI_AS`。用 `NVARCHAR` 存中文没有问题，但用 `VARCHAR` 存中文会变成问号，中文排序也不是拼音顺序。所以下面建库时显式指定 `COLLATE Chinese_PRC_CI_AS`。（也可以在第一次启动时加 `-e MSSQL_COLLATION=Chinese_PRC_CI_AS` 改服务器级默认值，⚠️ 这个做法未实机验证。）

### 建库建表

SQL Server 镜像**没有** MySQL 那样的初始化脚本目录，要自己执行脚本。在 `~/mssql-demo` 里写脚本（仓库里的 `code/ch12/init.sql`）：

```bash
nano init.sql
```

```sql
-- code/ch12/init.sql：建库、建表、插入示例数据（可重复执行）
IF DB_ID(N'PriceDemo') IS NULL
    CREATE DATABASE PriceDemo COLLATE Chinese_PRC_CI_AS;
GO
USE PriceDemo;
GO
IF OBJECT_ID(N'dbo.Products') IS NULL
BEGIN
    CREATE TABLE dbo.Products (
        Id    INT IDENTITY(1,1) PRIMARY KEY,
        Code  NVARCHAR(20)  NOT NULL UNIQUE,
        Name  NVARCHAR(100) NOT NULL,
        Price DECIMAL(10,2) NOT NULL
    );
    INSERT INTO dbo.Products (Code, Name, Price) VALUES
        (N'P-001', N'彩超主机 X5',   680000.00),
        (N'P-002', N'凸阵探头 C5-1',  45000.00),
        (N'P-003', N'耦合剂 250ml',      18.50);
END
GO
```

`IF ... IS NULL` 的写法让脚本可以重复执行：库和表已经存在就跳过。第 19 章自动初始化数据库时会依赖这一点。

把脚本复制进容器，执行：

```bash
docker cp init.sql sql2022:/tmp/init.sql
docker exec sql2022 /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -i /tmp/init.sql
```

```text
Changed database context to 'PriceDemo'.

(3 rows affected)
```

查询：

```bash
docker exec sql2022 /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -d PriceDemo -W -Q 'SET NOCOUNT ON; SELECT * FROM dbo.Products'
```

```text
Id Code Name Price
-- ---- ---- -----
1 P-001 彩超主机 X5 680000.00
2 P-002 凸阵探头 C5-1 45000.00
3 P-003 耦合剂 250ml 18.50
```

不加 `-W` 时，每列按定义的长度补满空格（`NVARCHAR(100)` 就是 100 个字符宽），输出会很宽。

数据库文件就在数据卷里：

```bash
docker exec sql2022 ls -l /var/opt/mssql/data | grep -i price
```

```text
-rw-r----- 1 mssql mssql  8388608 Dec 11 17:27 PriceDemo.mdf
-rw-r----- 1 mssql mssql  8388608 Dec 11 17:27 PriceDemo_log.ldf
```

熟悉的 `.mdf` 和 `.ldf`，属于 mssql 用户。

### 改坏一处试试：密码错误

```bash
docker exec sql2022 /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'wrong' -Q 'select 1'
```

```text
Sqlcmd: Error: Microsoft ODBC Driver 18 for SQL Server : Login failed for user 'sa'..
```

和 Windows 上的 18456 登录失败是同一回事。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 镜像里的 `/opt/mssql-tools18/bin/sqlcmd` 是 SQL Server 的命令行客户端，用 `docker exec` 调用，连接容器自己要加 `-C` 信任证书 |
| 业务场景 | 部署脚本里用 `docker cp` + `sqlcmd -i` 执行建库脚本，新服务器一键准备好数据库 |
| 反例：什么时候不该用 | 日常大量查询和调试，用 SSMS 或 Azure Data Studio 这类图形工具更高效；sqlcmd 适合脚本和快速检查 |

## 12.5 从其他容器和 Windows 连接

### 从同一网络的容器连接

```bash
docker run --rm --network price-net mcr.microsoft.com/mssql/server:2022-latest \
  /opt/mssql-tools18/bin/sqlcmd -C -S sql2022 -U sa -P 'Sa#Price2026' -W \
  -Q 'SET NOCOUNT ON; SELECT @@SERVERNAME AS name, SYSDATETIME() AS now'
```

```text
SQL Server 2022 will run as non-root by default.
This container is running as user mssql.
To learn more visit https://go.microsoft.com/fwlink/?linkid=2099216.
name now
---- ---
sql2022 2026-12-11 17:26:19.3831673
```

前三行是镜像启动脚本打印的提示，可以忽略。`-S sql2022` 用的是容器名（第 10 章）；`@@SERVERNAME` 是 `sql2022`，来自 `--hostname`。程序容器的连接串也这样写：

```text
Server=sql2022,1433;Database=PriceDemo;User Id=sa;Password=Sa#Price2026;TrustServerCertificate=True;
```

`TrustServerCertificate=True` 和 sqlcmd 的 `-C` 是同一个意思，第 19 章的 .NET 程序会用到。

### 从 Windows 用 SSMS 连接

### 🖼 图解

![SSMS 连接窗口要填的四项：服务器名称用逗号分隔端口、SQL Server 身份验证、sa 和密码、信任服务器证书](images/ch12-ssms.png)

在 Windows 电脑上打开 SSMS（SQL Server Management Studio），在“连接到服务器”窗口里填写（⚠️ 本段未实机验证）：

| 项 | 填写 |
|---|---|
| 服务器类型 | 数据库引擎 |
| 服务器名称 | `192.168.1.50,1433`（换成你的服务器 IP。**IP 和端口之间用逗号**，这是 SQL Server 的写法；端口是 1433 时也可以只写 IP） |
| 身份验证 | SQL Server 身份验证 |
| 登录名 / 密码 | `sa` / `Sa#Price2026` |
| 加密 / 信任服务器证书 | 勾选“信任服务器证书”。SSMS 20 及以后版本默认要求加密，不勾选会报证书链不受信任的错误 |

📷 截图占位 ch12-01：SSMS“连接到服务器”窗口填写完成的样子。
<!-- ![SSMS 连接窗口](images/ch12-01.png) -->

连上以后，在“对象资源管理器”里能看到 `PriceDemo` 库和 `dbo.Products` 表，和连一台普通的 SQL Server 没有区别。

连不上时按顺序检查：

| 检查 | 方法 |
|---|---|
| 容器在运行 | `docker ps` 里 sql2022 是 Up |
| 端口映射对外 | `docker ps` 的 PORTS 是 `0.0.0.0:1433->1433/tcp`，不是 `127.0.0.1:...` |
| 网络能通 | 在 Windows PowerShell 里 `Test-NetConnection 192.168.1.50 -Port 1433`，`TcpTestSucceeded` 应为 `True` |
| 云服务器 | 安全组要放行 1433 |

> ⚠️ 1433 对外开放意味着局域网里谁都能尝试登录 sa。实际使用时建一个权限小一些的登录名给程序和日常查询用，sa 只留给管理；有公网 IP 的服务器上不要这样开放，用 ssh 隧道（第 11 章 11.4 节）。

## 12.6 目录挂载的权限坑

第 8 章说过“数据库的数据目录不建议用目录挂载”，SQL Server 是最典型的例子。

### 💻 动手

```bash
mkdir mssql-bind
docker run -d --name sql-bind -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='Sa#Price2026' \
  -v ./mssql-bind:/var/opt/mssql mcr.microsoft.com/mssql/server:2022-latest
```

等 12 秒：

```bash
docker ps -a --filter name=sql-bind --format '{{.Status}}'
docker logs sql-bind 2>&1 | tail -1
```

```text
Exited (1) 12 seconds ago
/opt/mssql/bin/sqlservr: Error: The system directory [/.system] could not be created. File: LinuxDirectory.cpp:420 [Status: 0xC0000022 Access Denied errno = 0xD(13) Permission denied]
```

### 🔍 看结果

`mssql-bind` 是你（或 root）建的目录，SQL Server 用 uid 10001 运行，没有权限往里写，`Permission denied`。数据卷不会有这个问题，因为空卷第一次挂载时，Docker 会按镜像里这个目录的属主设置好权限（第 8 章 8.4 节）。

![SQL Server 以 uid 10001 运行：数据卷可写，普通主机目录不可写，chown 10001 后可写](images/ch12-perm.png)

确实要用主机目录（比如想直接把 .bak 备份文件放在主机上），先把目录的属主改成 10001：

```bash
docker rm -f sql-bind
sudo rm -rf mssql-bind
mkdir mssql-bind
sudo chown 10001 mssql-bind
ls -ld mssql-bind
```

```text
drwxr-xr-x 2 10001 zhang 4096 Dec 11 09:26 mssql-bind
```

主机上没有编号为 10001 的用户，所以属主直接显示数字。再启动：

```bash
docker run -d --name sql-bind -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='Sa#Price2026' \
  -v ./mssql-bind:/var/opt/mssql mcr.microsoft.com/mssql/server:2022-latest
```

```bash
docker ps -a --filter name=sql-bind --format '{{.Status}}'
ls mssql-bind
ls mssql-bind/data | head -3
```

```text
Up 8 seconds
data
log
secrets
Entropy.bin
master.mdf
mastlog.ldf
```

这次正常运行了，系统数据库文件 `master.mdf` 直接出现在主机目录里。

```bash
docker rm -f sql-bind
sudo rm -rf mssql-bind
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 容器里的程序以哪个用户运行，就要求挂进去的主机目录对这个用户可写；SQL Server 是 uid 10001 |
| 业务场景 | 把 `/var/opt/mssql/backup` 挂到主机的 `~/sql-backup`（先 `chown 10001`），在 SSMS 里做的 .bak 备份直接出现在主机上，方便拷走 |
| 反例：什么时候不该用 | 数据文件本身（整个 `/var/opt/mssql`）没有特殊理由就用数据卷，不要自己维护权限；更不要为了省事 `chmod 777`，所有用户都能读写数据库文件 |

## 12.7 停止

```bash
time docker stop sql2022
```

```text
sql2022

real	0m1.093s
```

SQL Server 收到退出信号后正常关闭，日志末尾有 `SQL Trace was stopped due to server shutdown`。数据都在 `mssql-data` 卷里，下次 `docker start sql2022`（或者用同一个卷新建容器）数据都在。

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| `ACCEPT_EULA=Y` | 安装软件时那个“我同意”的勾，不勾安装程序不让往下走 |
| sa 密码复杂度 | 银行卡密码规则，不合规直接拒绝设置 |
| uid 10001 与目录权限 | 你给新员工配了办公室钥匙（数据卷），却让他去另一间锁着的房间（没改权限的主机目录）上班 |
| `-C` / TrustServerCertificate | 对方出示的是自己盖章的工作证，你决定“我认识他，信了” |
| 服务器名称写 `IP,1433` | SQL Server 自己的地址格式，和网址的冒号不同 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 日志 `The SQL Server End-User License Agreement (EULA) must be accepted`，容器退出 | 没加 `ACCEPT_EULA=Y` | 加 `-e ACCEPT_EULA=Y` |
| 容器 Up 十几秒后退出，日志 `Password validation failed` | sa 密码不满足复杂度规则 | 至少 8 位，大写、小写、数字、符号中至少三类，并用单引号括起来 |
| `docker pull mcr.microsoft.com/...` 很慢或超时 | 镜像在微软仓库，加速地址不管用 | 配 dockerd 代理（第 3 章 3.4 节），或在能下载的机器上 `docker save` |
| sqlcmd 报 `certificate verify failed: self-signed certificate` | ODBC Driver 18 默认验证证书 | sqlcmd 加 `-C`；连接串加 `TrustServerCertificate=True`；SSMS 勾选“信任服务器证书” |
| 日志 `Permission denied`，`/.system could not be created` | 主机目录挂载给了 `/var/opt/mssql`，uid 10001 没有写权限 | 用数据卷；或者 `sudo chown 10001 主机目录` |
| 中文存进去变成 `??` | 列用了 `VARCHAR`，而库的排序规则是默认的 `SQL_Latin1_General_CP1_CI_AS` | 中文列用 `NVARCHAR` 并给值加 `N` 前缀，或建库时指定 `COLLATE Chinese_PRC_CI_AS` |
| SSMS 连不上，服务器名写的是 `192.168.1.50:1433` | SQL Server 的服务器名用逗号分隔端口 | 写成 `192.168.1.50,1433` |
| SSMS 里没有“Windows 身份验证”可用 | 容器里的 SQL Server 没加入 Windows 域 | 用 SQL Server 身份验证 |

## 🎯 动手练习

**练习 1：建一个给程序用的登录名**

不要让程序用 sa。用 sqlcmd 建一个登录名 `price_app`（密码自己定，符合复杂度），只给它 `PriceDemo` 库的读写权限（`db_datareader` + `db_datawriter`）。

验收标准：

- 用 `price_app` 登录能 `SELECT * FROM dbo.Products`，返回 3 行；
- 用 `price_app` 执行 `CREATE DATABASE Test1` 报权限错误。

**练习 2：备份到主机目录**

把主机目录 `~/mssql-demo/backup` 挂到容器的 `/var/opt/mssql/backup`（数据仍然用 `mssql-data` 卷），用 `BACKUP DATABASE` 把 PriceDemo 备份到这个目录。

验收标准：

- 在主机上 `ls -l ~/mssql-demo/backup` 能看到 `PriceDemo.bak`；
- 说出为什么挂载前要执行一条 `chown` 命令。

提示：一个容器可以同时有多个 `-v`；要加挂载只能删掉容器重建，数据在卷里不会丢。

卡住了看文末参考答案。

## 📌 一句话总结

SQL Server 容器要同意许可、设强密码、给够内存，数据用卷，连接要信任证书。

## 下一章

用别人做好的镜像已经很熟练了。第 13 章开始做自己的镜像：写第一个 Dockerfile，把静态网页做成镜像。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：先在 master 里建登录名（服务器级），再在 PriceDemo 里建同名用户（库级）并加入两个固定角色。和在 Windows 上的 SQL Server 里做法完全一样。

```bash
docker exec sql2022 /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -Q "
CREATE LOGIN price_app WITH PASSWORD = 'App#Price2026';
USE PriceDemo;
CREATE USER price_app FOR LOGIN price_app;
ALTER ROLE db_datareader ADD MEMBER price_app;
ALTER ROLE db_datawriter ADD MEMBER price_app;
"
docker exec sql2022 /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U price_app -P 'App#Price2026' -d PriceDemo -W -Q 'SET NOCOUNT ON; SELECT * FROM dbo.Products'
docker exec sql2022 /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U price_app -P 'App#Price2026' -Q 'CREATE DATABASE Test1'
```

第二条返回 3 行数据；第三条报：

```text
Msg 262, Level 14, State 1, Server sql2022, Line 1
CREATE DATABASE permission denied in database 'master'.
```

### 练习 2

思路：SQL Server 以 uid 10001 运行，主机目录必须让它可写；加挂载要重建容器，数据在 `mssql-data` 卷里不受影响。

```bash
mkdir ~/mssql-demo/backup
sudo chown 10001 ~/mssql-demo/backup
docker rm -f sql2022
docker run -d --name sql2022 --hostname sql2022 --network price-net \
  -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='Sa#Price2026' -e TZ=Asia/Shanghai \
  -v mssql-data:/var/opt/mssql \
  -v ~/mssql-demo/backup:/var/opt/mssql/backup \
  -p 1433:1433 \
  mcr.microsoft.com/mssql/server:2022-latest
```

等日志出现 `Recovery is complete` 后：

```bash
docker exec sql2022 /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' \
  -Q "BACKUP DATABASE PriceDemo TO DISK = N'/var/opt/mssql/backup/PriceDemo.bak' WITH INIT"
ls -l ~/mssql-demo/backup
```

```text
Processed 472 pages for database 'PriceDemo', file 'PriceDemo' on file 1.
Processed 1 pages for database 'PriceDemo', file 'PriceDemo_log' on file 1.
BACKUP DATABASE successfully processed 473 pages in 0.073 seconds (50.533 MB/sec).
total 3864
-rw-r----- 1 10001 10001 3955200 Dec 11 09:28 PriceDemo.bak
```

（页数、速度、文件大小以你那里为准。）`chown 10001` 是因为 SQL Server 在容器里以 uid 10001 运行，主机上新建的目录属于你自己，10001 没有写权限。实测不改属主时备份报错：

```text
Msg 3201, Level 16, State 1, Server sql2022, Line 1
Cannot open backup device '/var/opt/mssql/backup/PriceDemo.bak'. Operating system error 5(Access is denied.).
Msg 3013, Level 16, State 1, Server sql2022, Line 1
BACKUP DATABASE is terminating abnormally.
```

`Operating system error 5(Access is denied.)` 在 Windows 上的 SQL Server 里也经常见到，原因一样：SQL Server 的服务账号对目标目录没有写权限。备份文件在主机上属于 10001，你要拷走它时用 `sudo cp`。
