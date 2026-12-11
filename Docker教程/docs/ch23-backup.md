# 第 23 章 备份和恢复数据卷

## 这一章解决什么问题

价格系统的数据全在数据卷 `price-system_mssql-data` 里。第 19 章提醒过：一个 `docker compose down -v` 就能把它删掉；磁盘坏了、有人误删了表、升级数据库版本失败，数据也会没。以前在 Windows 上你会用 SQL Server 代理做定时备份，备份文件拷到另一台机器上。容器里的数据怎么备份？备份文件放在哪？怎么恢复，恢复出来的东西能不能用？

这一章讲两种做法：**把整个数据卷打包成文件**（适用于任何数据卷），和**用数据库自己的备份命令**（数据库优先用这种）。每种都做一次完整的“备份 → 破坏 → 恢复 → 确认”。

## 开始之前

- 第 8 章：数据卷、目录挂载、`:ro`。
- 第 12 章：sqlcmd、`BACKUP DATABASE`，SQL Server 以 uid 10001（mssql 用户）运行。
- 第 20–22 章：`~/price-system` 项目正在运行。
- 本章在 `~/price-system` 里执行，备份文件放在 `~/backup`：

```bash
mkdir -p ~/backup
cd ~/price-system
docker compose up -d
```

先改一条数据，作为“备份前的状态”的标记：

```bash
docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -d PriceDemo \
  -Q "UPDATE dbo.Products SET Price=47000 WHERE Code=N'P-002'"
curl 'http://localhost:8080/api/products?keyword=P-002'
```

```text
[{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":47000.00}]
```

本章有 3 个新概念：**用临时容器打包数据卷**、**恢复到新数据卷**、**数据库原生备份与定时任务**。

> 💡 本章输出是实测的。实测机器的主目录不是 `/home/zhang`，命令里的 `~/backup` 在实测时是另一个目录，输出里的路径做了相应替换。定时任务 cron 的部分 ⚠️ 未实机验证。

---

## 23.1 文件级备份：把整个数据卷打成一个包

### 🖼 图解

![临时 alpine 容器同时挂载数据卷和主机的 backup 目录，用 tar 把数据卷打包到 backup 目录](images/ch23-tar.png)

数据卷的文件在 `/var/lib/docker/volumes/卷名/_data` 下（第 8 章），你可以用 `sudo tar` 直接打包它。但更通用的办法是**启动一个临时容器，把数据卷和一个主机目录同时挂进去，在容器里打包**。这样不用 sudo、不用知道卷的具体位置，换成任何机器、任何 Docker 存储方式都能用。

### 💻 动手

确认数据卷的名字（Compose 建的卷名是“项目名_卷名”）：

```bash
docker volume ls
```

```text
DRIVER    VOLUME NAME
local     price-system_mssql-data
```

**第 1 步：停掉用这个卷的容器**。数据库运行时文件随时在写，打包到一半的文件可能是坏的：

```bash
docker compose stop sqlserver
```

```text
 Container price-system-sqlserver-1 Stopping
 Container price-system-sqlserver-1 Stopped
```

**第 2 步：打包**：

```bash
docker run --rm \
  -v price-system_mssql-data:/data:ro \
  -v ~/backup:/backup \
  alpine:3.24 \
  tar czf /backup/mssql-data-20261211.tar.gz -C /data .
ls -lh ~/backup
```

```text
total 7.4M
-rw-r--r-- 1 root root 7.4M Dec 11 10:28 mssql-data-20261211.tar.gz
```

| 部分 | 作用 |
|---|---|
| `--rm` | 打包完容器自动删除 |
| `-v price-system_mssql-data:/data:ro` | 数据卷只读挂到 `/data`，防止误改 |
| `-v ~/backup:/backup` | 主机的备份目录挂到 `/backup`，打出来的包落在主机上 |
| `tar czf 包名 -C /data .` | `c` 打包、`z` 压缩、`f` 指定文件名；`-C /data .` 表示“进入 /data，打包里面的所有东西”，包里的路径就不带 `/data` 前缀 |

包里有什么：

```bash
docker run --rm -v ~/backup:/backup alpine:3.24 tar tzf /backup/mssql-data-20261211.tar.gz | head -8
```

```text
./
./.system/
./.system/system/
./.system/system/Temp/
./.system/system/lsasetup.log
./.system/system/debug/
./.system/system/debug/PASSWD.LOG
./.system/system/system32/
```

这是 SQL Server 在 `/var/opt/mssql` 下的全部内容，包括 master 等系统库、PriceDemo 的 mdf/ldf、日志、证书。

**第 3 步：重新启动数据库**：

```bash
docker compose start sqlserver
```

### 🔍 看结果

备份文件属于 root（容器里的 tar 以 root 运行）。拷走时用 `sudo cp`，或者先 `sudo chown $USER ~/backup/*`。这个包要**存到别的机器上**才算备份：和数据放在同一块磁盘上，磁盘坏了一起没。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 用一个临时容器同时挂上数据卷和主机目录，用 tar 把数据卷的全部文件打成一个包，做之前先停掉用这个卷的容器 |
| 业务场景 | 价格系统里另有一个存放上传附件的数据卷，每周日晚上停机几十秒打个包，拷到 NAS 上 |
| 反例：什么时候不该用 | 不要在数据库运行时直接 tar 它的数据卷，打出来的包可能恢复不了；不能停机的数据库用 23.3 节数据库自己的备份 |

## 23.2 恢复到一个新的数据卷

备份有没有用，**恢复一次才知道**。不要在原来的卷上试，恢复到一个新卷，用一个临时的 SQL Server 检查。

### 💻 动手

```bash
docker volume create mssql-restore
docker run --rm \
  -v mssql-restore:/data \
  -v ~/backup:/backup:ro \
  alpine:3.24 \
  sh -c 'tar xzf /backup/mssql-data-20261211.tar.gz -C /data && ls -ln /data'
```

```text
mssql-restore
total 4
drwxr-xr-x    2 10001    10001         4096 Dec 11 10:28 data
drwxr-xr-x    2 10001    10001          178 Dec 11 10:28 log
drwxr-xr-x    2 10001    10001           25 Dec 11 10:28 secrets
```

这次反过来：备份目录只读挂进去，`tar xzf` 解包到新卷。`ls -ln` 显示文件属主是 **10001**（SQL Server 的 mssql 用户）：tar 会保留文件原来的属主，所以恢复出来的卷 SQL Server 照样能读写（第 12 章 12.6 节的权限问题不会出现）。

用这个新卷启动一个临时 SQL Server（不加 `-p`，也不接价格系统的网络，不会干扰正在运行的系统）：

```bash
docker run -d --name sql-restore -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='Sa#Price2026' \
  -v mssql-restore:/var/opt/mssql mcr.microsoft.com/mssql/server:2022-latest
```

等十几秒后：

```bash
docker exec sql-restore /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -d PriceDemo -W \
  -Q "SET NOCOUNT ON; SELECT Code, Price FROM dbo.Products WHERE Code=N'P-002'"
```

```text
Code Price
---- -----
P-002 47000.00
```

### 🔍 看结果

`47000.00` 是备份前改的值，说明备份是完整、可用的。sa 的密码是备份里的那个（第 19 章：密码存在数据卷里），这里传的 `MSSQL_SA_PASSWORD` 不起作用，只是 SQL Server 启动时要求必须有这个变量。

检查完删掉：

```bash
docker rm -f sql-restore
docker volume rm mssql-restore
```

### 真的要用备份替换原来的数据时

```bash
docker compose down                              # 停掉并删除容器，数据卷保留
docker volume rm price-system_mssql-data         # 删掉坏掉的卷（确认备份可用以后再做！）
docker volume create price-system_mssql-data
docker run --rm -v price-system_mssql-data:/data -v ~/backup:/backup:ro alpine:3.24 \
  tar xzf /backup/mssql-data-20261211.tar.gz -C /data
docker compose up -d
```

卷名必须和 Compose 期望的 `项目名_卷名` 一致，`up` 时它才会用这个卷而不是新建一个。

![用备份替换原卷：down、删卷、建同名卷、解包、up](images/ch23-replace.png)

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 新建一个空数据卷，用临时容器把备份包解开到里面，再用这个卷启动程序 |
| 业务场景 | 每个月挑一个备份恢复到测试卷上，用临时 SQL Server 查几条数据，确认备份真的能用 |
| 反例：什么时候不该用 | 不要直接解到正在使用的卷上覆盖文件：程序运行中被换掉文件，结果不可预料。先停程序，最好恢复到新卷确认无误后再替换 |

## 23.3 数据库自己的备份

### 🖼 图解

![文件级备份要停机、包含整个卷；BACKUP DATABASE 不用停机、只备份需要的库、文件小](images/ch23-compare.png)

你在 Windows 上熟悉的 `BACKUP DATABASE`，在容器里照样能用，而且是数据库最推荐的备份方式：**不用停机**，SQL Server 保证备份出来的数据是一致的。

### 💻 动手：备份

```bash
docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' \
  -Q "BACKUP DATABASE PriceDemo TO DISK = N'/var/opt/mssql/data/PriceDemo.bak' WITH INIT, COMPRESSION"
```

```text
Processed 472 pages for database 'PriceDemo', file 'PriceDemo' on file 1.
Processed 1 pages for database 'PriceDemo', file 'PriceDemo_log' on file 1.
BACKUP DATABASE successfully processed 473 pages in 0.063 seconds (58.554 MB/sec).
```

备份文件现在在容器里（也就是在数据卷里）。把它拷到主机，然后删掉容器里的这一份：

```bash
docker compose cp sqlserver:/var/opt/mssql/data/PriceDemo.bak ~/backup/PriceDemo-20261211.bak
docker compose exec sqlserver rm /var/opt/mssql/data/PriceDemo.bak
ls -lh ~/backup
```

```text
 price-system-sqlserver-1 Copying price-system-sqlserver-1:/var/opt/mssql/data/PriceDemo.bak to /home/zhang/backup/PriceDemo-20261211.bak
 price-system-sqlserver-1 Copied price-system-sqlserver-1:/var/opt/mssql/data/PriceDemo.bak to /home/zhang/backup/PriceDemo-20261211.bak
total 8.0M
-rw-r--r-- 1 root  root  7.4M Dec 11 10:28 mssql-data-20261211.tar.gz
-rw-r----- 1 zhang zhang 590K Dec 11 10:28 PriceDemo-20261211.bak
```

`docker compose cp` 就是第 7 章的 `docker cp`，用服务名代替容器名。`WITH COMPRESSION` 压缩备份，590 KB，比整个卷的 7.4 MB 小得多。这个 `.bak` 文件和你在 Windows 上 SSMS 里做出来的完全一样，可以拿到 Windows 上的 SQL Server 恢复。

（第 12 章练习 2 用的是另一种办法：把一个主机目录挂到 `/var/opt/mssql/backup`，备份直接落到主机上。两种都可以，`docker compose cp` 的好处是不用改 compose.yaml。）

### 💻 动手：模拟误删，然后恢复

```bash
docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -d PriceDemo \
  -Q "DELETE FROM dbo.Products WHERE Code=N'P-005'"
curl -s http://localhost:8080/api/products | grep -o 'P-00[0-9]' | tr '\n' ' '
```

```text
P-001 P-002 P-003 P-004
```

P-005 没了。恢复：

**第 1 步：停掉后端**。恢复要独占数据库，后端连着它会失败：

```bash
docker compose stop api
```

**第 2 步：把备份文件拷进容器，并把属主改成 mssql**：

```bash
docker compose cp ~/backup/PriceDemo-20261211.bak sqlserver:/var/opt/mssql/data/restore.bak
docker compose exec -u root sqlserver chown mssql /var/opt/mssql/data/restore.bak
```

`-u root` 以 root 身份执行（容器默认用户是 mssql，没有权限改属主）。

**第 3 步：恢复**：

```bash
docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' \
  -Q "RESTORE DATABASE PriceDemo FROM DISK = N'/var/opt/mssql/data/restore.bak' WITH REPLACE"
```

```text
Processed 472 pages for database 'PriceDemo', file 'PriceDemo' on file 1.
Processed 1 pages for database 'PriceDemo', file 'PriceDemo_log' on file 1.
RESTORE DATABASE successfully processed 473 pages in 0.030 seconds (122.965 MB/sec).
```

**第 4 步：清理，启动后端**：

```bash
docker compose exec -u root sqlserver rm /var/opt/mssql/data/restore.bak
docker compose start api
curl -s http://localhost:8080/api/products | grep -o 'P-00[0-9]' | tr '\n' ' '
```

```text
P-001 P-002 P-003 P-004 P-005
```

P-005 回来了。

![RESTORE 的步骤：停 api、拷 .bak 并改属主、RESTORE WITH REPLACE、启动 api](images/ch23-restore-steps.png)

### 改坏一处试试

**不改属主就恢复：**

```text
Msg 3201, Level 16, State 2, Server sqlserver, Line 1
Cannot open backup device '/var/opt/mssql/data/restore.bak'. Operating system error 5(Access is denied.).
Msg 3013, Level 16, State 1, Server sqlserver, Line 1
RESTORE DATABASE is terminating abnormally.
```

`docker compose cp` 拷进去的文件属于 root，权限是 `-rw-r-----`（只有 root 和 root 组能读），SQL Server 用 mssql 用户运行，读不了：

```bash
docker compose exec sqlserver ls -l /var/opt/mssql/data/restore.bak
```

```text
-rw-r----- 1 root root 604160 Dec 11 18:28 /var/opt/mssql/data/restore.bak
```

**不停后端就恢复：**

```text
Msg 3101, Level 16, State 1, Server sqlserver, Line 1
Exclusive access could not be obtained because the database is in use.
Msg 3013, Level 16, State 1, Server sqlserver, Line 1
RESTORE DATABASE is terminating abnormally.
```

和在 Windows 上恢复时“数据库正在使用”是同一个错误。先停掉连着它的程序。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 在容器里执行 `BACKUP DATABASE` 生成 .bak，`docker compose cp` 拷到主机；恢复时拷回去、改属主、停掉程序后 `RESTORE DATABASE` |
| 业务场景 | 每天凌晨自动备份价格库，有人误删了数据，从前一天的备份恢复，损失最多一天的修改 |
| 反例：什么时候不该用 | 只想恢复误删的几行时，不要直接 `RESTORE ... WITH REPLACE` 覆盖整个库（会把误删之后别人的修改也冲掉）。先恢复成另一个库名（`RESTORE ... WITH MOVE` 改文件名），从里面把那几行查出来再插回去 |

## 23.4 写成脚本，每天自动执行

把 23.3 节的备份步骤写成脚本，并只保留最近 7 份（仓库里的 `code/ch23/backup.sh`）：

```bash
nano ~/backup.sh
```

```bash
#!/bin/bash
# code/ch23/backup.sh：备份价格系统的数据库（BACKUP DATABASE），保留最近 7 份
set -e
cd ~/price-system
BK=~/backup
mkdir -p $BK
NAME=PriceDemo-$(date +%Y%m%d-%H%M%S).bak
. ./.env
docker compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$SA_PASSWORD" -b \
  -Q "BACKUP DATABASE PriceDemo TO DISK = N'/var/opt/mssql/data/backup.bak' WITH INIT, COMPRESSION"
docker compose cp sqlserver:/var/opt/mssql/data/backup.bak $BK/$NAME
docker compose exec -T sqlserver rm /var/opt/mssql/data/backup.bak
ls -1t $BK/PriceDemo-*-*.bak | tail -n +8 | xargs -r rm --
echo "备份完成：$BK/$NAME"
```

| 行 | 作用 |
|---|---|
| `set -e` | 任何一条命令失败就立即停止，不会在备份失败后继续删旧备份 |
| `. ./.env` | 读取 .env 里的变量，密码不用写在脚本里 |
| `exec -T` | 不分配终端。脚本和定时任务里没有终端，不加 `-T` 会报错（第 7 章踩坑：脚本里没有终端） |
| `-b` | SQL 出错时 sqlcmd 返回非 0，配合 `set -e` 让脚本停下 |
| `ls -1t ... \| tail -n +8 \| xargs -r rm --` | 按时间从新到旧列出备份，从第 8 个开始的（也就是第 7 个以后的）都删掉。`PriceDemo-*-*.bak` 只匹配脚本生成的“日期-时间”文件名，23.3 节手工做的 `PriceDemo-20261211.bak` 只有一个 `-`，不会被误删 |

```bash
chmod +x ~/backup.sh
~/backup.sh
```

```text
Processed 472 pages for database 'PriceDemo', file 'PriceDemo' on file 1.
Processed 1 pages for database 'PriceDemo', file 'PriceDemo_log' on file 1.
BACKUP DATABASE successfully processed 473 pages in 0.057 seconds (64.718 MB/sec).
 price-system-sqlserver-1 Copying price-system-sqlserver-1:/var/opt/mssql/data/backup.bak to /home/zhang/backup/PriceDemo-20261211-103015.bak
 price-system-sqlserver-1 Copied price-system-sqlserver-1:/var/opt/mssql/data/backup.bak to /home/zhang/backup/PriceDemo-20261211-103015.bak
备份完成：/home/zhang/backup/PriceDemo-20261211-103015.bak
```

实测连续执行 9 次后：

```bash
ls -1 ~/backup/PriceDemo-*-*.bak | wc -l
```

```text
7
```

只留下最新的 7 份。23.3 节手工做的 `PriceDemo-20261211.bak` 还在，练习 2 要用它。

### 交给 cron 每天执行（⚠️ 本段未实机验证）

cron 是 Linux 的定时任务服务，相当于 Windows 的“任务计划程序”。编辑你的定时任务：

```bash
crontab -e
```

第一次会让你选编辑器，选 nano。在文件末尾加一行：

```text
30 2 * * * /home/zhang/backup.sh >> /home/zhang/backup.log 2>&1
```

| 部分 | 意思 |
|---|---|
| `30 2 * * *` | 分、时、日、月、星期：每天 2 点 30 分 |
| `/home/zhang/backup.sh` | 要执行的脚本，写完整路径（cron 里 `~` 不一定可靠） |
| `>> /home/zhang/backup.log 2>&1` | 输出和错误都追加到日志文件，第二天看它就知道备份成没成功 |

你的用户在 docker 组里（第 2 章），所以 cron 以你的身份执行 docker 命令没有问题。

![cron 每天执行 backup.sh：BACKUP DATABASE、拷出 .bak、只留 7 份、再拷到别的机器](images/ch23-daily.png)

**最后一步别忘了：定期把 `~/backup` 里的文件拷到别的机器上**（比如用 `scp` 拷到另一台服务器或 NAS）。备份和数据库在同一块磁盘上，磁盘坏了就一起没了。

---

## 🧱 类比

| 东西 | 日常生活里的类比 |
|---|---|
| 文件级备份 | 把整个档案柜搬上车拉走：要先锁柜子不让人放东西（停机），搬走的是柜子里的一切 |
| BACKUP DATABASE | 让档案管理员复印一份账本：不用关门营业，复印的那一刻账是平的 |
| 恢复到新卷检查 | 新买的备用钥匙，先试试能不能开门，而不是等丢了钥匙才发现打不开 |
| 保留 7 份 | 每天一份复印件，只留最近一周的，旧的碎掉 |
| 备份拷到别的机器 | 复印件不和原件放在同一个保险柜里 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 文件级备份恢复后数据库起不来或数据不全 | 打包时数据库还在运行 | 打包前 `docker compose stop sqlserver`；数据库优先用 BACKUP DATABASE |
| `Cannot open backup device ... Operating system error 5(Access is denied.)` | 拷进容器的 .bak 属于 root，mssql 用户读不了 | `docker compose exec -u root sqlserver chown mssql 文件` |
| `Exclusive access could not be obtained because the database is in use` | 后端还连着数据库 | 恢复前 `docker compose stop api`，恢复后再 start |
| 恢复后 `up`，Compose 新建了一个空卷 | 恢复到的卷名和 Compose 期望的不一致 | 卷名必须是 `项目名_卷名`，用 `docker volume ls` 核对 |
| 脚本手工执行正常，cron 里执行失败 | cron 里没有终端（`exec` 没加 `-T`），或者 PATH、当前目录不同 | 脚本里 `exec -T`、`cd` 到项目目录、cron 里写完整路径；看 backup.log 里的错误 |
| 备份一直在做，真要用时发现文件是坏的 | 从来没有做过恢复测试 | 定期按 23.2 节恢复到临时卷检查 |
| 磁盘坏了，备份也没了 | 备份和数据在同一台机器上 | 把备份拷到别的机器 |

## 🎯 动手练习

**练习 1：备份网页附件卷**

假设价格系统还有一个数据卷 `price-system_uploads` 存放产品图片。先用下面的命令造一个卷并放两个文件，然后对它做一次文件级备份，再恢复到 `uploads-check` 卷，确认两个文件都在。

```bash
docker volume create price-system_uploads
docker run --rm -v price-system_uploads:/data alpine:3.24 sh -c 'echo 主机图片 > /data/P-001.txt; echo 探头图片 > /data/P-002.txt'
```

验收标准：

- `~/backup` 里有 `uploads-日期.tar.gz`；
- `docker run --rm -v uploads-check:/data alpine:3.24 cat /data/P-002.txt` 输出“探头图片”。

**练习 2：把数据库恢复成另一个名字**

把 23.3 节的 `PriceDemo-20261211.bak` 恢复成一个新库 `PriceDemo_Check`，不影响原来的 `PriceDemo`。

验收标准：

- `SELECT name FROM sys.databases` 里同时有 `PriceDemo` 和 `PriceDemo_Check`；
- 价格系统照常运行（恢复时不需要停 api）。

提示：同一个 SQL Server 里两个库的数据文件不能同名，`RESTORE` 时用 `WITH MOVE '逻辑文件名' TO '新路径'` 改文件名。逻辑文件名用 `RESTORE FILELISTONLY FROM DISK = '...'` 查。

卡住了看文末参考答案。

## 📌 一句话总结

数据库用 BACKUP DATABASE 备份，其他卷用临时容器 tar，定期恢复验证，备份拷到别的机器。

## 下一章

镜像、容器、日志、构建缓存越攒越多，磁盘迟早会满。第 24 章查看空间都用在哪，并安全地清理。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：和 23.1、23.2 节完全一样，只是换了卷名。这个卷没有程序在用，不需要停容器。

```bash
docker run --rm -v price-system_uploads:/data:ro -v ~/backup:/backup alpine:3.24 \
  tar czf /backup/uploads-20261211.tar.gz -C /data .
docker volume create uploads-check
docker run --rm -v uploads-check:/data -v ~/backup:/backup:ro alpine:3.24 \
  tar xzf /backup/uploads-20261211.tar.gz -C /data
docker run --rm -v uploads-check:/data alpine:3.24 cat /data/P-002.txt
```

```text
探头图片
```

### 练习 2

思路：先用 FILELISTONLY 查备份里的逻辑文件名，再 RESTORE 成新库名，并用 MOVE 给数据文件和日志文件换个文件名。不覆盖 PriceDemo，所以不需要独占它，也就不用停 api。

```bash
docker compose cp ~/backup/PriceDemo-20261211.bak sqlserver:/var/opt/mssql/data/check.bak
docker compose exec -u root sqlserver chown mssql /var/opt/mssql/data/check.bak
docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -W \
  -Q "RESTORE FILELISTONLY FROM DISK = N'/var/opt/mssql/data/check.bak'" | cut -c1-60
```

输出的 LogicalName 列是 `PriceDemo` 和 `PriceDemo_log`。然后：

```bash
docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -Q "
RESTORE DATABASE PriceDemo_Check FROM DISK = N'/var/opt/mssql/data/check.bak'
WITH MOVE 'PriceDemo' TO '/var/opt/mssql/data/PriceDemo_Check.mdf',
     MOVE 'PriceDemo_log' TO '/var/opt/mssql/data/PriceDemo_Check_log.ldf'"
docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -W \
  -Q "SET NOCOUNT ON; SELECT name FROM sys.databases"
docker compose exec -u root sqlserver rm /var/opt/mssql/data/check.bak
```

库列表里有 `PriceDemo_Check`。用完可以 `DROP DATABASE PriceDemo_Check`。
