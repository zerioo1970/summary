# MySQL 8.4 新手教程

> **版本基线**
> - 数据库：MySQL 8.4 LTS 社区版（写作时 8.4.13，标准支持到 2029-04-30）
> - 练习环境：Windows 11 + MySQL 8.4 官方 MSI 安装包（带 MySQL Configurator）；服务器部分用 Ubuntu 26.04 LTS（官方软件源里是 8.4.13.1）
> - 客户端：`mysql` 命令行客户端为主，图形工具用 DBeaver 社区版（写作时 26.3.1）
> - 第十三部分 C# 程序：.NET 10 + C# 14 + Visual Studio 2026 + MySqlConnector 3.1.1（NuGet 包）
> - 正文里的输出都在 MySQL 8.4.13 上实测；Windows 安装界面和图形工具界面无法在写作环境实测，用 HTML 画示意图并注明

## PDF 下载

- [下载《MySQL 8.4 新手教程》完整 PDF](MySQL8.4新手教程.pdf)：A4 版式，607 页，约 26 MB；含可点击目录、标题书签、页码、50 章正文、附录 A–D 和全部 360 张图。
- PDF 生成和检查方法见 [`tools/pdf/README.md`](tools/pdf/README.md)。

## 这本教程写给谁

- 要在工作中用 MySQL 的新手：写查询、建表、改数据，能自己装好、备份好一个 MySQL。
- 学完能满足日常应用开发：设计表、写各种查询、建索引让查询变快、用事务保证数据正确、管理账号权限、定时备份和出错时恢复。
- 用过 SQL Server 的读者，每章末尾的「和 SQL Server 不同的地方」会列出写法差别；附录 C 把这些差别集中成一张速查表。
- 以后升级到 9.7 LTS 时，本书的内容基本都能照样用（附录 D 列出要改的地方）。

## 每章怎么写

| 顺序 | 小节 | 写什么 |
|---|---|---|
| 1 | 这一章学什么 | 学完能做到什么 |
| 2 | 开始之前 | 需要先完成哪一章、准备什么 |
| 3 | 原理 | 它是什么、为什么这样设计，配图说明 |
| 4 | 功能和目的 | 能做什么、什么时候用、**什么时候不该用** |
| 5 | 小例子 | 每个知识点先给一个最小的例子：完整 SQL + 实测输出 + 逐行解释 + **看到什么算做对**；再故意改错一处，看报错是什么、为什么 |
| 6 | ⚠ 常见问题 | 每个问题固定写：现象 → 原因 → 处理步骤 → 怎样算处理好 → 怎样预防 |
| 7 | 🎯 动手练习 | 1–2 题，每题带验收标准 |
| 8 | 📌 一句话总结 | |
| 9 | 和 SQL Server 不同的地方 | 小表：SQL Server 怎么写 → MySQL 怎么写 → 要注意什么；本章没有差别时写明「本章内容和 SQL Server 没有明显差别」 |
| 10 | 下一章 | |
| 11 | 参考答案 | 放在文末，和正文隔开 |

其他约定：

- **多配图**：原理图（B+ 树、JOIN 配对、事务隔离、备份流程等）用 HTML 画成 PNG；流程用 Mermaid；安装和图形工具界面用 HTML 示意图，图下注明「示意图，与真实界面可能有细节差异」。
- **多举小例子**：每个知识点至少一个能直接复制运行的小例子，结果用表格形式的实测输出。
- 执行位置标在命令前：`PS C:\Users\zhang>`（Windows PowerShell）、`mysql>`（MySQL 客户端）、`ubuntu@web01:~$`（Ubuntu 服务器）。
- 文件组织：正文 `docs/第NN章-标题.md`，图片 `docs/images/chNN-序号-中文名.png`，SQL 脚本 `code/chNN/`，示例库脚本 `code/sql/`。

## 示例数据库

全书用同一个小型销售库 `shop`，第 10 章建好，后面各章在它上面练习。表名和列名用小写英文加下划线（MySQL 的习惯写法，第 6 章讲原因），数据用中文。

| 表 | 内容 | 行数 |
|---|---|---|
| `dept` | 部门（带上级部门，第 24 章用来查部门树） | 6 |
| `employee` | 员工（销售员） | 10 |
| `customer` | 客户（医院、经销商） | 12 |
| `category` | 产品分类：主机、探头、耗材 | 3 |
| `product` | 产品（编码、名称、价格、库存） | 15 |
| `orders` | 订单（客户、销售员、下单时间、状态） | 30 |
| `order_item` | 订单明细（产品、数量、单价） | 80 |

`code/sql/00-reset-shop.sql` 可以随时把示例库恢复到初始状态，练习改坏了就重新运行。

## 最短路径和完整路径

- **最短路径**：第 1、2、4、6–8、10–12、14–16、19–22、26–27、29–31、33、40–41、43–44 章，共 26 章。各章标注用时合计约 31 小时，按每天 2 小时约 16 天。学完能装好 MySQL、建表、写日常的增删改查和多表查询、建索引、用事务、给程序建账号、备份和恢复。
- **完整路径**：50 章 + 4 个附录。50 章标注用时合计约 63 小时，附录按需查阅；按每天 2 小时约 32 天完成正文。

## 进度表

| 部分 | 章 | 约用时 | 状态 |
|---|---|---|---|
| 一 认识和安装 | 1–5 | 5 小时 | ✅ |
| 二 数据库和表 | 6–10 | 5.5 小时 | ✅ |
| 三 增删改 | 11–13 | 3 小时 | ✅ |
| **四 查询基础** | **14–18** | 5.5 小时 | ✅ |
| **五 汇总和分组** | **19–20** | 2.5 小时 | ✅ |
| 六 多表查询 | 21–25 | 6.5 小时 | ✅ |
| 七 约束和表设计 | 26–28 | 3.5 小时 | ✅ |
| **八 索引** | **29–32** | 5.5 小时 | ✅ |
| **九 事务和锁** | **33–35** | 3.5 小时 | ✅ |
| 十 视图、存储过程、触发器 | 36–39 | 4 小时 | ✅ |
| 十一 用户和权限 | 40–42 | 2.5 小时 | ✅ |
| **十二 备份恢复和日常维护** | **43–47** | 5 小时 | ✅ |
| 十三 用 C# 程序连接 MySQL | 48–50 | 3 小时 | ✅ |
| 附录 | A–D | 按需查阅 | ✅ |

状态：✅ 已完成

## 目录

### 第一部分 认识和安装

1. [MySQL 是什么：服务器和客户端](docs/第01章-MySQL是什么.md)
   - 客户端通过 3306 端口发 SQL，服务器 mysqld 执行后返回结果；数据库、表、行、列的关系；InnoDB 存储引擎是什么
   - 版本怎么选：LTS 和创新版，社区版和企业版，为什么本书选 8.4
2. [在 Windows 11 上安装 MySQL 8.4](docs/第02章-在Windows11上安装MySQL.md)
   - 下载 MSI 安装包、安装、用 MySQL Configurator 设置：root 密码、Windows 服务名 `MySQL84`、端口、开机自启
   - 装好后确认：服务在运行、3306 在监听、`mysql --version`；把 bin 目录加进 PATH
3. [在 Ubuntu 26.04 服务器上安装 MySQL 8.4](docs/第03章-在Ubuntu服务器上安装MySQL.md)
   - `apt install mysql-server`、`systemctl status mysql`；为什么 Ubuntu 上的 root 不用密码就能登录（`auth_socket` 认证）
   - `mysql_secure_installation` 每一问的作用；Windows 和 Ubuntu 上文件位置对照
4. [用 mysql 命令行客户端连接](docs/第04章-用mysql命令行客户端连接.md)
   - `mysql -u root -p`、`-h`、`-P`、`-D` 的作用；提示符 `mysql>` 和 `->`；分号、`\G` 竖着显示、`\c` 取消、`exit`
   - `SELECT VERSION(), NOW(), USER();` 第一条查询；ERROR 1045 密码错、ERROR 2003 连不上的处理
5. [图形工具 DBeaver 和配置文件](docs/第05章-图形工具DBeaver和配置文件.md)
   - 安装 DBeaver 社区版、新建 MySQL 连接（首次连接下载驱动、`allowPublicKeyRetrieval` 提示）、执行 SQL、看表结构和数据；什么时候用图形工具、什么时候用命令行
   - 配置文件 `my.ini`（Windows）和 `my.cnf`（Ubuntu）在哪里、怎样改、改完要重启服务；`SHOW VARIABLES` 查当前值

### 第二部分 数据库和表

6. [数据库：CREATE、USE、SHOW、DROP](docs/第06章-数据库.md)
   - 一个数据库在磁盘上就是数据目录里的一个文件夹；`information_schema`、`mysql`、`performance_schema`、`sys` 四个系统库是做什么的
   - 名字的规则：反引号、Linux 上表名区分大小写（`lower_case_table_names`），所以统一用小写加下划线
7. [字符集和排序规则：utf8mb4](docs/第07章-字符集和排序规则.md)
   - 字符集是什么、乱码怎样产生（存进去和读出来用的字符集不一致）；`utf8` 和 `utf8mb4` 的区别，为什么 emoji 和部分生僻字存不进 `utf8`
   - 排序规则 `utf8mb4_0900_ai_ci`：`ai` 不区分重音、`ci` 不区分大小写，所以 `'abc' = 'ABC'` 成立；需要区分时怎么办
8. [数据类型（一）：数字和字符串](docs/第08章-数据类型一数字和字符串.md)
   - `INT`、`BIGINT`、`TINYINT`、`UNSIGNED`；钱用 `DECIMAL(10,2)`，不用 `FLOAT`/`DOUBLE`（实测 0.1 + 0.2 的结果）
   - `CHAR` 和 `VARCHAR`、`VARCHAR(50)` 的 50 是字符数不是字节数；`TEXT` 什么时候用；超长时严格模式报错 1406
9. [数据类型（二）：日期时间、布尔、JSON](docs/第09章-数据类型二日期时间布尔JSON.md)
   - `DATE`、`TIME`、`DATETIME`、`TIMESTAMP` 的区别，`TIMESTAMP` 跟着时区变、2038 年上限；`DEFAULT CURRENT_TIMESTAMP` 和 `ON UPDATE`
   - `BOOL` 其实是 `TINYINT(1)`；`ENUM` 为什么慎用；`JSON` 列和 `->>` 取值（只简单介绍）
10. [建表和改表：建好示例库 shop](docs/第10章-建表和改表.md)
    - `CREATE TABLE`：主键、`AUTO_INCREMENT`、`NOT NULL`、`DEFAULT`、`COMMENT`；`SHOW CREATE TABLE`、`DESC`
    - `ALTER TABLE` 加列、改列、删列、改名；`DROP TABLE` 和 `TRUNCATE` 的区别；运行 `00-reset-shop.sql` 建好全部 7 张表

### 第三部分 增删改

11. [插入数据：INSERT](docs/第11章-插入数据.md)
    - 单行、多行、指定列名（为什么一定要写列名）；自增列和 `LAST_INSERT_ID()`；不给值时用默认值
    - 严格模式 `sql_mode`：为什么 8.4 插入错误数据会直接报错，而网上老教程说会“自动截断”
12. [修改和删除：UPDATE、DELETE](docs/第12章-修改和删除数据.md)
    - 一定要带 `WHERE`；先用同样条件 `SELECT` 看一遍再改；一次改多列、按计算结果改（库存减数量）
    - 忘写 `WHERE` 的后果和保护办法（`--safe-updates`、事务里先试）；用 `JOIN` 按另一张表的数据修改
13. [插入或更新：ON DUPLICATE KEY UPDATE 和导入 CSV](docs/第13章-插入或更新和导入CSV.md)
    - 数据不存在就插入、存在就更新；`INSERT IGNORE` 和 `REPLACE` 的区别，`REPLACE` 实际是先删后插（自增 ID 会变）
    - 用 `LOAD DATA` 把 CSV 文件导入表，`secure_file_priv` 限制和 `LOCAL` 选项

### 第四部分 查询基础

14. [SELECT 是怎样执行的](docs/第14章-SELECT怎样执行.md)
    - 书写顺序和执行顺序不同：FROM → WHERE → SELECT → ORDER BY → LIMIT（配图），所以 WHERE 里不能用列别名
    - 选列、计算列、列别名、`DISTINCT` 去重；为什么程序里不要写 `SELECT *`
15. [WHERE 条件](docs/第15章-WHERE条件.md)
    - 比较运算、`AND`/`OR` 的优先级（不加括号查错数据的例子）、`IN`、`BETWEEN`、`LIKE` 的 `%` 和 `_`
    - `NULL` 不能用 `=` 比较：`IS NULL`、三值逻辑，`NOT IN` 遇到 NULL 一行都查不出来
16. [排序和分页：ORDER BY、LIMIT](docs/第16章-排序和分页.md)
    - 多列排序、升序降序、NULL 排在哪里；排序列有相同值时每次顺序可能不同
    - `LIMIT 10 OFFSET 20` 分页公式；页数很大时为什么慢，改用“上一页最后一个 ID”的写法
17. [常用函数（一）：字符串、数值、条件](docs/第17章-常用函数一字符串数值条件.md)
    - `CONCAT`、`CONCAT_WS`、`SUBSTRING`、`REPLACE`、`TRIM`、`LENGTH` 和 `CHAR_LENGTH`（中文的区别）；`ROUND`、`TRUNCATE`、`ABS`
    - `IFNULL`、`COALESCE`、`IF`、`CASE WHEN`：把状态码显示成中文、把 NULL 显示成 0
18. [常用函数（二）：日期和时间](docs/第18章-常用函数二日期和时间.md)
    - `NOW`、`CURDATE`、`DATE_FORMAT`、`DATE_ADD`/`DATE_SUB`、`DATEDIFF`、`TIMESTAMPDIFF`、`LAST_DAY`
    - 按日期范围查询的正确写法：`>= '2026-12-01' AND < '2027-01-01'`，为什么 `BETWEEN` 和 `DATE(列)` 会漏数据或用不上索引

### 第五部分 汇总和分组

19. [聚合函数：COUNT、SUM、AVG、MAX、MIN](docs/第19章-聚合函数.md)
    - `COUNT(*)`、`COUNT(列)`、`COUNT(DISTINCT 列)` 的区别；聚合函数怎样对待 NULL（AVG 的分母不算 NULL）
    - 没有数据时 `SUM` 返回 NULL 而不是 0
20. [分组：GROUP BY、HAVING](docs/第20章-分组.md)
    - 分组原理图：先分成一堆一堆，再对每堆汇总；按客户、按月份统计销售额
    - `ONLY_FULL_GROUP_BY` 报错 1055 是什么意思；`WHERE` 和 `HAVING` 的区别；`WITH ROLLUP` 加合计行

### 第六部分 多表查询

21. [内连接：INNER JOIN](docs/第21章-内连接.md)
    - 原理图：两张表的行按 `ON` 条件配对；表别名；三张表连接（订单 + 客户 + 员工）
    - 忘写 `ON` 条件得到“笛卡尔积”（行数相乘）的例子
22. [外连接：LEFT JOIN](docs/第22章-外连接.md)
    - 左表的行全部保留、右表没配上的填 NULL；查“没有下过订单的客户”
    - 条件写在 `ON` 里和写在 `WHERE` 里结果不同；MySQL 没有 `FULL JOIN`，用 `UNION` 代替；自连接查员工的上级
23. [子查询和 UNION](docs/第23章-子查询和UNION.md)
    - 标量子查询、`IN` 子查询、`EXISTS`、放在 FROM 里的派生表；什么时候改写成 JOIN
    - `UNION` 和 `UNION ALL` 的区别（去重要排序，更慢）
24. [公用表表达式：WITH](docs/第24章-WITH与递归CTE.md)
    - 用 `WITH` 把复杂查询拆成几步，代替多层嵌套子查询
    - 递归 CTE：查一个部门及它下面的所有部门；递归深度上限 `cte_max_recursion_depth`
25. [窗口函数](docs/第25章-窗口函数.md)
    - 和 GROUP BY 的区别：汇总后不减少行数（配图）；`ROW_NUMBER`、`RANK`、`DENSE_RANK`
    - `SUM() OVER` 累计销售额、`PARTITION BY` 每个销售员的前 3 名订单、`LAG` 和上月比较

### 第七部分 约束和表设计

26. [约束：主键、唯一、非空、CHECK](docs/第26章-约束.md)
    - 约束是数据库替你把关；`UNIQUE` 报错 1062；`CHECK`（8.0.16 起才真正检查，老教程说 MySQL 忽略 CHECK 已过时）
    - 主键用自增整数还是业务编码，各自的好处
27. [外键与 ON DELETE](docs/第27章-外键与删除策略.md)
    - `FOREIGN KEY`、报错 1451（还有子记录不能删）和 1452（父记录不存在）
    - `ON DELETE RESTRICT`/`CASCADE`/`SET NULL` 的区别；什么时候不建外键
28. [表设计入门](docs/第28章-表设计入门.md)
    - 用例子讲三范式：同一个信息只存一处；一对多、多对多（中间表）怎样建
    - 示例库 shop 的 ER 图逐张表讲设计理由；命名规范；什么时候可以故意冗余（订单明细里存下单时的单价）

### 第八部分 索引

29. [索引的原理](docs/第29章-索引原理.md)
    - 没有索引时逐行找（全表扫描）；B+ 树图解：为什么几百万行也只要查三四层
    - InnoDB 的聚簇索引（主键索引的叶子就是整行数据）和二级索引（存的是主键，要“回表”）
30. [创建和使用索引](docs/第30章-创建和使用索引.md)
    - `CREATE INDEX`、`SHOW INDEX`、`DROP INDEX`；唯一索引
    - 联合索引和最左前缀原则（配图）；覆盖索引不用回表；索引不是越多越好（写入变慢、占空间）
31. [EXPLAIN 与 EXPLAIN ANALYZE](docs/第31章-EXPLAIN与EXPLAIN-ANALYZE.md)
    - `type`（ALL、index、range、ref、const）、`key`、`rows`、`Extra`（Using index、Using filesort、Using temporary）
    - `EXPLAIN ANALYZE` 看实际执行时间；加索引前后对比（10 万行测试数据）
32. [索引失效和慢查询日志](docs/第32章-索引失效和慢查询日志.md)
    - 索引用不上的常见写法：列上套函数、隐式类型转换（字符串列和数字比较）、`LIKE '%关键字'`、`OR`
    - 开启慢查询日志 `slow_query_log`、`long_query_time`，找到慢 SQL → EXPLAIN → 加索引的固定步骤

### 第九部分 事务和锁

33. **[事务](docs/第33章-事务.md)** ✅
    - 转账和扣库存的例子：几条 SQL 要么全成功要么全不做；ACID 四个字母各是什么
    - `START TRANSACTION`、`COMMIT`、`ROLLBACK`、`autocommit`；`CREATE`/`ALTER` 等语句会自动提交，不能回滚
34. **[隔离级别和 MVCC](docs/第34章-隔离级别和MVCC.md)** ✅
    - 开两个窗口演示脏读、不可重复读、幻读；四个隔离级别，MySQL 默认 `REPEATABLE READ`
    - MVCC 原理图：每个事务看到的是它开始时的“快照”；为什么长时间不提交的事务有害
35. **[锁和死锁](docs/第35章-锁和死锁.md)** ✅
    - 行锁：两个窗口同时改同一行，后一个等待；`SELECT … FOR UPDATE` 先锁再改；锁等待超时报错 1205
    - 演示死锁和报错 1213，MySQL 自动回滚其中一个；`SHOW ENGINE INNODB STATUS` 看最近一次死锁；减少死锁的写法

### 第十部分 视图、存储过程、触发器

36. **[视图](docs/第36章-视图.md)** ✅
    - 视图就是保存起来的查询；用来简化常用报表和限制能看到的列
    - 视图里不存数据；哪些视图可以 UPDATE；视图套视图为什么会变慢
37. **[存储过程（一）：创建和调用](docs/第37章-存储过程一创建和调用.md)** ✅
    - `DELIMITER` 为什么要改；`CREATE PROCEDURE`、`CALL`；`IN`、`OUT`、`INOUT` 参数
    - 两种变量：`DECLARE` 的局部变量和 `@` 开头的用户变量；`SHOW CREATE PROCEDURE`、`DROP PROCEDURE`
38. **[存储过程（二）：流程控制和错误处理](docs/第38章-存储过程二流程控制和错误处理.md)** ✅
    - `IF`、`CASE`、`WHILE`、`LOOP`；游标逐行处理（简单介绍，能用一条 SQL 就不用游标）
    - `DECLARE … HANDLER` 出错时回滚、`SIGNAL` 主动报错；写一个“下单扣库存”的存储过程
39. **[函数和触发器](docs/第39章-函数和触发器.md)** ✅
    - `CREATE FUNCTION`：`DETERMINISTIC`、开启 binlog 时的报错 1418
    - `BEFORE`/`AFTER` 触发器、`NEW` 和 `OLD`；用触发器记录价格修改日志；什么时候不该用触发器

### 第十一部分 用户和权限

40. **[用户和认证](docs/第40章-用户和认证.md)** ✅
    - MySQL 的用户是“用户名 + 来源主机”：`'app'@'localhost'` 和 `'app'@'%'` 是两个用户
    - `CREATE USER`、`ALTER USER` 改密码、`DROP USER`；默认认证插件 `caching_sha2_password`；忘记 root 密码怎样重置
41. **[权限和角色](docs/第41章-权限和角色.md)** ✅
    - 权限分全局、库、表、列四级；`GRANT`、`REVOKE`、`SHOW GRANTS`
    - 给程序建只读账号和读写账号（最小权限）；`CREATE ROLE` 把一组权限打包给多个用户
42. **[远程连接](docs/第42章-远程连接.md)** ✅
    - 让别的电脑连进来要满足三个条件：`bind-address`、防火墙放行 3306、有 `'用户'@'来源IP'` 账号
    - 报错 1130（主机不允许连接）、2003（连不上端口）逐个排查；为什么不要开放 root 远程登录

### 第十二部分 备份恢复和日常维护

43. **[备份：mysqldump](docs/第43章-mysqldump备份.md)** ✅
    - 逻辑备份和物理备份的区别；`mysqldump` 备份一个库、多个库、全部库
    - `--single-transaction` 不锁表、`--routines --triggers --events` 把存储过程也备份；备份文件里是什么
44. **[恢复和迁移](docs/第44章-恢复和迁移.md)** ✅
    - `mysql < 备份.sql` 和 `SOURCE`；只恢复一个库、只恢复一张表
    - 从一台服务器迁移到另一台；恢复后怎样核对数据
45. **[binlog 和按时间点恢复](docs/第45章-binlog和时间点恢复.md)** ✅
    - binlog 是什么（8.4 默认开启）、`SHOW BINARY LOGS`、`mysqlbinlog` 查看内容
    - 演示：误删了一张表 → 用昨天的备份 + binlog 恢复到误删前一刻；binlog 保留天数 `binlog_expire_logs_seconds`
46. **[定时自动备份](docs/第46章-定时自动备份.md)** ✅
    - 用 `mysql_config_editor` 保存登录信息，脚本里不写明文密码
    - Windows：.bat 脚本 + 任务计划程序；Ubuntu：shell 脚本 + cron；只保留最近 7 天、备份失败怎样发现
47. **[日常维护和检查](docs/第47章-日常维护和检查.md)** ✅
    - 错误日志在哪里、怎样看；`SHOW PROCESSLIST` 找卡住的查询、`KILL`；查每个库和表占多少空间
    - 常用参数 `innodb_buffer_pool_size`、`max_connections` 怎样设；小版本升级（8.4.x → 8.4.y）的步骤；每周检查清单

### 第十三部分 用 C# 程序连接 MySQL

48. **[用 MySqlConnector 连接 MySQL](docs/第48章-用MySqlConnector连接MySQL.md)** ✅
    - 程序怎样连数据库：驱动、连接字符串、连接池（配图）；为什么选 MySqlConnector 而不是 Oracle 的 MySql.Data
    - 建 .NET 10 控制台项目、装 NuGet 包 MySqlConnector、`MySqlConnection` 打开连接、`ExecuteScalarAsync` 查版本；连接字符串写错时的报错
49. **[参数化查询和增删改](docs/第49章-参数化查询和增删改.md)** ✅
    - `MySqlCommand` + `@参数` 查询产品、用 `MySqlDataReader` 逐行读；拼接 SQL 字符串为什么会被 SQL 注入（演示）
    - `ExecuteNonQueryAsync` 插入、修改、删除，取自增 ID（`LastInsertedId`）；NULL 和 `DBNull.Value`
50. **[事务和调用存储过程](docs/第50章-事务和调用存储过程.md)** ✅
    - `MySqlTransaction` 下单扣库存：成功 `Commit`、出错 `Rollback`
    - `CommandType.StoredProcedure` 调用第 38 章的存储过程、取 `OUT` 参数；最后把程序账号换成第 41 章建的最小权限账号

### 附录

- [附录 A　常用 SQL 速查](docs/附录A-常用SQL速查.md)
- [附录 B　常见错误码速查](docs/附录B-常见错误码速查.md)：1045、1062、1064、1146、1205、1213、1366、1406、1451、1452 等
- [附录 C　与 SQL Server 写法总对照](docs/附录C-与SQLServer写法总对照.md)：汇总各章末尾的语法、类型、事务、运维和 ADO.NET 差异
- [附录 D　升级到 MySQL 9.7 LTS 的注意事项](docs/附录D-升级到MySQL9.7注意事项.md)：认证插件、支持路径、兼容检查、演练与回退门禁
