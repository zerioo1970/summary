# 附录 A　常用 SQL 速查

> 版本基线：MySQL 8.4 LTS。以下语句默认在 `shop` 示例库执行；改数据前先确认 WHERE，生产操作先备份并明确回退方案。

## A.1 连接与当前环境

| 目的 | 命令 |
|---|---|
| 连接本机 | `mysql -u root -p` |
| 连接指定服务器和库 | `mysql -h 192.0.2.10 -P 3306 -u app -p -D shop` |
| 查版本、时间、登录身份 | `SELECT VERSION(),NOW(),USER(),CURRENT_USER();` |
| 查当前库 | `SELECT DATABASE();` |
| 切换库 | `USE shop;` |
| 取消尚未发送的多行输入 | `\c` |
| 竖向显示宽结果 | 在语句末尾用 `\G` 代替分号 |
| 退出 | `exit` |

`USER()` 是客户端提交的身份，`CURRENT_USER()` 是服务器实际匹配的 `用户@来源主机`。

## A.2 数据库、表与列

| 目的 | SQL |
|---|---|
| 查看数据库 | `SHOW DATABASES;` |
| 创建 utf8mb4 数据库 | `CREATE DATABASE demo CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;` |
| 查看建库定义 | `SHOW CREATE DATABASE demo;` |
| 删除数据库 | `DROP DATABASE demo;` |
| 查看表 | `SHOW TABLES;` |
| 查看列 | `DESC product;` |
| 查看完整建表语句 | `SHOW CREATE TABLE product;` |
| 新增列 | `ALTER TABLE product ADD COLUMN weight DECIMAL(8,2) NULL;` |
| 修改列 | `ALTER TABLE product MODIFY COLUMN weight DECIMAL(10,2) NULL;` |
| 删除列 | `ALTER TABLE product DROP COLUMN weight;` |
| 清空表并重置自增 | `TRUNCATE TABLE demo_log;` |
| 删除表 | `DROP TABLE demo_log;` |

最小建表示例：

```sql
-- MySQL8.4新手教程/docs/附录A-常用SQL速查.md
CREATE TABLE demo_product (
  id INT UNSIGNED NOT NULL AUTO_INCREMENT,
  code VARCHAR(20) NOT NULL,
  name VARCHAR(50) NOT NULL,
  price DECIMAL(10,2) NOT NULL,
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  UNIQUE KEY uk_demo_product_code (code),
  CONSTRAINT ck_demo_product_price CHECK (price >= 0)
) ENGINE=InnoDB;
```

## A.3 插入、修改与删除

| 目的 | SQL |
|---|---|
| 插入一行 | `INSERT INTO category(name) VALUES('配件');` |
| 插入多行 | `INSERT INTO category(name) VALUES('配件'),('服务');` |
| 取本连接刚生成的自增 ID | `SELECT LAST_INSERT_ID();` |
| 修改目标行 | `UPDATE product SET stock=stock-1 WHERE id=1 AND stock>=1;` |
| 删除目标行 | `DELETE FROM demo_product WHERE id=10;` |
| 存在则更新 | `INSERT INTO demo_product(code,name,price) VALUES('P01','产品',10) AS new ON DUPLICATE KEY UPDATE name=new.name,price=new.price;` |
| 导入 CSV | `LOAD DATA LOCAL INFILE 'C:/data/product.csv' INTO TABLE demo_product CHARACTER SET utf8mb4 FIELDS TERMINATED BY ',' ENCLOSED BY '"' LINES TERMINATED BY '\r\n' IGNORE 1 LINES (code,name,price);` |

执行 UPDATE/DELETE 前，用相同 WHERE 先 SELECT。程序中使用参数化命令，不把输入拼进 SQL。

## A.4 SELECT、筛选与分页

| 目的 | SQL |
|---|---|
| 选指定列 | `SELECT id,name,price FROM product;` |
| 去重 | `SELECT DISTINCT city FROM customer;` |
| 条件组合 | `SELECT * FROM product WHERE is_active=1 AND price>=1000;` |
| 集合 | `WHERE status IN (1,2,3)` |
| 范围（两端都含） | `WHERE price BETWEEN 100 AND 500` |
| 模糊匹配 | `WHERE name LIKE '%探头%'` |
| 判断空值 | `WHERE phone IS NULL` |
| 排序稳定分页 | `ORDER BY order_time DESC,id DESC LIMIT 20 OFFSET 40` |
| 深分页改用游标 | `WHERE id>1000 ORDER BY id LIMIT 20` |
| 日期半开区间 | `WHERE order_time>='2026-12-01' AND order_time<'2027-01-01'` |

逻辑执行顺序常用记忆：`FROM/JOIN → WHERE → GROUP BY → HAVING → SELECT → ORDER BY → LIMIT`。

## A.5 常用表达式与函数

| 用途 | MySQL 8.4 |
|---|---|
| 连接文本 | `CONCAT(first_name,' ',last_name)` |
| 任一参数为 NULL 时仍连接 | `CONCAT_WS(' ',first_name,last_name)` |
| 字符数 / 字节数 | `CHAR_LENGTH(name)` / `LENGTH(name)` |
| 去首尾空格 | `TRIM(name)` |
| 截取 | `SUBSTRING(code,1,3)` |
| 替换 | `REPLACE(name,'旧','新')` |
| 四舍五入 | `ROUND(price,2)` |
| 截断小数 | `TRUNCATE(price,2)` |
| 空值替代 | `IFNULL(phone,'未填写')` 或 `COALESCE(a,b,c)` |
| 条件映射 | `CASE status WHEN 0 THEN '新建' WHEN 1 THEN '已付款' ELSE '其他' END` |
| 当前日期时间 | `CURDATE()` / `NOW()` |
| 日期加减 | `DATE_ADD(order_time,INTERVAL 7 DAY)` |
| 日期差 | `DATEDIFF(end_date,start_date)` |
| 月末 | `LAST_DAY(order_time)` |
| 格式化日期 | `DATE_FORMAT(order_time,'%Y-%m')` |
| JSON 取文本 | `json_col->>'$.name'` |

## A.6 汇总、分组与窗口函数

```sql
-- MySQL8.4新手教程/docs/附录A-常用SQL速查.md
SELECT customer_id,
       COUNT(*) AS order_count,
       COALESCE(SUM(amount),0) AS total_amount
FROM orders
WHERE order_time >= '2026-01-01'
GROUP BY customer_id
HAVING SUM(amount) >= 10000
ORDER BY total_amount DESC;
```

| 目的 | 写法 |
|---|---|
| 全部行数 | `COUNT(*)` |
| 非 NULL 数 | `COUNT(phone)` |
| 去重计数 | `COUNT(DISTINCT customer_id)` |
| 合计 / 平均 / 最大 / 最小 | `SUM` / `AVG` / `MAX` / `MIN` |
| 加合计行 | `GROUP BY customer_id WITH ROLLUP` |
| 组内编号 | `ROW_NUMBER() OVER(PARTITION BY customer_id ORDER BY order_time)` |
| 并列排名留空位 | `RANK() OVER(ORDER BY amount DESC)` |
| 并列排名不留空位 | `DENSE_RANK() OVER(ORDER BY amount DESC)` |
| 累计值 | `SUM(amount) OVER(ORDER BY order_time,id)` |
| 上一行 | `LAG(amount) OVER(ORDER BY order_time,id)` |

## A.7 JOIN、子查询、UNION 与 CTE

```sql
-- MySQL8.4新手教程/docs/附录A-常用SQL速查.md
SELECT o.id,c.name,o.amount
FROM orders AS o
INNER JOIN customer AS c ON c.id=o.customer_id;
```

| 目的 | 写法或提醒 |
|---|---|
| 只保留匹配行 | `INNER JOIN ... ON ...` |
| 保留左表全部行 | `LEFT JOIN ... ON ...` |
| 查没有订单的客户 | `LEFT JOIN orders o ... WHERE o.id IS NULL` |
| 查存在关联行 | `WHERE EXISTS (SELECT 1 FROM orders o WHERE o.customer_id=c.id)` |
| 合并并去重 | `UNION` |
| 合并且保留重复 | `UNION ALL`，通常更省工作 |
| 拆分复杂查询 | `WITH name AS (SELECT ...) SELECT ... FROM name;` |
| 递归层级 | `WITH RECURSIVE tree AS (锚点 UNION ALL 递归项) ...` |

把右表筛选条件放 `LEFT JOIN` 的 ON 中，才能保留没有匹配的左表行；放 WHERE 中可能把它变成内连接效果。

## A.8 约束、外键与索引

| 目的 | SQL |
|---|---|
| 唯一约束 | `ALTER TABLE demo_product ADD CONSTRAINT uk_code UNIQUE(code);` |
| 检查约束 | `ALTER TABLE demo_product ADD CONSTRAINT ck_price CHECK(price>=0);` |
| 外键限制删除 | `FOREIGN KEY(category_id) REFERENCES category(id) ON DELETE RESTRICT` |
| 外键级联删除 | `... ON DELETE CASCADE`，只在子记录确实随父记录消亡时使用 |
| 创建普通索引 | `CREATE INDEX ix_orders_customer_time ON orders(customer_id,order_time);` |
| 查看索引 | `SHOW INDEX FROM orders;` |
| 删除索引 | `DROP INDEX ix_orders_customer_time ON orders;` |
| 看估算计划 | `EXPLAIN SELECT ...;` |
| 看实际执行 | `EXPLAIN ANALYZE SELECT ...;`，会真实执行查询 |

联合索引遵守最左前缀。不要因为某查询慢就盲目加索引；先看过滤、排序、行数和现有索引，写入成本也要计入。

## A.9 事务、锁与诊断

```sql
-- MySQL8.4新手教程/docs/附录A-常用SQL速查.md
START TRANSACTION;
SELECT stock FROM product WHERE id=1 FOR UPDATE;
UPDATE product SET stock=stock-1 WHERE id=1 AND stock>=1;
COMMIT;
-- 出错时改用 ROLLBACK;
```

| 目的 | SQL |
|---|---|
| 查当前隔离级别 | `SELECT @@transaction_isolation;` |
| 设置下一个事务隔离级别 | `SET TRANSACTION ISOLATION LEVEL READ COMMITTED;` |
| 查看活动连接 | `SHOW FULL PROCESSLIST;` |
| 只停止语句 | `KILL QUERY 123;` |
| 断开连接 | `KILL 123;` |
| 查看最近死锁 | `SHOW ENGINE INNODB STATUS\G` |
| 查看错误日志路径 | `SELECT @@log_error;` |
| 查关键连接状态 | `SHOW GLOBAL STATUS LIKE 'Threads%';` |

遇到 1213 死锁时，MySQL 已回滚其中一个事务。应用应从事务开头有限重试，并保证操作幂等。

## A.10 视图、过程、函数与触发器

| 目的 | SQL |
|---|---|
| 创建视图 | `CREATE VIEW active_product AS SELECT id,name FROM product WHERE is_active=1;` |
| 查看视图定义 | `SHOW CREATE VIEW active_product;` |
| 调用过程 | `CALL p_name(输入,@输出);` |
| 读取输出用户变量 | `SELECT @输出;` |
| 查看过程定义 | `SHOW CREATE PROCEDURE p_name;` |
| 删除过程 | `DROP PROCEDURE p_name;` |
| 查看触发器 | `SHOW TRIGGERS FROM shop;` |
| 删除触发器 | `DROP TRIGGER trigger_name;` |

`DELIMITER` 是 mysql 客户端命令，不是服务器 SQL。程序驱动通常发送完整定义，不处理该客户端命令。

## A.11 用户、权限与角色

| 目的 | SQL |
|---|---|
| 创建限定来源账号 | `CREATE USER 'app'@'10.0.0.%' IDENTIFIED BY '高强度密码';` |
| 授予只读 | `GRANT SELECT ON shop.* TO 'app'@'10.0.0.%';` |
| 授予列级更新 | `GRANT UPDATE(stock) ON shop.product TO 'app'@'10.0.0.%';` |
| 授予指定过程执行 | `GRANT EXECUTE ON PROCEDURE shop.p_name TO 'app'@'10.0.0.%';` |
| 查看授权 | `SHOW GRANTS FOR 'app'@'10.0.0.%';` |
| 撤销权限 | `REVOKE DELETE ON shop.* FROM 'app'@'10.0.0.%';` |
| 改密码 | `ALTER USER 'app'@'10.0.0.%' IDENTIFIED BY '新密码';` |
| 删除账号 | `DROP USER 'app'@'10.0.0.%';` |

不要给应用 root、`GRANT ALL ON *.*` 或 `%` 来源，除非已经证明这是必要且受控的边界。

## A.12 备份与恢复命令

以下命令在操作系统终端执行，不在 `mysql>` 中执行。

| 目的 | 命令 |
|---|---|
| 一致性备份 shop | `mysqldump -u backup -p --single-transaction --routines --triggers --events shop > shop.sql` |
| 恢复到已存在的库 | `mysql -u root -p shop < shop.sql` |
| mysql 客户端内执行脚本 | `SOURCE C:/backup/shop.sql` |
| 查看 binlog 列表 | `SHOW BINARY LOGS;` |
| 解码 ROW binlog | `mysqlbinlog --base64-output=DECODE-ROWS -vv binlog.000001` |
| 按时间输出 binlog | `mysqlbinlog --start-datetime='2026-01-01 10:00:00' --stop-datetime='2026-01-01 10:30:00' binlog.000001` |

备份文件存在不等于可恢复。定期在隔离环境恢复，并核对库、表、行数、对象和关键业务查询。
