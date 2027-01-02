# 第 9 章 数据类型（二）：日期时间、布尔、JSON

> 所属部分：第二部分 数据库和表　·　预计用时：55 分钟（阅读 35 分钟 + 动手 20 分钟）

## 这一章学什么

几乎每张业务表都有时间：下单时间、创建时间、修改时间、发货日期。这一章讲清楚日期时间类型怎样选，以及怎样让「创建时间」「修改时间」自动填写。后半章认识三个常在老系统和网上例子里见到的类型：BOOL、ENUM、JSON，知道它们的真实面目和什么时候不该用。

学完这一章，你能做到：

- 在 DATE、DATETIME、TIMESTAMP 之间做出选择，说清楚 DATETIME 和 TIMESTAMP 在时区和范围上的区别。
- 用 `DEFAULT CURRENT_TIMESTAMP` 和 `ON UPDATE CURRENT_TIMESTAMP` 让时间列自动填写。
- 知道 BOOL 其实是 TINYINT(1)，写条件时避开 `= TRUE` 的陷阱。
- 知道 ENUM 为什么慎用、JSON 适合存什么。

本章有三个新概念：日期时间类型、时间列的自动填写、JSON 类型。

## 开始之前

- 完成第 8 章。
- 本章的例子建一个临时的 `demo` 库，最后删掉。`UPDATE 表 SET 列 = 值 WHERE …` 是修改数据（第 12 章），这里只用来演示修改时间的自动更新。

本章输出都在 MySQL 8.4.13 上实测，服务器时区是北京时间（和你的电脑一样）。

---

## 9.1 日期和时间类型

### 原理

![DATE 存日期；TIME 存时间；DATETIME 存日期加时间，1000 到 9999 年；TIMESTAMP 按 UTC 存，只到 2038 年；YEAR 存年份](images/ch09-01-日期时间类型.png)

*图 9-1　日期和时间类型*

日期时间类型存的不是文字，而是 MySQL 能计算的时间值：能比较先后、能加减天数、能按月统计（第 18 章）。所以**不要把日期存成 VARCHAR**，否则 `'2026-9-5'` 和 `'2026-10-01'` 按文字比较，前者反而更大。

写法统一用「年-月-日 时:分:秒」。

### 小例子：存一行日期时间，再试几个错误的值

```text
mysql> CREATE TABLE d (d DATE, t TIME, dt DATETIME, ts TIMESTAMP);
Query OK, 0 rows affected (0.04 sec)

mysql> INSERT INTO d VALUES ('2026-12-01', '14:30:00', '2026-12-01 14:30:00', '2026-12-01 14:30:00');
Query OK, 1 row affected (0.01 sec)

mysql> INSERT INTO d (d) VALUES ('2026-02-30');
ERROR 1292 (22007): Incorrect date value: '2026-02-30' for column 'd' at row 1
mysql> INSERT INTO d (d) VALUES ('0000-00-00');
ERROR 1292 (22007): Incorrect date value: '0000-00-00' for column 'd' at row 1
```

| 插入 | 结果 |
|---|---|
| 四种类型各存一个值 | 成功 |
| `'2026-02-30'` | ERROR 1292：2 月没有 30 号 |
| `'0000-00-00'` | ERROR 1292：老系统常用全零表示「没有日期」，8.4 默认不允许，没有日期就存 `NULL` |

**看到什么算做对**：第一条成功，后两条都是 ERROR 1292。

### 改一处试试：不标准的写法

```text
mysql> INSERT INTO d (dt) VALUES ('2026/12/1 9:5');
Query OK, 1 row affected, 1 warning (0.01 sec)

mysql> SHOW WARNINGS;
+---------+------+----------------------------------------------------------------------------------------------------------------+
| Level   | Code | Message                                                                                                        |
+---------+------+----------------------------------------------------------------------------------------------------------------+
| Warning | 4095 | Delimiter '/' in position 4 in datetime value '2026/12/1 9:5' at row 1 is deprecated. Prefer the standard '-'. |
+---------+------+----------------------------------------------------------------------------------------------------------------+
```

能存进去（存成 `2026-12-01 09:05:00`），但有警告 4095：用 `/` 分隔的写法已不推荐，以后的版本可能不再支持。程序里统一用 `-` 和两位数。

---

## 9.2 DATETIME 和 TIMESTAMP 的区别

### 原理

两者都存「日期 + 时间」，区别在于怎样对待时区：

![DATETIME 原样存，换时区显示不变；TIMESTAMP 换成 UTC 存，换时区显示会变](images/ch09-02-DATETIME和TIMESTAMP.png)

*图 9-2　DATETIME 和 TIMESTAMP 怎样对待时区（实测）*

| | DATETIME | TIMESTAMP |
|---|---|---|
| 怎样存 | 写进去什么就存什么 | 按当前时区换算成 UTC（世界标准时间）存 |
| 怎样显示 | 原样 | 按当前连接的时区换算回来 |
| 范围 | 1000–9999 年 | 1970–**2038-01-19** |
| 占空间 | 5 字节 | 4 字节 |

**时区（time_zone）是每个连接可以自己设置的，默认 `SYSTEM`，也就是跟服务器的操作系统一样。**

### 小例子 1：切换时区，看两列的变化

```text
mysql> SELECT @@time_zone, @@system_time_zone;
+-------------+--------------------+
| @@time_zone | @@system_time_zone |
+-------------+--------------------+
| SYSTEM      | CST                |
+-------------+--------------------+

mysql> SET time_zone = '+00:00';
Query OK, 0 rows affected (0.00 sec)

mysql> SELECT dt, ts FROM d WHERE d = '2026-12-01';
+---------------------+---------------------+
| dt                  | ts                  |
+---------------------+---------------------+
| 2026-12-01 14:30:00 | 2026-12-01 06:30:00 |
+---------------------+---------------------+

mysql> SET time_zone = SYSTEM;
Query OK, 0 rows affected (0.00 sec)

mysql> SELECT dt, ts FROM d WHERE d = '2026-12-01';
+---------------------+---------------------+
| dt                  | ts                  |
+---------------------+---------------------+
| 2026-12-01 14:30:00 | 2026-12-01 14:30:00 |
+---------------------+---------------------+
```

| 步骤 | dt（DATETIME） | ts（TIMESTAMP） |
|---|---|---|
| 服务器时区 CST（中国标准时间，北京时间） | 14:30 | 14:30 |
| 把本连接的时区改成 UTC（`+00:00`） | 14:30，不变 | **06:30**，减了 8 小时 |
| 改回 `SYSTEM` | 14:30 | 14:30 |

`SET time_zone` 只影响当前连接，不影响别人。

**看到什么算做对**：时区改成 `+00:00` 后，只有 ts 变了。

### 小例子 2：TIMESTAMP 存不了 2039 年

![TIMESTAMP 到 2038-01-19 为止，DATETIME 到 9999 年；插入 2039 年 TIMESTAMP 报错，DATETIME 成功](images/ch09-03-TIMESTAMP的上限.png)

*图 9-3　TIMESTAMP 的范围只到 2038 年（实测）*

```text
mysql> INSERT INTO d (ts) VALUES ('2039-01-01 00:00:00');
ERROR 1292 (22007): Incorrect datetime value: '2039-01-01 00:00:00' for column 'ts' at row 1
mysql> INSERT INTO d (dt) VALUES ('2039-01-01 00:00:00');
Query OK, 1 row affected (0.01 sec)
```

TIMESTAMP 内部存的是「从 1970 年开始过了多少秒」，用 4 字节只能数到 2038 年 1 月 19 日。

### 怎样选

![只要日期用 DATE；到时分秒的一般用 DATETIME；要跨时区换算且不超过 2038 年才用 TIMESTAMP](images/ch09-04-时间用什么类型.png)

*图 9-4　时间用什么类型*

**本书统一用 DATETIME**：服务器和用户都在中国，只用北京时间，存进去什么就是什么，也没有 2038 年的问题。

**什么时候不该用 DATETIME**：系统的用户分布在多个时区（例如海外分公司也在用），同一个时刻要按各地时间显示时，TIMESTAMP 的自动换算才有用。

---

## 9.3 让创建时间和修改时间自动填写

### 原理

大多数业务表都有两列：这一行什么时候建的（`created_at`）、最后一次什么时候改的（`updated_at`）。让程序每次自己填既麻烦又容易漏，MySQL 可以自动填：

| 写法 | 作用 |
|---|---|
| `DEFAULT CURRENT_TIMESTAMP` | 插入时这一列没给值，就填当前时间 |
| `ON UPDATE CURRENT_TIMESTAMP` | 这一行的任何一列被修改时，自动改成当前时间 |

`CURRENT_TIMESTAMP` 就是当前时间，和 `NOW()` 一样。虽然名字里有 TIMESTAMP，用在 DATETIME 列上完全没问题。

### 小例子

![插入时两个时间都是 16:44:40；2 秒后修改内容，created_at 不变，updated_at 变成 16:44:43](images/ch09-05-创建时间和修改时间.png)

*图 9-5　创建时间和修改时间自动填写（实测）*

```text
mysql> CREATE TABLE note (
    ->   id INT PRIMARY KEY,
    ->   content VARCHAR(50),
    ->   created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    ->   updated_at DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
    -> );
Query OK, 0 rows affected (0.04 sec)

mysql> INSERT INTO note (id, content) VALUES (1, '第一版');
Query OK, 1 row affected (0.01 sec)

mysql> SELECT * FROM note;
+----+-----------+---------------------+---------------------+
| id | content   | created_at          | updated_at          |
+----+-----------+---------------------+---------------------+
|  1 | 第一版    | 2027-01-01 16:44:40 | 2027-01-01 16:44:40 |
+----+-----------+---------------------+---------------------+

mysql> SELECT SLEEP(2);
+----------+
| SLEEP(2) |
+----------+
|        0 |
+----------+
1 row in set (2.00 sec)

mysql> UPDATE note SET content = '第二版' WHERE id = 1;
Query OK, 1 row affected (0.01 sec)
Rows matched: 1  Changed: 1  Warnings: 0

mysql> SELECT * FROM note;
+----+-----------+---------------------+---------------------+
| id | content   | created_at          | updated_at          |
+----+-----------+---------------------+---------------------+
|  1 | 第二版    | 2027-01-01 16:44:40 | 2027-01-01 16:44:43 |
+----+-----------+---------------------+---------------------+
```

| 步骤 | 说明 |
|---|---|
| `INSERT` 只给了 id 和 content | 两个时间列都自动填了当前时间 |
| `SELECT SLEEP(2);` | 等 2 秒，好看出时间的变化 |
| `UPDATE` 改了 content | `updated_at` 自动变成修改时的时间，`created_at` 不变 |

**看到什么算做对**：修改后 `updated_at` 比 `created_at` 晚几秒。

**改一处试试**：如果 `UPDATE` 改成的值和原来一样，MySQL 会显示 `Changed: 0`，这一行实际没有变，`updated_at` 也不会更新（实测，练习 2 的表上再执行一次同样的 UPDATE）：

```text
mysql> UPDATE orders_test SET need_invoice = 1 WHERE id = 1;
Query OK, 0 rows affected (0.00 sec)
Rows matched: 1  Changed: 0  Warnings: 0
```

`Rows matched: 1` 是找到了 1 行，`Changed: 0` 是实际改了 0 行。

### 更精确的时间

```text
mysql> SELECT NOW(), NOW(3), CURDATE(), CURTIME();
+---------------------+-------------------------+------------+-----------+
| NOW()               | NOW(3)                  | CURDATE()  | CURTIME() |
+---------------------+-------------------------+------------+-----------+
| 2027-01-01 16:44:44 | 2027-01-01 16:44:44.107 | 2027-01-01 | 16:44:44  |
+---------------------+-------------------------+------------+-----------+
```

| 函数 | 返回 |
|---|---|
| `NOW()` | 当前日期时间，到秒 |
| `NOW(3)` | 到毫秒（小数点后 3 位） |
| `CURDATE()` | 今天的日期 |
| `CURTIME()` | 现在的时间 |

需要存毫秒时，列也要写成 `DATETIME(3)`。一般的业务表到秒就够了。

---

## 9.4 BOOL：其实是 TINYINT(1)

### 原理

MySQL 没有真正的布尔类型。**写 `BOOL` 或 `BOOLEAN`，MySQL 建出来的是 `TINYINT(1)`；`TRUE` 就是 1，`FALSE` 就是 0。**

![BOOL 建出来是 tinyint(1)；TRUE 存 1，FALSE 存 0，5 也能存；值为 5 时 = TRUE 不成立](images/ch09-06-BOOL其实是TINYINT.png)

*图 9-6　BOOL 其实是 TINYINT(1)（实测）*

### 小例子

```text
mysql> CREATE TABLE b (is_active BOOL);
mysql> SHOW CREATE TABLE b\G
*************************** 1. row ***************************
       Table: b
Create Table: CREATE TABLE `b` (
  `is_active` tinyint(1) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci

mysql> INSERT INTO b VALUES (TRUE), (FALSE), (5);
Query OK, 3 rows affected (0.01 sec)
Records: 3  Duplicates: 0  Warnings: 0

mysql> SELECT is_active, is_active = TRUE, IF(is_active, '是', '否') FROM b;
+-----------+------------------+-----------------------------+
| is_active | is_active = TRUE | IF(is_active, '是', '否')   |
+-----------+------------------+-----------------------------+
|         1 |                1 | 是                          |
|         0 |                0 | 否                          |
|         5 |                0 | 是                          |
+-----------+------------------+-----------------------------+
```

| 发现 | 说明 |
|---|---|
| `SHOW CREATE TABLE` 显示 `tinyint(1)` | BOOL 只是别名 |
| 5 也能存进去 | TINYINT 能存 -128～127，不会只限于 0 和 1 |
| 值是 5 时 `is_active = TRUE` 是 0 | 因为 TRUE 就是 1，5 不等于 1 |
| `IF(is_active, '是', '否')` 把 5 当成「是」 | 在条件里，非 0 的数都算「真」（`IF` 在第 17 章讲） |

**看到什么算做对**：第三行 `is_active = TRUE` 是 0。

所以写条件时用 `WHERE is_active = 1`（或者 `WHERE is_active`），并且保证程序只往这一列写 0 和 1。本书的列名用 `is_` 开头，例如 `is_active`，一看就知道是「是否」。

---

## 9.5 ENUM：为什么慎用

![ENUM 只能存列表里的值，插入列表外的值报错；排序按位置；新增一个值要改表结构](images/ch09-07-ENUM为什么慎用.png)

*图 9-7　ENUM 的限制（实测）*

**ENUM 类型规定这一列只能从一组固定的值里选一个。** 看起来很适合订单状态：

```text
mysql> CREATE TABLE e (status ENUM('新建', '已付款', '已发货'));
mysql> INSERT INTO e VALUES ('已付款'), ('新建');
Query OK, 2 rows affected (0.01 sec)
Records: 2  Duplicates: 0  Warnings: 0

mysql> INSERT INTO e VALUES ('已取消');
ERROR 1265 (01000): Data truncated for column 'status' at row 1
mysql> SELECT status, status + 0 FROM e ORDER BY status;
+-----------+------------+
| status    | status + 0 |
+-----------+------------+
| 新建      |          1 |
| 已付款    |          2 |
+-----------+------------+
```

| 现象 | 说明 |
|---|---|
| 插入列表里没有的「已取消」 | ERROR 1265 |
| `status + 0` 显示 1、2 | ENUM 内部存的是值在列表里的位置编号 |
| `ORDER BY status` | 按位置编号排，不是按文字排 |

问题在于：**业务上多一个状态（例如「已取消」），就要改表结构**（`ALTER TABLE`），大表改结构很慢；而且编号和文字混在一起，排序、比较容易出乎意料。

本书的做法：订单状态用 `TINYINT` 存状态码（0 新建、1 已付款、2 已发货、3 已完成），在查询里用 `CASE` 显示成文字（第 17 章）。状态很多、经常变、还要存说明时，单独建一张状态表（第 28 章）。

**什么时候可以用 ENUM**：值确定永远不会变的情况，比如「男/女/未知」。即使这样，用 TINYINT 或 CHAR(1) 也同样好用。

---

## 9.6 JSON：存结构不固定的数据

### 原理

**JSON 类型的列存的是一段 JSON 文本，MySQL 会检查格式是否正确，并能按路径取出其中的值。** JSON 是一种常见的数据格式，网页和程序之间传数据时经常用到，长这样：

```json
{"freq": "3.5MHz", "length": 1.2, "ports": ["USB", "LAN"]}
```

花括号里是「键: 值」，方括号是数组（一组值）。

![attrs->'$.freq' 取出带引号的 JSON；->> 取出普通文字；ports 后面加下标 0 取数组第一个；格式不对报 3140](images/ch09-08-JSON列.png)

*图 9-8　JSON 列的存取（实测）*

### 小例子

```text
mysql> CREATE TABLE j (id INT, attrs JSON);
mysql> INSERT INTO j VALUES (1, '{"freq": "3.5MHz", "length": 1.2, "ports": ["USB", "LAN"]}');
Query OK, 1 row affected (0.01 sec)

mysql> INSERT INTO j VALUES (2, '{freq: 3.5MHz}');
ERROR 3140 (22032): Invalid JSON text: "Missing a name for object member." at position 1 in value for column 'j.attrs'.
mysql> SELECT attrs->'$.freq', attrs->>'$.freq', attrs->>'$.length', attrs->>'$.ports[0]' FROM j;
+-----------------+------------------+--------------------+----------------------+
| attrs->'$.freq' | attrs->>'$.freq' | attrs->>'$.length' | attrs->>'$.ports[0]' |
+-----------------+------------------+--------------------+----------------------+
| "3.5MHz"        | 3.5MHz           | 1.2                | USB                  |
+-----------------+------------------+--------------------+----------------------+

mysql> SELECT id FROM j WHERE attrs->>'$.freq' = '3.5MHz';
+------+
| id   |
+------+
|    1 |
+------+
```

| 写法 | 意思 |
|---|---|
| `'$.freq'` | 路径：`$` 是整段 JSON，`.freq` 是其中的 freq |
| `->` | 取出的值还是 JSON，字符串带双引号 |
| `->>` | 取出的值变成普通文字，**平时用这个** |
| `'$.ports[0]'` | ports 数组的第 1 个元素（从 0 开始数） |
| 插入 `{freq: 3.5MHz}` | ERROR 3140：JSON 要求键名和字符串值都用双引号 |

**看到什么算做对**：`->>'$.freq'` 取出的是不带引号的 `3.5MHz`。

JSON 的键名建议用英文，路径里写起来最省事。

### 什么时候用、什么时候不该用

| 适合 | 不适合 |
|---|---|
| 不同种类的产品各有不同的技术参数，不值得每个参数建一列 | 经常按它查询、排序、统计的数据（例如价格、分类） |
| 从外部接口收到、原样保存备查的数据 | 要和别的表关联的数据（例如客户编号） |
| 很少改动的附加信息 | 要求每个值都符合规则（类型、范围、不能为空）的数据 |

本书的示例库不用 JSON 列。它是「补充手段」，不能代替正常的表设计（第 28 章）。

---

## ⚠ 常见问题

### 时间差了 8 小时

**现象**：程序写进去的时间是下午 2:30，在另一个程序或 DBeaver 里看到的是早上 6:30（或者反过来，差了 8 小时）。

**原因**：常见的有两种：

| 原因 | 说明 |
|---|---|
| 列是 TIMESTAMP，两个程序连接的时区不同 | TIMESTAMP 按连接的时区换算显示（9.2 节） |
| 程序本身按 UTC 生成时间（例如用了 C# 的 `DateTime.UtcNow`），写进 DATETIME 列 | DATETIME 原样存，存进去的就是 UTC 时间 |

**处理步骤**：

1. `SHOW CREATE TABLE 表名;` 看这一列是 DATETIME 还是 TIMESTAMP。
2. 在两个程序里分别执行 `SELECT @@time_zone, NOW();`，看时区和当前时间是否一致。
3. 是 TIMESTAMP 且时区不同：让程序都使用北京时间（连接后执行 `SET time_zone = '+08:00';`，或在连接字符串里设置）。
4. 是 DATETIME：检查写入的程序用的是本地时间还是 UTC 时间，统一成本地时间（C# 用 `DateTime.Now`）。

**怎样算处理好**：同一条数据在各个程序里显示的时间相同，和实际时间一致。

**怎样预防**：时间列统一用 DATETIME，所有程序统一写北京时间；或者统一写 UTC、显示时再换算，但全系统只能选一种。

### 老系统的数据里有 0000-00-00，导入时报错

**现象**：从 MySQL 5.x 的老系统导出的数据，导入 8.4 时报 `ERROR 1292 (22007): Incorrect date value: '0000-00-00'`。

**原因**：老系统用全零日期表示「没有日期」。8.4 默认的严格模式（`sql_mode` 里的 `NO_ZERO_DATE`、`NO_ZERO_IN_DATE`）不允许这样的日期。

**处理步骤**：

1. 在导出文件里把 `'0000-00-00'` 和 `'0000-00-00 00:00:00'` 替换成 `NULL`（列要允许 NULL）。
2. 再导入。

**怎样算处理好**：导入成功，原来全零的日期变成 `NULL`。

**怎样预防**：没有值就存 `NULL`，不要用特殊的日期代替。不要为了导入而关掉严格模式，那会让其他错误的数据也悄悄进来。

### BOOL 列用 = TRUE 查不出某些行

**现象**：`WHERE is_active = TRUE` 查出来的行数比预期少。

**原因**：有的程序往这一列写了 1 以外的非 0 值（例如 -1、2）。`TRUE` 就是 1，只匹配值为 1 的行（9.4 节）。

**处理步骤**：

1. `SELECT is_active, COUNT(*) FROM 表 GROUP BY is_active;` 看有哪些值（第 20 章讲 GROUP BY）。
2. 把非 0 值统一改成 1：`UPDATE 表 SET is_active = 1 WHERE is_active <> 0;`（第 12 章）。
3. 以后的条件写 `WHERE is_active = 1`。

**怎样算处理好**：这一列只有 0 和 1 两种值，查询结果正确。

**怎样预防**：程序里只写 0 和 1；可以加一个 CHECK 约束（第 26 章）：`CHECK (is_active IN (0, 1))`。

---

## 🎯 动手练习

### 练习 1：设计订单表的时间相关列

订单表需要记录：下单日期时间、约定的发货日期（只有日期）、这一行的创建时间、最后修改时间；还要记录「是否需要发票」。写出这 5 列的列名和完整类型（包括自动填写的部分）。

**验收标准**：下单时间和创建、修改时间用 DATETIME；发货日期用 DATE；创建时间和修改时间会自动填写；是否需要发票用 BOOL 或 TINYINT，列名以 is_ 或 has_ 开头。

### 练习 2：验证修改时间的自动更新

在 `demo` 库里按练习 1 建一张 `orders_test` 表（再加一个主键 `id INT PRIMARY KEY`），插入一行（只给 id 和下单时间），等 2 秒后把「是否需要发票」改成 1，查看结果。

**验收标准**：插入后创建时间和修改时间相同；修改后只有修改时间变了。

卡住了看文末参考答案。

---

## 📌 一句话总结

时间用 DATETIME（只要日期用 DATE），创建、修改时间让 MySQL 自动填；BOOL 就是 TINYINT(1)。

---

## 和 SQL Server 不同的地方

| 项目 | SQL Server | MySQL 8.4 | 要注意什么 |
|---|---|---|---|
| 日期时间类型 | `DATETIME`、`DATETIME2`、`DATE`、`TIME`、`DATETIMEOFFSET` | `DATETIME`、`DATE`、`TIME`、`TIMESTAMP` | MySQL 的 `DATETIME(3)` 相当于 `DATETIME2(3)` |
| 名为 TIMESTAMP 的类型 | `TIMESTAMP`（即 `ROWVERSION`）是行版本号，**不是时间** | `TIMESTAMP` 是真正的日期时间，按 UTC 存 | 同名不同物 |
| 当前时间 | `GETDATE()`、`SYSDATETIME()` | `NOW()`、`CURRENT_TIMESTAMP`、`NOW(3)` | |
| 修改时间自动更新 | 没有对应写法，要用触发器 | `ON UPDATE CURRENT_TIMESTAMP` | MySQL 更省事 |
| 布尔 | `BIT`（0、1、NULL） | `BOOL` 即 `TINYINT(1)`，能存 -128～127 | MySQL 的 BOOL 不限于 0 和 1 |
| 枚举 | 没有，用 CHECK 约束或外键 | `ENUM` | 慎用 |
| JSON | 没有专门类型（2025 版起有 `JSON` 类型），用 `NVARCHAR(MAX)` + `JSON_VALUE()` | `JSON` 类型，`->>` 取值 | `JSON_VALUE(col, '$.freq')` 对应 `col->>'$.freq'` |
| 空日期 | 可以存 `1900-01-01` 这样的默认值 | 8.4 不允许 `0000-00-00` | 没有值就存 NULL |

---

## 下一章

把学过的类型用起来：用 CREATE TABLE 建表，用 ALTER TABLE 改表，并运行脚本建好全书的示例库 shop。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

```sql
order_time   DATETIME,
ship_date    DATE,
created_at   DATETIME DEFAULT CURRENT_TIMESTAMP,
updated_at   DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
need_invoice BOOL
```

思路：下单时间要到时分秒，用 DATETIME；发货日期只要日期，用 DATE；创建、修改时间按 9.3 节的写法自动填。「是否需要发票」的列名也可以叫 `is_invoice` 或 `has_invoice`，本书示例库里叫 `need_invoice`，同样是「是否」的意思。

### 练习 2

```text
mysql> CREATE DATABASE IF NOT EXISTS demo;
mysql> USE demo;
mysql> CREATE TABLE orders_test (
    ->   id INT PRIMARY KEY,
    ->   order_time DATETIME,
    ->   ship_date DATE,
    ->   created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    ->   updated_at DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    ->   need_invoice BOOL
    -> );
Query OK, 0 rows affected (0.04 sec)

mysql> INSERT INTO orders_test (id, order_time) VALUES (1, '2026-12-01 14:30:00');
Query OK, 1 row affected (0.01 sec)

mysql> SELECT SLEEP(2);
mysql> UPDATE orders_test SET need_invoice = 1 WHERE id = 1;
Query OK, 1 row affected (0.01 sec)
Rows matched: 1  Changed: 1  Warnings: 0

mysql> SELECT * FROM orders_test\G
*************************** 1. row ***************************
          id: 1
  order_time: 2026-12-01 14:30:00
   ship_date: NULL
  created_at: 2027-01-01 16:47:33
  updated_at: 2027-01-01 16:47:35
need_invoice: 1
1 row in set (0.00 sec)

mysql> DROP DATABASE demo;
```

思路：只给了 id 和 order_time，`created_at`、`updated_at` 自动填当前时间，`ship_date`、`need_invoice` 没有默认值，是 NULL。修改后 `updated_at` 晚了 2 秒。你看到的时间和这里不同。
