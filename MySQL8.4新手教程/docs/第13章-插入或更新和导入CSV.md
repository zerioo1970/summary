# 第 13 章 插入或更新：ON DUPLICATE KEY UPDATE 和导入 CSV

> 所属部分：第三部分 增删改　·　预计用时：75 分钟（阅读 45 分钟 + 动手 30 分钟）

## 这一章学什么

供应商每天发来一份库存表：产品编码第一次出现时要新增，已经存在时要更新价格和库存。先 SELECT 判断、再决定 INSERT 还是 UPDATE，不仅要写两套 SQL，还会遇到两个程序同时判断为「不存在」的并发问题。MySQL 可以用一条语句完成。

学完这一章，你能做到：

- 用 `INSERT … ON DUPLICATE KEY UPDATE` 实现「不存在就插入，存在就更新」。
- 用 MySQL 8.4 推荐的 `VALUES (…) AS new` 写法，不再使用已弃用的 `VALUES(列名)`。
- 说清楚 `INSERT IGNORE` 和 `REPLACE` 遇到重复键时分别做什么，知道它们的风险。
- 用 `LOAD DATA LOCAL INFILE` 把 UTF-8 CSV 文件批量导入表。
- 看懂 `secure_file_priv`、`local_infile` 两个安全开关。

本章有三个新概念：UPSERT、IGNORE/REPLACE 的重复键处理、`LOAD DATA` 导入 CSV。

## 开始之前

- 完成第 11、12 章。
- 下载本章 CSV 示例：[code/ch13/product-import.csv](../code/ch13/product-import.csv)，保存为 `D:\mysql-study\product-import.csv`。请下载原始文件，不要用 Excel 重新保存，以免编码或换行改变。
- 本章使用临时的 `demo` 库和 `stock_import`、`product_import` 表，最后删除，不改 shop 的初始数据。

本章 SQL 输出和 CSV 导入都在 MySQL 8.4.13 上实测。

---

## 13.1 先准备一张有唯一产品编码的表

「重复」必须先有明确的判断规则。这里创建一张小表，规定：

- id 是主键，自动编号。
- code 是唯一键（UNIQUE KEY），同一个产品编码只能出现一次。

```text
mysql> CREATE DATABASE demo;
mysql> USE demo;
mysql> CREATE TABLE stock_import (
    ->   id INT UNSIGNED NOT NULL AUTO_INCREMENT,
    ->   code VARCHAR(20) NOT NULL,
    ->   name VARCHAR(50) NOT NULL,
    ->   price DECIMAL(10,2) NOT NULL,
    ->   stock INT NOT NULL DEFAULT 0,
    ->   PRIMARY KEY (id),
    ->   UNIQUE KEY uk_code (code)
    -> );
Query OK, 0 rows affected (0.04 sec)
```

![只有主键 id 或唯一键 code 冲突才算重复键，普通的 name、price、stock 相同并不算重复](images/ch13-01-什么算重复键.png)

*图 13-1　什么才算重复键（示意图）*

`UNIQUE KEY uk_code (code)` 给 code 加一个名为 `uk_code` 的唯一键。第 26 章讲唯一约束，第 30 章讲唯一索引；本章先知道它定义了「code 不能重复」。

**如果没有主键或唯一键**，即使两行所有文字看起来一样，MySQL 也不认为冲突，`ON DUPLICATE KEY UPDATE` 只会继续插入新行。

---

## 13.2 不存在就插入，存在就更新

### 原理

这种操作常叫 **UPSERT**，是 UPDATE 和 INSERT 两个词合在一起：

![INSERT 准备写入一行；唯一 code 不存在时插入，已存在时改走 UPDATE，保留原 id](images/ch13-02-UPSERT流程.png)

*图 13-2　ON DUPLICATE KEY UPDATE 的流程*

MySQL 的写法：

```sql
INSERT INTO 表名 (列名…)
VALUES (值…) AS new
ON DUPLICATE KEY UPDATE
  列1 = new.列1,
  列2 = new.列2;
```

### 小例子 1：code 不存在，插入

```text
mysql> INSERT INTO stock_import (code, name, price, stock)
    -> VALUES ('PRB-C5-2', '凸阵探头 C5-2', 12800.00, 20)
    -> AS new
    -> ON DUPLICATE KEY UPDATE
    ->   name = new.name,
    ->   price = new.price,
    ->   stock = new.stock;
Query OK, 1 row affected (0.01 sec)

mysql> SELECT * FROM stock_import;
+----+----------+-------------------+----------+-------+
| id | code     | name              | price    | stock |
+----+----------+-------------------+----------+-------+
|  1 | PRB-C5-2 | 凸阵探头 C5-2     | 12800.00 |    20 |
+----+----------+-------------------+----------+-------+
1 row in set (0.00 sec)
```

表里没有 `PRB-C5-2`，执行普通 INSERT，生成 id=1，显示 `1 row affected`。

### 小例子 2：code 已存在，更新

```text
mysql> INSERT INTO stock_import (code, name, price, stock)
    -> VALUES ('PRB-C5-2', '凸阵探头 C5-2（新包装）', 13500.00, 25)
    -> AS new
    -> ON DUPLICATE KEY UPDATE
    ->   name = new.name,
    ->   price = new.price,
    ->   stock = new.stock;
Query OK, 2 rows affected (0.01 sec)

mysql> SELECT * FROM stock_import;
+----+----------+----------------------------------+----------+-------+
| id | code     | name                             | price    | stock |
+----+----------+----------------------------------+----------+-------+
|  1 | PRB-C5-2 | 凸阵探头 C5-2（新包装）          | 13500.00 |    25 |
+----+----------+----------------------------------+----------+-------+
1 row in set (0.00 sec)
```

code 唯一键冲突，MySQL 不报 ERROR 1062，转而执行 UPDATE：名称、价格、库存变了，原来的 id=1 保留。

### AS new 是什么意思

![AS new 给 VALUES 里的新行起名 new；左边 name 是表里的列，右边 new.name 是这次准备写入的新值](images/ch13-03-new别名.png)

*图 13-3　AS new 区分旧列和新值*

以 `price = new.price` 为例：

| 左边 | 右边 |
|---|---|
| `price` | 现有行里要被修改的列 |
| `new.price` | 这次 VALUES 准备写入的 13500.00 |

`new` 是你起的别名，也可以叫 `incoming`，但短名 new 最清楚。

### 旧教程里的 VALUES(price) 已弃用

网上常见：

```sql
ON DUPLICATE KEY UPDATE stock = VALUES(stock);
```

MySQL 8.4 还能执行，但实测给出警告：

```text
mysql> SHOW WARNINGS;
+---------+------+---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------+
| Level   | Code | Message                                                                                                                                                                                                                   |
+---------+------+---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------+
| Warning | 1287 | 'VALUES function' is deprecated and will be removed in a future release. Please use an alias (INSERT INTO ... VALUES (...) AS alias) and replace VALUES(col) in the ON DUPLICATE KEY UPDATE clause with alias.col instead |
+---------+------+---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------+
1 row in set (0.00 sec)
```

**新代码一律用 `VALUES (…) AS new` 和 `new.列名`。**

---

## 13.3 affected rows 为什么会是 1、2、0

![插入新行算 1，重复键后真的更新算 2，找到重复键但新旧值相同算 0](images/ch13-04-UPSERT影响行数.png)

*图 13-4　UPSERT 的 affected rows（实测）*

| 情况 | 输出 |
|---|---|
| 新行，执行 INSERT | 1 row affected |
| 重复键，UPDATE 改变了值 | 2 rows affected |
| 重复键，但新旧值完全相同 | 0 rows affected |

第三种实测：

```text
mysql> INSERT INTO stock_import (code, name, price, stock)
    -> VALUES ('PRB-C5-2', '凸阵探头 C5-2（新包装）', 13500.00, 25)
    -> AS new
    -> ON DUPLICATE KEY UPDATE
    ->   name = new.name,
    ->   price = new.price,
    ->   stock = new.stock;
Query OK, 0 rows affected (0.00 sec)
```

这不是失败，而是表里的值本来就相同，不需要写回。

### 批量 UPSERT

```text
mysql> INSERT INTO stock_import (code, name, price, stock)
    -> VALUES ('PRB-L12-4', '线阵探头 L12-4', 15600.00, 12),
    ->        ('PRB-C5-2', '凸阵探头 C5-2', 13600.00, 30)
    -> AS new
    -> ON DUPLICATE KEY UPDATE price = new.price, stock = new.stock;
Query OK, 3 rows affected (0.01 sec)
Records: 2  Duplicates: 1  Warnings: 0
```

- PRB-L12-4 不存在，插入，算 1。
- PRB-C5-2 已存在，价格、库存更新，算 2。
- 合计 affected rows 是 3；实际处理了 2 条输入，所以 `Records: 2`；其中 1 条重复，所以 `Duplicates: 1`。

查询结果：

```text
mysql> SELECT * FROM stock_import ORDER BY id;
+----+-----------+----------------------------------+----------+-------+
| id | code      | name                             | price    | stock |
+----+-----------+----------------------------------+----------+-------+
|  1 | PRB-C5-2  | 凸阵探头 C5-2（新包装）          | 13600.00 |    30 |
|  4 | PRB-L12-4 | 线阵探头 L12-4                   | 15600.00 |    12 |
+----+-----------+----------------------------------+----------+-------+
2 rows in set (0.00 sec)
```

为什么新行的 id 是 4，不是 2？前面的两次重复键尝试也向 AUTO_INCREMENT 申请过编号，虽然最后走 UPDATE，编号仍不回收。和第 11 章失败批量插入一样，**自动编号有缺口是正常的。**

### 只更新一部分列

批量例子只写：

```sql
ON DUPLICATE KEY UPDATE price = new.price, stock = new.stock;
```

所以已存在行的 name 保留「新包装」，没有被这次 VALUES 里的「凸阵探头 C5-2」覆盖。`ON DUPLICATE KEY UPDATE` 后列出的才更新，没列出的保留旧值。

---

## 13.4 INSERT IGNORE：跳过还是悄悄修正

### 重复键时跳过

```text
mysql> INSERT INTO stock_import (code, name, price, stock)
    -> VALUES ('P001', '原来的产品', 100.00, 10);
Query OK, 1 row affected (0.01 sec)

mysql> INSERT IGNORE INTO stock_import (code, name, price, stock)
    -> VALUES ('P001', '想覆盖的产品', 200.00, 20);
Query OK, 0 rows affected, 1 warning (0.00 sec)

mysql> SHOW WARNINGS;
+---------+------+-------------------------------------------------------+
| Level   | Code | Message                                               |
+---------+------+-------------------------------------------------------+
| Warning | 1062 | Duplicate entry 'P001' for key 'stock_import.uk_code' |
+---------+------+-------------------------------------------------------+
1 row in set (0.00 sec)
```

旧行仍是「原来的产品」、100.00、库存 10。IGNORE 的意思是「这行有可忽略的问题就跳过/调整，继续处理」，**不是更新**。

批量时，一行重复、一行正常：

```text
mysql> INSERT IGNORE INTO stock_import (code, name, price, stock) VALUES
    -> ('P001', '重复产品', 300.00, 30),
    -> ('P002', '新产品', 150.00, 15);
Query OK, 1 row affected, 1 warning (0.00 sec)
Records: 2  Duplicates: 1  Warnings: 1
```

P001 跳过，P002 插入。每次使用 IGNORE 后都要执行 `SHOW WARNINGS;`，否则容易以为全部成功。

### IGNORE 不只忽略重复，还会让错误数据进表

![重复键时 IGNORE 跳过；文字超长时截短后插入；错误数字 12abc 转成 12.00 后插入](images/ch13-05-INSERT-IGNORE.png)

*图 13-5　INSERT IGNORE 对三类错误的处理（实测）*

```text
mysql> INSERT IGNORE INTO stock_import (code, name, price, stock)
    -> VALUES ('CODE-TOO-LONG', '名称也特别特别特别长', '12abc', -5);
Query OK, 1 row affected, 2 warnings (0.01 sec)

mysql> SHOW WARNINGS;
+---------+------+--------------------------------------------+
| Level   | Code | Message                                    |
+---------+------+--------------------------------------------+
| Warning | 1265 | Data truncated for column 'code' at row 1  |
| Note    | 1265 | Data truncated for column 'price' at row 1 |
+---------+------+--------------------------------------------+

mysql> SELECT * FROM stock_import WHERE code LIKE 'CODE%';
+----+------------+--------------------------------+-------+-------+
| id | code       | name                           | price | stock |
+----+------------+--------------------------------+-------+-------+
|  5 | CODE-TOO-L | 名称也特别特别特别长           | 12.00 |    -5 |
+----+------------+--------------------------------+-------+-------+
```

错误的 code 被截成 10 个字符，`'12abc'` 被转成 12.00，负库存也符合 INT 类型所以原样进入。普通 INSERT 在严格模式下会报错并拒绝这一行，IGNORE 却把错误降级成警告。

**什么时候可以用 INSERT IGNORE**：你明确只想跳过重复行，并且输入已在程序中严格校验；执行后立即检查 warnings。更清楚的做法通常是 `ON DUPLICATE KEY UPDATE`。

---

## 13.5 REPLACE：先删旧行，再插新行

### 原理

REPLACE 看起来像「替换」，实际不是 UPDATE：

![原行 id=1 code=P001；REPLACE 遇到唯一 code 冲突，先删 id=1，再插入，生成新 id=6，输出 2 rows affected](images/ch13-06-REPLACE删除再插入.png)

*图 13-6　REPLACE 的删除再插入过程（实测）*

```text
mysql> REPLACE INTO stock_import (code, name, price, stock)
    -> VALUES ('P001', '替换后的产品', 250.00, 25);
Query OK, 2 rows affected (0.01 sec)

mysql> SELECT * FROM stock_import WHERE code = 'P001';
+----+------+--------------------+--------+-------+
| id | code | name               | price  | stock |
+----+------+--------------------+--------+-------+
|  6 | P001 | 替换后的产品       | 250.00 |    25 |
+----+------+--------------------+--------+-------+
1 row in set (0.00 sec)
```

原来的 id=1 没了，新行是 id=6。输出的 2 rows affected 是「删除 1 行 + 插入 1 行」。如果 code 不存在，REPLACE 只插入，显示 1 row affected。

### REPLACE 的风险

- 原主键可能改变，其他表如果记着旧 id，会断开关联。
- 没在 REPLACE 列名中写出的列，不保留旧值，而是用默认值或 NULL。
- 删除触发器、外键的删除规则可能被触发（第 27、39 章）。
- AUTO_INCREMENT 出现更多缺口。

![ON DUPLICATE KEY UPDATE 保留 id 并更新指定列；INSERT IGNORE 跳过重复；REPLACE 删除旧行再插新行](images/ch13-07-三种写法对比.png)

*图 13-7　三种重复键处理方式对比*

**日常同步库存、价格，优先用 ON DUPLICATE KEY UPDATE。** REPLACE 只在确认接受「删掉整行重建」的语义时使用。

---

## 13.6 CSV 文件是什么

CSV（Comma-Separated Values，逗号分隔值）是纯文本表格：每行是一条记录，每列用逗号分开。本章文件内容：

```csv
code,name,category_id,price,stock
ACC-CART,移动台车,4,2800.00,10
ACC-COVER,"探头保护套,100只",4,260.00,50
ACC-GEL-W,耦合剂加热器,4,1200.00,8
```

![CSV 表头跳过，其他每行变成表里一行；内容本身有逗号时用双引号括住](images/ch13-08-CSV和表怎样对应.png)

*图 13-8　CSV 的列怎样对应表的列（示意图）*

| 细节 | 说明 |
|---|---|
| 第一行 | 表头，写列名；导入时用 `IGNORE 1 LINES` 跳过 |
| 逗号 | 列分隔符 |
| 双引号 | 内容本身有逗号时，把整项括起来；`探头保护套,100只` 是一个 name |
| 换行 | Windows 文件使用 `\r\n` |
| 编码 | 文件必须是 UTF-8，和 utf8mb4 连接一致 |

这里的 `IGNORE 1 LINES` 只表示「忽略开头 1 行表头」，和 `INSERT IGNORE` 没有关系。

先建接收数据的表：

```sql
CREATE TABLE product_import (
  id          INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  code        VARCHAR(20) NOT NULL,
  name        VARCHAR(50) NOT NULL,
  category_id INT UNSIGNED NOT NULL,
  price       DECIMAL(10,2) NOT NULL,
  stock       INT NOT NULL DEFAULT 0,
  UNIQUE KEY uk_code (code)
);
```

---

## 13.7 LOAD DATA LOCAL INFILE 导入 CSV

### INFILE 和 LOCAL INFILE 的区别

| 写法 | 谁读取文件 | 文件在哪里 | 受什么限制 |
|---|---|---|---|
| `LOAD DATA INFILE` | MySQL 服务器 mysqld | 服务器的磁盘 | `secure_file_priv`，服务器账号的文件权限 |
| `LOAD DATA LOCAL INFILE` | 客户端 mysql.exe | 你的 Windows 电脑 | 服务器 `local_infile` 开关 + 客户端 `--local-infile=1` |

![Windows 上的 mysql 客户端读取 CSV，通过启用 LOCAL 的连接发给服务器，服务器解析后写入 3 行](images/ch13-09-LOCAL导入过程.png)

*图 13-9　LOAD DATA LOCAL INFILE 的数据流*

学习环境的文件在 Windows 电脑上，MySQL 也在本机，但仍建议用 LOCAL：路径由客户端读取，不受服务器数据目录和 `secure_file_priv` 的限制。

### 第 1 步：查看两个开关

```text
mysql> SHOW VARIABLES LIKE 'secure_file_priv';
+------------------+-------+
| Variable_name    | Value |
+------------------+-------+
| secure_file_priv | NULL  |
+------------------+-------+
1 row in set (0.01 sec)

mysql> SHOW VARIABLES LIKE 'local_infile';
+---------------+-------+
| Variable_name | Value |
+---------------+-------+
| local_infile  | OFF   |
+---------------+-------+
1 row in set (0.00 sec)
```

写作环境实测：

- `secure_file_priv = NULL`：服务器端 `LOAD DATA INFILE`、`SELECT … INTO OUTFILE` 被禁用。
- `local_infile = OFF`：LOCAL 导入被禁用。

你电脑上的 `secure_file_priv` 可能是 `C:\ProgramData\MySQL\MySQL Server 8.4\Uploads\`（只能在这个目录做服务器端导入导出）、空字符串（不限制目录）或 NULL，以实际查询为准。它**不限制 LOCAL**。

### 第 2 步：只开服务器端开关还不够

没开启时执行，实测报：

```text
ERROR 3948 (42000): Loading local data is disabled; this must be enabled on both the client and server sides
```

用 root 临时打开服务器开关：

```text
mysql> SET GLOBAL local_infile = ON;
Query OK, 0 rows affected (0.00 sec)
mysql> exit
Bye
```

`SET GLOBAL` 只改服务器运行中的值，重启后会恢复配置文件的默认值。当前连接建立时没有声明支持 LOCAL，所以退出后重新连接。

### 第 3 步：客户端也明确允许 LOCAL

```text
PS C:\Users\zhang> mysql -u root -p --local-infile=1 -D demo
Enter password:
…
```

`--local-infile=1` 表示这个客户端连接允许服务器请求本地文件。

### 第 4 步：导入

```text
mysql> LOAD DATA LOCAL INFILE 'D:/mysql-study/product-import.csv'
    -> INTO TABLE product_import
    -> CHARACTER SET utf8mb4
    -> FIELDS TERMINATED BY ',' OPTIONALLY ENCLOSED BY '"'
    -> LINES TERMINATED BY '\r\n'
    -> IGNORE 1 LINES
    -> (code, name, category_id, price, stock);
Query OK, 3 rows affected (0.00 sec)
Records: 3  Deleted: 0  Skipped: 0  Warnings: 0
```

逐行解释：

| 行 | 作用 |
|---|---|
| `LOCAL INFILE '…'` | 客户端读取这个文件，Windows 路径用正斜杠 |
| `INTO TABLE product_import` | 写入哪张表 |
| `CHARACTER SET utf8mb4` | CSV 是 UTF-8，按 utf8mb4 解释 |
| `FIELDS TERMINATED BY ','` | 列用逗号分隔 |
| `OPTIONALLY ENCLOSED BY '"'` | 字段可以用双引号括住 |
| `LINES TERMINATED BY '\r\n'` | Windows 的每行以 CRLF 结束 |
| `IGNORE 1 LINES` | 跳过第一行表头 |
| `(code, name, …)` | CSV 的 5 列依次写到表的这 5 列；id 自动生成 |

### 第 5 步：核对结果和警告

```text
mysql> SELECT * FROM product_import ORDER BY id;
+----+-----------+------------------------+-------------+---------+-------+
| id | code      | name                   | category_id | price   | stock |
+----+-----------+------------------------+-------------+---------+-------+
|  1 | ACC-CART  | 移动台车               |           4 | 2800.00 |    10 |
|  2 | ACC-COVER | 探头保护套,100只       |           4 |  260.00 |    50 |
|  3 | ACC-GEL-W | 耦合剂加热器           |           4 | 1200.00 |     8 |
+----+-----------+------------------------+-------------+---------+-------+
3 rows in set (0.00 sec)

mysql> SHOW WARNINGS;
Empty set (0.00 sec)
```

**看到什么算做对**：3 rows affected，`Skipped: 0`、`Warnings: 0`；第二行 name 里的逗号保留在文字里，没有被拆成两列。

### 第 6 步：用完立即关掉

退出允许 LOCAL 的客户端，重新用普通连接登录，关闭服务器开关：

```text
mysql> SET GLOBAL local_infile = OFF;
Query OK, 0 rows affected (0.00 sec)
```

为什么要关：允许 LOCAL 的客户端连接到恶意或被冒充的服务器时，服务器可能请求客户端有权限读取的其他文件。只对可信的本机服务器、确实要导入的这段时间打开。

---

## ⚠ 常见问题

### 报 ERROR 3948：客户端和服务器没有同时启用 LOCAL

**现象**：

```text
ERROR 3948 (42000): Loading local data is disabled; this must be enabled on both the client and server sides
```

**原因**：只满足了一边：服务器 `local_infile` 仍是 OFF，或者客户端连接时没加 `--local-infile=1`。两个条件都要满足。

**处理步骤**：

1. 普通 root 连接执行 `SET GLOBAL local_infile = ON;`。
2. 退出这个连接。
3. 用 `mysql -u root -p --local-infile=1 -D demo` 重新连接。
4. 再执行 LOAD DATA。
5. 完成后关闭 `local_infile`。

**怎样算处理好**：LOAD DATA 显示 Records、Skipped、Warnings，不再报 3948。

**怎样预防**：按 13.7 节固定顺序临时开启、导入、核对、关闭。

### 导入 0 行，或所有内容挤在一列

**现象**：`Records: 0`；或者 code 列里出现一整行 `ACC-CART,移动台车,4,2800.00,10`，其他列报错/为空。

**原因**：行分隔符或字段分隔符和文件实际格式不同。Windows 常用 `\r\n`，Linux 常用 `\n`；CSV 也可能实际用分号或 Tab，不是逗号。

**处理步骤**：

1. 用 VS Code 或记事本打开原始文件，确认第一行和换行类型，不要先用 Excel 改写。
2. Windows CSV 用 `LINES TERMINATED BY '\r\n'`；Linux 文件改成 `'\n'`。
3. 逗号分隔用 `FIELDS TERMINATED BY ','`；Tab 分隔用 `'\t'`。
4. 重新建空表后导入，避免和失败时留下的数据混在一起。

**怎样算处理好**：Records 等于数据行数；每一列内容在正确的列中。

**怎样预防**：导入前先用文本编辑器看前 3 行；保存一份固定的 CSV 模板给数据提供方。

### 中文乱码或报 ERROR 1366

**现象**：导入后中文变成乱码；或报 `Incorrect string value`。

**原因**：文件不是 UTF-8，却写了 `CHARACTER SET utf8mb4`；或者文件是 UTF-8，导入时用了 gbk/latin1。

**处理步骤**：

1. 用记事本「另存为」查看文件编码。
2. 统一保存为 UTF-8。
3. LOAD DATA 保留 `CHARACTER SET utf8mb4`。
4. 清空错误数据，重新导入；乱码是在写入时产生的，改显示设置修不好已存错的数据（第 7 章）。

**怎样算处理好**：中文显示正常；`SHOW WARNINGS` 为空；`HEX(name)` 符合 utf8mb4。

**怎样预防**：CSV 模板明确要求 UTF-8；导入脚本固定写 `CHARACTER SET utf8mb4`。

### 使用 INSERT IGNORE 后显示成功，数据却被截短

**现象**：语句显示 Query OK，但 code 变短、价格从 `12abc` 变成 12.00。

**原因**：IGNORE 把严格模式的错误降级成警告并使用修正后的值，不是只跳过重复。

**处理步骤**：

1. 立即 `SHOW WARNINGS;`。
2. 删除或修正这批错误数据。
3. 改回普通 INSERT，先让错误暴露出来；只在输入已校验、明确允许跳过重复时用 IGNORE。

**怎样算处理好**：数据和原始输入一致，warnings 为 0；不合法输入被拒绝。

**怎样预防**：不要用 IGNORE 作为「消除报错」的办法；每次检查 Records、Duplicates、Warnings。

---

## 🎯 动手练习

### 练习 1：做两轮库存同步

在 demo 库创建本章的 `stock_import` 表，然后：

第一轮用一条批量 UPSERT 导入：

| code | name | price | stock |
|---|---|---:|---:|
| P100 | 便携主机 | 100000.00 | 5 |
| P200 | 凸阵探头 | 12000.00 | 20 |

第二轮用一条批量 UPSERT：

| code | name | price | stock |
|---|---|---:|---:|
| P100 | 便携主机（升级版） | 108000.00 | 8 |
| P300 | 耦合剂 | 35.50 | 500 |

**验收标准**：最后只有 P100、P200、P300 三行；P100 保留原 id，名称、价格、库存更新；第二轮显示 Records: 2、Duplicates: 1，affected rows 是 3。

### 练习 2：导入本章 CSV

按 13.7 节：

1. 创建 `product_import` 表。
2. 临时开启服务器 `local_infile`。
3. 用带 `--local-infile=1` 的新连接导入 `D:\mysql-study\product-import.csv`。
4. 核对 3 行和 warnings。
5. 关闭 `local_infile`，删除 demo 库。

**验收标准**：Records: 3、Skipped: 0、Warnings: 0；`探头保护套,100只` 完整地在 name 一列；最后 `SHOW VARIABLES LIKE 'local_infile';` 是 OFF。

卡住了看文末参考答案。

---

## 📌 一句话总结

同步数据优先用 ON DUPLICATE KEY UPDATE；IGNORE 可能让错误数据进表，REPLACE 会删旧行；CSV 用 LOCAL 临时导入后关闭开关。

---

## 和 SQL Server 不同的地方

| 项目 | SQL Server | MySQL 8.4 | 要注意什么 |
|---|---|---|---|
| 插入或更新 | 常见 `MERGE`，或事务中先 UPDATE、再判断 `@@ROWCOUNT` INSERT | `INSERT … ON DUPLICATE KEY UPDATE` | SQL Server 的 MERGE 有并发和历史缺陷，生产中也常不用；两边都要靠唯一键定义重复 |
| 引用待插入的新值 | MERGE 的 `source.列` | `VALUES (…) AS new` 后用 `new.列` | MySQL 旧写法 `VALUES(列)` 已弃用 |
| 忽略重复 | 没有 `INSERT IGNORE`；可捕获 2601/2627，或用条件插入 | `INSERT IGNORE` | IGNORE 还会把其他错误降成警告，风险更大 |
| 替换整行 | 没有直接对应；DELETE + INSERT | `REPLACE` | MySQL REPLACE 真的会删除再插入，id 可能改变 |
| 批量导入 | `BULK INSERT`、`bcp`、`OPENROWSET` | `LOAD DATA INFILE/LOCAL INFILE` | LOCAL 文件在客户端，非 LOCAL 文件在服务器 |
| 跳过 CSV 表头 | `FIRSTROW = 2` | `IGNORE 1 LINES` | 这里的 IGNORE 只是跳过行 |
| CSV 字符集 | `CODEPAGE = '65001'` 表示 UTF-8 | `CHARACTER SET utf8mb4` | |
| 本地文件安全开关 | SQL Server 服务账号权限、Ad Hoc 设置等 | `secure_file_priv`、`local_infile`、客户端 `--local-infile=1` | LOCAL 要客户端和服务器两边都允许 |

---

## 下一章

开始查询数据：SELECT 的书写顺序和真正执行顺序为什么不同，列别名什么时候能用、什么时候不能用，以及为什么程序里不该写 `SELECT *`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

建表见 13.1 节。第一轮：

```text
mysql> INSERT INTO stock_import (code, name, price, stock) VALUES
    -> ('P100', '便携主机', 100000.00, 5),
    -> ('P200', '凸阵探头', 12000.00, 20)
    -> AS new
    -> ON DUPLICATE KEY UPDATE
    ->   name = new.name, price = new.price, stock = new.stock;
Query OK, 2 rows affected (0.01 sec)
Records: 2  Duplicates: 0  Warnings: 0
```

第二轮：

```text
mysql> INSERT INTO stock_import (code, name, price, stock) VALUES
    -> ('P100', '便携主机（升级版）', 108000.00, 8),
    -> ('P300', '耦合剂', 35.50, 500)
    -> AS new
    -> ON DUPLICATE KEY UPDATE
    ->   name = new.name, price = new.price, stock = new.stock;
Query OK, 3 rows affected (0.01 sec)
Records: 2  Duplicates: 1  Warnings: 0

mysql> SELECT * FROM stock_import ORDER BY id;
+----+------+-----------------------------+-----------+-------+
| id | code | name                        | price     | stock |
+----+------+-----------------------------+-----------+-------+
|  1 | P100 | 便携主机（升级版）          | 108000.00 |     8 |
|  2 | P200 | 凸阵探头                    |  12000.00 |    20 |
|  3 | P300 | 耦合剂                      |     35.50 |   500 |
+----+------+-----------------------------+-----------+-------+
3 rows in set (0.00 sec)
```

思路：P100 重复，更新算 2；P300 新增算 1，合计 affected rows=3。第二轮批量操作中，P100 保留原 id=1，P300 得到下一个 id=3；自动编号的具体缺口不要作为业务规则依赖。

### 练习 2

root 连接中准备表并开启开关：

```text
mysql> SET GLOBAL local_infile = ON;
Query OK, 0 rows affected (0.00 sec)
mysql> exit
Bye
```

重新连接并导入：

```text
PS C:\Users\zhang> mysql -u root -p --local-infile=1 -D demo
Enter password:
…
mysql> LOAD DATA LOCAL INFILE 'D:/mysql-study/product-import.csv'
    -> INTO TABLE product_import
    -> CHARACTER SET utf8mb4
    -> FIELDS TERMINATED BY ',' OPTIONALLY ENCLOSED BY '"'
    -> LINES TERMINATED BY '\r\n'
    -> IGNORE 1 LINES
    -> (code, name, category_id, price, stock);
Query OK, 3 rows affected (0.00 sec)
Records: 3  Deleted: 0  Skipped: 0  Warnings: 0

mysql> SELECT * FROM product_import ORDER BY id;
+----+-----------+------------------------+-------------+---------+-------+
| id | code      | name                   | category_id | price   | stock |
+----+-----------+------------------------+-------------+---------+-------+
|  1 | ACC-CART  | 移动台车               |           4 | 2800.00 |    10 |
|  2 | ACC-COVER | 探头保护套,100只       |           4 |  260.00 |    50 |
|  3 | ACC-GEL-W | 耦合剂加热器           |           4 | 1200.00 |     8 |
+----+-----------+------------------------+-------------+---------+-------+
3 rows in set (0.00 sec)

mysql> SHOW WARNINGS;
Empty set (0.00 sec)
```

最后用普通连接：

```text
mysql> SET GLOBAL local_infile = OFF;
Query OK, 0 rows affected (0.00 sec)
mysql> SHOW VARIABLES LIKE 'local_infile';
+---------------+-------+
| Variable_name | Value |
+---------------+-------+
| local_infile  | OFF   |
+---------------+-------+
1 row in set (0.00 sec)
mysql> DROP DATABASE demo;
```

思路：服务器和客户端两边临时允许 LOCAL；导入后检查数据和 warnings；用完立即关闭。
