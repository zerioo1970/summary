# 第 31 章 EXPLAIN 与 EXPLAIN ANALYZE

> 所属部分：第八部分 索引　·　预计用时：90 分钟（阅读 55 分钟 + 动手 35 分钟）

## 这一章学什么

查询慢时不能靠猜。执行计划说明 MySQL 准备怎样访问表，实际执行计划还能告诉你每一步真正处理了多少行、用了多久。

- 读 `type`、`key`、`rows` 和 `Extra`。
- 区分 EXPLAIN 的估算与 EXPLAIN ANALYZE 的实测。
- 用可重现的 10 万行数据比较加索引前后。

本章有三个新概念：执行计划、访问类型、实际执行统计。

## 开始之前

- 完成第 30 章，会建立联合索引。
- 准备约 10MB 空间；脚本会重建独立的 `ch31_test`。

本章 10 万行生成、正确查询、错误查询、练习和时间均在 MySQL 8.4.13 实测。时间只代表本次写作环境，读者电脑的绝对值会不同。

---

## 31.1 EXPLAIN：先看优化器准备怎么做

**执行计划（execution plan）**是优化器为 SQL 选择的访问路径。`EXPLAIN` 只生成计划，适合先检查生产查询；它不会真正读取并返回全部查询结果。计划良好的小查询不必为了追求某个 `type` 强行改索引。

![EXPLAIN与实际执行](images/ch31-01-计划与执行.png)

*图 31-1　EXPLAIN 看估算，EXPLAIN ANALYZE 还会执行并计时*

```sql
EXPLAIN SELECT id, order_time, amount
FROM orders_100k
WHERE customer_id = 777
  AND order_time >= '2026-01-01';
```

先看四列：

| 列 | 含义 | 读法 |
|---|---|---|
| `type` | 访问表的方式 | 是单点、范围还是全扫描 |
| `key` | 实际选择的索引 | `NULL` 表示没选索引 |
| `rows` | 预计检查行数 | 是估算，不是精确值 |
| `Extra` | 额外工作 | 筛选、覆盖、排序、临时表等 |

**访问类型（access type）**描述如何找行。下面按常见的读取范围从小到大排列，但不是脱离业务的评分表。

![常见访问类型](images/ch31-02-type阶梯.png)

*图 31-2　ALL 不总是坏，读取表中大部分数据时扫描可能更便宜*

| type | 常见含义 | 例子 |
|---|---|---|
| `const` | 主键或唯一键等值，至多一行 | `WHERE id=1` |
| `ref` | 非唯一索引等值，可能多行 | `WHERE customer_id=8` |
| `range` | 索引区间 | 日期范围、`BETWEEN` |
| `index` | 扫描整棵索引 | 覆盖扫描全部索引项 |
| `ALL` | 扫描整表 | 无可用索引或扫描更便宜 |

### 改坏一处试试：写错列名

```sql
EXPLAIN SELECT missing_col FROM orders_100k;
```

实测仍报 `ERROR 1054 (42S22): Unknown column 'missing_col' in 'field list'`。EXPLAIN 不会跳过 SQL 语义检查；先修正语句再分析计划。

---

## 31.2 可重现地生成 10 万行

脚本不用随机数。五个 0–9 数字表交叉组合，固定生成 0 到 99999；每 1000 行循环客户编号，因此每位客户恰好 100 单。

![十万行生成方法](images/ch31-03-十万行生成.png)

*图 31-3　10 的五次组合得到 100000 个确定编号*

在 mysql 客户端执行：

```sql
SOURCE C:/你的路径/MySQL8.4新手教程/code/ch31/generate-100k.sql;
```

脚本核心完整保存在 `code/ch31/generate-100k.sql`，关键生成语句是：

```sql
-- MySQL8.4新手教程/code/ch31/generate-100k.sql
INSERT INTO orders_100k(customer_id, order_time, amount, status)
SELECT MOD(seq.n,1000)+1,
       TIMESTAMP('2026-01-01') + INTERVAL seq.n MINUTE,
       100 + MOD(seq.n,9900),
       IF(MOD(seq.n,4)=0,'paid','new')
FROM (
  SELECT a.n + b.n*10 + c.n*100 + d.n*1000 + e.n*10000 AS n
  FROM digit a CROSS JOIN digit b CROSS JOIN digit c
  CROSS JOIN digit d CROSS JOIN digit e
) AS seq
ORDER BY seq.n;
```

写作环境实测生成耗时 0.70 秒；验收查询返回：

| row_count | min_id | max_id |
|---:|---:|---:|
| 100000 | 1 | 100000 |

性能测试不该用只有几行的表推断大表计划，也不该把随机生成且不记录种子的结果当可复现基准。

---

## 31.3 加索引前后对比

### 加索引前

EXPLAIN 实测：

| type | key | rows | filtered | Extra |
|---|---|---:|---:|---|
| ALL | NULL | 100000 | 3.33 | Using where |

`rows=100000` 表示预计扫描整表；`filtered` 也是估算比例，不要用它计算精确返回行数。

`EXPLAIN ANALYZE` 会真正执行查询并显示每个迭代器的 `actual time`、`rows`、`loops`：

```sql
EXPLAIN ANALYZE SELECT id, order_time, amount
FROM orders_100k
WHERE customer_id = 777
  AND order_time >= '2026-01-01';
```

关键实测输出：

```text
Table scan ... actual time=0.36..10.6 rows=100000 loops=1
Filter ... actual time=0.438..14.8 rows=100 loops=1
```

![加索引前扫描十万行](images/ch31-04-加索引前.png)

*图 31-4　返回 100 行之前先读取了 100000 行*

### 加联合索引后

```sql
CREATE INDEX idx_orders_customer_time
ON orders_100k(customer_id, order_time);
```

EXPLAIN 变为：

| type | key | rows | Extra |
|---|---|---:|---|
| range | idx_orders_customer_time | 100 | Using index condition |

EXPLAIN ANALYZE 关键实测输出：

```text
Index range scan ... actual time=0.221..0.228 rows=100 loops=1
```

![加索引后范围扫描](images/ch31-05-加索引后.png)

*图 31-5　本次从 14.8 ms 降到 0.228 ms，约 65 倍，仅代表本次运行*

看到实际读取行数从 100000 降到 100，才是比绝对毫秒数更可迁移的证据。缓存、并发、硬件和数据分布都会影响时间，不能承诺线上也快 65 倍。

### 改坏一处试试：只看 key 不看 rows

计划选了索引不代表读取少。若条件匹配表中大部分行，索引可能读大量键并回表。必须结合 `rows`、实际行数、返回列和耗时判断。

---

## 31.4 Extra 与实际计划

![Extra常见提示](images/ch31-06-Extra提示.png)

*图 31-6　Extra 是线索，需要结合 SQL 目标解释*

| Extra | 含义 | 是否一定有问题 |
|---|---|---|
| `Using index` | 查询被索引覆盖 | 通常是好信号 |
| `Using where` | 读取后还要判断条件 | 很常见 |
| `Using filesort` | 需要额外排序算法 | 不等于一定写磁盘 |
| `Using temporary` | 需要临时中间结果 | 小结果可能完全可接受 |

本章分组练习实测 `type=index`、`rows=100000`，并出现 `Using index; Using temporary; Using filesort`。业务要求按聚合结果倒序时，本来就需要汇总后排序；不该只为消除词语而建立无效索引。

![估算行数与实际行数](images/ch31-07-估算实际.png)

*图 31-7　EXPLAIN 的 rows 是估算，ANALYZE 的 actual rows 是本次事实*

估算与实际差距很大时，可先运行 `ANALYZE TABLE orders_100k` 更新统计信息，再检查数据是否倾斜。不要一看到估算不准就增加索引。

![执行计划调优流程](images/ch31-08-调优流程.png)

*图 31-8　修改前后必须在相同数据和参数下复测*

> ⚠ `EXPLAIN ANALYZE` 会真正执行语句。对昂贵查询会真实消耗资源；对可执行的修改语句更要先在测试环境确认。生产环境先用普通 EXPLAIN，并遵守变更流程。

---

## ⚠ 常见问题

### 把 rows 当成准确行数

- **现象**：计划估算与查询实际返回数不一致，就认为 EXPLAIN 错了。
- **原因**：`rows` 来自统计信息与成本模型，本来就是估算。
- **处理步骤**：用 EXPLAIN ANALYZE 看实际行数；检查统计信息和数据倾斜。
- **怎样算处理好**：能解释估算与实际差异，计划仍适合当前数据。
- **怎样预防**：报告中明确写“估算 rows”或“actual rows”。

### 看到 ALL 就立刻建索引

- **现象**：小表或返回大部分行的查询增加很多索引，收益很小。
- **原因**：忽略了全表扫描有时成本最低。
- **处理步骤**：核对表行数、返回比例与实际耗时；只为关键选择性条件建索引。
- **怎样算处理好**：关键查询少读数据，写入成本没有无意义增加。
- **怎样预防**：用实际行数和业务目标判断，不按 type 单列评分。

### 在生产直接跑 EXPLAIN ANALYZE

- **现象**：分析动作本身占满资源或执行时间过长。
- **原因**：误以为 ANALYZE 和普通 EXPLAIN 一样不执行查询。
- **处理步骤**：先终止受控会话；改在测试环境与副本复现；生产先用普通 EXPLAIN。
- **怎样算处理好**：分析不再影响业务，测试数据规模与分布接近生产。
- **怎样预防**：把 EXPLAIN ANALYZE 标为会执行的性能操作。

## 🎯 动手练习

### 练习 1：确认 10 万行与计划变化

运行生成脚本；加索引前后分别执行本章查询的 EXPLAIN ANALYZE。

**验收标准**：总行数恰好 100000；返回 100 行；访问由 Table scan 变为 Index range scan。

### 练习 2：观察分组排序

按客户统计订单数，并按数量倒序查看 EXPLAIN。

**验收标准**：计划出现 `Using temporary` 和 `Using filesort`，扫描 100000 个索引项。

卡住了看文末参考答案。

## 📌 一句话总结

用估算计划定位方向，用实际计划验证读取行数和耗时。

## 和 SQL Server 不同的地方

| SQL Server | MySQL 8.4 | 要注意什么 |
|---|---|---|
| Actual Execution Plan | `EXPLAIN ANALYZE` 文本树 | 两者都会执行查询并给实际统计 |
| Estimated Number of Rows | EXPLAIN 的 `rows` | 都是优化器估算 |
| Table Scan / Index Seek | `ALL` / `range`、`ref`、`const` | 名称不同，判断思路相同 |
| Sort、Spool 等算子 | Extra 的 filesort、temporary | `filesort` 不代表一定落盘文件 |

## 下一章

下一章定位索引失效写法，并用慢查询日志建立“发现、解释、修复、复测”流程。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->






























## 参考答案

### 练习 1

依次运行 `code/ch31/generate-100k.sql`、索引前 EXPLAIN ANALYZE、`CREATE INDEX`、索引后 EXPLAIN ANALYZE。写作环境实际行为是扫描 100000 行变为范围读取 100 行。

### 练习 2

```sql
-- MySQL8.4新手教程/code/ch31/exercises.sql
EXPLAIN SELECT customer_id, COUNT(*) AS order_count
FROM orders_100k
GROUP BY customer_id
ORDER BY order_count DESC;
```

实测 Extra 为 `Using index; Using temporary; Using filesort`；排序聚合结果本来就是查询要求。
