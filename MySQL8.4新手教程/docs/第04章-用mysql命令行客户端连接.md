# 第 4 章 用 mysql 命令行客户端连接

> 所属部分：第一部分 认识和安装　·　预计用时：60 分钟（阅读 35 分钟 + 动手 25 分钟）

## 这一章学什么

第 2 章已经用 `mysql -u root -p` 登录过一次。本书后面几乎所有的例子都在这个命令行客户端里运行，这一章把它的用法一次学会。

学完这一章，你能做到：

- 看懂连接命令的每个参数：`-u`、`-p`、`-h`、`-P`、`-D`，不再混淆小写 `-p` 和大写 `-P`。
- 看懂提示符 `mysql>`、`->`、`'>` 的意思，知道语句写到一半时怎样继续或放弃。
- 分清 **SQL 语句**和**客户端命令**，会用 `\G` 竖着显示结果、`\c` 放弃当前语句、`\s` 看连接状态。
- 用 `-e` 执行一条 SQL 就退出。
- 看到连接失败时，从错误号（2003、1045、1049）判断是哪里出了问题。

本章有三个新概念：连接参数、语句结束符、客户端命令。

## 开始之前

- 完成第 2 章：MySQL84 服务在运行，bin 目录已经加进 Path，`mysql --version` 能显示 8.4.13。
- 知道自己的 root 密码。本书例子里是 `Root#2026`。

本章所有 `mysql>` 里的输出都在 MySQL 8.4.13 上实测。命令前的 `PS C:\Users\zhang>` 表示在 Windows PowerShell 里输入。

---

## 4.1 连接参数

### 原理

客户端连服务器要知道四件事：**连谁**（哪台电脑、哪个端口）、**你是谁**（用户名）、**怎么证明**（密码）。登录后还可以顺便指定进入哪个数据库。这些都通过命令行参数告诉 `mysql`：

![mysql -u root -p -h localhost -P 3306 -D shop 各部分的意思](images/ch04-01-连接命令的组成.png)

*图 4-1　连接命令的组成（示意图）*

几个规则：

| 规则 | 说明 |
|---|---|
| 参数分短写法和长写法 | `-u root` 和 `--user=root` 一样。本书用短写法 |
| 短写法的值可以空格隔开，也可以紧挨着 | `-u root` 和 `-uroot` 一样，`-P 3306` 和 `-P3306` 一样 |
| **`-p` 例外** | `-p` 后面紧挨着的才是密码；`-p` 后面有空格，表示「请提示我输入密码」 |
| 命令最后单独的一个词是数据库名 | `mysql -u root -p shop` 等于 `mysql -u root -p -D shop` |
| 大小写有区别 | `-p` 是密码，`-P` 是端口；`-d` 和 `-D` 也不一样 |

**什么时候不用写这么多参数**：连本机、默认端口 3306 时，`-h` 和 `-P` 都可以省略，只写 `mysql -u root -p`。连别的电脑或改过端口时才写。

### 小例子：写全参数连接，并直接进入一个数据库

```text
PS C:\Users\zhang> mysql -u root -p -h 127.0.0.1 -P 3306 -D mysql
Enter password: 
Reading table information for completion of table and column names
You can turn off this feature to get a quicker startup with -A

Welcome to the MySQL monitor.  Commands end with ; or \g.
Your MySQL connection id is 9
Server version: 8.4.13 MySQL Community Server - GPL

Copyright (c) 2000, 2026, Oracle and/or its affiliates.

Oracle is a registered trademark of Oracle Corporation and/or its
affiliates. Other names may be trademarks of their respective
owners.

Type 'help;' or '\h' for help. Type '\c' to clear the current input statement.

mysql> SELECT DATABASE();
+------------+
| DATABASE() |
+------------+
| mysql      |
+------------+
1 row in set (0.00 sec)
```

| 部分 | 说明 |
|---|---|
| `-h 127.0.0.1` | 连 127.0.0.1，也就是本机。写 `localhost` 效果一样 |
| `-P 3306` | 端口 3306（默认值，可以不写） |
| `-D mysql` | 登录后直接进入 mysql 系统数据库 |
| `Reading table information …` | 进入了一个数据库，客户端在读这个库里的表名和列名，给 Tab 键自动补全用。表多时会慢一点，加 `-A` 可以跳过 |
| `SELECT DATABASE();` | 查「当前在哪个数据库里」，结果是 `mysql` |

**看到什么算做对**：`SELECT DATABASE();` 的结果是 `mysql`。

### 改一处试试：把密码写在命令里

```text
PS C:\Users\zhang> mysql -u root -pRoot#2026
mysql: [Warning] Using a password on the command line interface can be insecure.
Welcome to the MySQL monitor.  Commands end with ; or \g.
```

能登录，但有一条警告：在命令行里写密码不安全。原因是这条命令会被 PowerShell 记进历史记录（按上箭头就能翻出来），旁边的人也能看到屏幕。**学习和日常都用 `-p` 回车、再输入密码的方式。**

---

## 4.2 输入 SQL：分号和提示符

### 原理

**客户端按回车时并不马上把内容发给服务器，而是等一条语句完整了才发。怎样算完整？遇到不在引号里的分号 `;`。** 所以一条语句可以分多行写，也可以在一行里写好几条。

等待的时候，提示符会变，告诉你它在等什么：

![mysql提示符表示准备好了；箭头表示语句没结束；单引号提示符表示引号没配对；另有双引号、反引号和注释提示符](images/ch04-02-提示符的样子.png)

*图 4-2　提示符的几种样子*

### 小例子 1：一条语句分两行

```text
mysql> SELECT 1 + 1
    -> ;
+-------+
| 1 + 1 |
+-------+
|     2 |
+-------+
1 row in set (0.00 sec)
```

第一行没有分号，回车后提示符变成 `->`，表示「还没结束」。第二行输入分号，语句完整了，客户端把 `SELECT 1 + 1` 发给服务器，得到结果 2。

**看到什么算做对**：输入分号之后才出现结果。

### 小例子 2：写了一半不想要了

```text
mysql> SELECT
    ->   VERSION()
    -> \c
mysql> 
```

`\c`（clear）表示放弃当前正在输入的语句，什么都不执行，回到 `mysql>`。写错了一长串、想重来时用它，不用删掉重打。

### 小例子 3：引号没配对

```text
mysql> SELECT 'abc
    '> '\c
mysql> 
```

第一行的单引号没有配对，提示符变成 `'>`，意思是「你还在一个字符串里面」。这时输入的分号、`\c` 都被当成字符串的一部分，不起作用。要先补一个 `'` 把字符串关上，再输入 `\c` 放弃（或者输入 `;` 执行）。

**改一处试试**：在 `'>` 提示符下直接输入 `;` 回车，提示符还是 `'>`，因为分号在字符串里面。很多新手在这里以为客户端「卡死了」。

### 关键字不分大小写

```text
mysql> select version();
+-----------+
| version() |
+-----------+
| 8.4.13    |
+-----------+
1 row in set (0.00 sec)
```

`select` 和 `SELECT`、`version()` 和 `VERSION()` 都一样。本书的写法是：**SQL 关键字和函数名大写，表名、列名小写**，方便一眼分清哪些是语法、哪些是你的数据。

### 语法写错：ERROR 1064

```text
mysql> SELEC 1;
ERROR 1064 (42000): You have an error in your SQL syntax; check the manual that corresponds to your MySQL server version for the right syntax to use near 'SELEC 1' at line 1
```

| 部分 | 意思 |
|---|---|
| `ERROR 1064` | 错误号 1064：语法错误 |
| `(42000)` | SQLSTATE，一个标准的错误分类码，程序里会用到，现在可以不看 |
| `near 'SELEC 1'` | **从这里开始看不懂**。错误就在这段文字的开头或它的前面一点 |
| `at line 1` | 在语句的第 1 行 |

看到 1064，先看 `near` 后面的内容，再检查它前面的一个词。

---

## 4.3 SQL 语句和客户端命令

### 原理

在 `mysql>` 后面能输入两类东西，处理它们的程序不同：

![SQL 语句发给服务器，以分号结束；客户端命令由客户端自己处理，以反斜杠开头，不用分号](images/ch04-03-SQL语句和客户端命令.png)

*图 4-3　SQL 语句和客户端命令的区别（示意图）*

**客户端命令是 mysql 客户端自己提供的功能，不发给服务器。** 它们大多以反斜杠开头，只能写在一行里，不用分号。输入 `help` 可以看到全部客户端命令（实测输出的一部分）：

```text
mysql> help

List of all MySQL commands:
Note that all text commands must be first on line and end with ';'
?         (\?) Synonym for `help'.
clear     (\c) Clear the current input statement.
connect   (\r) Reconnect to the server. Optional arguments are db and host.
delimiter (\d) Set statement delimiter.
edit      (\e) Edit command with $EDITOR.
ego       (\G) Send command to mysql server, display result vertically.
exit      (\q) Exit mysql. Same as quit.
go        (\g) Send command to mysql server.
help      (\h) Display this help.
…
source    (\.) Execute an SQL script file. Takes a file name as an argument.
status    (\s) Get status information from the server.
…
use       (\u) Use another database. Takes database name as argument.
…
```

每行是「长名字（短写法）说明」。本书常用的是这几个：

| 命令 | 短写法 | 作用 | 哪一章再用 |
|---|---|---|---|
| `clear` | `\c` | 放弃当前正在输入的语句 | 本章 |
| `ego` | `\G` | 结束语句并**竖着**显示结果 | 本章，以后经常用 |
| `status` | `\s` | 显示连接状态：版本、用户、端口、字符集 | 第 1、7 章 |
| `use` | `\u` | 切换数据库，等于 SQL 的 `USE 库名;` | 第 6 章 |
| `source` | `\.` | 运行一个 .sql 脚本文件 | 第 10 章建示例库 |
| `delimiter` | `\d` | 临时把语句结束符从 `;` 换成别的 | 第 37 章存储过程 |
| `exit` / `quit` | `\q` | 退出客户端 | 本章 |

**什么时候不能用客户端命令**：在 DBeaver、C# 程序里执行 SQL 时，`\G`、`\c`、`source`、`delimiter` 都不能用，它们只有 mysql 命令行客户端认识。

### 小例子：\G 竖着显示

同一条查询，用分号和用 `\G` 结束：

![分号结尾横着显示一行；\G 结尾每列一行，列名: 值](images/ch04-04-表格和竖着显示.png)

*图 4-4　表格显示和竖着显示*

```text
mysql> SELECT VERSION(), NOW(), USER(), DATABASE();
+-----------+---------------------+----------------+------------+
| VERSION() | NOW()               | USER()         | DATABASE() |
+-----------+---------------------+----------------+------------+
| 8.4.13    | 2027-01-01 16:14:18 | root@localhost | NULL       |
+-----------+---------------------+----------------+------------+
1 row in set (0.00 sec)

mysql> SELECT VERSION(), NOW(), USER(), DATABASE()\G
*************************** 1. row ***************************
 VERSION(): 8.4.13
     NOW(): 2027-01-01 16:14:18
    USER(): root@localhost
DATABASE(): NULL
1 row in set (0.00 sec)
```

顺便认识这 4 个函数，以后经常用来确认「我现在在哪、是谁」：

| 函数 | 返回 |
|---|---|
| `VERSION()` | 服务器版本 |
| `NOW()` | 服务器当前的日期和时间 |
| `USER()` | 你登录时的用户名和来源主机 |
| `DATABASE()` | 当前所在的数据库；还没进入任何数据库时是 `NULL`（表示「没有值」，第 15 章讲） |

**看到什么算做对**：`\G` 的结果是 4 行「列名: 值」，上面有 `*** 1. row ***`。

**改一处试试**：`\G` 后面再加一个分号：

```text
mysql> SELECT VERSION()\G;
*************************** 1. row ***************************
VERSION(): 8.4.13
1 row in set (0.00 sec)

ERROR: 
No query specified
```

查询照常执行，但多出一个 `ERROR: No query specified`。因为 `\G` 已经结束了这条语句，后面的 `;` 成了一条空语句。这个报错没有害处，知道原因就行：**`\G` 后面不加分号**。

### 小例子：\u 切换数据库

```text
mysql> \u mysql
Reading table information for completion of table and column names
You can turn off this feature to get a quicker startup with -A

Database changed
mysql> SELECT DATABASE();
+------------+
| DATABASE() |
+------------+
| mysql      |
+------------+
1 row in set (0.00 sec)
```

`\u mysql` 和 SQL 语句 `USE mysql;` 效果相同，显示 `Database changed`。

---

## 4.4 执行一条 SQL 就退出：-e

### 原理

![交互模式进入 mysql> 一条条输入；-e 执行完引号里的 SQL 就回到 PowerShell](images/ch04-05-交互模式和执行一条就退出.png)

*图 4-5　两种用法（示意图）*

`-e`（execute）后面跟一段 SQL，客户端连上服务器执行它、显示结果，然后马上退出。写脚本、定时任务时用它（第 46 章的自动备份就会用到）。

### 小例子

```text
PS C:\Users\zhang> mysql -u root -p -e "SELECT VERSION(), NOW();"
Enter password: 
+-----------+---------------------+
| VERSION() | NOW()               |
+-----------+---------------------+
| 8.4.13    | 2027-01-01 16:14:25 |
+-----------+---------------------+
PS C:\Users\zhang> 
```

| 部分 | 说明 |
|---|---|
| `-e "…"` | 要执行的 SQL 用双引号括起来。SQL 里要用字符串时用单引号，例如 `-e "SELECT 'abc';"` |
| 没有 `1 row in set` | `-e` 模式不显示行数和耗时 |
| 最后回到 `PS C:\Users\zhang>` | 执行完就退出了 |

**看到什么算做对**：显示结果后直接回到 PowerShell 提示符，没有进入 `mysql>`。

两个常和 `-e` 一起用的参数：

| 参数 | 作用 | 实测结果 |
|---|---|---|
| `-N` | 不显示列名 | `mysql -u root -p -N -e "SELECT VERSION();"` 只显示 `8.4.13` 那一格（练习 2 会用到） |
| 把结果重定向到文件 `> 文件名` | 结果存进文件，格式变成用 Tab 分隔的纯文本（没有边框线） | 文件内容是 `VERSION()` Tab `NOW()` 一行、`8.4.13` Tab `2027-01-01 16:14:10` 一行 |

---

## 4.5 连接失败时看错误号

![2003 是那个地址端口没有服务器；1045 是用户名或密码不对；1049 是数据库名不存在](images/ch04-06-连接失败看错误号.png)

*图 4-6　连接失败时按错误号判断*

连接失败时，错误号告诉你问题出在哪一步：

| 错误号 | 实测的报错 | 出在哪一步 | 先查什么 |
|---|---|---|---|
| 2003 | `ERROR 2003 (HY000): Can't connect to MySQL server on '127.0.0.1:3307' (111)` | 根本没连上服务器 | 服务在不在运行、`-h` 和 `-P` 写对没有 |
| 1045 | `ERROR 1045 (28000): Access denied for user 'root'@'localhost' (using password: YES)` | 连上了，但用户名或密码不对 | 密码、`-u` 后面的用户名 |
| 1049 | `ERROR 1049 (42000): Unknown database 'shopp'` | 登录成功了，但要进入的数据库不存在 | `-D` 或命令最后的数据库名拼写 |

上面 2003 那一行是故意把端口写成 3307（那里没有服务器）得到的；写作环境是 Linux，Windows 上括号里是 `(10061)`，地址显示成 `'localhost:3307'`。

三个错误号按顺序对应「连接 → 认证 → 进入数据库」三步，排查时从前往后查。

---

## ⚠ 常见问题

### 小写 -p 后面加了端口号，报 Unknown database

![-p -P 3307 是端口；-p 3306 把 3306 当成数据库名；-pRoot#2026 是密码；-p Root#2026 把密码当成数据库名](images/ch04-07-小写p和大写P.png)

*图 4-7　-p 和 -P 的区别（实测）*

**现象**：想连 3306 端口，输入了 `mysql -u root -p 3306`，输入正确的密码后：

```text
PS C:\Users\zhang> mysql -u root -p 3306
Enter password: 
ERROR 1049 (42000): Unknown database '3306'
```

**原因**：小写 `-p` 是密码，不是端口。`-p` 后面有空格，表示「提示输入密码」；后面单独的 `3306` 被当成了数据库名。

**处理步骤**：

1. 端口用大写：`mysql -u root -p -P 3306`。
2. 默认端口 3306 可以直接不写：`mysql -u root -p`。

**怎样算处理好**：能看到 `mysql>` 提示符。

**怎样预防**：记住「小写 p 密码（password），大写 P 端口（Port）」。同理，`mysql -u root -p Root#2026` 会报 `Unknown database 'Root#2026'`（实测），密码要么紧挨着 `-p` 写，要么按提示输入。

### 按回车后一直是 -> 或 '>，好像卡住了

**现象**：输入了一条 SQL，按回车后没有结果，提示符变成 `->` 或 `'>`，再怎么按回车都一样。

**原因**：`->` 表示语句还没结束，忘了写分号；`'>` 表示有一个单引号没有配对，后面输入的东西都被当成字符串。

**处理步骤**：

1. 看提示符是哪一种（图 4-2）。
2. `->`：输入 `;` 回车，语句就会执行；不想执行就输入 `\c` 回车。
3. `'>`：先输入 `'`，再输入 `\c` 回车放弃，然后重新输入正确的语句。`">`、`` `> `` 同理，补对应的引号。
4. 实在搞不清，按 Ctrl+C。MySQL 8.4 的客户端按 Ctrl+C 会放弃当前输入，回到 `mysql>`，不会退出客户端（实测：在 `'>` 提示符下按 Ctrl+C，屏幕显示 `^C`，回到 `mysql>`）。

**怎样算处理好**：提示符回到 `mysql>`。

**怎样预防**：每条语句写完先看结尾有没有分号；字符串的引号成对输入。

### 忘了自己现在在哪个数据库里

**现象**：执行 `SELECT * FROM product;` 报错（实测）：

```text
mysql> SELECT * FROM product;
ERROR 1046 (3D000): No database selected
```

或者报表不存在。

**原因**：还没进入任何数据库，或者进入的不是你以为的那个库。表名前面没写库名时，MySQL 在当前数据库里找。

**处理步骤**：

1. 执行 `SELECT DATABASE();` 看当前数据库，`NULL` 表示还没进入任何库。
2. 用 `USE 库名;`（或 `\u 库名`）进入正确的库，再执行。

**怎样算处理好**：`SELECT DATABASE();` 显示你要的库名，原来的语句能执行。

**怎样预防**：登录时用 `-D 库名` 直接进入；或者在表名前写库名，例如 `SELECT * FROM shop.product;`。

---

## 🎯 动手练习

### 练习 1：一条语句查出四个信息，并竖着显示

登录后，只用一条语句同时查出：服务器版本、当前时间、当前用户、当前数据库，要求结果竖着显示。然后退出客户端。

**验收标准**：结果是 4 行「列名: 值」，上方有 `*** 1. row ***`，没有出现 `No query specified`；最后回到 PowerShell 提示符。

### 练习 2：不进入 mysql>，查出有哪些数据库

用一条 PowerShell 命令，列出服务器上所有的数据库，而且不显示列名 `Database` 那一行。

**验收标准**：命令执行完直接回到 PowerShell 提示符；输出里有 `information_schema`、`mysql`、`performance_schema`、`sys` 四个名字，没有 `Database` 这个词。

卡住了看文末参考答案。

---

## 📌 一句话总结

小写 -p 是密码、大写 -P 是端口；语句以分号或 \G 结束，写坏了用 \c 放弃。

---

## 和 SQL Server 不同的地方

| 项目 | SQL Server（sqlcmd） | MySQL（mysql） | 要注意什么 |
|---|---|---|---|
| 连接命令 | `sqlcmd -S localhost -U sa -P 密码` | `mysql -h localhost -u root -p` | 两边的 `-P` 意思不同：sqlcmd 的 `-P` 是密码，mysql 的 `-P` 是端口 |
| 服务器和端口 | `-S 主机,1433`（逗号隔开） | `-h 主机 -P 3306`（分两个参数） | |
| Windows 身份登录 | `sqlcmd -S . -E` | 社区版没有 | 总要写 `-u` 用户名 |
| 语句什么时候执行 | 输入 `GO` 后把整批发送 | 遇到分号就发送 | mysql 里没有 `GO`，输入 GO 会被当成 SQL 的一部分 |
| 竖着显示 | 没有对应功能（SSMS 可以「结果显示为文本」） | `\G` | |
| 放弃当前输入 | `:reset` | `\c` | |
| 执行一条就退出 | `sqlcmd -Q "SELECT …"` | `mysql -e "SELECT …"` | |
| 运行脚本文件 | `sqlcmd -i 文件.sql` 或 `:r 文件.sql` | `mysql … < 文件.sql` 或 `source 文件.sql` | 第 10 章 |
| 当前数据库 | `SELECT DB_NAME();` | `SELECT DATABASE();` | |
| 当前用户 | `SELECT SUSER_NAME();` | `SELECT USER();` 或 `CURRENT_USER();` | |

---

## 下一章

安装 DBeaver，用图形界面连接 MySQL、执行同样的 SQL；再找到配置文件 my.ini，学会查看和修改服务器的设置。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

```text
PS C:\Users\zhang> mysql -u root -p
Enter password: 
…
mysql> SELECT VERSION(), NOW(), USER(), DATABASE()\G
*************************** 1. row ***************************
 VERSION(): 8.4.13
     NOW(): 2027-01-01 16:14:18
    USER(): root@localhost
DATABASE(): NULL
1 row in set (0.00 sec)

mysql> exit
Bye
PS C:\Users\zhang> 
```

思路：四个函数用逗号隔开写在一个 `SELECT` 里；用 `\G` 结束语句就会竖着显示，后面不加分号，所以不会出现 `No query specified`。你的时间和这里不同。

### 练习 2

```text
PS C:\Users\zhang> mysql -u root -p -N -e "SHOW DATABASES;"
Enter password: 
+--------------------+
| information_schema |
|              mysql |
| performance_schema |
|                sys |
+--------------------+
PS C:\Users\zhang> 
```

思路：`-e` 执行完就退出，不进入 `mysql>`；`-N` 去掉列名行。以上输出是实测的，加了 `-N` 以后名字靠右对齐，这是客户端的显示方式，不影响内容。
