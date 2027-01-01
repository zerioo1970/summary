# 第 5 章 图形工具 DBeaver 和配置文件

> 所属部分：第一部分 认识和安装　·　预计用时：60 分钟（DBeaver 30 分钟 + 配置文件 30 分钟）

## 这一章学什么

命令行适合输入 SQL、看结果，但浏览一张表的数据、看表结构时，图形工具更方便。这一章装好 DBeaver，用它连接 MySQL、执行 SQL。后半章找到 MySQL 服务器的配置文件 my.ini，学会查看和修改服务器的设置。

学完这一章，你能做到：

- 说清楚 DBeaver 和 mysql 命令行都是客户端，同一条 SQL 结果一样。
- 安装 DBeaver 社区版，新建 MySQL 连接，执行 SQL，看结果。
- 处理 DBeaver 最常见的连接错误 `Public Key Retrieval is not allowed`。
- 用 `SHOW VARIABLES` 和 `@@` 查看服务器的设置。
- 用三种方式修改设置：改 my.ini 后重启、`SET GLOBAL`、`SET PERSIST`，知道它们的区别。

本章有三个新概念：数据库驱动、配置文件、系统变量。

## 开始之前

- 完成第 4 章，会用 `mysql -u root -p` 登录，知道 `-h`、`-P`、`-u` 的意思。
- 电脑能上网（DBeaver 第一次连接 MySQL 时要下载驱动）。

⚠ DBeaver 的界面无法在写作环境里实测，界面用示意图表示，按钮和菜单的英文名称以你安装的版本为准；写作时 DBeaver 社区版最新是 26.3.1。配置文件和系统变量部分的输出都在 MySQL 8.4.13 上实测。

---

## 5.1 原理：DBeaver 也是客户端

![mysql 命令行自己会说 MySQL 协议；DBeaver 借助 Connector/J 驱动；两者都连到 localhost:3306 的 MySQL84 服务](images/ch05-01-DBeaver也是客户端.png)

*图 5-1　DBeaver 和 mysql 命令行都是客户端（示意图）*

DBeaver 是一个免费、开源的数据库图形工具，能连 MySQL、SQL Server、PostgreSQL 等几十种数据库。它和第 4 章的 mysql 命令行一样，是**客户端**：把 SQL 发给服务器，把结果显示出来。

**数据库驱动（driver）是一小段程序，负责按某种数据库的规矩（协议）和它通信。** DBeaver 是用 Java 写的，它连 MySQL 用的是 MySQL 官方的 Java 驱动 Connector/J。DBeaver 安装包里不带这个驱动，第一次连接 MySQL 时自动下载。第 48 章用 C# 连 MySQL 时，也要装一个驱动（MySqlConnector）。

### 什么时候用哪个

| 要做的事 | 用哪个 | 理由 |
|---|---|---|
| 浏览一张表的数据、筛选、排序 | DBeaver | 点一下就能看，还能拖动列宽、按列排序 |
| 看表结构、索引、外键 | DBeaver | 树形列出，不用记 `SHOW` 语句 |
| 写一长段 SQL、反复修改后执行 | DBeaver | 编辑器有语法高亮、自动补全 |
| 照着本书练习，对照书上的输出 | mysql 命令行 | 输出格式和书上一模一样 |
| 服务器上操作（只有命令行） | mysql 命令行 | 服务器一般没有图形界面 |
| 备份、脚本、定时任务 | mysql 命令行 | 能写进脚本自动运行 |

两个都会用最好。本书的例子以命令行为准，你也可以在 DBeaver 里执行同样的 SQL，结果的内容相同，只是显示方式不同。

---

## 5.2 安装 DBeaver

### 第 1 步：下载

浏览器打开 `https://dbeaver.io/download/`，在 Community Edition（社区版，免费）下面选 **Windows (installer)**，下载 `dbeaver-ce-26.3.1-x86_64-setup.exe`（版本号以页面为准）。

不要下载 DBeaver PRO 或 Enterprise，那是收费版本。

### 第 2 步：安装

双击安装程序：

1. 选择语言，可以选「简体中文」。本书界面说明用英文名称，中文版菜单名不同时以你看到的为准。
2. 许可协议点「我接受」。
3. 选择用户：「只为我安装」即可。
4. 组件保持默认（包含 Java 运行环境，不用另外装 Java）。
5. 安装位置保持默认，点「安装」，完成后点「完成」。

### 第 3 步：第一次启动

从开始菜单打开 DBeaver。第一次启动时可能会问是否创建示例数据库（Create sample database），选 **No**（否）。

**看到什么算做对**：DBeaver 主窗口打开，左边有一个 **Database Navigator**（数据库导航器）面板，里面是空的。

⚠ 本节安装步骤未实机验证，以安装程序的实际显示为准。

---

## 5.3 新建 MySQL 连接

### 第 1 步：选择数据库类型

![在 Select your database 页选 MySQL，点 Next](images/ch05-02-选择数据库类型.png)

*图 5-2　选择数据库类型（示意图）*

1. 点菜单 **Database → New Database Connection**（或按 Ctrl+Shift+N）。
2. 在列表里选 **MySQL**，点 **Next**。

### 第 2 步：填写连接信息

![Server Host localhost，Port 3306，Database 留空，Username root，输入密码，点 Test Connection](images/ch05-03-连接设置.png)

*图 5-3　填写连接信息（示意图）*

| 项目 | 填什么 | 对应第 4 章的 |
|---|---|---|
| Connect by | Host | |
| Server Host | `localhost` | `-h localhost` |
| Port | `3306` | `-P 3306` |
| Database | 留空 | `-D`，留空就能看到所有数据库 |
| Authentication | Database Native | 用 MySQL 自己的用户名和密码 |
| Username | `root` | `-u root` |
| Password | root 的密码 | `-p` 之后输入的密码 |
| Save password | 勾选 | 学习电脑上可以保存；公用电脑上不要勾 |

### 第 3 步：测试连接，下载驱动

![第一次连接弹出 Download driver files，点 Download；下载后显示 Connected](images/ch05-04-下载驱动.png)

*图 5-4　下载驱动并测试连接（示意图）*

1. 点左下角 **Test Connection ...**。
2. 第一次会弹出 **Download driver files**，点 **Download**，等下载完成。
3. 弹出 **Connected**，显示服务器版本 8.4.13，点 **OK**。
4. 点 **Finish**。

**看到什么算做对**：左边的 Database Navigator 里出现 `localhost`，展开后有 `Databases`。

`Databases` 下面列出哪些系统数据库，和 DBeaver 的「显示系统对象」设置有关，有的可能不显示。它们仍然存在，用 SQL 查询时照样能用（例如 `SHOW DATABASES;` 能列出全部 4 个）。

如果这一步报错 `Public Key Retrieval is not allowed`，看本章的常见问题。

⚠ 本节 DBeaver 操作未实机验证。

---

## 5.4 在 DBeaver 里执行 SQL

### 界面的三个区域

![左边数据库导航器，右上 SQL 编辑器，右下结果面板](images/ch05-05-DBeaver主界面.png)

*图 5-5　DBeaver 主界面（示意图）*

打开 SQL 编辑器：在左边选中 `localhost`，点菜单 **SQL Editor → New SQL script**（或按 Ctrl+]）。右边出现一个空白的编辑器，标签页上写着 `<localhost> Script`，表示这个编辑器里的 SQL 会发给 localhost 这个连接。

### 小例子：执行一条和执行全部

在编辑器里输入：

```sql
SELECT VERSION();

SELECT NOW();

SHOW DATABASES;
```

![光标放在 SELECT NOW(); 那一行按 Ctrl+Enter 只执行这一条；Alt+X 执行全部](images/ch05-06-执行SQL的快捷键.png)

*图 5-6　执行 SQL 的快捷键（示意图）*

| 操作 | 结果 |
|---|---|
| 把光标放在 `SELECT NOW();` 这一行，按 **Ctrl+Enter** | 只执行这一条，下方显示一个结果网格：当前时间 |
| 按 **Alt+X** | 从上到下执行三条，下方出现三个结果标签页 |

**看到什么算做对**：Ctrl+Enter 后结果区只有 `NOW()` 一列；Alt+X 后有三个结果标签页，第三个里是 4 个系统数据库的名字。

结果和命令行里的一样，只是显示成网格：

| 命令行（第 4 章） | DBeaver |
|---|---|
| `+----+` 画出的文字表格 | 可以点、可以排序、可以拖动列宽的网格 |
| `1 row in set (0.00 sec)` | 结果区下方的 `1 row(s) fetched - 12ms` |
| `\G` 竖着显示 | 结果区左侧的「Record」按钮可以切换成一条记录竖着显示（或按 Tab 键） |

### 改一处试试：在 DBeaver 里用 \G

第 4 章学过 `\G` 是 mysql 命令行客户端的命令。在 DBeaver 里输入 `SELECT VERSION()\G` 执行，DBeaver 会把整段文字原样发给服务器，服务器不认识 `\G`，报语法错误。服务器收到这段文字时的报错（实测）：

```text
ERROR 1064 (42000): You have an error in your SQL syntax; check the manual that corresponds to your MySQL server version for the right syntax to use near '\G' at line 1
```

DBeaver 会把它显示成 `SQL Error [1064] [42000]: You have an error in your SQL syntax; … near '\G' at line 1`。这就是第 4 章说的：**客户端命令只在 mysql 命令行客户端里有效。**

### 一个要知道的默认设置：自动提交

DBeaver 工具栏上有一个显示 **Auto** 的按钮，表示「自动提交（auto-commit）」：每条修改数据的语句执行完立即生效。mysql 命令行默认也是这样。第 33 章讲事务时再细讲，现在保持默认。

---

## 5.5 配置文件 my.ini

### 原理

**配置文件是一个文本文件，mysqld 每次启动时从里面读取设置：端口、数据目录、最大连接数、日志写到哪里等。** Windows 上是 `C:\ProgramData\MySQL\MySQL Server 8.4\my.ini`（第 2 章由 MySQL Configurator 生成）。

![my.ini 里有 [client]、[mysql]、[mysqld] 几个组，服务器的设置写在 [mysqld] 下面](images/ch05-09-my.ini的结构.png)

*图 5-7　my.ini 的结构（示例）*

| 组 | 谁读 |
|---|---|
| `[client]` | 所有客户端程序（mysql、mysqldump 等） |
| `[mysql]` | 只有 mysql 命令行客户端 |
| `[mysqld]` | 只有服务器 mysqld。**改服务器的设置就改这一组** |

### mysqld 怎样知道读哪个配置文件

第 2 章图 2-1 里，服务 MySQL84 实际运行的命令带着 `--defaults-file="C:\ProgramData\MySQL\MySQL Server 8.4\my.ini"`。在「服务」窗口里双击 MySQL84，「常规」页的「可执行文件的路径」一栏就能看到这一行。如果你的 my.ini 不在默认位置，按这个路径找。

### 查看当前的设置：系统变量

**系统变量（system variable）是服务器的一项设置在运行中的当前值。** my.ini 里写的每一个设置，启动后都变成一个系统变量。查看方法有两种：

```text
mysql> SHOW VARIABLES LIKE 'max_connections';
+-----------------+-------+
| Variable_name   | Value |
+-----------------+-------+
| max_connections | 200   |
+-----------------+-------+
1 row in set (0.00 sec)

mysql> SELECT @@max_connections;
+-------------------+
| @@max_connections |
+-------------------+
|               200 |
+-------------------+
1 row in set (0.00 sec)
```

| 写法 | 特点 |
|---|---|
| `SHOW VARIABLES LIKE '名字';` | 可以用 `%` 模糊查找，例如 `LIKE 'slow_query%'` 查出所有以 slow_query 开头的 |
| `SELECT @@名字;` | 只查一个，可以和别的内容写在一条 SELECT 里，例如 `SELECT @@port, @@datadir;` |

`max_connections` 是「最多同时允许多少个连接」，默认 151。上面结果是 200，因为写作环境的配置文件里设成了 200（下一节的做法）。

模糊查找的例子：

```text
mysql> SHOW VARIABLES LIKE 'slow_query%';
+---------------------+----------------------------------------------------------+
| Variable_name       | Value                                                    |
+---------------------+----------------------------------------------------------+
| slow_query_log      | OFF                                                      |
| slow_query_log_file | /projects/sandbox/.tools/data84/ip-10-149-39-71-slow.log |
+---------------------+----------------------------------------------------------+
2 rows in set (0.01 sec)
```

慢查询日志（第 32 章）的开关和文件位置。写作环境是 Linux，路径和你的不同；你的电脑上文件名是「电脑名-slow.log」，开关的值以 MySQL Configurator 的设置为准。

**看到什么算做对**：能查出你的 MySQL 的 `max_connections`（没改过是 151）。

---

## 5.6 修改设置的三种方法

![默认值被 my.ini 覆盖，my.ini 被 SET PERSIST 覆盖；SET GLOBAL 只改内存，重启后失效](images/ch05-08-设置从哪里来.png)

*图 5-8　系统变量的值从哪里来*

| 方法 | 什么时候生效 | 重启后还在吗 | 适合 |
|---|---|---|---|
| 改 my.ini，重启服务 | 重启后 | 在 | 长期的设置，所有设置集中在一个文件里，一看就知道 |
| `SET GLOBAL 名字 = 值;` | 立刻 | **不在** | 临时调整、试验一个值 |
| `SET PERSIST 名字 = 值;` | 立刻 | 在（记在数据目录的 mysqld-auto.cnf 里） | 不方便改文件、又想长期保留时 |

本书的做法：**长期设置改 my.ini**，试验时用 `SET GLOBAL`。`SET PERSIST` 方便，但设置会分散在 my.ini 和 mysqld-auto.cnf 两个地方，以后查问题容易漏看。

### 方法一：改 my.ini

![复制备份，打开 my.ini，在 [mysqld] 里改一行，保存为 UTF-8，重启服务，确认新值](images/ch05-10-改配置的步骤.png)

*图 5-9　修改 my.ini 的步骤*

以把 `max_connections` 改成 200 为例：

1. 在 `C:\ProgramData\MySQL\MySQL Server 8.4\` 里复制一份 `my.ini`，改名为 `my.ini.bak`。改坏了就用它恢复。
2. 用记事本打开 `my.ini`。运行 MySQL Configurator 的 Windows 用户对这个文件有修改权限；打不开或保存不了时，以管理员身份运行记事本再打开。
3. 按 Ctrl+F 查找 `max_connections`：
   - 找到了：把 `max_connections=151` 改成 `max_connections=200`。
   - 没找到：在 `[mysqld]` 那一行下面添加一行 `max_connections=200`。
4. 保存。记事本右下角显示编码，应该是 **UTF-8**；如果显示「带有 BOM 的 UTF-8」，用「另存为」把编码改成 UTF-8 再保存（原因见常见问题）。
5. 用管理员 PowerShell 运行 `Restart-Service MySQL84`（或在「服务」窗口里右键「重新启动」）。
6. 登录后查看：

```text
mysql> SHOW VARIABLES LIKE 'max_connections';
+-----------------+-------+
| Variable_name   | Value |
+-----------------+-------+
| max_connections | 200   |
+-----------------+-------+
1 row in set (0.00 sec)
```

**看到什么算做对**：`Value` 是 200。

写作环境是用一个只含几行的配置文件测试的（`tools/ch05/my.ini`），结果相同；Windows 上的记事本和服务操作未实机验证。

**改一处试试**：把名字写错（`max_conections`），重启时服务起不来。错误日志里是（实测）：

```text
[ERROR] [MY-000067] [Server] unknown variable 'max_conections=200'.
[ERROR] [MY-010119] [Server] Aborting
```

这时用 `my.ini.bak` 恢复，或者改正那一行，再启动服务。

### 方法二：SET GLOBAL，立刻生效但重启就没了

```text
mysql> SET GLOBAL max_connections = 300;
Query OK, 0 rows affected (0.00 sec)

mysql> SELECT @@max_connections;
+-------------------+
| @@max_connections |
+-------------------+
|               300 |
+-------------------+
1 row in set (0.00 sec)
```

不用重启，马上就是 300。但服务重启后，又回到 my.ini 里的 200。

**改一处试试**：

```text
mysql> SET GLOBAL datadir = 'D:/data';
ERROR 1238 (HY000): Variable 'datadir' is a read only variable
mysql> SET GLOBAL max_conections = 300;
ERROR 1193 (HY000): Unknown system variable 'max_conections'
```

| 报错 | 意思 |
|---|---|
| ERROR 1238 read only variable | 这个变量运行中不能改（数据目录、端口等），只能改 my.ini 后重启 |
| ERROR 1193 Unknown system variable | 没有这个名字的变量，多半是拼错了 |

### 方法三：SET PERSIST，立刻生效，重启后还在

```text
mysql> SET PERSIST max_connections = 250;
Query OK, 0 rows affected (0.01 sec)
```

MySQL 把这个设置写进数据目录下的 `mysqld-auto.cnf`。重启服务后再查：

```text
mysql> SELECT @@max_connections;
+-------------------+
| @@max_connections |
+-------------------+
|               250 |
+-------------------+
1 row in set (0.00 sec)
```

还是 250，而且比 my.ini 里的 200 优先（图 5-8）。mysqld-auto.cnf 的内容是这样的（实测）：

```json
{"Version": 2, "mysql_dynamic_parse_early_variables": {"max_connections": {"Value": "250", "Metadata": {"Host": "localhost", "User": "root", "Timestamp": 1798791449329305}}}}
```

里面记着值 250、是谁（root）从哪里（localhost）什么时候设的。**不要手工编辑这个文件**。撤销用 `RESET PERSIST`：

```text
mysql> RESET PERSIST max_connections;
Query OK, 0 rows affected (0.01 sec)
```

`RESET PERSIST` 只是从 mysqld-auto.cnf 里删掉这一项，当前运行中的值不变。重启后，值回到 my.ini 里的 200（实测）。

---

## ⚠ 常见问题

### DBeaver 连接时报 Public Key Retrieval is not allowed

![caching_sha2_password 要求连接加密或者客户端拿到服务器公钥，两者都没有时报错](images/ch05-07-公钥检索的原理.png)

*图 5-10　Public Key Retrieval is not allowed 的原因*

**现象**：Test Connection 时报错，信息里有 `Public Key Retrieval is not allowed`。常见的情况是昨天还能连，今天重启了电脑就连不上。

**原因**：这**不是**密码错误。MySQL 8.4 默认的密码认证方式 `caching_sha2_password` 要求：连接是加密的，或者客户端拿到服务器的公钥来加密密码。服务器重启后它的「已验证用户缓存」清空了，如果 DBeaver 的连接没有加密，驱动又默认不允许向服务器要公钥，就被拒绝。

用 mysql 命令行可以重现同样的情况（实测）。关闭加密连接（`--ssl-mode=DISABLED`），在服务器刚启动时登录：

```text
PS C:\Users\zhang> mysql -u root -p --ssl-mode=DISABLED
Enter password: 
ERROR 2061 (HY000): Authentication plugin 'caching_sha2_password' reported error: Authentication requires secure connection.
```

加上「允许获取服务器公钥」的参数就能登录：

```text
PS C:\Users\zhang> mysql -u root -p --ssl-mode=DISABLED --get-server-public-key
Enter password: 
Welcome to the MySQL monitor.  Commands end with ; or \g.
```

DBeaver 的解决方法是同一个道理。

**处理步骤**：

1. 在 Database Navigator 里右键 `localhost` → **Edit Connection**（或按 F4）。
2. 切到 **Driver properties** 标签页。
3. 找到 `allowPublicKeyRetrieval`，把值改成 `true`。
4. 点 **OK**，右键连接 → **Disconnect**，再双击重新连接。

**怎样算处理好**：Test Connection 显示 Connected。

**怎样预防**：新建连接时就把 `allowPublicKeyRetrieval` 设成 `true`。在本机学习时这样设没有风险；连网络上的服务器时，更好的做法是在 **SSL** 标签页勾选 Use SSL，让连接加密。

⚠ DBeaver 的菜单和设置项名称未实机验证，取自 DBeaver 官方讨论区和 2026 年的使用说明；mysql 命令行的两段输出是实测的。

### 改了 my.ini，重启后服务起不来，日志里什么都没有

**现象**：改了 my.ini 保存，重启服务时提示服务启动后又停止了；打开数据目录里的 `.err` 错误日志，最后几行没有新内容。

**原因**：mysqld 在读配置文件时就失败了，还没来得及打开错误日志。最常见的原因是 my.ini 开头多了看不见的 BOM 字节：记事本用「带有 BOM 的 UTF-8」保存时，会在文件最前面加 3 个字节的标记，MySQL 把它当成第一行的内容，这一行又不在任何 `[组]` 里。实测的报错是：

```text
mysqld: [ERROR] Found option without preceding group in config file /projects/sandbox/.tools/run/bom.ini at line 1.
mysqld: [ERROR] Fatal error in defaults handling. Program aborted!
```

另一种原因是在 `[mysqld]` 之前写了设置，报错相同。

**处理步骤**：

1. 看报错（服务没有在运行时才能这样做）：在「事件查看器」→「Windows 日志」→「应用程序」里找来源是 MySQL 的错误，内容和上面类似；或者在管理员 PowerShell 里手工运行一次，直接看报错：

   ```text
   PS C:\Windows\system32> & "C:\Program Files\MySQL\MySQL Server 8.4\bin\mysqld.exe" --defaults-file="C:\ProgramData\MySQL\MySQL Server 8.4\my.ini" --console
   ```

   `--console` 让报错显示在窗口里。看完按 Ctrl+C 结束。
2. 报错是 `Found option without preceding group … at line 1`：用记事本打开 my.ini，「另存为」，编码选 **UTF-8**（不带 BOM），覆盖保存。
3. 报错是 `unknown variable`：改正拼错的那一行。
4. 再启动服务。

**怎样算处理好**：服务状态是「正在运行」，能登录。

**怎样预防**：改之前先备份 my.ini；保存时看一眼记事本右下角的编码；改完马上重启并确认。

⚠ 事件查看器和手工运行 mysqld.exe 的步骤未实机验证；报错文字是在 MySQL 8.4.13 上实测的（写作环境的文件路径和你的不同）。

### 改了 my.ini，但设置没有变

**现象**：改了 my.ini 并重启了服务，`SHOW VARIABLES` 查到的还是旧值。

**原因**：常见的有四种：

| 原因 | 怎样确认 |
|---|---|
| 改的不是服务实际读的那个文件 | 看服务的「可执行文件的路径」里 `--defaults-file` 指向哪个文件（5.5 节） |
| 写在了 `[client]` 或 `[mysql]` 组下面 | 看那一行上面最近的 `[组名]` 是不是 `[mysqld]` |
| 同一个设置在文件后面还写了一次 | Ctrl+F 查找，同名设置以后面的为准 |
| 以前用 `SET PERSIST` 设过，它比 my.ini 优先 | 执行 `SELECT * FROM performance_schema.persisted_variables;` 看有没有这一项（有的话会列出 `VARIABLE_NAME` 和 `VARIABLE_VALUE`，例如 `max_connections`、`250`） |

**处理步骤**：按上表逐项排查。是 SET PERSIST 的原因，就执行 `RESET PERSIST 名字;` 再重启。

**怎样算处理好**：重启后 `SHOW VARIABLES` 是 my.ini 里写的值。

**怎样预防**：长期设置统一写在 my.ini 的 `[mysqld]` 组里，不混用 SET PERSIST。

---

## 🎯 动手练习

### 练习 1：在 DBeaver 里执行多条语句

在 DBeaver 的 SQL 编辑器里写三条语句：查服务器版本；查当前用户；查 `max_connections` 的值。先用 Ctrl+Enter 只执行第二条，再用 Alt+X 执行全部。

**验收标准**：Ctrl+Enter 后结果区只有当前用户一个结果；Alt+X 后有三个结果标签页，第三个里能看到 `max_connections` 的值，和命令行里 `SELECT @@max_connections;` 的结果相同。

### 练习 2：体验 SET PERSIST，再恢复原样

1. 记下当前的 `max_connections`。
2. 用 `SET PERSIST` 把它改成 250，重启 MySQL84 服务，确认还是 250。
3. 撤销这个设置，重启服务，确认回到第 1 步的值。

**验收标准**：第 2 步重启后是 250；第 3 步重启后和第 1 步记下的值相同；`SELECT * FROM performance_schema.persisted_variables;` 的结果里没有 `max_connections`。

卡住了看文末参考答案。

---

## 📌 一句话总结

DBeaver 和命令行都是客户端；服务器的长期设置写在 my.ini 的 [mysqld] 组里，改完重启生效。

---

## 和 SQL Server 不同的地方

| 项目 | SQL Server | MySQL 8.4 | 要注意什么 |
|---|---|---|---|
| 官方图形工具 | SSMS | MySQL Workbench；本书用 DBeaver | DBeaver 也能连 SQL Server，一个工具管两边 |
| 执行 SQL 的快捷键（SSMS / DBeaver） | F5 执行全部或选中部分 | Ctrl+Enter 执行光标所在的一条，Alt+X 执行全部 | 在 DBeaver 里按 F5 不是执行 |
| 服务器设置在哪里 | 大部分在数据库里：`sp_configure` + `RECONFIGURE`；启动参数在 SQL Server 配置管理器 | 文本文件 my.ini + 运行中的 `SET GLOBAL` / `SET PERSIST` | MySQL 改 my.ini 必须重启服务 |
| 查看设置 | `SELECT * FROM sys.configurations;` | `SHOW VARIABLES;` 或 `SELECT @@名字;` | |
| 永久生效的在线修改 | `sp_configure` 后 `RECONFIGURE`，重启后仍有效 | `SET PERSIST` | `SET GLOBAL` 重启就没了，相当于只改了「运行值」 |
| 最大连接数 | `user connections`，默认 0（不限制） | `max_connections`，默认 151 | MySQL 默认有上限，连接多的系统要调大 |
| 连接加密 | 驱动 18 起默认加密，要 `TrustServerCertificate` 等设置 | 服务器默认支持加密，密码认证要求加密或公钥 | DBeaver 连 MySQL 常见 `Public Key Retrieval` 报错 |

---

## 下一章

开始建自己的数据库：数据库在磁盘上是什么、四个系统数据库各做什么、名字为什么统一用小写加下划线。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

在 SQL 编辑器里输入：

```sql
SELECT VERSION();

SELECT CURRENT_USER();

SHOW VARIABLES LIKE 'max_connections';
```

把光标放在第二条上按 Ctrl+Enter，结果是 `root@localhost`；按 Alt+X，出现三个结果标签页。

思路：语句之间空一行，Ctrl+Enter 才能准确判断「光标所在的那一条」到哪里结束。`SHOW VARIABLES` 在 DBeaver 里同样能用，它是 SQL 语句，不是客户端命令。

### 练习 2

```text
mysql> SELECT @@max_connections;
+-------------------+
| @@max_connections |
+-------------------+
|               200 |
+-------------------+

mysql> SET PERSIST max_connections = 250;
Query OK, 0 rows affected (0.01 sec)
```

管理员 PowerShell 运行 `Restart-Service MySQL84`，再登录：

```text
mysql> SELECT @@max_connections;
+-------------------+
| @@max_connections |
+-------------------+
|               250 |
+-------------------+

mysql> RESET PERSIST max_connections;
Query OK, 0 rows affected (0.01 sec)
```

再重启一次服务，登录：

```text
mysql> SELECT @@max_connections;
+-------------------+
| @@max_connections |
+-------------------+
|               200 |
+-------------------+

mysql> SELECT * FROM performance_schema.persisted_variables;
Empty set (0.00 sec)
```

思路：`SET PERSIST` 写进 mysqld-auto.cnf，所以重启后还在；`RESET PERSIST` 删掉那一项，重启后回到 my.ini 的值。第 1 步的值以你电脑上的为准（没改过是 151，写作环境的配置文件里是 200）。`persisted_variables` 为空表示没有 SET PERSIST 的设置。

以上 `mysql>` 输出是实测的（省略了 `1 row in set` 行）；`Restart-Service` 未实机验证，写作环境用重新启动 mysqld 代替。
