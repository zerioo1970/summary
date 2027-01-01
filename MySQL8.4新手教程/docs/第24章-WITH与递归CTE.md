# 第 24 章 WITH 与递归 CTE

> 所属部分：第六部分 多表查询　·　预计用时：85 分钟（阅读 55 分钟 + 动手 30 分钟）

## 这一章学什么

多层子查询会让中间步骤难以命名。部门树又不知道有多少层，固定写几次自连接不够。本章用 CTE 解决可读性和层级遍历问题。

学完这一章，你能做到：

- 用 `WITH` 给中间查询命名，拆开复杂 SQL。
- 用递归 CTE 的锚点成员和递归成员查询部门树。
- 识别递归停止条件与 `cte_max_recursion_depth` 上限。

本章有三个新概念：普通 CTE、递归 CTE、递归深度上限。

## 开始之前

- 完成第 23 章，理解派生表和 `UNION ALL`。
- `shop` 示例库保持初始数据；本章只查询。

本章 SQL、错误信息和练习答案都在 MySQL 8.4.13 上实测。

---

## 24.1 WITH 给中间结果命名

**公用表表达式（common table expression，CTE）**用 `WITH 名字 AS (查询)` 定义一个只供当前语句使用的结果。场景是先计算客户总额，再连接客户名称。只有一步简单查询时不该加 CTE，否则名字比逻辑还多。

![WITH 给中间结果命名](images/ch24-01-WITH命名中间结果.png)

*图 24-1　customer_total 是查询中的名字，不会创建真实表*

```sql
-- MySQL8.4新手教程/code/ch24/examples.sql
WITH customer_total AS (
  SELECT customer_id, SUM(amount) AS total_amount
  FROM orders
  GROUP BY customer_id
)
SELECT c.name, t.total_amount
FROM customer_total AS t
INNER JOIN customer AS c ON c.id = t.customer_id
WHERE t.total_amount >= 100000
ORDER BY t.total_amount DESC;
```

实测输出：

| name | total_amount |
|---|---:|
| 济南市立医院 | 869675.00 |
| 南京鼓楼医院 | 206090.00 |
| 天津康泰医疗器械公司 | 164064.00 |
| 苏州华康医疗器械有限公司 | 141982.20 |

看到 4 行且总额降序，就算做对。阅读顺序很明确：`customer_total` 负责汇总，主查询负责补客户名和筛选。

![CTE 的作用范围](images/ch24-02-CTE作用范围.png)

*图 24-2　CTE 不是临时表，只属于紧随 WITH 的一条语句*

同一 CTE 可在当前语句中引用多次，但语句结束后名字消失。需要跨多条 SQL 复用数据时，不该用 CTE，可根据场景选临时表或视图。

### 改坏一处试试：下一条语句继续引用

```sql
WITH totals AS (
  SELECT customer_id, SUM(amount) AS total_amount
  FROM orders GROUP BY customer_id
)
SELECT * FROM totals;

-- 这是第二条语句，totals 已不存在
SELECT * FROM totals;
```

第二条返回 `ERROR 1146 (42S02): Table 'shop.totals' doesn't exist`。每条需要它的语句都要重新写 `WITH`。

---

## 24.2 递归 CTE 查询部门树

**递归 CTE（recursive CTE）**会反复引用自己生成下一层。它由两部分组成：

1. 锚点成员：确定起点，例如总经理办公室。
2. 递归成员：用上一轮行找子部门。

它适合邻接表保存的组织树、分类树。层级固定为一层时不该用递归，普通自连接更短。

![递归 CTE 的两部分](images/ch24-03-递归两部分.png)

*图 24-3　锚点提供第 0 层，递归成员按 parent_id 不断找下一层*

```sql
-- MySQL8.4新手教程/code/ch24/examples.sql
WITH RECURSIVE dept_tree AS (
  SELECT id, name, parent_id,
         0 AS level,
         CAST(name AS CHAR(200)) AS path
  FROM dept
  WHERE id = 1

  UNION ALL

  SELECT d.id, d.name, d.parent_id,
         t.level + 1,
         CONCAT(t.path, ' > ', d.name)
  FROM dept AS d
  INNER JOIN dept_tree AS t ON d.parent_id = t.id
)
SELECT id, name, level, path
FROM dept_tree
ORDER BY path;
```

实测输出：

| id | name | level | path |
|---:|---|---:|---|
| 1 | 总经理办公室 | 0 | 总经理办公室 |
| 6 | 财务部 | 1 | 总经理办公室 > 财务部 |
| 2 | 销售部 | 1 | 总经理办公室 > 销售部 |
| 3 | 华东区 | 2 | 总经理办公室 > 销售部 > 华东区 |
| 5 | 华北区 | 2 | 总经理办公室 > 销售部 > 华北区 |
| 4 | 华南区 | 2 | 总经理办公室 > 销售部 > 华南区 |

![示例库的部门树](images/ch24-04-部门树.png)

*图 24-4　查询从 id=1 出发，得到两层子部门*

看到 6 个部门，根节点层级为 0，三个区域层级为 2，就算做对。

关键点：

- 必须写 `WITH RECURSIVE`，否则 CTE 内不能引用自己。
- 两段用 `UNION ALL` 连接；每轮只追加新找到的行。
- 两段列数、顺序和类型要兼容。
- `CAST(... AS CHAR(200))` 先给路径足够宽度，因为递归 CTE 列类型由锚点成员决定。

![UNION ALL 连接各轮结果](images/ch24-05-UNION-ALL连接.png)

*图 24-5　每轮产生的部门追加到结果，不做没有必要的去重*

![递归 CTE 的执行流程](images/ch24-06-递归CTE流程.png)

*图 24-6　当某一轮找不到新子部门时正常结束*

### 改坏一处试试：漏写 RECURSIVE

```sql
WITH dept_tree AS (
  SELECT id, name, parent_id FROM dept WHERE id = 1
  UNION ALL
  SELECT d.id, d.name, d.parent_id
  FROM dept AS d
  JOIN dept_tree AS t ON d.parent_id = t.id
)
SELECT * FROM dept_tree;
```

MySQL 会把 `dept_tree` 当成要查的普通表并报错。补上 `WITH RECURSIVE` 才允许自引用。

---

## 24.3 停止条件与深度上限

递归成员必须最终不再产生新行。部门树靠“叶子部门没有子部门”自然停止；数列通常靠 `WHERE` 明确停止。

![递归怎样停止](images/ch24-07-递归停止.png)

*图 24-7　停止条件不是最后删除多余行，而是阻止生成下一轮*

先看一个最小递归：

```sql
WITH RECURSIVE n AS (
  SELECT 1 AS value
  UNION ALL
  SELECT value + 1
  FROM n
  WHERE value < 5
)
SELECT * FROM n;
```

实测返回 1、2、3、4、5，共 5 行。`value < 5` 在值为 5 的这一行上不成立，因此不再生成 6。

MySQL 用系统变量 `cte_max_recursion_depth` 限制递归轮数，默认值实测为 1000。它是防护上限，不是业务停止条件。

```sql
SET SESSION cte_max_recursion_depth = 3;

WITH RECURSIVE n AS (
  SELECT 1 AS value
  UNION ALL
  SELECT value + 1 FROM n WHERE value < 5
)
SELECT * FROM n;
```

实测返回：

```text
ERROR 3636 (HY000): Recursive query aborted after 4 iterations.
Try increasing @@cte_max_recursion_depth to a larger value.
```

![递归深度上限](images/ch24-08-深度上限.png)

*图 24-8　上限负责中止异常查询，正确 SQL 仍要有停止逻辑*

演示后恢复当前连接：

```sql
SET SESSION cte_max_recursion_depth = 1000;
```

### 改坏一处试试：删除停止条件

删掉 `WHERE value < 5` 后会持续生成更大数字，直到报 `ERROR 3636`。不要先调大上限掩盖问题；先检查递归关系、停止条件和数据中是否有环。

---

## ⚠ 常见问题

### CTE 名在下一条 SQL 中找不到

- **现象**：第一条能查，下一条报 1146 表不存在。
- **原因**：CTE 的作用范围只有紧随 `WITH` 的一条语句。
- **处理步骤**：把 `WITH` 与使用它的主查询放在同一条语句；需要再次使用时重新定义。
- **怎样算处理好**：每条主查询都能在同一语句开头看到所需 CTE。
- **怎样预防**：不要把 CTE 当成会话级临时表。

### 递归查询报错 3636

- **现象**：提示递归查询超过 `cte_max_recursion_depth`。
- **原因**：停止条件错误、层级数据有环，或合法层级确实超过当前上限。
- **处理步骤**：先用小数据检查递归关系；确认每轮更接近停止；检查环；最后才评估是否临时调高会话上限。
- **怎样算处理好**：查询在预期层数结束，返回节点数与源数据一致。
- **怎样预防**：表设计增加防环检查，递归查询保留明确边界。

### 递归路径被截断或报数据过长

- **现象**：路径列不完整，或递归时提示列数据过长。
- **原因**：递归列类型由锚点成员确定，起点名称的类型或表达式宽度不够容纳完整路径。
- **处理步骤**：在锚点中把路径 `CAST` 为足够宽的字符类型；估算最大层级与名称长度；重新执行。
- **怎样算处理好**：最深节点的完整路径可见，没有截断和错误。
- **怎样预防**：递归拼接字符串时在锚点显式声明目标宽度。

## 🎯 动手练习

### 练习 1：只统计非取消订单

用普通 CTE 汇总 `status <> 4` 的客户总额，再连接客户名称，筛总额不少于 10 万。

**验收标准**：返回客户 10、3、9、4，共 4 行；客户 4 的总额是 102842.20。

### 练习 2：从销售部开始查子树

用递归 CTE 从部门 2 开始，输出编号、名称、层级；起点层级为 0。

**验收标准**：返回销售部和华东、华南、华北三个区域，共 4 行。

卡住了看文末参考答案。

## 📌 一句话总结

WITH 命名中间结果，递归 CTE 逐层生成树结构。

## 和 SQL Server 不同的地方

| SQL Server | MySQL 8.4 | 要注意什么 |
|---|---|---|
| `WITH cte AS (...)` | `WITH cte AS (...)` | 普通 CTE 写法接近 |
| 递归时仍写 `WITH` | 必须写 `WITH RECURSIVE` | MySQL 多一个 `RECURSIVE` 关键字 |
| `OPTION (MAXRECURSION n)` | `cte_max_recursion_depth` 会话/全局变量 | 控制位置和方式不同 |
| 默认递归上限 100 | 默认实测 1000 | 都不能替代正确停止条件 |

## 下一章

下一章学习窗口函数，在保留每一条明细的同时做排名、累计和前后行比较。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->






























## 参考答案

### 练习 1

```sql
-- MySQL8.4新手教程/code/ch24/exercises.sql
WITH active_total AS (
  SELECT customer_id, SUM(amount) AS total_amount
  FROM orders
  WHERE status <> 4
  GROUP BY customer_id
)
SELECT c.name, t.total_amount
FROM active_total AS t
JOIN customer AS c ON c.id = t.customer_id
WHERE t.total_amount >= 100000
ORDER BY t.total_amount DESC;
```

先在 CTE 排除取消单并汇总，主查询只负责名称和汇总后筛选。

### 练习 2

```sql
-- MySQL8.4新手教程/code/ch24/exercises.sql
WITH RECURSIVE tree AS (
  SELECT id, name, parent_id, 0 AS level
  FROM dept WHERE id = 2
  UNION ALL
  SELECT d.id, d.name, d.parent_id, t.level + 1
  FROM dept AS d
  JOIN tree AS t ON d.parent_id = t.id
)
SELECT id, name, level
FROM tree
ORDER BY level, id;
```

实测销售部层级 0，三个区域层级 1。