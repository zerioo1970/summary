# 第 2 章 准备练习用的 MySQL 8.4

> 第一部分 原理和准备

## 这一章学什么

后面每一章的例子都要连一个真实的 MySQL。这一章准备好它：

- 确认手上有一台 MySQL 8.4。没有的话，在自己的 Windows 电脑上装一个。
- 执行建库脚本，建好练习库 `invoice_demo`：三张表和示例数据。
- 建一个程序专用账号 `app_invoice`，只给它操作练习库的权限。

学完后，你能用 `mysql` 命令行分别以 root 和 app_invoice 登录，查出 10 张发票。

## 开始之前

- 上一章你已经知道：MySQL 是一个在 3306 端口等待连接的服务器程序，C# 程序通过驱动连过去。
- 需要的环境：Windows 11 电脑。如果公司已经有 MySQL 8.4 服务器，并且你有 root 或能建库建账号的账号，可以不装，直接从 2.3 节开始。
- 需要的文件：本书仓库里的 `code/sql/01-create-invoice-demo.sql` 和 `code/sql/02-create-app-user.sql`。下载后放到 `D:\mysql-study\sql\`。

## 原理

### 2.1 练习环境需要哪几样东西

![准备流程](images/ch02-01-准备流程.png)

*图 2-1 这一章的准备流程*

为什么要单独建一个练习库，而不是直接用公司正式库：

- 练习时会故意改错、删数据、建存储过程。在正式库上做这些，可能影响别人。
- 练习库很小，脚本可以反复执行。改乱了，重新执行一次脚本就恢复原样。

练习库的三张表如下：

![练习库的三张表](images/ch02-06-练习库的三张表.png)

*图 2-2 练习库 invoice_demo 的三张表*

它们模仿的就是你现有代码里的业务：员工把发票放进票夹，页面按票夹列出「未使用」（`apply_status = 0`）的发票。

### 2.2 MySQL 的账号：用户名 + 允许从哪里登录

这是 MySQL 和 SQL Server 差别很大的一个地方，后面连不上时经常和它有关，所以先讲清楚。

SQL Server 的登录名就是一个名字。MySQL 的账号由两部分组成：**用户名**和**主机**（允许从哪台电脑登录），写成 `'用户名'@'主机'`。

![账号的主机部分](images/ch02-07-账号的主机部分.png)

*图 2-3 MySQL 账号的主机部分*

本书的练习账号用 `'app_invoice'@'%'`，从哪台电脑都能登录，省去排查的麻烦。第 35 章发布到 IIS 时，再讲正式环境怎样只允许 IIS 服务器登录。

## 功能和目的

| 做什么 | 目的 | 什么时候不该这样做 |
|---|---|---|
| 在自己电脑上装 MySQL | 随时可以练习，改坏了不影响别人 | 公司已经给了你一个专门的测试库，就不用再装 |
| 用脚本建库建表 | 一条命令建好，出错了重新执行就恢复 | 不要在正式库上执行：脚本第一行就是 `DROP DATABASE`，会删掉整个库 |
| 建程序专用账号 | 程序只有它需要的权限，出了 SQL 注入之类的问题，损失也有限 | 不要给程序用 root：root 能删任何库、改任何账号 |

## 方法

准备 MySQL 有三种做法：

| 做法 | 优点 | 缺点 |
|---|---|---|
| **MSI 安装包**（本书用这个） | 图形界面一步步装，自动注册成 Windows 服务、放行防火墙 | 要管理员权限 |
| ZIP 压缩包 | 不用安装，解压就能用 | 要自己初始化数据目录、注册服务，步骤多，不适合新手 |
| 用公司现成的服务器 | 不用装 | 要请管理员帮你建库和账号 |

建库建账号用 SQL 脚本，通过 `mysql` 命令行的 `SOURCE` 命令执行。第 3 章还会讲用图形工具 DBeaver 执行脚本。

## 操作步骤

### 2.3 确认有没有现成的 MySQL

如果公司已经有 MySQL 服务器，先问管理员要五项信息：服务器地址、端口、一个能建库和建账号的账号、它的密码，并确认版本是 8.4。拿到后跳到 2.5 节。

自己电脑上以前装过 MySQL 的话，打开「开始」菜单，搜索「服务」并打开，在列表里找名字以 MySQL 开头的服务：

- 找到 MySQL84，并且状态是「正在运行」：已经装好了 8.4，跳到 2.5 节。
- 找到的是 MySQL80 或 MySQL57：那是旧版本。可以和 8.4 同时装，但端口不能都是 3306，见本章常见问题。
- 一个都没有：按 2.4 节安装。

### 2.4 在自己电脑上安装 MySQL 8.4

> ⚠ 本节的 Windows 安装界面无法在写作环境实测，图是按官方安装程序画的示意图，步骤以实际界面为准。

**第 1 步：下载安装包。**

用浏览器打开 `https://dev.mysql.com/downloads/mysql/`：

![下载页面](images/ch02-02-下载页面.png)

*图 2-4 MySQL 下载页面*

下载的文件名是 `mysql-8.4.13-winx64.msi`。写作时 8.4 的最新版本是 8.4.13，你看到的版本号可能更大，8.4 开头的都可以。

**第 2 步：运行安装程序。**

双击 msi 文件。选择安装类型时选 **Typical**（典型），点 Install。Windows 弹出「你要允许此应用对你的设备进行更改吗」时点「是」。

装完后最后一页有一个勾选项「Run MySQL Configurator」，保持勾选，点 Finish。MySQL Configurator 是配置程序，负责设置端口、root 密码、Windows 服务。

**第 3 步：设置类型和网络。**

![类型和网络](images/ch02-03-类型和网络.png)

*图 2-5 Configurator 的 Type and Networking 页*

**第 4 步：设置 root 密码。**

![root 密码](images/ch02-04-root密码.png)

*图 2-6 Configurator 的 Accounts and Roles 页*

**第 5 步：设置 Windows 服务。**

![Windows 服务](images/ch02-05-Windows服务.png)

*图 2-7 Configurator 的 Windows Service 页*

**第 6 步：完成配置。**

后面的 Server File Permissions 和 Sample Databases 两页保持默认，点 Next。到 Apply Configuration 页点 **Execute**，每一项前面都出现绿色的勾以后，点 Next，再点 Finish。

**看到什么算做对**：打开「服务」，能找到 MySQL84，状态是「正在运行」，启动类型是「自动」。

**第 7 步：让 PowerShell 能找到 mysql 命令。**

`mysql.exe` 装在 `C:\Program Files\MySQL\MySQL Server 8.4\bin`，这个目录默认不在 PATH 环境变量里，直接输入 `mysql` 会找不到命令。把它加进 PATH：

1. 按 Win 键，搜索「编辑系统环境变量」并打开。
2. 点「环境变量」，在下半部分「系统变量」里选中 `Path`，点「编辑」。
3. 点「新建」，输入 `C:\Program Files\MySQL\MySQL Server 8.4\bin`，一路点「确定」。
4. **关掉所有 PowerShell 窗口，重新打开一个**。已经打开的窗口不会读到新的 PATH。

验证：

```powershell
PS C:\Users\zhang> mysql --version
mysql  Ver 8.4.13 for Win64 on x86_64 (MySQL Community Server - GPL)
```

**看到什么算做对**：显示 `Ver 8.4.` 开头的版本号。（写作环境在 Linux 上，实测显示的是 `for Linux`，Windows 上是 `for Win64`。）

### 2.5 确认能以 root 登录

在 PowerShell 里输入下面的命令，提示 `Enter password:` 时输入 root 密码（输入时不显示任何字符，这是正常的），按回车：

```powershell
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

参数的作用：

| 参数 | 作用 |
|---|---|
| `-u root` | 用哪个用户名登录 |
| `-p` | 要输入密码。不要把密码直接写在 `-p` 后面，会留在 PowerShell 的历史记录里 |
| （没有 `-h`） | 不写服务器地址时连本机。连公司服务器要加 `-h 服务器地址`，例如 `-h 192.168.1.60` |

提示符变成 `mysql>` 后，就可以输入 SQL 了。每条语句以分号 `;` 结尾再按回车：

```sql
mysql> SELECT VERSION();
+-----------+
| VERSION() |
+-----------+
| 8.4.13    |
+-----------+
1 row in set (0.00 sec)
```

**看到什么算做对**：版本是 `8.4.` 开头。

### 2.6 执行建库脚本

先看一下脚本的内容：

```sql
-- code/sql/01-create-invoice-demo.sql
-- 建练习库 invoice_demo：票夹、发票、使用记录三张表和示例数据。
-- 可以重复执行：每次先删掉整个库再重建，练习中改乱了的数据会恢复原样。
DROP DATABASE IF EXISTS invoice_demo;
CREATE DATABASE invoice_demo CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
USE invoice_demo;

-- 票夹：每个员工自己建的分类，比如「差旅费」「办公用品」
CREATE TABLE invoice_folder (
  folder_id   INT          NOT NULL AUTO_INCREMENT,
  submit_by   VARCHAR(30)  NOT NULL COMMENT '员工账号',
  folder_name VARCHAR(50)  NOT NULL COMMENT '票夹名称',
  PRIMARY KEY (folder_id),
  UNIQUE KEY uk_folder (submit_by, folder_name)
);

-- 进项发票
CREATE TABLE input_invoice (
  invoice_id   INT           NOT NULL AUTO_INCREMENT,
  invoice_no   VARCHAR(20)   NOT NULL COMMENT '发票号码',
  invoice_date DATE          NOT NULL COMMENT '开票日期',
  amount       DECIMAL(12,2) NOT NULL COMMENT '价税合计',
  seller_name  VARCHAR(100)  NOT NULL COMMENT '销售方名称',
  folder_name  VARCHAR(50)   NULL     COMMENT '所在票夹，NULL 表示没放进票夹',
  submit_by    VARCHAR(30)   NOT NULL COMMENT '提交人账号',
  apply_status TINYINT       NOT NULL DEFAULT 0 COMMENT '0 未使用，1 已使用',
  remark       VARCHAR(200)  NULL     COMMENT '备注',
  created_at   DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '录入时间',
  PRIMARY KEY (invoice_id),
  UNIQUE KEY uk_invoice_no (invoice_no),
  KEY ix_submit (submit_by, apply_status, folder_name)
);

-- 发票使用记录：标记为已使用时写一条
CREATE TABLE invoice_use_log (
  log_id     INT          NOT NULL AUTO_INCREMENT,
  invoice_id INT          NOT NULL,
  used_by    VARCHAR(30)  NOT NULL COMMENT '操作人账号',
  purpose    VARCHAR(100) NOT NULL COMMENT '用途，比如报销单号',
  used_at    DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (log_id),
  KEY ix_invoice (invoice_id)
);

INSERT INTO invoice_folder (submit_by, folder_name) VALUES
  ('zhangsan', '差旅费'), ('zhangsan', '办公用品'), ('zhangsan', '招待费'),
  ('lisi', '差旅费');

INSERT INTO input_invoice
  (invoice_no, invoice_date, amount, seller_name, folder_name, submit_by, apply_status, remark, created_at) VALUES
  ('25310001', '2026-11-03',  368.00, '上海虹桥宾馆有限公司',   '差旅费',   'zhangsan', 0, '上海出差住宿',  '2026-11-05 09:12:00'),
  ('25310002', '2026-11-04',  553.00, '中国东方航空股份有限公司', '差旅费',   'zhangsan', 0, NULL,            '2026-11-05 09:15:00'),
  ('25310003', '2026-11-10',   86.50, '得力办公用品有限公司',   '办公用品', 'zhangsan', 0, '打印纸两箱',    '2026-11-11 14:20:00'),
  ('25310004', '2026-11-12', 1280.00, '南京金陵饭店有限公司',   '招待费',   'zhangsan', 1, '客户来访晚餐',  '2026-11-13 10:02:00'),
  ('25310005', '2026-11-20',  245.00, '滴滴出行科技有限公司',   '差旅费',   'zhangsan', 0, NULL,            '2026-11-21 08:40:00'),
  ('25310006', '2026-12-01',  139.90, '京东商城',               '办公用品', 'zhangsan', 0, '键盘',          '2026-12-02 16:30:00'),
  ('25310007', '2026-12-03',  420.00, '杭州西湖国宾馆',         NULL,       'zhangsan', 0, '还没分类',      '2026-12-04 11:05:00'),
  ('25310008', '2026-12-08',  960.00, '中国国际航空股份有限公司', '差旅费',   'lisi',     0, '北京出差',      '2026-12-09 09:00:00'),
  ('25310009', '2026-12-09',  312.00, '北京饭店',               '差旅费',   'lisi',     0, NULL,            '2026-12-10 09:30:00'),
  ('25310010', '2026-12-15',   58.00, '得力办公用品有限公司',   '办公用品', 'zhangsan', 0, '文件夹',        '2026-12-16 13:45:00');

INSERT INTO invoice_use_log (invoice_id, used_by, purpose, used_at) VALUES
  (4, 'zhangsan', '报销单 BX2026110021', '2026-11-15 17:20:00');
```

脚本里几处和 SQL Server 不同的写法：

| 写法 | 含义 | SQL Server 里的对应写法 |
|---|---|---|
| `CHARACTER SET utf8mb4` | 库的字符集，能存所有中文和表情符号，第 28 章详讲 | 排序规则 `Chinese_PRC_CI_AS` + `nvarchar` |
| `AUTO_INCREMENT` | 自增列 | `IDENTITY(1,1)` |
| `COMMENT '...'` | 列的说明文字，直接写在列定义后面 | 扩展属性 `sp_addextendedproperty` |
| `USE invoice_demo;` | 切换当前库 | `USE invoice_demo` |
| 文本用单引号 `'差旅费'` | 没有 `N'...'` 前缀，中文照样能存 | `N'差旅费'` |

在 `mysql>` 提示符下执行：

```sql
mysql> SOURCE D:/mysql-study/sql/01-create-invoice-demo.sql
Query OK, 0 rows affected (0.00 sec)

Query OK, 0 rows affected (0.00 sec)

Query OK, 0 rows affected (0.00 sec)

Query OK, 0 rows affected, 1 warning (0.01 sec)

Query OK, 1 row affected (0.01 sec)

Database changed
Query OK, 0 rows affected (0.00 sec)

Query OK, 0 rows affected (0.05 sec)

Query OK, 0 rows affected (0.00 sec)

Query OK, 0 rows affected (0.06 sec)

Query OK, 0 rows affected (0.00 sec)

Query OK, 0 rows affected (0.05 sec)

Query OK, 4 rows affected (0.01 sec)
Records: 4  Duplicates: 0  Warnings: 0

Query OK, 10 rows affected (0.01 sec)
Records: 10  Duplicates: 0  Warnings: 0

Query OK, 1 row affected (0.01 sec)
```

要注意的几点：

- 路径里用正斜杠 `/`。mysql 客户端会把反斜杠 `\` 当成它自己命令的开头（比如 `\s` 是显示状态），写成 `D:\mysql-study\...` 容易出错，Windows 上也认正斜杠。
- `SOURCE` 是 mysql 客户端的命令，不是 SQL，所以结尾不用分号。
- 第一次执行时有 `1 warning`，那是 `DROP DATABASE IF EXISTS` 发现库本来就不存在，提醒一下，不是错误。
- 最后三行 `4 rows`、`10 rows`、`1 row` 分别是票夹、发票、使用记录的示例数据。

检查结果：

```sql
mysql> SHOW TABLES FROM invoice_demo;
+------------------------+
| Tables_in_invoice_demo |
+------------------------+
| input_invoice          |
| invoice_folder         |
| invoice_use_log        |
+------------------------+
3 rows in set (0.01 sec)

mysql> SELECT folder_id, submit_by, folder_name FROM invoice_demo.invoice_folder ORDER BY folder_id;
+-----------+-----------+--------------+
| folder_id | submit_by | folder_name  |
+-----------+-----------+--------------+
|         1 | zhangsan  | 差旅费       |
|         2 | zhangsan  | 办公用品     |
|         3 | zhangsan  | 招待费       |
|         4 | lisi      | 差旅费       |
+-----------+-----------+--------------+
4 rows in set (0.00 sec)
```

**看到什么算做对**：有三张表，票夹有 4 行，中文显示正常。

### 2.7 建程序专用账号

脚本内容：

```sql
-- code/sql/02-create-app-user.sql
-- 建程序专用账号 app_invoice：只能操作 invoice_demo 库，不能建表、删表，也碰不到别的库。
-- '%' 表示从任何电脑都可以用这个账号登录；第 2 章讲怎样改成只允许某个网段。
DROP USER IF EXISTS 'app_invoice'@'%';
CREATE USER 'app_invoice'@'%' IDENTIFIED BY 'Inv#App2027';
GRANT SELECT, INSERT, UPDATE, DELETE, EXECUTE ON invoice_demo.* TO 'app_invoice'@'%';
```

逐行解释：

| 语句 | 作用 |
|---|---|
| `DROP USER IF EXISTS` | 账号已经存在就先删掉，让脚本可以重复执行 |
| `CREATE USER ... IDENTIFIED BY '密码'` | 建账号并设密码。8.4 默认用 `caching_sha2_password` 方式保存密码，第 14 章讲它对连接的影响 |
| `GRANT ... ON invoice_demo.*` | 只给 invoice_demo 库里所有对象的查询、增删改和执行存储过程权限。`invoice_demo.*` 的 `*` 表示这个库里的所有表和存储过程 |

执行并检查：

```sql
mysql> SOURCE D:/mysql-study/sql/02-create-app-user.sql
Query OK, 0 rows affected (0.00 sec)

Query OK, 0 rows affected (0.00 sec)

Query OK, 0 rows affected (0.00 sec)

Query OK, 0 rows affected (0.01 sec)

Query OK, 0 rows affected (0.01 sec)

Query OK, 0 rows affected (0.00 sec)

mysql> SHOW GRANTS FOR 'app_invoice'@'%';
+----------------------------------------------------------------------------------------+
| Grants for app_invoice@%                                                               |
+----------------------------------------------------------------------------------------+
| GRANT USAGE ON *.* TO `app_invoice`@`%`                                                |
| GRANT SELECT, INSERT, UPDATE, DELETE, EXECUTE ON `invoice_demo`.* TO `app_invoice`@`%` |
+----------------------------------------------------------------------------------------+
2 rows in set (0.01 sec)

mysql> exit
Bye
```

第一行 `GRANT USAGE ON *.*` 的意思是「能登录，但对所有库都没有权限」，每个账号都有这一行。真正的权限在第二行。

**看到什么算做对**：第二行的权限和库名与上面一致。

### 2.8 以程序账号登录试一下

```powershell
PS C:\Users\zhang> mysql -u app_invoice -p invoice_demo
Enter password:
Reading table information for completion of table and column names
You can turn off this feature to get a quicker startup with -A

Welcome to the MySQL monitor.  Commands end with ; or \g.
……（欢迎信息同上，略）
mysql> SELECT CURRENT_USER();
+----------------+
| CURRENT_USER() |
+----------------+
| app_invoice@%  |
+----------------+
1 row in set (0.00 sec)

mysql> SELECT COUNT(*) FROM input_invoice;
+----------+
| COUNT(*) |
+----------+
|       10 |
+----------+
1 row in set (0.00 sec)
```

命令最后的 `invoice_demo` 是登录后直接进入的库，相当于登录后执行 `USE invoice_demo`。`CURRENT_USER()` 显示 MySQL 认出的是哪个账号，这里是 `app_invoice@%`。

**改错一处试试**：用这个账号去做它没有权限的事：

```sql
mysql> CREATE TABLE t1 (id INT);
ERROR 1142 (42000): CREATE command denied to user 'app_invoice'@'localhost' for table 't1'
mysql> USE mysql;
ERROR 1044 (42000): Access denied for user 'app_invoice'@'%' to database 'mysql'
mysql> exit
Bye
```

两条都被拒绝了，这正是我们想要的：程序账号不能建表，也进不了别的库。报错里的 `'app_invoice'@'localhost'` 是你从哪台电脑连过来的；在本机登录显示 `localhost`，从别的电脑连接时会显示那台电脑的 IP。

**看到什么算做对**：查到 10 张发票；建表和进入 mysql 库都被拒绝。

## ⚠ 常见问题

### PowerShell 提示无法识别 mysql

**现象**（中文版 Windows PowerShell 的提示，⚠ 未实机验证）：

```text
mysql : 无法将“mysql”项识别为 cmdlet、函数、脚本文件或可运行程序的名称。请检查名称的拼写，如果包括路径，请确保路径正确，然后再试一次。
```

**原因**：`mysql.exe` 所在的目录不在 PATH 环境变量里；或者刚改了 PATH，但用的还是改之前打开的 PowerShell 窗口。

**处理步骤**：

1. 按 2.4 节第 7 步把 `C:\Program Files\MySQL\MySQL Server 8.4\bin` 加进 PATH。
2. 关掉所有 PowerShell 窗口，重新打开。
3. 临时不想改 PATH 的话，用完整路径运行：`& "C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe" -u root -p`（前面的 `&` 是 PowerShell 运行带空格路径的写法）。

**怎样算处理好**：`mysql --version` 能显示版本号。

**怎样预防**：装完 MySQL 马上加 PATH，加完记得重开窗口。

### 3306 端口被占用，或者电脑上还有旧版本 MySQL

**现象**：Configurator 的 Type and Networking 页在端口旁边提示端口已被使用；或者装完后 MySQL84 服务启动失败。

**原因**：电脑上已经有别的程序在用 3306，最常见的是以前装的 MySQL 5.7 / 8.0 服务（MySQL57、MySQL80）。

**处理步骤**：

1. 在 PowerShell 里查是谁占用了 3306：`Get-NetTCPConnection -LocalPort 3306 -State Listen`，记下 `OwningProcess` 列的数字，再用 `Get-Process -Id 这个数字` 看进程名。
2. 旧 MySQL 不再需要：在「服务」里停止它，并把启动类型改成「禁用」，再回到 Configurator 用 3306。
3. 旧 MySQL 还要用：新的 8.4 改用别的端口，比如 3307。之后本书所有连接都要写 `-P 3307`（命令行）或 `Port=3307`（连接字符串）。

**怎样算处理好**：MySQL84 服务正在运行，`mysql -u root -p`（用了别的端口时加 `-P 3307`）能登录，`SELECT VERSION();` 显示 8.4。

**怎样预防**：装之前先看「服务」里有没有旧的 MySQL 服务。

### 建账号报 ERROR 1396 Operation CREATE USER failed

**现象**：

```sql
mysql> CREATE USER 'app_invoice'@'%' IDENTIFIED BY 'Inv#App2027';
ERROR 1396 (HY000): Operation CREATE USER failed for 'app_invoice'@'%'
```

**原因**：同样用户名和主机的账号已经存在。单独执行 `CREATE USER`，第二次就会报这个错。

**处理步骤**：

1. 查已有的账号：`SELECT user, host, plugin FROM mysql.user WHERE user = 'app_invoice';`
2. 只是想重置密码：`ALTER USER 'app_invoice'@'%' IDENTIFIED BY '新密码';`
3. 想从头再建：执行本书的 `02-create-app-user.sql`，它先 `DROP USER IF EXISTS` 再建。

**怎样算处理好**：`SHOW GRANTS FOR 'app_invoice'@'%';` 显示 2.7 节那两行权限。

**怎样预防**：建账号的脚本开头加 `DROP USER IF EXISTS`，或者改用 `CREATE USER IF NOT EXISTS`。

### 密码明明是对的，登录还是 Access denied

**现象**：

```text
ERROR 1045 (28000): Access denied for user 'app_test'@'localhost' (using password: YES)
```

下面是实测：建一个只允许 `192.168.1.%` 登录的账号，再从本机登录：

```sql
mysql> CREATE USER 'app_test'@'192.168.1.%' IDENTIFIED BY 'Test#2027';
Query OK, 0 rows affected (0.01 sec)

mysql> SELECT user, host FROM mysql.user WHERE user LIKE 'app%';
+-------------+-------------+
| user        | host        |
+-------------+-------------+
| app_invoice | %           |
| app_test    | 192.168.1.% |
+-------------+-------------+
2 rows in set (0.00 sec)
```

```powershell
PS C:\Users\zhang> mysql -u app_test -p
Enter password:
ERROR 1045 (28000): Access denied for user 'app_test'@'localhost' (using password: YES)
```

**原因**：MySQL 账号是「用户名 + 主机」。从本机登录时主机是 `localhost`，不在 `192.168.1.%` 里，MySQL 找不到匹配的账号，就报 Access denied。它不区分「没有这个账号」和「密码错了」，报错都一样。`using password: YES` 只表示你输入了密码。

**处理步骤**：

1. 看报错里 `@` 后面的部分，这是 MySQL 认为你来自哪里。
2. 用 root 查这个用户名有哪些主机：`SELECT user, host FROM mysql.user WHERE user = 'app_test';`
3. 如果没有能匹配你所在电脑的主机，请管理员加一个，比如 `CREATE USER 'app_test'@'localhost' IDENTIFIED BY '...'` 并授予同样的权限；或者改用 `'%'`。
4. 主机能匹配的话，就是密码确实错了，用 `ALTER USER` 重设。

**怎样算处理好**：能用这个账号登录，`SELECT CURRENT_USER();` 显示的账号正是你想用的那个。

**怎样预防**：建账号时就想好程序会从哪些电脑连接（开发电脑、IIS 服务器），主机部分要把它们都包含进去。

## 🎯 动手练习

**练习 1**：把 `input_invoice` 表里发票号为 `25310003` 的金额改成 `999.00`，再把练习库恢复成原样。

验收标准：改完后 `SELECT amount FROM invoice_demo.input_invoice WHERE invoice_no = '25310003';` 显示 `999.00`；恢复后再查显示 `86.50`。

**练习 2**：以 app_invoice 登录，执行 `DROP TABLE input_invoice;`，看看会发生什么，并解释原因。

验收标准：说出报错的错误号，并说明这个账号缺的是哪一项权限。

卡住了看文末参考答案。

## 📌 一句话总结

练习库用脚本建、随时重建；程序只用权限最小的专用账号。

## 和 SqlClient 的对照

| 项 | SQL Server | MySQL | 要注意什么 |
|---|---|---|---|
| 登录账号 | 登录名 | `'用户名'@'主机'` | 同名不同主机是两个账号 |
| 命令行工具 | `sqlcmd -S 服务器 -U sa` | `mysql -h 服务器 -u root -p` | `-p` 后面不要直接写密码 |
| 执行脚本 | `sqlcmd -i 文件.sql` 或 SSMS 打开执行 | `mysql>` 里 `SOURCE D:/路径/文件.sql` | 路径用正斜杠 |
| 自增列 | `IDENTITY(1,1)` | `AUTO_INCREMENT` | |
| 中文字符串 | `N'中文'` + `nvarchar` | `'中文'` + 库用 utf8mb4 | 不需要 N 前缀 |
| 授权 | `GRANT SELECT ON SCHEMA::dbo TO 用户` | `GRANT SELECT ON 库名.* TO '用户'@'主机'` | MySQL 的「库」相当于 SQL Server 的数据库，没有 dbo 这一层 |

## 下一章

下一章从另一台电脑的角度测试：网络能不能通到 3306、程序账号能不能远程登录，再装上图形工具 DBeaver。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

以 root 登录后执行：

```sql
mysql> UPDATE invoice_demo.input_invoice SET amount = 999.00 WHERE invoice_no = '25310003';
Query OK, 1 row affected (0.01 sec)
Rows matched: 1  Changed: 1  Warnings: 0

mysql> SELECT amount FROM invoice_demo.input_invoice WHERE invoice_no = '25310003';
+--------+
| amount |
+--------+
| 999.00 |
+--------+
1 row in set (0.00 sec)

mysql> SOURCE D:/mysql-study/sql/01-create-invoice-demo.sql
Query OK, 3 rows affected (0.05 sec)
……（其余输出同 2.6 节）
mysql> SELECT amount FROM invoice_demo.input_invoice WHERE invoice_no = '25310003';
+--------+
| amount |
+--------+
|  86.50 |
+--------+
1 row in set (0.00 sec)
```

思路：建库脚本第一行就是 `DROP DATABASE IF EXISTS`，重新执行一次就是「删掉重建」，所有改动都会恢复。第二次执行时这一行显示 `3 rows affected`（删掉了 3 张表），不再有 warning。重建库不会删掉 app_invoice 账号和它的权限，因为账号存在 mysql 库里，授权是按库名 `invoice_demo` 记的，库重建后权限照样有效。

**练习 2**

```sql
mysql> DROP TABLE input_invoice;
ERROR 1142 (42000): DROP command denied to user 'app_invoice'@'localhost' for table 'input_invoice'
```

错误号是 1142。app_invoice 只有 SELECT、INSERT、UPDATE、DELETE、EXECUTE 五项权限，没有 DROP 权限，所以不能删表。程序账号就该这样：能改数据，不能改表结构。
