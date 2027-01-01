# 附录 C　与 SQL Server 写法总对照

> 本附录汇总第 1–50 章末尾的差异。左列以 SQL Server 2022/常用 T-SQL 为参照，右列为 MySQL 8.4。两者都在持续演进，迁移前仍要用目标版本测试执行计划、类型边界与并发行为。

## C.1 先建立整体映射

| 主题 | SQL Server | MySQL 8.4 | 章 |
|---|---|---|---|
| 服务器进程 | SQL Server Database Engine 服务 | `mysqld` | 1–3 |
| 默认端口 | TCP 1433 | TCP 3306 | 1、42 |
| 命令行客户端 | `sqlcmd` | `mysql` | 4 |
| 图形工具 | SSMS | DBeaver/MySQL Shell 等 | 5 |
| 数据库与 schema | database 下通常还有 `dbo` 等 schema | database 常直接承担对象命名空间 | 6 |
| 默认存储引擎 | 引擎内部管理 | 表可指定引擎，事务表通常用 InnoDB | 1、10 |
| 元数据 | `sys.*`、`INFORMATION_SCHEMA`、DMV | `information_schema`、`performance_schema`、`sys` | 6、47 |
| 批处理分隔 | `GO` 是客户端/工具批处理分隔符 | `DELIMITER` 是 mysql 客户端结束符设置 | 37 |

不要把 database 与 schema 机械一一对应。SQL Server 常写 `Sales.dbo.Orders`；MySQL 常写 `shop.orders`。

## C.2 标识符、变量和参数

| SQL Server | MySQL 8.4 | 要注意什么 | 章 |
|---|---|---|---|
| `[order]` 或 ANSI 双引号 | `` `order` `` | 最好不用关键字命名对象 | 6 |
| `@local_variable` 是 T-SQL 局部变量 | 存储程序局部变量通常无 `@`；`@v` 是连接级用户变量 | 相同符号含义不同 | 37 |
| 存储过程参数常写 `@id` | 过程参数常命名 `p_id` | MySQL 用 `IN/OUT/INOUT` 声明方向 | 37 |
| ADO.NET 参数 `@id` | MySqlConnector 参数也可写 `@id` | 两者都只能代表值，不能代表表名/列名 | 49 |
| 常见对象名前缀 `dbo.` | 常见库名前缀 `shop.` | 默认上下文来自当前 database | 6、37 |
| Windows 上通常大小写不敏感 | Linux 上表名常区分大小写 | MySQL 项目统一小写下划线 | 6 |

## C.3 建库、建表与自增列

| 目的 | SQL Server | MySQL 8.4 | 章 |
|---|---|---|---|
| 创建数据库 | `CREATE DATABASE demo;` | `CREATE DATABASE demo CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;` | 6–7 |
| 切换数据库 | `USE demo;` | `USE demo;` | 6 |
| 自增列 | `id int IDENTITY(1,1)` | `id INT AUTO_INCREMENT` | 10 |
| 取当前作用域自增值 | `SCOPE_IDENTITY()` 或 `OUTPUT inserted.id` | `LAST_INSERT_ID()`；驱动用 `LastInsertedId` | 11、49 |
| 布尔 | `bit` | `BOOL` 是 `TINYINT(1)` 的同义写法 | 9 |
| 当前时间默认值 | `DEFAULT SYSDATETIME()` | `DEFAULT CURRENT_TIMESTAMP` | 9–10 |
| 自动更新时间 | 常由触发器或 UPDATE 显式设置 | 可用 `ON UPDATE CURRENT_TIMESTAMP` | 9 |
| 查看表定义 | SSMS 脚本、`OBJECT_DEFINITION`、目录视图 | `SHOW CREATE TABLE` | 10 |
| 改列 | `ALTER TABLE ... ALTER COLUMN` | `ALTER TABLE ... MODIFY COLUMN` | 10 |
| 表改名 | `sp_rename` | `RENAME TABLE old TO new` 或 ALTER TABLE RENAME | 10 |
| 删除表（存在才删） | `DROP TABLE IF EXISTS t` | `DROP TABLE IF EXISTS t` | 10 |

### TRUNCATE 与 DDL 事务差异

SQL Server 中许多 DDL 和 `TRUNCATE TABLE` 可以放在显式事务中回滚。MySQL 的许多 DDL 会造成隐式提交，不能按普通 DML 回滚。迁移脚本不要假设两边的 DDL 事务语义相同。

## C.4 数据类型

| 场景 | SQL Server | MySQL 8.4 | 章 |
|---|---|---|---|
| Unicode 可变文本 | `nvarchar(n)` | `VARCHAR(n)` 配合 utf8mb4 | 7–8 |
| Unicode 大文本 | `nvarchar(max)` | `TEXT` / `MEDIUMTEXT` / `LONGTEXT` | 8 |
| 固定精度金额 | `decimal(p,s)` | `DECIMAL(p,s)` | 8 |
| 64 位整数 | `bigint` | `BIGINT`，另有 `UNSIGNED` | 8 |
| 日期 | `date` | `DATE` | 9 |
| 日期时间 | 常用 `datetime2` | 常用 `DATETIME` | 9 |
| 带时区 | `datetimeoffset` | 无直接等价通用列；通常存 UTC DATETIME/TIMESTAMP 并另存时区 | 9 |
| 自动按会话时区转换 | 没有与 MySQL TIMESTAMP 完全相同的常用类型语义 | `TIMESTAMP` 存取时按会话时区转换，且范围较窄 | 9 |
| JSON | 常存 `nvarchar`，用 JSON 函数和约束 | 原生 `JSON` 类型 | 9 |
| 枚举 | 常用字典表/CHECK | 有 `ENUM`，但跨系统设计通常仍优先字典表 | 9 |
| 二进制大对象 | `varbinary(max)` | `BLOB` 系列 | 8 |

MySQL `VARCHAR(50)` 的 50 是字符数；实际字节受字符集影响。迁移 `nvarchar` 时要同时核对字符集、排序规则、索引字节限制和比较语义。

## C.5 INSERT、UPDATE、DELETE 与 upsert

| 目的 | SQL Server | MySQL 8.4 | 章 |
|---|---|---|---|
| 插入并返回 ID | `INSERT ... OUTPUT inserted.id` | INSERT 后 `LAST_INSERT_ID()` / 驱动 `LastInsertedId` | 11、49 |
| 多行 VALUES | `INSERT ... VALUES (...),(...)` | 相同 | 11 |
| UPDATE JOIN | `UPDATE p SET ... FROM product p JOIN ...` | `UPDATE product p JOIN ... ON ... SET ...` | 12 |
| DELETE JOIN | `DELETE p FROM product p JOIN ...` | `DELETE p FROM product p JOIN ...`，细节需重测 | 12 |
| upsert | 可用受控 UPDATE+INSERT、MERGE 等方案 | `INSERT ... ON DUPLICATE KEY UPDATE` | 13 |
| 忽略重复 | 常通过条件/错误处理 | `INSERT IGNORE`，还可能把其他可忽略错误降为警告 | 13 |
| 替换整行 | 没有常用直接等价 | `REPLACE` 本质可能先删后插，自增 ID/外键/触发器会受影响 | 13 |
| 批量导入 | `BULK INSERT`、bcp | `LOAD DATA [LOCAL] INFILE` | 13 |
| 安全更新保护 | SSMS/事务/权限与流程 | mysql 客户端可用 safe-updates | 12 |

不要把 `MERGE` 与 `ON DUPLICATE KEY UPDATE` 当逐字翻译。触发条件、并发、返回结果和触发器行为都要按业务重新设计。

## C.6 SELECT、分页与 NULL

| 目的 | SQL Server | MySQL 8.4 | 章 |
|---|---|---|---|
| 前 N 行 | `SELECT TOP (10) ...` | `SELECT ... LIMIT 10` | 16 |
| 分页 | `ORDER BY ... OFFSET 20 ROWS FETCH NEXT 10 ROWS ONLY` | `ORDER BY ... LIMIT 10 OFFSET 20` | 16 |
| 变量赋值式 SELECT | `SELECT @v=col ...` | 过程内 `SELECT col INTO v ...` | 37–38 |
| NULL 判断 | `IS NULL` / `IS NOT NULL` | 相同 | 15 |
| NULL 替代 | `ISNULL(x,0)` 或 `COALESCE` | `IFNULL(x,0)` 或 `COALESCE` | 17 |
| 条件表达式 | `CASE`; `IIF` | `CASE`; `IF` | 17 |
| 不等于 | `<>`（也常接受 `!=`） | `<>` 或 `!=` | 15 |
| 模式匹配 | `LIKE`，字符类支持行为与排序规则相关 | `LIKE` 支持 `%`、`_`，无 SQL Server 风格字符类语义 | 15 |
| 字符串连接 | `CONCAT` 或 `+` | `CONCAT` / `CONCAT_WS`；`+` 是数值运算 | 17 |

两边都遵守 SQL 的三值逻辑。`NOT IN` 子查询只要含 NULL，就可能一行也不返回；优先明确排除 NULL 或使用 `NOT EXISTS`。

## C.7 字符串、数字与日期函数

| SQL Server | MySQL 8.4 | 章 |
|---|---|---|
| `LEN(s)` | `CHAR_LENGTH(s)` | 17 |
| `DATALENGTH(s)` | `LENGTH(s)` 返回字节数 | 17 |
| `SUBSTRING(s,start,len)` | 同名同类写法，起点均从 1 开始 | 17 |
| `CHARINDEX(find,s)` | `LOCATE(find,s)` | 17 |
| `LTRIM` / `RTRIM` / `TRIM` | `TRIM` 及相关写法 | 17 |
| `ISNULL(v,x)` | `IFNULL(v,x)` | 17 |
| `GETDATE()` / `SYSDATETIME()` | `NOW()` | 18 |
| `CAST(GETDATE() AS date)` | `CURDATE()` | 18 |
| `DATEADD(day,7,d)` | `DATE_ADD(d,INTERVAL 7 DAY)` | 18 |
| `DATEDIFF(day,a,b)` | `DATEDIFF(b,a)`，仅天数且参数顺序不同 | 18 |
| `DATEDIFF(month,a,b)` | `TIMESTAMPDIFF(MONTH,a,b)` | 18 |
| `EOMONTH(d)` | `LAST_DAY(d)` | 18 |
| `FORMAT` / `CONVERT` | `DATE_FORMAT(d,'%Y-%m')` | 18 |

SQL Server `DATEDIFF` 计算跨过的指定日期边界；MySQL `DATEDIFF` 只返回日期天数差。月、小时等单位应使用 `TIMESTAMPDIFF` 并用边界日期重测。

## C.8 聚合与 GROUP BY

| SQL Server | MySQL 8.4 | 要注意什么 | 章 |
|---|---|---|---|
| `COUNT_BIG(*)` 可返回 bigint | `COUNT(*)` 返回 BIGINT | 类型映射到 C# 时核对范围 | 19 |
| 标准聚合忽略 NULL | 相同 | `COUNT(*)` 与 `COUNT(col)` 都有差别 | 19 |
| 空集 `SUM` 返回 NULL | 相同 | 需要 0 时用 COALESCE | 19 |
| GROUP BY 严格要求非聚合列 | `ONLY_FULL_GROUP_BY` 默认启用并执行类似检查 | 不要关闭模式掩盖不确定查询 | 20 |
| `ROLLUP(a,b)` / GROUPING SETS | `GROUP BY a,b WITH ROLLUP` | MySQL 能力与语法范围不同 | 20 |
| `HAVING` | `HAVING` | 都在分组后筛选 | 20 |

## C.9 JOIN、子查询与集合

| 目的 | SQL Server | MySQL 8.4 | 章 |
|---|---|---|---|
| 内/左/右连接 | `INNER/LEFT/RIGHT JOIN` | 相同核心语法 | 21–22 |
| 全外连接 | `FULL OUTER JOIN` | 没有直接 FULL JOIN，常用左右结果配合 UNION 模拟 | 22 |
| CROSS APPLY / OUTER APPLY | `APPLY` | 没有逐字等价；按场景改写相关子查询、LATERAL 派生表或窗口查询 | 23 |
| `EXISTS` / `IN` | 支持 | 支持 | 23 |
| 合并去重 | `UNION` | `UNION` | 23 |
| 合并不去重 | `UNION ALL` | `UNION ALL` | 23 |
| EXCEPT | `EXCEPT` | 支持 `EXCEPT`；8.4 也支持 `EXCEPT ALL`，仍需核对重复行语义 | 23 |
| INTERSECT | `INTERSECT` | 支持 `INTERSECT`；8.4 也支持 `INTERSECT ALL`，仍需核对优先级与重复行 | 23 |

模拟 FULL JOIN 时要处理重复行和 NULL 键，不能只把 LEFT JOIN 与 RIGHT JOIN 无条件 `UNION ALL`。

## C.10 CTE 与窗口函数

| SQL Server | MySQL 8.4 | 章 |
|---|---|---|
| `WITH cte AS (...)` | 相同基本写法 | 24 |
| 递归 CTE 不写 RECURSIVE | 必须写 `WITH RECURSIVE` | 24 |
| `MAXRECURSION` 查询提示 | `cte_max_recursion_depth` 控制深度 | 24 |
| `ROW_NUMBER/RANK/DENSE_RANK` | 同名窗口函数 | 25 |
| `LAG/LEAD` | 同名窗口函数 | 25 |
| `SUM() OVER(...)` | 同类写法 | 25 |
| 窗口 frame 默认值 | 有自身规则 | 也有自身规则 | 25 |

窗口函数迁移时要显式写稳定排序键和需要的 `ROWS BETWEEN ...` frame，不要依赖默认 frame 恰好相同。

## C.11 约束、外键与表设计

| SQL Server | MySQL 8.4 | 章 |
|---|---|---|
| 主键、UNIQUE、CHECK | 同类约束 | 26 |
| SQL Server UNIQUE 对 NULL 有其索引语义 | MySQL UNIQUE 通常允许多个 NULL | 26 |
| 过滤唯一索引可表达“非 NULL 唯一” | 无直接相同过滤索引语法 | 需改表设计、生成列或业务策略 | 26、30 |
| `ON DELETE NO ACTION/CASCADE/SET NULL` | `RESTRICT/CASCADE/SET NULL` 等 | 27 |
| 关闭约束可用 NOCHECK 且有可信状态 | `foreign_key_checks` 是会话/全局检查开关 | 不要用关闭检查制造孤儿数据 | 27 |
| 一对多、多对多设计 | 关系建模原则相同 | 28 |

MySQL 早期版本曾解析但不执行 CHECK；8.0.16 起会执行。迁移旧系统时应检查历史数据，而不是假设约束一直有效。

## C.12 索引与执行计划

| SQL Server | MySQL 8.4 | 章 |
|---|---|---|
| 聚集索引可独立选择，堆表也存在 | InnoDB 表数据按主键聚簇；无显式主键时会选择/生成聚簇键 | 29 |
| 非聚集索引叶子保存行定位信息 | InnoDB 二级索引叶子保存主键值 | 29 |
| `INCLUDE` 覆盖列 | 没有同名 INCLUDE；覆盖列放入索引键结构 | 30 |
| 过滤索引 `WHERE ...` | 无直接等价 | 30 |
| 图形/实际执行计划 | `EXPLAIN`、`EXPLAIN FORMAT=JSON` | 31 |
| Actual Execution Plan | `EXPLAIN ANALYZE` 会执行并给实际迭代信息 | 31 |
| Query Store、DMV、Extended Events | performance_schema、sys、慢查询日志 | 32 |
| 参数嗅探是常见主题 | 优化器与预处理语句行为不同 | 不要照搬 SQL Server 诊断结论 | 31–32 |

SQL Server 的 clustered/nonclustered 与 InnoDB 的 clustered/secondary 只可用于建立直觉，页结构、统计信息、优化器和锁行为并不相同。

## C.13 事务、隔离和锁

| SQL Server | MySQL 8.4 | 章 |
|---|---|---|
| `BEGIN TRANSACTION` | `START TRANSACTION` 或 `BEGIN` | 33 |
| `COMMIT` / `ROLLBACK` | 相同关键字 | 33 |
| `@@TRANCOUNT` 与嵌套事务计数 | 不提供独立嵌套提交语义 | 33、50 |
| 常用默认隔离级别 READ COMMITTED | InnoDB 默认 REPEATABLE READ | 34 |
| READ COMMITTED 默认常用锁式读，RCSI/SNAPSHOT 可启用版本读 | InnoDB 一致性读主要基于 MVCC | 34 |
| `WITH (UPDLOCK)` 等锁提示 | `SELECT ... FOR UPDATE` | 35 |
| `NOWAIT`、`READPAST` 等有 T-SQL 写法 | `NOWAIT`、`SKIP LOCKED` 有 MySQL 写法与限制 | 35 |
| 死锁图/Extended Events | `SHOW ENGINE INNODB STATUS`、performance_schema | 35 |
| 1205 在 SQL Server 是死锁受害者错误 | MySQL 1205 是锁等待超时；MySQL 1213 才是死锁 | 35、附录 B |

错误号绝不能跨数据库套用。SQL Server Error 1205 与 MySQL Error 1205 含义不同。

## C.14 视图、过程、函数与触发器

| 主题 | SQL Server | MySQL 8.4 | 章 |
|---|---|---|---|
| 创建视图 | `CREATE VIEW dbo.v AS ...` | `CREATE VIEW v AS ...` | 36 |
| schema binding / indexed view | 有 `SCHEMABINDING` 和索引视图规则 | 没有直接等价机制 | 36 |
| 调用过程 | `EXEC dbo.p @x=1` | `CALL p(1)` | 37 |
| OUT 参数 | 参数后写 `OUTPUT` | 定义时写 `OUT`，另有 `INOUT` | 37 |
| 局部变量 | `DECLARE @v int` | `DECLARE v INT`，仅存储程序块内 | 37 |
| 分支 | `IF ... BEGIN ... END` | `IF ... THEN ... END IF` | 38 |
| 循环 | `WHILE` | `WHILE`、`LOOP` 等 | 38 |
| 异常处理 | `TRY...CATCH`、`THROW` | `DECLARE ... HANDLER`、`SIGNAL`、`RESIGNAL` | 38 |
| 标量函数特征 | 可声明 schema binding 等 | `DETERMINISTIC`、`NO SQL`、`READS SQL DATA` 等 | 39 |
| 触发器伪表 | `inserted` / `deleted` 可含多行 | `NEW` / `OLD` 是行级上下文 | 39 |
| DML 触发器粒度 | 语句级触发，一次处理多行 | `FOR EACH ROW` | 39 |

迁移触发器时最危险的是粒度差异。SQL Server 触发器必须正确处理 inserted/deleted 多行；MySQL 触发器则对受影响的每行执行。

## C.15 用户、认证、权限和远程连接

| SQL Server | MySQL 8.4 | 章 |
|---|---|---|
| login 与 database user 分层 | 账号由 `用户名@来源主机` 标识 | 40 |
| Windows/AD 集成认证常见 | 社区部署常用 MySQL 认证插件 | 40 |
| server role / database role | 全局权限、库/表/列权限、角色 | 41 |
| `GRANT SELECT ON schema::dbo` 等 | `GRANT SELECT ON shop.* TO 'u'@'host'` | 41 |
| 登录名本身不含来源 IP | 来源主机参与账号匹配 | 40、42 |
| SQL Server Configuration Manager 启用 TCP/IP | `bind-address` 控制监听范围 | 42 |
| Windows 防火墙放 1433 | 主机/云防火墙放 3306 | 42 |
| 不建议远程 sa | 不建议远程 root | 42 |

MySQL `'app'@'localhost'` 与 `'app'@'10.0.0.%'` 是两个账号。只改防火墙或 bind-address 不能替代创建精确来源账号。

## C.16 备份、恢复与日志链

| SQL Server | MySQL 8.4 | 章 |
|---|---|---|
| 完整/差异/事务日志备份 | `mysqldump` 是逻辑备份；物理备份需其他工具/方案 | 43 |
| `BACKUP DATABASE` | `mysqldump --single-transaction ...` | 43 |
| `RESTORE DATABASE` | `mysql db < dump.sql` 或客户端 SOURCE | 44 |
| 事务日志备份链和 STOPAT | 全量备份 + binlog，`mysqlbinlog` 截止位置/时间 | 45 |
| LSN | binlog 文件与 position/GTID | 45 |
| SQL Server Agent | Windows Task Scheduler 或 cron/systemd timer | 46 |
| SQL Server Error Log | MySQL error log，路径看 `@@log_error` | 47 |
| `sp_who2`、DMV、KILL session_id | PROCESSLIST、`KILL QUERY id` / `KILL id` | 47 |
| max server memory 等容量配置 | `innodb_buffer_pool_size` 等 | 47 |
| CU/GDR 维护 | 8.4.x LTS 小版本维护 | 47 |

`mysqldump` 不等价于 SQL Server 原生完整备份的所有能力。RPO/RTO、数据规模、锁影响和恢复时间必须通过真实恢复演练确定。

## C.17 C# ADO.NET 对照

| SQL Server / Microsoft.Data.SqlClient | MySQL / MySqlConnector 3.1.1 | 章 |
|---|---|---|
| `SqlConnection` | `MySqlConnection` | 48 |
| `SqlConnectionStringBuilder` | `MySqlConnectionStringBuilder` | 48 |
| `SqlCommand` | `MySqlCommand` | 49 |
| `SqlDataReader` | `MySqlDataReader` | 49 |
| `SqlException.Number` | `MySqlException.Number` | 48 |
| `SqlDbType` | `MySqlDbType` | 49 |
| `ExecuteScalarAsync` | 同名方法 | 48 |
| `ExecuteReaderAsync` | 同名方法 | 49 |
| `ExecuteNonQueryAsync` | 同名方法 | 49 |
| `DBNull.Value` | 相同 ADO.NET 空值对象 | 49 |
| `SqlTransaction` | `MySqlTransaction` | 50 |
| `CommandType.StoredProcedure` | 相同枚举值与调用模型 | 50 |
| OUTPUT/`SCOPE_IDENTITY()` | `MySqlCommand.LastInsertedId` | 49 |

生命周期原则相同：短时创建并打开连接，及时 Dispose，由连接池复用物理连接。不要把一个 Connection 单例给并发请求共用。

## C.18 迁移时最容易误判的项目

| 误判 | 应采取的检查 |
|---|---|
| “语法能执行，结果就一样” | 对 NULL、排序相同值、日期边界、排序规则、整数范围做结果集对比 |
| “都有事务，DDL 也能同样回滚” | 列出每条 DDL 的隐式提交行为，在隔离环境演练失败恢复 |
| “都有索引，原索引直接照搬” | 用 MySQL 真实数据跑 EXPLAIN ANALYZE，重新设计联合索引顺序 |
| “默认隔离级别差不多” | 明确 SQL Server 与 MySQL 实例实际设置，做并发读写测试 |
| “错误号可以沿用” | 按数据库产品分别映射；尤其不要混淆 1205 |
| “字符串都是 Unicode” | 核对 utf8mb4、列/连接排序规则、长度单位和索引限制 |
| “TOP 换 LIMIT 就完成分页” | 加唯一稳定排序；深分页改游标方式 |
| “过程和触发器逐字翻译” | 重做事务边界、异常处理、参数方向和触发器粒度测试 |
| “备份文件生成就是成功” | 隔离恢复并核对对象、数据、账号、过程和业务查询 |
| “先给 ALL，稳定后再收权” | 从最小权限脚本开始，用拒绝测试证明边界 |

## C.19 一页迁移核对表

- [ ] 所有对象名改为一致的小写下划线，并处理关键字与大小写。
- [ ] `nvarchar` 已按 utf8mb4、排序规则、字符数和索引字节重新核对。
- [ ] `IDENTITY`、返回新 ID、序列生成策略已重写并发测试。
- [ ] `TOP/OFFSET` 已改为稳定 `ORDER BY ... LIMIT`，没有无序分页。
- [ ] `GETDATE/DATEADD/DATEDIFF/EOMONTH` 已按边界日期验证。
- [ ] FULL JOIN、APPLY、EXCEPT、INTERSECT 已按结果语义改写。
- [ ] `ISNULL`、字符串 `+`、方括号、`GO` 等 T-SQL 写法已替换。
- [ ] MERGE/upsert 已按唯一键、并发和重复请求重新设计。
- [ ] 索引已用 MySQL 执行计划与真实数据验证，没有机械复制 INCLUDE/过滤索引。
- [ ] 默认隔离级别、锁语句、死锁重试和事务长度已做并发测试。
- [ ] DDL 隐式提交与发布失败回退已经演练。
- [ ] 过程参数、异常处理、DEFINER 与触发器行级语义已经核对。
- [ ] 程序账号按 `用户@来源` 创建，并通过正向/拒绝测试验证最小权限。
- [ ] 备份、binlog、恢复时间点和恢复验收已经完整演练。
- [ ] C# 驱动异常号、连接字符串、参数类型、NULL 和连接池容量已经重测。
