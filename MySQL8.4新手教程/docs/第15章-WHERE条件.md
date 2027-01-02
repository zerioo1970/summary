# 第 15 章 WHERE 条件

> 所属部分：第四部分 查询基础　·　预计用时：70 分钟（阅读 45 分钟 + 动手 25 分钟）

## 这一章学什么

WHERE 决定哪些行能进入查询结果。条件写少了会多查数据，AND/OR 括号写错会查出完全不同的人，NULL 用等号比较则一行都查不出来。本章把这些高频问题一次讲清楚。

学完这一章，你能做到：

- 使用比较运算符、AND、OR、NOT，并用括号明确优先级。
- 用 IN、BETWEEN、LIKE 写列表、范围和模糊查找。
- 用 `IS NULL`、`IS NOT NULL` 正确判断没有值。
- 说清楚 NULL 的三值逻辑，以及 `NOT IN` 列表里有 NULL 为什么返回空结果。

本章有三个新概念：逻辑条件组合、LIKE 通配符、NULL 三值逻辑。

## 开始之前

- 完成第 14 章，知道 WHERE 在 SELECT 之前执行。
- shop 示例库保持初始数据。本章只查询，不修改。

本章输出都在 MySQL 8.4.13 上实测。

---

## 15.1 WHERE 怎样筛选行

### 原理

**MySQL 对 FROM 得到的每一行计算一次 WHERE 条件，只让结果为 TRUE 的行通过。**

![WHERE逐行计算条件，TRUE保留，FALSE和UNKNOWN丢弃](images/ch15-01-WHERE像筛子.png)

*图 15-1　WHERE 像逐行工作的筛子（示意图）*

基本格式：

```sql
SELECT 列名
FROM 表名
WHERE 条件;
```

### 比较运算符

![等于、不等于、大于、大于等于、小于、小于等于的写法和例子](images/ch15-02-比较运算符.png)

*图 15-2　比较运算符*

```text
mysql> SELECT id, code, name, price
    -> FROM product
    -> WHERE price >= 100000
    -> ORDER BY price DESC;
+----+----------+------------------------+-----------+
| id | code     | name                   | price     |
+----+----------+------------------------+-----------+
|  2 | HOST-T80 | 台式彩超主机 T80       | 398000.00 |
|  1 | HOST-P50 | 便携彩超主机 P50       | 168000.00 |
+----+----------+------------------------+-----------+
2 rows in set (0.00 sec)
```

| 运算符 | 意思 | 例子 |
|---|---|---|
| `=` | 等于 | `category_id = 2` |
| `<>` 或 `!=` | 不等于；推荐 SQL 标准写法 `<>` | `stock <> 0` |
| `>`、`>=` | 大于、大于等于 | `price >= 100000` |
| `<`、`<=` | 小于、小于等于 | `stock <= 3` |

多个比较可以用 AND 连接：

```text
mysql> SELECT id, code, stock
    -> FROM product
    -> WHERE stock <> 0 AND stock <= 3
    -> ORDER BY stock, id;
+----+----------+-------+
| id | code     | stock |
+----+----------+-------+
|  2 | HOST-T80 |     2 |
|  9 | PRB-V6-2 |     2 |
|  3 | HOST-V30 |     3 |
+----+----------+-------+
3 rows in set (0.00 sec)
```

文字比较遵守第 7 章的排序规则。默认不区分大小写：

```text
mysql> SELECT id, code FROM product WHERE code = 'host-p50';
+----+----------+
| id | code     |
+----+----------+
|  1 | HOST-P50 |
+----+----------+
1 row in set (0.00 sec)
```

---

## 15.2 AND、OR、NOT 和括号

### 基本含义

| 写法 | 什么时候为 TRUE |
|---|---|
| `条件1 AND 条件2` | 两个都成立 |
| `条件1 OR 条件2` | 至少一个成立 |
| `NOT 条件` | 条件不成立 |

### 优先级陷阱

逻辑运算的优先级是：**NOT → AND → OR**。AND 比 OR 先算。

![没有括号时AND先算，停售主机也被选中；用括号表达主机或探头整体，再要求在售，才能排除停售主机](images/ch15-03-AND和OR优先级.png)

*图 15-3　AND 比 OR 先计算（实测）*

本来想查「主机或探头，并且在售」，没有括号：

```text
mysql> SELECT id, code, category_id, is_active
    -> FROM product
    -> WHERE category_id = 1 OR category_id = 2 AND is_active = 1
    -> ORDER BY id;
+----+-----------+-------------+-----------+
| id | code      | category_id | is_active |
+----+-----------+-------------+-----------+
|  1 | HOST-P50  |           1 |         1 |
|  2 | HOST-T80  |           1 |         1 |
|  3 | HOST-V30  |           1 |         1 |
|  4 | HOST-B10  |           1 |         0 |
|  5 | PRB-C5-2  |           2 |         1 |
|  6 | PRB-L12-4 |           2 |         1 |
|  7 | PRB-P4-2  |           2 |         1 |
|  8 | PRB-E8-4  |           2 |         1 |
|  9 | PRB-V6-2  |           2 |         1 |
+----+-----------+-------------+-----------+
9 rows in set (0.00 sec)
```

MySQL 按优先级理解成：

```text
category_id = 1 OR (category_id = 2 AND is_active = 1)
```

所以所有主机都通过，包括停售的 HOST-B10。

正确写法：

```sql
WHERE (category_id = 1 OR category_id = 2)
  AND is_active = 1
```

实测返回 8 行，id=4 被排除。

**规则：同一个 WHERE 同时有 AND、OR 时，一律加括号表达业务分组。** 即使你记得优先级，下一位维护者也不用猜。

---

## 15.3 IN 和 BETWEEN

### IN：多个等于的简写

```sql
WHERE category_id IN (1, 3)
```

等于：

```sql
WHERE category_id = 1 OR category_id = 3
```

实测返回 4 个主机和 6 个耗材，共 10 行。列表较长时，IN 比一串 OR 清楚得多。

反面用 `NOT IN (1, 3)`，表示既不是 1，也不是 3。但列表里如果有 NULL 会有陷阱，见 15.7 节。

### BETWEEN：包含两端

![IN是多个等于的简写；BETWEEN等于大于等于下限并且小于等于上限，两端都包含](images/ch15-04-IN和BETWEEN.png)

*图 15-4　IN 和 BETWEEN*

```text
mysql> SELECT id, code, price
    -> FROM product
    -> WHERE price BETWEEN 35.50 AND 45.00
    -> ORDER BY price;
+----+-------------+-------+
| id | code        | price |
+----+-------------+-------+
| 10 | CON-GEL-250 | 35.50 |
| 12 | CON-PAPER   | 45.00 |
+----+-------------+-------+
2 rows in set (0.00 sec)
```

`BETWEEN 35.50 AND 45.00` 等于：

```sql
price >= 35.50 AND price <= 45.00
```

两端都包含。实测 35.50、45.00 的比较结果都是 1（TRUE）。

**什么时候不该用 BETWEEN**：查询 DATETIME 的整个月时，`BETWEEN '2026-11-01' AND '2026-11-30'` 的结束值是 11 月 30 日 00:00:00，会漏掉当天白天。第 18 章用 `>= 开始 AND < 下月第一天`。

---

## 15.4 LIKE 模糊匹配

### 两个通配符

![百分号匹配任意长度，下划线恰好匹配一个字符，反斜杠加下划线表示真正的下划线](images/ch15-05-LIKE通配符.png)

*图 15-5　LIKE 的通配符（实测）*

| 通配符 | 匹配多少字符 |
|---|---|
| `%` | 0 个、1 个或任意多个 |
| `_` | 恰好 1 个 |

### 以某段文字开头

```text
mysql> SELECT id, code, name
    -> FROM product
    -> WHERE code LIKE 'PRB-%'
    -> ORDER BY id;
+----+-----------+----------------------+
| id | code      | name                 |
+----+-----------+----------------------+
|  5 | PRB-C5-2  | 凸阵探头 C5-2        |
|  6 | PRB-L12-4 | 线阵探头 L12-4       |
|  7 | PRB-P4-2  | 相控阵探头 P4-2      |
|  8 | PRB-E8-4  | 腔内探头 E8-4        |
|  9 | PRB-V6-2  | 容积探头 V6-2        |
+----+-----------+----------------------+
5 rows in set (0.01 sec)
```

`PRB-` 必须在开头，后面 `%` 可以是任意文字。

### 包含某段文字

```text
mysql> SELECT id, name
    -> FROM customer
    -> WHERE name LIKE '%医院%'
    -> ORDER BY id;
+----+-----------------------------+
| id | name                        |
+----+-----------------------------+
|  1 | 上海市第一人民医院          |
|  2 | 杭州市中医院                |
|  3 | 南京鼓楼医院                |
|  7 | 厦门大学附属医院            |
| 10 | 济南市立医院                |
+----+-----------------------------+
5 rows in set (0.00 sec)
```

前后都有 `%`，表示任意位置包含「医院」。

### 下划线和转义

```text
mysql> SELECT 'ABC' LIKE 'A_C',
    ->        'AC' LIKE 'A_C',
    ->        'ABBC' LIKE 'A%C';
+------------------+-----------------+-------------------+
| 'ABC' LIKE 'A_C' | 'AC' LIKE 'A_C' | 'ABBC' LIKE 'A%C' |
+------------------+-----------------+-------------------+
|                1 |               0 |                 1 |
+------------------+-----------------+-------------------+
```

要匹配真正的 `%` 或 `_`，前面加反斜杠：

```text
mysql> SELECT 'A_1' LIKE 'A\_%', 'AB1' LIKE 'A\_%';
+-------------------+-------------------+
| 'A_1' LIKE 'A\_%' | 'AB1' LIKE 'A\_%' |
+-------------------+-------------------+
|                 1 |                 0 |
+-------------------+-------------------+
```

**性能提醒**：`LIKE 'PRB-%'` 前面是固定文字，可以利用索引；`LIKE '%医院%'` 以 `%` 开头，普通索引通常帮不上忙，会逐行检查。第 32 章实测。

---

## 15.5 NULL 不能用等号比较

### NULL 的含义

NULL 表示「没有值、未知」。它不是：

- 数字 0；
- 空字符串 `''`；
- 文字 `'NULL'`；
- 日期 `0000-00-00`。

不知道一个客户的手机号，不等于手机号是空白文字，更不等于手机号是 0。

### 错误写法：= NULL

```text
mysql> SELECT id, name, phone
    -> FROM customer
    -> WHERE phone = NULL;
Empty set (0.00 sec)
```

表里明明有 4 行 phone 是 NULL，为什么一行没有？因为「未知是否等于未知」的结果仍是未知，不是 TRUE。

![NULL等于NULL和NULL不等于NULL都得到UNKNOWN；IS NULL得到TRUE，IS NOT NULL得到FALSE](images/ch15-06-NULL三值逻辑.png)

*图 15-6　NULL 的比较结果（实测）*

```text
mysql> SELECT NULL = NULL, NULL <> NULL,
    ->        NULL IS NULL, NULL IS NOT NULL;
+-------------+--------------+--------------+------------------+
| NULL = NULL | NULL <> NULL | NULL IS NULL | NULL IS NOT NULL |
+-------------+--------------+--------------+------------------+
|        NULL |         NULL |            1 |                0 |
+-------------+--------------+--------------+------------------+
1 row in set (0.01 sec)
```

### 正确写法：IS NULL

```text
mysql> SELECT id, name, contact, phone
    -> FROM customer
    -> WHERE phone IS NULL
    -> ORDER BY id;
+----+--------------------------------+-----------+-------+
| id | name                           | contact   | phone |
+----+--------------------------------+-----------+-------+
|  3 | 南京鼓楼医院                   | 许主任    | NULL  |
|  7 | 厦门大学附属医院               | 蔡科长    | NULL  |
| 10 | 济南市立医院                   | NULL      | NULL  |
| 12 | 宁波海诚医疗科技公司           | 潘经理    | NULL  |
+----+--------------------------------+-----------+-------+
4 rows in set (0.00 sec)
```

| 要找 | 写法 |
|---|---|
| 没有值 | `IS NULL` |
| 有值 | `IS NOT NULL` |

---

## 15.6 三值逻辑：TRUE、FALSE、UNKNOWN

普通逻辑只有真、假；SQL 因为有 NULL，多了 UNKNOWN（未知）。结果网格里 UNKNOWN 显示为 NULL。

![TRUE AND UNKNOWN是UNKNOWN，FALSE AND UNKNOWN是FALSE，TRUE OR UNKNOWN是TRUE，FALSE OR UNKNOWN是UNKNOWN](images/ch15-07-AND-OR遇到NULL.png)

*图 15-7　AND、OR 遇到 NULL（实测）*

```text
mysql> SELECT TRUE AND NULL, FALSE AND NULL,
    ->        TRUE OR NULL, FALSE OR NULL;
+---------------+----------------+--------------+---------------+
| TRUE AND NULL | FALSE AND NULL | TRUE OR NULL | FALSE OR NULL |
+---------------+----------------+--------------+---------------+
|          NULL |              0 |            1 |          NULL |
+---------------+----------------+--------------+---------------+
1 row in set (0.00 sec)
```

白话理解：

- `FALSE AND 未知`：已有一项是假，整体一定是假。
- `TRUE OR 未知`：已有一项是真，整体一定是真。
- 其他两种还取决于未知值，结果仍未知。

**WHERE 只保留 TRUE，FALSE 和 UNKNOWN 都丢弃。** 这就是 `phone = NULL` 一行都没有的机制。

---

## 15.7 NOT IN 遇到 NULL 的陷阱

没有 NULL 时正常：

```sql
WHERE id NOT IN (1, 2)
```

返回除了 1、2 以外的 10 个客户。

列表里多一个 NULL：

```text
mysql> SELECT id, name
    -> FROM customer
    -> WHERE id NOT IN (1, 2, NULL);
Empty set (0.00 sec)
```

![NOT IN展开为多个不等于再AND；3不等于NULL是UNKNOWN，整体变UNKNOWN，WHERE不保留](images/ch15-08-NOT-IN遇到NULL.png)

*图 15-8　NOT IN 列表里有 NULL 为什么返回空结果*

对 id=3 展开：

```text
3 <> 1 AND 3 <> 2 AND 3 <> NULL
 TRUE      TRUE       UNKNOWN
```

`TRUE AND TRUE AND UNKNOWN` 的结果是 UNKNOWN，不能通过 WHERE。其他 id 也一样，因此一行都没有。

**怎样避免**：

- 程序拼 IN 列表时，先把 NULL 去掉。
- 值来自子查询时，在子查询里加 `WHERE 列 IS NOT NULL`（第 23 章）。
- 如果业务上 NULL 也要保留/排除，单独写 `IS NULL` 或 `IS NOT NULL`，不要指望 IN 自动处理。

`IN (1,2,NULL)` 没有同样的「全部消失」表现：id=1、2 的比较先得到 TRUE，所以能通过；其他行得到 UNKNOWN。这种不对称更容易让人困惑，列表里不要放 NULL。

---

## 15.8 复杂条件怎样写得清楚

![先把业务拆成在售、价格至少30万或库存不超过2两个小组，OR组加括号，再用AND连接](images/ch15-09-复杂条件的写法.png)

*图 15-9　从业务句子写出复杂 WHERE*

业务要求：「找在售产品，并且价格至少 30 万或者库存不超过 2。」

先拆组：

1. 在售：`is_active = 1`
2. 价格/库存组：`price >= 300000 OR stock <= 2`

OR 组加括号，再用 AND：

```text
mysql> SELECT id, code, price, stock, is_active
    -> FROM product
    -> WHERE (price >= 300000 OR stock <= 2)
    ->   AND is_active = 1
    -> ORDER BY id;
+----+----------+-----------+-------+-----------+
| id | code     | price     | stock | is_active |
+----+----------+-----------+-------+-----------+
|  2 | HOST-T80 | 398000.00 |     2 |         1 |
|  9 | PRB-V6-2 |  32000.00 |     2 |         1 |
+----+----------+-----------+-------+-----------+
2 rows in set (0.00 sec)
```

停售的 HOST-B10 库存是 0，但 `is_active=0`，被排除。

写复杂条件的固定方法：

1. 把业务要求写成一句没有歧义的话。
2. 每个小条件单独 SELECT，确认结果。
3. OR 组加括号。
4. 一个 AND/OR 写一行，缩进对齐。
5. 组合后再检查几个「边界行」（例如价格刚好 300000、库存刚好 2、停售但低库存）。

---

## ⚠ 常见问题

### AND 和 OR 混用，结果多出一批数据

**现象**：本来只要在售的主机和探头，结果包含停售的 HOST-B10。

**原因**：AND 比 OR 优先，没加括号的条件被理解成「所有主机，或者在售探头」。

**处理步骤**：把业务上的 OR 组括起来：`WHERE (category_id=1 OR category_id=2) AND is_active=1`；先分别查询每个小条件再组合。

**怎样算处理好**：结果 8 行，不含 id=4、is_active=0 的 HOST-B10。

**怎样预防**：同一 WHERE 同时出现 AND、OR 时强制使用括号，不依赖优先级。

### 用 phone = NULL，一行都查不到

**现象**：确定有空手机号，却得到 Empty set。

**原因**：任何值用 `=`、`<>` 和 NULL 比较都得到 UNKNOWN，WHERE 不保留 UNKNOWN。

**处理步骤**：改成 `phone IS NULL`；找有手机号的用 `phone IS NOT NULL`。

**怎样算处理好**：IS NULL 返回 id 3、7、10、12 共 4 行。

**怎样预防**：看到 NULL，只使用 IS NULL / IS NOT NULL，不用等号。

### NOT IN 本来应该有结果，却返回 Empty set

**现象**：`NOT IN` 的列表或子查询结果里有 NULL，查询一行没有。

**原因**：NOT IN 展开后的每一行都包含 `列 <> NULL`，结果 UNKNOWN，整个 AND 条件不是 TRUE。

**处理步骤**：去掉列表中的 NULL；子查询加 `WHERE 列 IS NOT NULL`；需要单独处理 NULL 时明确写 IS NULL/IS NOT NULL。

**怎样算处理好**：`NOT IN (1,2)` 返回其余 10 行；结果符合业务。

**怎样预防**：放进 NOT IN 的列尽量定义 NOT NULL；程序构造列表前过滤 NULL。

### LIKE 搜索下划线，结果比预期多

**现象**：想找包含字符 `_` 的编码，写 `LIKE '%_%'`，几乎所有非空字符串都匹配。

**原因**：LIKE 里的 `_` 是通配符，表示任意一个字符，不是普通下划线。

**处理步骤**：用反斜杠转义：`LIKE '%\_%'`。百分号本身同样写成 `\%`。

**怎样算处理好**：只返回真正包含下划线的值；实测 `'A_1' LIKE 'A\_%'` 为 1，`'AB1'` 为 0。

**怎样预防**：用户输入用于 LIKE 搜索时，程序先转义反斜杠、`%`、`_`，再在两边加所需通配符；第 49 章参数化查询也不能自动替你转义通配符。

---

## 🎯 动手练习

### 练习 1：价格高或库存低，但必须在售

查询满足以下条件的产品：价格至少 300000，或者库存不超过 2；无论哪一种，都必须在售。显示 id、code、price、stock、is_active，按 id 排序。

**验收标准**：只有 id=2 的 HOST-T80 和 id=9 的 PRB-V6-2；停售的 HOST-B10 即使库存为 0 也不能出现。

### 练习 2：指定城市里联系信息不完整的客户

查询南京、济南、宁波三个城市中，phone 或 contact 任意一个为 NULL 的客户。显示 id、name、city、contact、phone，按 id 排序。

**验收标准**：返回 id=3、10、12 三行；正确使用 IN、括号、OR、AND、IS NULL。

卡住了看文末参考答案。

---

## 📌 一句话总结

WHERE 只保留 TRUE；AND/OR 混用要加括号；NULL 用 IS NULL 判断，绝不能让 NULL 混进 NOT IN。

---

## 和 SQL Server 不同的地方

| 项目 | SQL Server | MySQL 8.4 | 要注意什么 |
|---|---|---|---|
| 不等于 | `<>`，也支持 `!=` | 相同 | 推荐标准写法 `<>` |
| AND/OR 优先级 | NOT → AND → OR | 相同 | 两边都应加括号明确业务 |
| IN、BETWEEN | 相同 | 相同 | BETWEEN 都包含两端 |
| LIKE 通配符 | `%`、`_` | 相同 | 转义方法受设置影响；MySQL 默认可用反斜杠 |
| 判断 NULL | `IS NULL`、`IS NOT NULL` | 相同 | `= NULL` 两边都错 |
| 三值逻辑 | TRUE/FALSE/UNKNOWN | 相同 | NOT IN 遇到 NULL 的陷阱完全相同 |
| 布尔文字 | SQL Server 不能直接写 TRUE/FALSE（通常用 1/0） | TRUE=1、FALSE=0 | 本章原理输出里的 TRUE/FALSE 是 MySQL 写法 |
| 默认文字比较 | 取决于排序规则，常见不区分大小写 | 取决于 collation，默认不区分大小写 | 两边都不能凭数据库产品名判断，必须看列的排序规则 |

---

## 下一章

对结果排序和分页：多列 ORDER BY、NULL 排在哪里、相同值为什么必须再加 id；用 LIMIT 做分页，以及页数很大时为什么越来越慢。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

```text
mysql> SELECT id, code, price, stock, is_active
    -> FROM product
    -> WHERE (price >= 300000 OR stock <= 2)
    ->   AND is_active = 1
    -> ORDER BY id;
+----+----------+-----------+-------+-----------+
| id | code     | price     | stock | is_active |
+----+----------+-----------+-------+-----------+
|  2 | HOST-T80 | 398000.00 |     2 |         1 |
|  9 | PRB-V6-2 |  32000.00 |     2 |         1 |
+----+----------+-----------+-------+-----------+
2 rows in set (0.00 sec)
```

思路：价格/库存是一个 OR 组，先加括号；整个组再和 `is_active=1` 用 AND 连接。

### 练习 2

```text
mysql> SELECT id, name, city, contact, phone
    -> FROM customer
    -> WHERE (phone IS NULL OR contact IS NULL)
    ->   AND city IN ('南京', '济南', '宁波')
    -> ORDER BY id;
+----+--------------------------------+--------+-----------+-------+
| id | name                           | city   | contact   | phone |
+----+--------------------------------+--------+-----------+-------+
|  3 | 南京鼓楼医院                   | 南京   | 许主任    | NULL  |
| 10 | 济南市立医院                   | 济南   | NULL      | NULL  |
| 12 | 宁波海诚医疗科技公司           | 宁波   | 潘经理    | NULL  |
+----+--------------------------------+--------+-----------+-------+
3 rows in set (0.00 sec)
```

思路：phone/contact 是一个 OR 组；城市列表用 IN；两个组再用 AND。NULL 必须用 IS NULL。
