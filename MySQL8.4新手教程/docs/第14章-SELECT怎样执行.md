# 第 14 章 SELECT 是怎样执行的

> 所属部分：第四部分 查询基础　·　预计用时：60 分钟（阅读 40 分钟 + 动手 20 分钟）

## 这一章学什么

SELECT 看起来是「从左往右读」：先写 SELECT，再写 FROM、WHERE、ORDER BY。但 MySQL 理解它时，先从 FROM 取得表，再按 WHERE 筛选，之后才计算 SELECT。这就是为什么列别名能在 ORDER BY 里使用，却不能在 WHERE 里使用。

学完这一章，你能做到：

- 说清楚 SELECT 的书写顺序和逻辑执行顺序。
- 明确选择需要的列，并控制结果列的顺序。
- 写计算列和列别名，知道别名在 WHERE、ORDER BY 中什么时候可用。
- 用 DISTINCT 去重，知道多列 DISTINCT 去重的是列的组合。
- 说清楚为什么程序和正式报表里不应该写 `SELECT *`。

本章有三个新概念：SELECT 的逻辑执行顺序、计算列与别名、DISTINCT 去重。

## 开始之前

- 完成第 10–13 章，shop 示例库是初始状态。
- 本章只查询数据，不修改数据。
- WHERE 的各种条件放在第 15 章，ORDER BY 和 LIMIT 的完整用法放在第 16 章。本章只用最简单的条件、排序和前几行来说明 SELECT 的过程。

本章输出都在 MySQL 8.4.13 上实测。

---

## 14.1 SELECT 决定结果长什么样

### 原理

**SELECT 后面写哪些列，结果就有哪几列；按什么顺序写，结果就按什么顺序显示。**

![SELECT 后写 name、code、stock、price，结果也按这个顺序显示，不受表里原始列顺序影响](images/ch14-01-SELECT结果的形状.png)

*图 14-1　SELECT 决定结果列和顺序（示意图）*

基本格式：

```sql
SELECT 列1, 列2, 列3
FROM 表名;
```

### 小例子：明确选择产品的 5 列

```text
mysql> SELECT id, code, name, price, stock
    -> FROM product
    -> LIMIT 5;
+----+----------+------------------------+-----------+-------+
| id | code     | name                   | price     | stock |
+----+----------+------------------------+-----------+-------+
|  1 | HOST-P50 | 便携彩超主机 P50       | 168000.00 |     5 |
|  2 | HOST-T80 | 台式彩超主机 T80       | 398000.00 |     2 |
|  3 | HOST-V30 | 兽用彩超主机 V30       |  88000.00 |     3 |
|  4 | HOST-B10 | 黑白超主机 B10         |  35000.00 |     0 |
|  5 | PRB-C5-2 | 凸阵探头 C5-2          |  12800.00 |    20 |
+----+----------+------------------------+-----------+-------+
5 rows in set (0.00 sec)
```

`LIMIT 5` 暂时理解为「最多返回 5 行」，第 16 章讲完整用法。

改变 SELECT 的列顺序：

```text
mysql> SELECT name, code, stock, price FROM product LIMIT 3;
+------------------------+----------+-------+-----------+
| name                   | code     | stock | price     |
+------------------------+----------+-------+-----------+
| 便携彩超主机 P50       | HOST-P50 |     5 | 168000.00 |
| 台式彩超主机 T80       | HOST-T80 |     2 | 398000.00 |
| 兽用彩超主机 V30       | HOST-V30 |     3 |  88000.00 |
+------------------------+----------+-------+-----------+
3 rows in set (0.00 sec)
```

product 表里的物理顺序是 id、code、name、category_id、price……，但结果按 SELECT 写的 name、code、stock、price 显示。

**看到什么算做对**：结果第 1 列是 name，第 2 列是 code；id、category_id 等没写的列不出现。

### SELECT 不一定需要 FROM

只计算一个表达式、查看函数时，不需要从表里取数据：

```text
mysql> SELECT 1 + 1 AS answer,
    ->        VERSION() AS server_version,
    ->        'MySQL 8.4' AS course;
+--------+----------------+-----------+
| answer | server_version | course    |
+--------+----------------+-----------+
|      2 | 8.4.13         | MySQL 8.4 |
+--------+----------------+-----------+
1 row in set (0.00 sec)
```

这条 SELECT 自己产生一行结果：一个计算值、一个函数值、一个固定文字。

---

## 14.2 书写顺序和逻辑执行顺序

### 原理

SQL 的语法规定必须先写 SELECT，但理解一条查询时，要按另一套顺序：

![左边是 SELECT、FROM、WHERE、ORDER BY、LIMIT 的书写顺序；右边是 FROM、WHERE、SELECT、DISTINCT、ORDER BY、LIMIT 的逻辑执行顺序](images/ch14-02-书写顺序和逻辑顺序.png)

*图 14-2　书写顺序和逻辑执行顺序*

本章只涉及的完整顺序：

| 逻辑阶段 | 做什么 | 例子 |
|---:|---|---|
| 1 FROM | 取得数据来源 | product 表的 15 行、8 列 |
| 2 WHERE | 筛选行 | 只留下库存金额超过 10 万的产品 |
| 3 SELECT | 选择列、计算表达式、产生别名 | 只输出 id、name、inventory_amount |
| 4 DISTINCT | 去掉 SELECT 结果里的重复行 | 分类编号从 15 行变成 3 行 |
| 5 ORDER BY | 排序 | 库存金额从大到小 |
| 6 LIMIT | 截取前几行 | 只返回前 5 行 |

![FROM 取 15 行，WHERE 留 7 行，SELECT 留 3 列，ORDER BY 排序，LIMIT 留 5 行](images/ch14-03-一条查询怎样变小.png)

*图 14-3　一条查询从整张表变成最终结果（示意图）*

注意，这是帮助理解语义的**逻辑顺序**。MySQL 优化器实际执行时可能先走索引、改变读取方法，但最终结果必须和逻辑顺序相同。第 31 章用 EXPLAIN 看实际执行计划。

### 小例子：库存金额超过 10 万，按金额降序

```text
mysql> SELECT id, name, price * stock AS inventory_amount
    -> FROM product
    -> WHERE price * stock > 100000
    -> ORDER BY inventory_amount DESC;
+----+------------------------+------------------+
| id | name                   | inventory_amount |
+----+------------------------+------------------+
|  1 | 便携彩超主机 P50       |        840000.00 |
|  2 | 台式彩超主机 T80       |        796000.00 |
|  3 | 兽用彩超主机 V30       |        264000.00 |
|  5 | 凸阵探头 C5-2          |        256000.00 |
|  6 | 线阵探头 L12-4         |        187200.00 |
|  8 | 腔内探头 E8-4          |        113600.00 |
|  7 | 相控阵探头 P4-2        |        113400.00 |
+----+------------------------+------------------+
7 rows in set (0.00 sec)
```

按逻辑顺序读：

1. FROM product：取得 15 个产品。
2. WHERE：逐行计算 `price * stock`，留下大于 100000 的 7 行。
3. SELECT：输出 id、name，再计算同一个表达式，给它别名 inventory_amount。
4. ORDER BY：此时别名已经存在，按它从大到小（DESC）排序。

---

## 14.3 计算列和列别名

### 计算列是什么

SELECT 不只能取原来的列，也能用列做计算：

```text
mysql> SELECT id, name, price, stock,
    ->        price * stock AS inventory_amount
    -> FROM product
    -> WHERE id <= 5;
+----+------------------------+-----------+-------+------------------+
| id | name                   | price     | stock | inventory_amount |
+----+------------------------+-----------+-------+------------------+
|  1 | 便携彩超主机 P50       | 168000.00 |     5 |        840000.00 |
|  2 | 台式彩超主机 T80       | 398000.00 |     2 |        796000.00 |
|  3 | 兽用彩超主机 V30       |  88000.00 |     3 |        264000.00 |
|  4 | 黑白超主机 B10         |  35000.00 |     0 |             0.00 |
|  5 | 凸阵探头 C5-2          |  12800.00 |    20 |        256000.00 |
+----+------------------------+-----------+-------+------------------+
5 rows in set (0.00 sec)
```

![price 和 stock 来自表，price乘stock 在查询时临时计算成 inventory_amount，不会写进 product 表](images/ch14-04-计算列不是表里的列.png)

*图 14-4　计算列只存在于查询结果中（示意图）*

`AS inventory_amount` 给表达式结果起一个**列别名（column alias）**。AS 可以省略，但写上更清楚：

```sql
price * stock AS inventory_amount
```

计算列不会写回表：`DESC product;` 里没有 inventory_amount，执行 SELECT 后 product 也没有改变。

**什么时候不该把计算结果真的存成一列**：库存金额等于单价 × 库存，两个原值变了就能重新算。存一份 inventory_amount 容易忘记同步更新，产生不一致。只有计算特别慢、业务明确需要快照时才考虑存（例如订单明细保存下单时的 price）。

### 别名为什么不能在 WHERE 里使用

```text
mysql> SELECT id, name, price * stock AS inventory_amount
    -> FROM product
    -> WHERE inventory_amount > 100000;
ERROR 1054 (42S22): Unknown column 'inventory_amount' in 'where clause'
```

![WHERE 在 SELECT 之前执行，看不到 inventory_amount；ORDER BY 在 SELECT 之后执行，能使用别名](images/ch14-05-别名何时存在.png)

*图 14-5　列别名什么时候存在*

WHERE 执行时，SELECT 还没计算，inventory_amount 这个名字还不存在。正确写法是在 WHERE 里重复表达式：

```sql
WHERE price * stock > 100000
```

ORDER BY 在 SELECT 后面，别名已经产生，所以可以：

```sql
ORDER BY inventory_amount DESC
```

### 同一个 SELECT 列表也不能引用刚起的别名

```text
mysql> SELECT id, name,
    ->        price * stock AS inventory_amount,
    ->        inventory_amount * 1.13 AS tax_amount
    -> FROM product LIMIT 1;
ERROR 1054 (42S22): Unknown column 'inventory_amount' in 'field list'
```

SELECT 列表里的表达式处在同一个阶段，后一项也看不到前一项刚起的别名。可以重复写表达式：

```sql
(price * stock) * 1.13 AS tax_amount
```

复杂表达式不想重复时，第 23 章用子查询、第 24 章用 CTE 先算一层，再在外层引用。

---

## 14.4 DISTINCT 去掉重复行

### 一列去重

product 有 15 行，直接查询 category_id 会看到很多重复值：

```text
mysql> SELECT category_id FROM product ORDER BY category_id;
+-------------+
| category_id |
+-------------+
|           1 |
|           1 |
|           1 |
|           1 |
|           2 |
|           2 |
|           2 |
|           2 |
|           2 |
|           3 |
|           3 |
|           3 |
|           3 |
|           3 |
|           3 |
+-------------+
15 rows in set (0.00 sec)
```

加 DISTINCT：

```text
mysql> SELECT DISTINCT category_id
    -> FROM product
    -> ORDER BY category_id;
+-------------+
| category_id |
+-------------+
|           1 |
|           2 |
|           3 |
+-------------+
3 rows in set (0.00 sec)
```

**DISTINCT 在 SELECT 结果形成后，把内容完全相同的重复行合成一行。**

### 多列 DISTINCT：按组合去重

![只选 category_id 时去重得到 1、2、3；同时选 category_id 和 is_active 时按两列组合去重，得到 4 种组合](images/ch14-06-DISTINCT去重.png)

*图 14-6　DISTINCT 一列和多列的区别（实测）*

```text
mysql> SELECT DISTINCT category_id, is_active
    -> FROM product
    -> ORDER BY category_id, is_active;
+-------------+-----------+
| category_id | is_active |
+-------------+-----------+
|           1 |         0 |
|           1 |         1 |
|           2 |         1 |
|           3 |         1 |
+-------------+-----------+
4 rows in set (0.00 sec)
```

主机分类（category_id=1）有在售和停售两种，所以出现 `(1,0)`、`(1,1)` 两行。其他分类只有在售。

DISTINCT 作用于**SELECT 后的整行**，不是只作用于紧跟它的第一列。下面的括号写法结果完全相同：

```sql
SELECT DISTINCT(category_id), is_active FROM product;
```

括号会让人误以为只去重 category_id，因此不要这样写。把 DISTINCT 当作 SELECT 的修饰词：

```sql
SELECT DISTINCT category_id, is_active
```

### DISTINCT 什么时候不该用

- 查询本来不应该重复，却靠 DISTINCT 把重复藏起来。这通常是 JOIN 条件写错（第 21 章）。
- 只想知道每组有几行、求合计。应该用 GROUP BY（第 20 章）。
- 数据量很大、列很多。去重需要比较和排序/哈希，会消耗资源；先确认业务确实需要。

---

## 14.5 DISTINCT 和 ORDER BY 的限制

用了 DISTINCT 后，排序表达式必须出现在 SELECT 结果中：

![SELECT DISTINCT 只返回 category_id，却想按 price 排序，MySQL 不知道同一分类的多个价格选哪个，报 ERROR 3065](images/ch14-07-DISTINCT和ORDER限制.png)

*图 14-7　DISTINCT 后不能按结果外的列排序（实测）*

```text
mysql> SELECT DISTINCT category_id
    -> FROM product
    -> ORDER BY price;
ERROR 3065 (HY000): Expression #1 of ORDER BY clause is not in SELECT list, references column 'shop.product.price' which is not in SELECT list; this is incompatible with DISTINCT
```

原因：去重后每个 category_id 只有一行，但分类 1 原来有 4 个不同价格，MySQL 不知道该拿哪个价格决定分类 1 的位置。

正确写法要看业务目的：

- 只按分类编号排：`ORDER BY category_id`。
- 要按每类最低价排：先 `GROUP BY category_id` 并计算 `MIN(price)`（第 19、20 章）。
- 把 price 也放进 SELECT 会按 `(category_id, price)` 组合去重，不再是每类一行。

---

## 14.6 为什么程序里不要 SELECT 星号

`SELECT *` 表示当前表的所有列。临时查看数据很方便，但不适合写进程序、接口和正式报表。

![SELECT星号把customer七列全传回；明确写id、name、city只返回页面需要的三列，结果稳定且不带手机号](images/ch14-08-为什么不用SELECT星号.png)

*图 14-8　SELECT 星号和明确列名的区别（示意图）*

### 实测对比

```text
mysql> SELECT * FROM customer WHERE id = 10\G
*************************** 1. row ***************************
        id: 10
      name: 济南市立医院
      type: 1
      city: 济南
   contact: NULL
     phone: NULL
created_at: 2027-01-01 18:31:00
1 row in set (0.00 sec)

mysql> SELECT id, name, city FROM customer WHERE id = 10;
+----+--------------------+--------+
| id | name               | city   |
+----+--------------------+--------+
| 10 | 济南市立医院       | 济南   |
+----+--------------------+--------+
1 row in set (0.00 sec)
```

第二条只需要页面显示的 3 列。

### SELECT 星号的具体问题

| 问题 | 机制 |
|---|---|
| 多传数据 | 表有 30 列，页面只用 3 列，服务器仍读取并通过网络传 30 列 |
| 结果不稳定 | 后来 ALTER TABLE 新增一列，程序突然收到多一列；按列位置读取的旧代码可能出错 |
| 无意泄露 | 页面只显示客户名，却把手机号、内部备注、密码散列等也取回应用程序 |
| 妨碍覆盖索引 | 只查少数列可能直接从索引返回；星号通常还要回表读全部数据（第 30 章） |
| 意图不清 | 看 SQL 不知道页面真正需要哪些字段 |

**什么时候可以用 SELECT 星号**：在 mysql/DBeaver 里临时查看一张小表，或者本书为了展示一行全部内容。正式 SQL 明确列名。

---

## ⚠ 常见问题

### WHERE 里使用列别名，报 ERROR 1054

**现象**：

```text
ERROR 1054 (42S22): Unknown column 'inventory_amount' in 'where clause'
```

**原因**：WHERE 在 SELECT 之前执行，别名要到 SELECT 阶段才产生。

**处理步骤**：

1. 把 WHERE 里的别名换回原表达式：`WHERE price * stock > 100000`。
2. ORDER BY 仍可以使用 `ORDER BY inventory_amount`。
3. 表达式特别复杂时，用子查询或 CTE 先计算（第 23、24 章）。

**怎样算处理好**：查询成功；WHERE 筛选结果正确；ORDER BY 可以使用别名。

**怎样预防**：按图 14-2 记逻辑顺序：FROM → WHERE → SELECT → ORDER BY。

### DISTINCT 以后行数仍然很多

**现象**：本来想把 category_id 去重，写了 `SELECT DISTINCT category_id, name FROM product;`，结果仍有 15 行。

**原因**：DISTINCT 对 `(category_id, name)` 整行组合去重。每个产品 name 不同，所以 15 个组合都不同。

**处理步骤**：

1. 只想要分类编号，就只选 `DISTINCT category_id`。
2. 想每个分类同时显示名称，需要 JOIN category 表（第 21 章），因为分类名称在 category 表里。
3. 想每类任选一个产品名，先明确选哪个（最小、最大、第一名），再用聚合或窗口函数。

**怎样算处理好**：结果行数和要找的唯一组合数量一致。

**怎样预防**：使用 DISTINCT 前先写出一句话：「我要对哪几个列的组合去重」。

### LIMIT 5 每次都以为是 id 最小的 5 行

**现象**：`SELECT … FROM product LIMIT 5` 目前看起来总是 id 1–5，于是程序依赖这个顺序；换环境或加索引后结果变了。

**原因**：没有 ORDER BY，关系型数据库不保证行的返回顺序。现在按 id 出现只是当前执行计划碰巧如此。

**处理步骤**：明确顺序，例如：`ORDER BY id LIMIT 5`；要最贵的 5 个则 `ORDER BY price DESC LIMIT 5`。

**怎样算处理好**：SQL 里有明确的 ORDER BY，多次运行结果顺序稳定。

**怎样预防**：凡是「前 N 条」「第一页」「第一名」，都必须同时写 ORDER BY（第 16 章）。

### 程序用了 SELECT 星号，新增列后出错

**现象**：表加一列后，接口映射失败、导出列错位，或页面无意收到新列。

**原因**：程序依赖 `SELECT *` 的列数量或位置；表结构一变，查询结果也跟着变。

**处理步骤**：把星号改成程序实际需要的明确列名；数据读取按列名映射，不按位置猜。

**怎样算处理好**：以后给表增加无关列，旧功能的查询结果形状不变。

**怎样预防**：正式 SQL 禁止 `SELECT *`；代码审查时检查。

---

## 🎯 动手练习

### 练习 1：查询库存金额最高的三个产品

查询库存金额（price × stock）至少 20 万的产品，结果只显示：id、name、inventory_amount。按库存金额从大到小，只取前 3 行。

要求：

- SELECT 里给计算结果起别名 `inventory_amount`。
- WHERE 不能使用这个别名。
- ORDER BY 要使用这个别名。

**验收标准**：结果依次是便携彩超主机 P50、台式彩超主机 T80、兽用彩超主机 V30；金额分别是 840000、796000、264000。

### 练习 2：查出订单里出现过哪些状态

用 DISTINCT 查询 orders 表实际出现过的 status，给结果列起别名 `order_status`，按状态码从大到小排序。

**验收标准**：结果只有 5 行，依次是 4、3、2、1、0；ORDER BY 使用别名。

卡住了看文末参考答案。

---

## 📌 一句话总结

按 FROM → WHERE → SELECT → DISTINCT → ORDER BY → LIMIT 理解查询；别名在 WHERE 里还不存在；正式 SQL 明确列名。

---

## 和 SQL Server 不同的地方

| 项目 | SQL Server | MySQL 8.4 | 要注意什么 |
|---|---|---|---|
| 取前 N 行 | `SELECT TOP (5) … FROM … ORDER BY …` | `SELECT … FROM … ORDER BY … LIMIT 5` | SQL Server 的 TOP 写在 SELECT 后，MySQL 的 LIMIT 写在最后 |
| 无 FROM 的 SELECT | `SELECT 1 + 1;` | 相同 | Oracle 等数据库需要 FROM dual，但这两者不用 |
| 列别名 | `AS inventory_amount` | 相同 | 两边 WHERE 都不能使用 SELECT 别名，ORDER BY 可以 |
| 带空格的别名 | `[库存 金额]` 或双引号 | 反引号 `` `库存 金额` ``；也允许单引号作为输出别名但不推荐 | 统一用不带空格的英文别名最省事 |
| DISTINCT | `SELECT DISTINCT a, b` | 相同 | 都对结果中的整行组合去重 |
| DISTINCT 后排序 | ORDER BY 表达式必须在 SELECT 列表里 | 相同（MySQL 报 ERROR 3065） | |
| 字符串连接 | `+` 或 `CONCAT` | 只能用 `CONCAT`；`+` 会按数字相加 | 第 17 章 |
| SELECT 星号 | 不建议用于正式程序 | 同样不建议 | 原因相同 |

---

## 下一章

WHERE 条件的完整写法：比较、AND/OR 优先级、IN、BETWEEN、LIKE，以及最容易出错的 NULL 三值逻辑和 NOT IN 陷阱。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

```text
mysql> SELECT id, name, price * stock AS inventory_amount
    -> FROM product
    -> WHERE price * stock >= 200000
    -> ORDER BY inventory_amount DESC
    -> LIMIT 3;
+----+------------------------+------------------+
| id | name                   | inventory_amount |
+----+------------------------+------------------+
|  1 | 便携彩超主机 P50       |        840000.00 |
|  2 | 台式彩超主机 T80       |        796000.00 |
|  3 | 兽用彩超主机 V30       |        264000.00 |
+----+------------------------+------------------+
3 rows in set (0.00 sec)
```

思路：WHERE 执行时别名还不存在，所以重复 `price * stock`；ORDER BY 执行时别名已经产生，可以写 inventory_amount；最后 LIMIT 3。

### 练习 2

```text
mysql> SELECT DISTINCT status AS order_status
    -> FROM orders
    -> ORDER BY order_status DESC;
+--------------+
| order_status |
+--------------+
|            4 |
|            3 |
|            2 |
|            1 |
|            0 |
+--------------+
5 rows in set (0.00 sec)
```

思路：先 SELECT 产生别名 order_status，DISTINCT 把 30 张订单里的重复状态去掉，ORDER BY 再使用别名倒序排列。
