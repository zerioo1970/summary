# 第 23 章 子查询和 UNION

> 所属部分：第六部分 多表查询　·　预计用时：85 分钟（阅读 55 分钟 + 动手 30 分钟）

## 这一章学什么

有些条件本身也要查询，例如“价格高于平均价”。还有些报表要把两个形状相同的结果上下合并。本章解决这两类组合查询。

学完这一章，你能做到：

- 按结果形状使用标量、`IN` 和 `FROM` 子查询。
- 用 `EXISTS` 判断相关数据是否至少存在一行。
- 选择 `UNION` 或 `UNION ALL` 合并结果。

本章有三个新概念：子查询、`EXISTS`、集合合并。

## 开始之前

- 完成第 22 章，会用各种连接处理多表关系。
- `shop` 示例库保持初始数据；本章只查询。

本章 SQL、错误信息和练习答案都在 MySQL 8.4.13 上实测。

---

## 23.1 子查询的结果形状

**子查询（subquery）**是嵌在另一条 SQL 中的查询。业务场景是先算平均价，再筛高于平均价的商品。能用一次清楚的 `JOIN` 完成时，不要为了“分步骤”强行嵌套多层子查询。

![子查询把结果交给外层](images/ch23-01-子查询里外层.png)

*图 23-1　内层返回一个平均价，外层把它当成比较值*

### 标量子查询：只返回一个值

```sql
-- MySQL8.4新手教程/code/ch23/examples.sql
SELECT name, price
FROM product
WHERE price > (SELECT AVG(price) FROM product)
ORDER BY price DESC, id;
```

实测输出：

| name | price |
|---|---:|
| 台式彩超主机 T80 | 398000.00 |
| 便携彩超主机 P50 | 168000.00 |
| 兽用彩超主机 V30 | 88000.00 |

看到 3 个商品且价格都高于全表平均价，就算做对。括号里的 `AVG` 只返回一行一列，因此可以放在 `>` 右侧。

### 改坏一处试试：单值位置返回多行

```sql
-- orders 有多行，不能当成一个值
SELECT (SELECT customer_id FROM orders) AS customer_id;
```

实测返回：

```text
ERROR 1242 (21000): Subquery returns more than 1 row
```

![子查询位置要求不同形状](images/ch23-02-四种位置.png)

*图 23-2　先判断内层返回一个值、一列值，还是一张结果表*

### IN 子查询：返回一列多个值

查有新建订单的客户：

```sql
SELECT name
FROM customer
WHERE id IN (
  SELECT customer_id
  FROM orders
  WHERE status = 0
)
ORDER BY id;
```

实测返回厦门大学附属医院、天津康泰医疗器械公司、济南市立医院。`IN` 只关心编号是否出现在内层结果中，重复编号不会让客户重复。

### FROM 子查询：返回临时结果表

放在 `FROM` 中的子查询叫**派生表（derived table）**。先汇总每个客户总额，再筛不少于 10 万的客户：

```sql
-- MySQL8.4新手教程/code/ch23/examples.sql
SELECT x.customer_id, x.total_amount
FROM (
  SELECT customer_id, SUM(amount) AS total_amount
  FROM orders
  GROUP BY customer_id
) AS x
WHERE x.total_amount >= 100000
ORDER BY x.total_amount DESC;
```

实测输出：

| customer_id | total_amount |
|---:|---:|
| 10 | 869675.00 |
| 3 | 206090.00 |
| 9 | 164064.00 |
| 4 | 141982.20 |

![派生表先汇总再筛选](images/ch23-03-派生表.png)

*图 23-3　外层把括号中的查询结果当作表 x 使用*

看到 4 行且按总额降序，就算做对。派生表必须有别名 `x`。如果只是 `GROUP BY ... HAVING SUM(amount) >= 100000` 就能清楚完成，不必增加这一层；这里用它演示外层还要继续处理汇总结果的结构。

![检查子查询返回形状](images/ch23-04-子查询执行思路.png)

*图 23-4　出现 1242 等错误时，先单独运行内层查询看行列数*

---

## 23.2 EXISTS 判断是否存在

**`EXISTS`**只判断相关子查询能不能找到至少一行，不使用它选出的列。业务场景是找“至少有一张取消订单的客户”。要展示订单号、金额等右表列时，不该只用 `EXISTS`，改用 `JOIN`。

![IN 与 EXISTS 的问题角度](images/ch23-05-IN和EXISTS.png)

*图 23-5　IN 比较一个值与集合，EXISTS 为每个外层客户检查是否有行*

```sql
-- MySQL8.4新手教程/code/ch23/examples.sql
SELECT c.id, c.name
FROM customer AS c
WHERE EXISTS (
  SELECT 1
  FROM orders AS o
  WHERE o.customer_id = c.id
    AND o.status = 4
)
ORDER BY c.id;
```

实测输出：

| id | name |
|---:|---|
| 4 | 苏州华康医疗器械有限公司 |
| 7 | 厦门大学附属医院 |

内层的 `o.customer_id = c.id` 引用了外层当前客户，这叫相关条件。`SELECT 1` 表明只检查行是否存在；写 `SELECT *` 也能运行，但容易让人误以为会取出那些列。

看到客户 4 和 7，共 2 行，就算做对。

### 改坏一处试试：漏掉相关条件

删掉 `o.customer_id = c.id` 后，只要全表存在一张取消订单，`EXISTS` 对每个客户都为真，12 个客户会全部返回。SQL 不报错，因此要抽查结果与业务关系。

### IN、EXISTS 还是 JOIN

| 目标 | 优先写法 | 理由 |
|---|---|---|
| 当前编号是否在一个小结果中 | `IN (子查询)` | 语义直接 |
| 只问相关行是否存在 | `EXISTS` | 不会因多条明细复制外层行 |
| 要显示两边的列 | `JOIN` | 一次取出相关列 |

MySQL 优化器可能把不同写法改造成相近计划。先选最能表达业务意图的写法，再用第 31 章的 `EXPLAIN` 判断性能，不要只凭“某种写法一定更快”的旧经验。

---

## 23.3 UNION 与 UNION ALL

集合合并把两个查询结果上下追加。`UNION` 会去重，`UNION ALL` 保留全部行。日志、流水等允许重复且不要求去重时，不该用 `UNION`，因为去重多做工作，也可能误删业务上有效的重复行。

![UNION 合并后去重](images/ch23-06-UNION去重.png)

*图 23-6　UNION 只保留不同结果行*

```sql
SELECT id
FROM customer
WHERE id IN (1, 2, 3)
UNION
SELECT customer_id
FROM orders
WHERE customer_id IN (1, 2, 3)
ORDER BY id;
```

实测只返回 `1、2、3`，共 3 行。

![UNION ALL 保留重复](images/ch23-07-UNION-ALL.png)

*图 23-7　UNION ALL 直接追加，两段中的重复值仍存在*

把中间改成 `UNION ALL`，实测返回 8 行：编号 1 有 4 行、编号 2 有 1 行、编号 3 有 3 行。

合并规则：

1. 每段列数必须相同。
2. 对应列的数据类型必须兼容。
3. 最终列名取第一段的列名。
4. 整体排序只写一次，放在最后一段之后。

### 改坏一处试试：两段列数不同

```sql
SELECT id, name FROM customer
UNION ALL
SELECT id FROM employee;
```

MySQL 返回 `ERROR 1222 (21000): The used SELECT statements have a different number of columns`。给第二段也选两列，且让对应列含义一致。

---

## ⚠ 常见问题

### 标量子查询报错 1242

- **现象**：提示 `Subquery returns more than 1 row`。
- **原因**：`=`、`>` 或 `SELECT (子查询)` 只接受一个值，内层却返回多行。
- **处理步骤**：单独运行内层查询；如果业务需要集合，改用 `IN` 或 `EXISTS`；如果只应有一行，补正确条件或聚合。
- **怎样算处理好**：内层形状符合外层要求，最终结果与业务唯一性一致。
- **怎样预防**：写外层前先确定内层预计返回几行几列。

### EXISTS 返回了所有外层行

- **现象**：每个客户都被选中。
- **原因**：相关子查询漏写外层与内层的关联条件。
- **处理步骤**：检查内层是否引用当前外层行；补 `o.customer_id = c.id`；抽查有和没有相关行的两个客户。
- **怎样算处理好**：取消订单示例只返回客户 4 和 7。
- **怎样预防**：相关条件紧跟在子查询 `WHERE` 第一行。

### UNION 报错 1222 或结果列含义混乱

- **现象**：列数不同时报 1222，或合并成功但一列混入不同含义的数据。
- **原因**：两段结果形状不一致，只凑了列数却没对齐业务含义。
- **处理步骤**：分别运行两段；逐列核对数量、类型和含义；用第一段别名定义最终列名。
- **怎样算处理好**：两段能独立运行，合并后的每列始终表达同一含义。
- **怎样预防**：合并前写出统一的结果列清单。

## 🎯 动手练习

### 练习 1：查价格最高的商品

用标量子查询取得最高价，再找等于该价格的商品。不要直接 `ORDER BY ... LIMIT 1`，因为最高价可能并列。

**验收标准**：返回台式彩超主机 T80，价格 398000.00。

### 练习 2：合并上海客户与华东区员工名称

结果两列：`name` 和固定文字 `source`；客户标记 `customer`，员工标记 `employee`，保留全部行。

**验收标准**：返回 4 行：1 个上海客户和 3 个华东区员工。

卡住了看文末参考答案。

## 📌 一句话总结

先认清子查询形状，再决定比较、判存在或合并结果。

## 和 SQL Server 不同的地方

| SQL Server | MySQL 8.4 | 要注意什么 |
|---|---|---|
| 标量、`IN`、`EXISTS` 子查询 | 写法基本相同 | 多行放进标量位置都会报错 |
| 派生表必须有别名 | 派生表必须有别名 | 两者规则相同 |
| `UNION` / `UNION ALL` | `UNION` / `UNION ALL` | 列数和对应类型要求相同 |
| 支持 `INTERSECT`、`EXCEPT` | MySQL 8.4 也支持 `INTERSECT`、`EXCEPT` | 8.4 还支持 `ALL`；组合多个集合运算时要核对优先级与重复行语义 |

## 下一章

下一章用 `WITH` 给中间结果命名，并用递归 CTE 查询部门树。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->






























## 参考答案

### 练习 1

```sql
-- MySQL8.4新手教程/code/ch23/exercises.sql
SELECT name, price
FROM product
WHERE price = (SELECT MAX(price) FROM product);
```

`MAX(price)` 始终返回一个值；外层会保留所有并列最高价商品。

### 练习 2

```sql
-- MySQL8.4新手教程/code/ch23/exercises.sql
SELECT name, 'customer' AS source
FROM customer
WHERE city = '上海'
UNION ALL
SELECT name, 'employee'
FROM employee
WHERE dept_id = 3
ORDER BY source, name;
```

实测返回上海市第一人民医院，以及刘洋、张伟、陈静；`UNION ALL` 不做无必要的去重。