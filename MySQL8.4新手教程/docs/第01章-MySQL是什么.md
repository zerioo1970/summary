# 第 1 章 MySQL 是什么：服务器和客户端

> 所属部分：第一部分 认识和安装　·　预计用时：50 分钟（阅读 40 分钟 + 练习 10 分钟）

## 这一章学什么

开始装 MySQL 之前，先弄清楚它是怎样工作的。很多新手问题都来自这里没弄清，例如装了一个图形工具就以为装好了 MySQL，结果一直连不上。

学完这一章，你能做到：

- 说清楚 MySQL 的**服务器**和**客户端**分别是什么，一条 SQL 从输入到显示结果经过了哪些步骤。
- 说清楚**数据库、表、行、列**的关系，知道它们在磁盘上是什么样子。
- 知道 **InnoDB 存储引擎**是做什么的。
- 看懂 MySQL 的版本号，知道为什么本书用 8.4 LTS。

本章有三个新概念：服务器和客户端、数据库和表、存储引擎。

## 开始之前

- 不需要任何数据库基础。
- 本章以读懂原理为主，不用安装软件。文中的例子是在 MySQL 8.4.13 上实际运行的结果，你先看懂命令和输出。第 2 章装好 MySQL、第 4 章学会连接以后，可以回来亲手运行一遍。

---

## 1.1 MySQL 是做什么的

### 原理

**MySQL 是一个关系型数据库管理系统（Relational Database Management System，简称 RDBMS）：它把数据按表格的形式保存在硬盘上，其他程序用 SQL 语言向它存取数据。**

拆开来看：

| 词 | 意思 |
|---|---|
| 数据库管理系统 | 专门负责保存数据、查找数据的软件 |
| 关系型 | 数据放在一张张表里，表和表之间可以通过某一列关联起来（例如订单表里记着客户编号，对应客户表里的客户） |
| SQL | Structured Query Language，结构化查询语言。一种专门用来查数据、改数据的语言，例如 `SELECT * FROM product;` 表示「把产品表的数据全拿出来」 |

MySQL 在整个系统里的位置是这样的：

![网站、程序和你都通过 MySQL 存取数据，MySQL 再读写硬盘上的数据文件](images/ch01-01-MySQL在系统里的位置.png)

*图 1-1　MySQL 在系统里的位置（示意图）*

关键在中间那一层：**程序不直接打开数据文件，而是把要求写成 SQL 交给 MySQL**。为什么要这样绕一下？

| 如果每个程序直接读写文件 | 交给 MySQL 统一处理 |
|---|---|
| 两个人同时改同一个产品的库存，后写的覆盖先写的，库存就错了 | MySQL 让两个修改排队，一个改完另一个再改 |
| 写到一半断电，文件只写了一半，数据损坏 | MySQL 先记日志再写数据，重启后自动恢复完整 |
| 谁都能打开文件看工资数据 | MySQL 先核对账号和权限，没有权限就拒绝 |
| 想找「价格大于 1 万的产品」，每个程序都要自己写查找代码 | 写一句 SQL，MySQL 替你找 |

### 功能和目的

MySQL 常用在这些地方：

| 场景 | 例子 |
|---|---|
| 网站和业务系统的后台数据库 | 订单系统、价格申请审批、员工门户、WordPress 网站 |
| 多个程序共用一份数据 | 网页、手机 App、定时任务都读写同一个库 |
| 需要多人同时修改、不能出错的数据 | 库存、账户余额、订单状态 |

**什么时候不该用 MySQL：**

| 情况 | 更合适的做法 |
|---|---|
| 只有一个人用的小工具，数据只有几百行 | 用 Excel，或者嵌入程序里的 SQLite（不用装服务器） |
| 对几亿行历史数据做复杂的统计分析 | 用专门的分析型数据库；MySQL 擅长的是大量的小查询和小修改 |
| 公司已经统一用 SQL Server，新系统和老系统要共享数据 | 继续用 SQL Server，不要为了换而换 |

---

## 1.2 服务器和客户端

### 原理

MySQL 不是一个程序，而是**两类程序**：

- **服务器（server）**：程序名是 `mysqld`（最后的 d 是 daemon，意思是在后台一直运行的程序）。它真正保存和处理数据。在 Windows 上，它作为一个「服务」在后台运行，开机自动启动，没有窗口。
- **客户端（client）**：负责把你写的 SQL 发给服务器、再把结果显示出来的程序。例如 MySQL 自带的命令行客户端 `mysql`、图形工具 DBeaver、你用 C# 写的程序。

![三个客户端各自通过 3306 端口连接到同一个 MySQL 服务器](images/ch01-02-服务器和客户端.png)

*图 1-2　一个服务器，多个客户端（示意图）*

几个要点：

| 要点 | 说明 |
|---|---|
| 服务器只有一个，客户端可以有很多个 | 你、同事、网站程序可以同时连着同一个 MySQL |
| 客户端通过**连接（connection）**和服务器说话 | 连接时要给出 4 样东西：服务器地址、端口、用户名、密码 |
| 端口默认是 **3306** | 端口是一台电脑上区分不同服务的编号，就像一栋楼里的门牌号。MySQL 默认在 3306 号门口等客人 |
| 客户端关掉不影响数据 | 数据在服务器那里。关掉 DBeaver，数据还在 |
| 服务器停了，所有客户端都连不上 | 这就是为什么服务器要设成开机自动启动 |

服务器和客户端可以在同一台电脑上（学习时就是这样，地址写 `localhost`，意思是「本机」），也可以在不同电脑上（正式环境里 MySQL 通常装在服务器上，程序从别的电脑连过去，第 42 章讲）。

### 一条查询的往返

你在客户端输入一条 SQL，按下回车，到看到结果，经过了这几步：

![输入 SQL，客户端发送，服务器执行，服务器返回结果，客户端显示](images/ch01-03-一条查询的往返.png)

*图 1-3　一条查询的往返*

客户端自己不会查数据，它只负责「发送」和「显示」。所以同一条 SQL，在 mysql 命令行里运行和在 DBeaver 里运行，结果完全一样，只是显示的样子不同。

### 小例子：看看连接的信息

下面是用命令行客户端连接 MySQL 后的样子。第 1 行是在 Windows PowerShell 里输入的命令，`-u root` 表示用 root 用户登录，`-p` 表示要输入密码（第 4 章详细讲）：

```text
PS C:\Users\zhang> mysql -u root -p
Enter password: 
Welcome to the MySQL monitor.  Commands end with ; or \g.
Your MySQL connection id is 7
Server version: 8.4.13 MySQL Community Server - GPL

Copyright (c) 2000, 2026, Oracle and/or its affiliates.

Oracle is a registered trademark of Oracle Corporation and/or its
affiliates. Other names may be trademarks of their respective
owners.

Type 'help;' or '\h' for help. Type '\c' to clear the current input statement.

mysql> 
```

看输出：

| 输出 | 意思 |
|---|---|
| `Enter password:` | 输入密码。输入时屏幕上什么都不显示，这是正常的 |
| `Welcome to the MySQL monitor.` | 客户端已经连上服务器。monitor 是这个命令行客户端的老名字 |
| `Your MySQL connection id is 7` | 服务器给这个连接编了号 7。每来一个连接就分一个新编号 |
| `Server version: 8.4.13 MySQL Community Server - GPL` | **服务器**的版本是 8.4.13 社区版 |
| `mysql>` | 提示符，表示客户端在等你输入 SQL |

接着输入 `\s`（status 的缩写，显示当前连接的状态）：

```text
mysql> \s
--------------
mysql  Ver 8.4.13 for Linux on x86_64 (MySQL Community Server - GPL)

Connection id:		7
Current database:	
Current user:		root@localhost
SSL:			Cipher in use is TLS_AES_128_GCM_SHA256
Current pager:		stdout
Using outfile:		''
Using delimiter:	;
Server version:		8.4.13 MySQL Community Server - GPL
Protocol version:	10
Connection:		127.0.0.1 via TCP/IP
Server characterset:	utf8mb4
Db     characterset:	utf8mb4
Client characterset:	utf8mb4
Conn.  characterset:	utf8mb4
TCP port:		3306
Binary data as:		Hexadecimal
Uptime:			1 sec

Threads: 2  Questions: 6  Slow queries: 0  Opens: 119  Flush tables: 3  Open tables: 38  Queries per second avg: 6.000
--------------
```

这里只看和本节有关的几行：

| 行 | 意思 |
|---|---|
| `mysql  Ver 8.4.13 for Linux …` | 第一行是**客户端**自己的版本。写作环境是 Linux，你在 Windows 上看到的是 `for Win64 on x86_64` |
| `Server version: 8.4.13 …` | **服务器**的版本。客户端和服务器是两个程序，各有各的版本号 |
| `Current user: root@localhost` | 当前登录的用户是 root，从本机（localhost）连过来 |
| `Connection: 127.0.0.1 via TCP/IP` | 通过网络协议 TCP/IP 连接。127.0.0.1 就是本机的地址。在 Windows 上这一行显示为 `localhost via TCP/IP`，意思一样 |
| `TCP port: 3306` | 连的是 3306 端口 |
| `Uptime: 1 sec` | **服务器**已经运行了多久。写作环境的服务器刚启动 1 秒；你电脑上的服务器开机就启动了，会显示几小时几分 |

**看到什么算做对**：能在输出里分别找到客户端的版本和服务器的版本，并能说出连的是哪个端口。

**改一处试试**：如果服务器没有运行，客户端就连不上，会显示：

```text
ERROR 2003 (HY000): Can't connect to MySQL server on '127.0.0.1:3306' (111)
```

意思是「连不上 3306 端口上的 MySQL 服务器」。最后括号里的数字是操作系统给出的原因代码：写作环境（Linux）是 111，在 Windows 上是 10061，两个都表示「对方拒绝连接」，也就是那个端口上没有程序在等待连接。1.6 节的常见问题会讲怎样处理。

---

## 1.3 数据库、表、行、列

### 原理

一个 MySQL 服务器里的数据是一层套一层组织起来的：

![MySQL 服务器里有多个数据库，每个数据库有多张表，每张表由行和列组成](images/ch01-04-数据库表行列.png)

*图 1-4　服务器、数据库、表、行和列的关系（示意图）*

| 层 | 是什么 | 例子 |
|---|---|---|
| 服务器 | 一个正在运行的 mysqld | 你电脑上的 MySQL84 服务 |
| 数据库（database） | 一组相关的表。一般一个业务系统用一个数据库 | 销售系统用 `shop`，人事系统用 `hr` |
| 表（table） | 同一类东西的清单 | 产品表 `product`、订单表 `orders` |
| 行（row） | 一个具体的东西，也叫一条记录 | 「耦合剂」这个产品 |
| 列（column） | 每个东西都有的一项信息，也叫字段 | 价格 `price` |

表看起来像 Excel 工作表，但有一个根本区别：**表的每一列事先规定好了能放什么**。

![Excel 里格子可以乱写，MySQL 的表每一列有类型和规则，写错会被拒绝](images/ch01-05-一张表的组成.png)

*图 1-5　表和 Excel 工作表的区别（示意图）*

这些规定写在建表语句里，MySQL 每次插入、修改数据时都会自动检查。数据错了当场就报错，而不是等月底对账时才发现。

### 小例子：建一个库、一张表，放两行数据

下面这一段先让你看看完整的过程。每条语句的写法会在第 6、10、11、14 章逐个讲，现在只要看懂每一步在做什么：

```text
mysql> CREATE DATABASE demo;
Query OK, 1 row affected (0.01 sec)

mysql> USE demo;
Database changed
mysql> CREATE TABLE product (
    ->   id INT PRIMARY KEY,
    ->   name VARCHAR(50),
    ->   price DECIMAL(10,2)
    -> );
Query OK, 0 rows affected (0.03 sec)

mysql> INSERT INTO product VALUES (1, '凸阵探头', 12800.00), (2, '耦合剂', 35.50);
Query OK, 2 rows affected (0.01 sec)
Records: 2  Duplicates: 0  Warnings: 0

mysql> SELECT * FROM product;
+----+--------------+----------+
| id | name         | price    |
+----+--------------+----------+
|  1 | 凸阵探头     | 12800.00 |
|  2 | 耦合剂       |    35.50 |
+----+--------------+----------+
2 rows in set (0.00 sec)
```

| 语句 | 做了什么 |
|---|---|
| `CREATE DATABASE demo;` | 建一个叫 demo 的数据库 |
| `USE demo;` | 接下来的操作都在 demo 库里进行（`Database changed`） |
| `CREATE TABLE product (…);` | 建产品表，规定三列：`id` 是整数且是主键（不能重复），`name` 最多 50 个字，`price` 是保留 2 位小数的金额。一条语句可以分多行写，`->` 表示「这条语句还没结束，请继续输入」，直到遇到分号 `;` |
| `INSERT INTO product VALUES …;` | 插入两行数据（`2 rows affected`，影响了 2 行） |
| `SELECT * FROM product;` | 查出表里所有的行和列（`2 rows in set`，结果有 2 行） |

**看到什么算做对**：`SELECT` 的结果是一张 2 行 3 列的表格，最后一行显示 `2 rows in set`。

**改一处试试**：再插入一行 `id` 也是 1 的数据，MySQL 会拒绝，因为 `id` 是主键，不能重复：

```text
mysql> INSERT INTO product VALUES (1, '线阵探头', 9800.00);
ERROR 1062 (23000): Duplicate entry '1' for key 'product.PRIMARY'
```

`Duplicate entry '1'` 的意思是「值 1 重复了」，`for key 'product.PRIMARY'` 指出是 product 表的主键不允许重复。这就是图 1-5 里说的「规定写在建表语句里，每次自动检查」。

### 数据在磁盘上是什么样子

数据库和表最终都是硬盘上的文件夹和文件。MySQL 把它们放在**数据目录（data directory，datadir）**里：

![数据目录下每个数据库是一个文件夹，每张表是一个 .ibd 文件](images/ch01-06-数据在磁盘上.png)

*图 1-6　数据库和表在磁盘上的样子（示意图）*

在写作环境里执行完上面的例子后，数据目录下确实多了一个 `demo` 文件夹，里面只有一个文件 `product.ibd`（ibd 是 InnoDB data 的意思，下一节讲 InnoDB）。Windows 上数据目录的默认位置是 `C:\ProgramData\MySQL\MySQL Server 8.4\Data\`（`ProgramData` 是隐藏文件夹），第 2 章装好后你会亲眼看到。

**不要直接操作这些文件**。MySQL 运行时一直在读写它们，复制到一半的文件是不完整的；删掉一个 .ibd 文件，MySQL 里的表就坏了。备份要用第 43 章的 `mysqldump`。

---

## 1.4 存储引擎：InnoDB

### 原理

MySQL 服务器内部分成几层，一条 SQL 依次经过它们：

![连接层核对账号，SQL 层解析和优化，存储引擎层读写磁盘](images/ch01-07-MySQL内部分层.png)

*图 1-7　MySQL 服务器的内部分层（示意图）*

**存储引擎（storage engine）是 MySQL 里真正负责把表的数据写到磁盘、从磁盘读出来的那一部分。** MySQL 的特别之处是：存储引擎可以换，每张表可以用不同的引擎。不同引擎的能力不同，就像同一辆车可以装不同的发动机。

MySQL 8.4 默认、也是最常用的存储引擎是 **InnoDB**。它提供了三项对业务系统最重要的能力：

| 能力 | 意思 | 本书哪一章讲 |
|---|---|---|
| 事务（transaction） | 几条修改要么全部成功，要么全部不做。例如下单时「写订单」和「扣库存」不会只做了一半 | 第 33 章 |
| 行级锁（row-level locking） | 两个人改不同的产品时互不影响，改同一个产品时排队 | 第 35 章 |
| 外键（foreign key） | 订单里的客户编号必须在客户表里存在 | 第 27 章 |

此外，InnoDB 在断电或死机后重启时，会用重做日志（图 1-6 里的 `#innodb_redo`）把数据恢复到一致的状态。

### 小例子：查看有哪些存储引擎

`SHOW ENGINES;` 列出这个 MySQL 支持的存储引擎：

```text
mysql> SHOW ENGINES;
+--------------------+---------+----------------------------------------------------------------+--------------+------+------------+
| Engine             | Support | Comment                                                        | Transactions | XA   | Savepoints |
+--------------------+---------+----------------------------------------------------------------+--------------+------+------------+
| ndbcluster         | NO      | Clustered, fault-tolerant tables                               | NULL         | NULL | NULL       |
| MEMORY             | YES     | Hash based, stored in memory, useful for temporary tables      | NO           | NO   | NO         |
| InnoDB             | DEFAULT | Supports transactions, row-level locking, and foreign keys     | YES          | YES  | YES        |
| PERFORMANCE_SCHEMA | YES     | Performance Schema                                             | NO           | NO   | NO         |
| MyISAM             | YES     | MyISAM storage engine                                          | NO           | NO   | NO         |
| FEDERATED          | NO      | Federated MySQL storage engine                                 | NULL         | NULL | NULL       |
| ndbinfo            | NO      | MySQL Cluster system information storage engine                | NULL         | NULL | NULL       |
| MRG_MYISAM         | YES     | Collection of identical MyISAM tables                          | NO           | NO   | NO         |
| BLACKHOLE          | YES     | /dev/null storage engine (anything you write to it disappears) | NO           | NO   | NO         |
| CSV                | YES     | CSV storage engine                                             | NO           | NO   | NO         |
| ARCHIVE            | YES     | Archive storage engine                                         | NO           | NO   | NO         |
+--------------------+---------+----------------------------------------------------------------+--------------+------+------------+
11 rows in set (0.00 sec)
```

只看 InnoDB 那一行：

| 列 | 值 | 意思 |
|---|---|---|
| `Support` | `DEFAULT` | 它是默认引擎，建表时不指定引擎就用它 |
| `Comment` | Supports transactions, row-level locking, and foreign keys | 支持事务、行级锁和外键，就是上面表格里的三项能力 |
| `Transactions` | `YES` | 支持事务。其他引擎这一列大多是 `NO` |

再看上一节建的 product 表用的是什么引擎。`SHOW CREATE TABLE` 显示建表语句的完整写法，末尾的 `\G` 让结果竖着显示，长内容更好读（第 4 章讲）：

```text
mysql> SHOW CREATE TABLE product\G
*************************** 1. row ***************************
       Table: product
Create Table: CREATE TABLE `product` (
  `id` int NOT NULL,
  `name` varchar(50) DEFAULT NULL,
  `price` decimal(10,2) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci
1 row in set (0.00 sec)
```

建表时没写引擎，MySQL 自动补上了 `ENGINE=InnoDB`。后面的 `CHARSET=utf8mb4` 是字符集，第 7 章讲。

**看到什么算做对**：能在 `SHOW CREATE TABLE` 的结果里找到 `ENGINE=InnoDB`。

**什么时候不该用别的引擎**：网上老教程常建 MyISAM 表。MyISAM 不支持事务，死机后表容易损坏，改一行要锁整张表。业务表一律用默认的 InnoDB，建表时不写 `ENGINE` 就行。本书所有的表都用 InnoDB。

---

## 1.5 版本怎么选：为什么用 8.4 LTS

### 原理

从 2023 年起，MySQL 同时发布两种版本：

![8.0 已停止支持；8.4 LTS 和 9.7 LTS 各支持多年；创新版每个只有约 3 个月](images/ch01-08-版本时间线.png)

*图 1-8　MySQL 各版本的支持期（示意图，日期来自 MySQL 官方的支持计划）*

| 类型 | 发布频率 | 特点 | 适合 |
|---|---|---|---|
| LTS（Long-Term Support，长期支持版） | 大约两年一个：8.4、9.7 | 发布后功能不再变，只修 bug 和安全漏洞；标准支持 5 年，延长支持再 3 年 | 正式运行的业务系统 |
| 创新版（Innovation） | 每季度一个：9.0–9.6，之后改成年.月格式 26.7、26.10 | 带最新功能，但下一个版本发布后就不再修复 | 试用新功能 |

版本号的读法：`8.4.13` 中 `8.4` 是系列，`13` 是这个系列的第 13 次修复版。同一个系列内升级（8.4.12 → 8.4.13）只是修复问题，不改功能，可以放心升（第 47 章讲）。

另外还有两种「版」，说的是收不收费：

| | 社区版（Community Edition） | 企业版（Enterprise Edition） |
|---|---|---|
| 价格 | 免费，开源（GPL 许可证） | 向 Oracle 付费订阅 |
| 功能 | 日常开发和运行需要的全部功能 | 多一些企业工具：企业级备份、审计、数据脱敏等 |
| 本书 | **使用社区版** | 不涉及 |

登录后看到的 `Server version: 8.4.13 MySQL Community Server - GPL`，意思就是「8.4.13 社区版服务器，GPL 许可证」。

### 怎样选

![正式系统选 LTS：新项目选 9.7，有老程序或刚学选 8.4；只想试新功能选创新版](images/ch01-09-怎样选版本.png)

*图 1-9　怎样选 MySQL 版本*

本书选 8.4 LTS 的理由：

- 支持到 2029 年 4 月（延长支持到 2032 年），够用很多年。
- 从 8.0 升级过来最平滑，网上的资料、各种工具和驱动对它的支持最完整。
- 以后升到 9.7，本书的内容基本都能照样用。需要注意的地方在附录 D。

**什么时候不该选 8.4**：如果是全新的项目，所有程序和驱动都是新版本，又希望支持时间尽量长，可以直接选 9.7 LTS。不要在正式系统上用创新版。

---

## ⚠ 常见问题

### 装了 DBeaver（或别的图形工具），却一直连不上 MySQL

![ERROR 2003 时先确认装没装服务器，再看服务有没有运行，最后检查地址和端口](images/ch01-10-连不上时先查什么.png)

*图 1-10　连不上 MySQL 时按顺序检查*

**现象**：DBeaver 里新建连接，测试时报错「Connection refused」；或者在命令行里报 `ERROR 2003 (HY000): Can't connect to MySQL server on 'localhost:3306' (10061)`。

**原因**：DBeaver 和 mysql 命令行都只是**客户端**。电脑上没有装 MySQL **服务器**，或者服务器的服务没有运行，3306 端口上就没有程序在等待连接。

**处理步骤**：

1. 按 Win+R，输入 `services.msc` 回车，打开「服务」窗口。
2. 在列表里找名字以 MySQL 开头的服务（第 2 章装好后是 `MySQL84`）。
3. 找不到：说明没装服务器，按第 2 章安装。
4. 找到了但「状态」不是「正在运行」：右键选「启动」。
5. 服务在运行还是连不上：检查连接里填的地址是不是 `localhost`、端口是不是 `3306`（第 4 章）。

**怎样算处理好**：在命令行运行 `mysql -u root -p` 输入密码后，能看到 `Welcome to the MySQL monitor.` 和 `mysql>` 提示符。

**怎样预防**：记住「客户端 + 服务器」两样都要有。第 2 章安装时把服务设成开机自动启动。

⚠ 本问题的 Windows 操作和 10061 这个代码未在写作环境实机验证；写作环境（Linux）实测的报错见 1.2 节，原因代码是 111。

### 照着网上教程输入命令，报 ERROR 1064

**现象**：照着网上的教程建账号并授权，报语法错误：

```text
mysql> GRANT ALL ON demo.* TO 'app'@'%' IDENTIFIED BY 'App#2026';
ERROR 1064 (42000): You have an error in your SQL syntax; check the manual that corresponds to your MySQL server version for the right syntax to use near 'IDENTIFIED BY 'App#2026'' at line 1
```

**原因**：这篇教程是为 MySQL 5.7 或更早的版本写的。`GRANT … IDENTIFIED BY` 这种「授权的同时建账号」的写法在 MySQL 8.0 就取消了。`ERROR 1064` 表示语法错误，`near '…'` 指出从哪里开始看不懂。

**处理步骤**：

1. 看报错里 `near` 后面的内容，找到出错的位置（这里是 `IDENTIFIED BY`）。
2. 查这篇教程写于哪一年、用的是哪个版本。2018 年以前的教程大多是 5.7 或更早。
3. 改用 8.4 的写法：先建账号，再授权（第 40、41 章）：

   ```sql
   CREATE USER 'app'@'%' IDENTIFIED BY 'App#2026';
   GRANT ALL ON demo.* TO 'app'@'%';
   ```

**怎样算处理好**：两条语句都显示 `Query OK, 0 rows affected`。

**怎样预防**：查资料时优先看 MySQL 8.4 官方手册（dev.mysql.com/doc/refman/8.4/en/），看网上文章先确认它用的版本是 8.0 以后。

### 教程或软件包里的其实是 MariaDB

**现象**：用集成软件包（例如 XAMPP）装的「MySQL」，有些语句的结果和本书不一样，或者 DBeaver 识别出来的是 MariaDB。

**原因**：MariaDB 是 2009 年从 MySQL 分出来的另一个数据库，大部分基本语法相同，但从 MySQL 8.0 起两者差别越来越大（认证方式、JSON、窗口函数的细节、系统变量等）。很多集成软件包装的是 MariaDB，界面上仍然叫 MySQL。

**处理步骤**：

1. 连接后执行 `SELECT VERSION();`。
2. 结果里带 `MariaDB` 字样（例如 `10.11.x-MariaDB`），就是 MariaDB；显示 `8.4.13` 这样的，才是 MySQL。
3. 学本书时，卸载集成软件包里的数据库，按第 2 章安装官方的 MySQL 8.4。

**怎样算处理好**：`SELECT VERSION();` 显示 `8.4.x`。

**怎样预防**：从 MySQL 官网下载安装包（第 2 章），不用集成软件包学习 MySQL。

---

## 🎯 动手练习

### 练习 1：读懂一段连接信息

下面是某台电脑上 `\s` 的部分输出：

```text
mysql  Ver 8.4.13 for Win64 on x86_64 (MySQL Community Server - GPL)

Connection id:		23
Current user:		root@localhost
Server version:		8.4.12 MySQL Community Server - GPL
Connection:		localhost via TCP/IP
TCP port:		3307
Uptime:			3 days 2 hours 5 min 10 sec
```

回答：

1. 客户端是什么版本？服务器是什么版本？
2. 这个 MySQL 服务器在哪个端口上等待连接？和默认端口一样吗？
3. 服务器已经连续运行多久了？

**验收标准**：三个问题都答对，并能说出每个答案是从哪一行看出来的。

### 练习 2：选版本

下面三种情况各应该选哪个版本？说出理由。

1. 公司的老订单系统用 MySQL 8.0，要尽快换到还有支持的版本，程序不想改。
2. 新开发一个内部系统，用最新的 .NET 10 和新版驱动，希望数据库用得越久越好。
3. 想在自己电脑上试一下 MySQL 最新加的功能。

**验收标准**：三个选择都和参考答案一致，理由能对应到 1.5 节的表格或图 1-9。

卡住了看文末参考答案。

---

## 📌 一句话总结

MySQL 服务器在 3306 端口等客户端发来 SQL，数据按库、表、行、列组织，由 InnoDB 写到磁盘。

---

## 和 SQL Server 不同的地方

| 项目 | SQL Server | MySQL 8.4 | 要注意什么 |
|---|---|---|---|
| 服务器程序和服务名 | `sqlservr.exe`，服务 `MSSQLSERVER` 或 `MSSQL$实例名` | `mysqld.exe`，服务 `MySQL84`（安装时可改） | MySQL 没有「命名实例」的说法，一台电脑上装多个 MySQL 就是多个服务，用不同端口区分 |
| 默认端口 | 1433 | 3306 | 防火墙放行时别写错（第 42 章） |
| 命令行客户端 | `sqlcmd` | `mysql` | 用法不同，第 4 章讲 |
| 图形工具 | SSMS | DBeaver、MySQL Workbench | DBeaver 也能连 SQL Server，可以两边共用 |
| 层次 | 服务器 → 数据库 → 架构（如 `dbo`）→ 表 | 服务器 → 数据库 → 表 | MySQL 没有 `dbo` 这一层。MySQL 里 `SCHEMA` 和 `DATABASE` 是同一个意思，`CREATE SCHEMA shop` 等于 `CREATE DATABASE shop` |
| 表的全名 | `shop.dbo.product` | `shop.product` | 跨库查询时只写「库名.表名」 |
| 数据文件 | 每个库一个 `.mdf` 数据文件 + `.ldf` 日志文件 | 每个库一个文件夹，每张表一个 `.ibd` 文件 | 两边都不能在运行时直接复制数据文件来备份 |
| 存储引擎 | 没有这个概念，只有一种 | 可以选，默认 InnoDB | 业务表一律用 InnoDB |
| 版本 | 按年份：2019、2022、2025 | LTS 8.4、9.7 和季度创新版 | 正式环境用 LTS |
| 语句结束 | 分号可省略，批次之间用 `GO` | 每条语句必须以分号 `;` 结束，没有 `GO` | 在 mysql 命令行里忘了分号，会一直显示 `->` 等你继续输入（第 4 章） |

---

## 下一章

在自己的 Windows 11 电脑上把 MySQL 8.4 服务器装好，并确认服务在运行、3306 端口在等待连接。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

| 问题 | 答案 | 从哪一行看出来 |
|---|---|---|
| 客户端版本 | 8.4.13 | 第一行 `mysql  Ver 8.4.13 for Win64 …`，第一行是客户端自己 |
| 服务器版本 | 8.4.12 | `Server version: 8.4.12 …` |
| 端口 | 3307，和默认的 3306 不一样 | `TCP port: 3307`。安装时改过端口，或者这台电脑上装了两个 MySQL |
| 运行时间 | 3 天 2 小时 5 分 10 秒 | `Uptime:` 行，它说的是服务器 |

思路：客户端和服务器是两个程序，版本可以不同；`\s` 的第一行是客户端，带 `Server` 字样的是服务器。客户端 8.4.13 连服务器 8.4.12 没有问题，同一个系列的小版本可以混用。

### 练习 2

| 情况 | 选择 | 理由 |
|---|---|---|
| 1 老系统从 8.0 换过来，程序不想改 | 8.4 LTS | 8.0 已在 2026-04 停止支持；8.0 只能直接升级到 8.4，改动最小，支持到 2029 年 |
| 2 新系统，驱动都是新的，希望用得久 | 9.7 LTS | 最新的 LTS，标准支持到 2031 年，比 8.4 多两年 |
| 3 试最新功能 | 创新版（写作时是 26.10） | 功能最新；只是试用，不在意支持期短 |
