# 第 43 章 mysqldump 备份

> 所属部分：第十二部分 备份恢复和日常维护　·　预计用时：85 分钟（阅读 50 分钟 + 动手 35 分钟）

## 这一章学什么

备份不是复制数据目录。本章用 mysqldump 把表结构、数据和存储对象写成可查看的 SQL 文件，并分别备份一个库、多个库和全部库。

- 区分逻辑备份与物理备份，选择适用场景。
- 正确使用 `--single-transaction`、`--routines --triggers --events`。
- 打开备份文件，确认内容完整且命令成功结束。

本章有三个新概念：逻辑备份、一致性快照、数据库对象完整性。

## 开始之前

- 完成第 42 章，能从受控位置连接 MySQL。
- 确认客户端工具与服务器版本：本章 mysqldump 和服务器均为 8.4.13。
- 可复现脚本在 `code/ch43/setup.sql` 与 `tools/ch43/run.sh`，完整输出在 `tools/ch43/session-output.txt`。

---

## 43.1 逻辑备份与物理备份

**逻辑备份（logical backup）**把对象定义和数据写成 SQL；恢复时重新执行这些语句。mysqldump 生成的就是逻辑备份。

![两种备份](images/ch43-01-两种备份.png)

*图 43-1　逻辑备份重放 SQL，物理备份复制存储文件*

| 对比 | mysqldump 逻辑备份 | 物理备份 |
|---|---|---|
| 内容 | CREATE、INSERT、对象定义 | InnoDB 数据文件、日志等 |
| 可读性 | 文本可查看 | 不能当 SQL 阅读 |
| 跨平台迁移 | 较方便 | 受版本和存储布局约束 |
| 大库速度 | 导出和恢复较慢 | 通常更快 |
| 适合 | 小中型库、迁移、对象级恢复 | 大库、短恢复时间目标 |

先准备两个小库：

```sql
-- MySQL8.4新手教程/code/ch43/setup.sql
CREATE DATABASE ch43_shop CHARACTER SET utf8mb4;
CREATE TABLE ch43_shop.product(
  id INT PRIMARY KEY,
  name VARCHAR(30),
  price DECIMAL(10,2)
);
INSERT INTO ch43_shop.product
VALUES(1,'监护仪',1000.00),(2,'血氧仪',300.00);
```

mysqldump 是客户端程序，不是在 `mysql>` 提示符里执行。Windows PowerShell 示例：

```powershell
# Windows PowerShell；当前目录 D:\mysql-backup
mysqldump -h 127.0.0.1 -u backup_user -p `
  --databases ch43_shop `
  --result-file=ch43_shop.sql
```

`--result-file` 让 mysqldump 自己写文件，避免不同 shell 的重定向编码差异。目标磁盘必须有足够空间，并且执行账号要能创建或覆盖文件。

### 改坏一处试试：运行时复制 data 目录

正在写入的 InnoDB 文件彼此有关联，普通文件复制可能在不同时间点取得不同文件。不要把“复制完成”当作可恢复备份；物理备份要使用支持在线一致性和对应恢复流程的工具。

### 什么时候不该用 mysqldump

数据库数百 GB、恢复时间要求很短或导出会造成明显负载时，mysqldump 通常不合适。应评估 MySQL Enterprise Backup、文件系统快照或经过验证的物理备份方案，同时保留恢复演练。

---

## 43.2 备份一个库、多个库和全部库

`--databases` 会在文件里写 `CREATE DATABASE` 和 `USE`，恢复时不必手工先选库。它后面可以跟一个或多个库名。

![三种范围](images/ch43-02-三种范围.png)

*图 43-2　按恢复目标选择单库、多库或全部库*

### 一个库

```powershell
mysqldump -h 127.0.0.1 -u backup_user -p `
  --single-transaction --routines --triggers --events `
  --databases ch43_shop `
  --result-file=ch43_shop.sql
```

### 多个库

```powershell
mysqldump -h 127.0.0.1 -u backup_user -p `
  --single-transaction --routines --triggers --events `
  --databases ch43_shop ch43_log `
  --result-file=ch43_business.sql
```

本章实测多库文件包含：

```text
-- Current Database: `ch43_shop`
-- Current Database: `ch43_log`
```

### 全部库

```powershell
mysqldump -h 127.0.0.1 -u backup_user -p `
  --single-transaction --routines --triggers --events `
  --all-databases `
  --result-file=all_databases.sql
```

实测全库文件包含 `mysql` 授权库和全部用户库；`information_schema`、`performance_schema` 这类虚拟系统库不会作为普通业务表导出。全库文件包含账号等敏感信息，必须限制读取权限并加密保存。

不要用全局 root 作为日常备份账号。按官方文档和实际对象为备份账号配置读取、视图、触发器、事件等所需权限，并在测试实例验证；不同选项所需权限会变化。

### 改坏一处试试：漏写 --databases

```powershell
mysqldump -u backup_user -p ch43_shop --result-file=data.sql
```

这种写法也能导出库内容，但默认不写 `CREATE DATABASE` 和 `USE`。恢复时必须明确目标库，不能把两种文件的恢复命令混用。

### 什么时候不该用 --all-databases

只迁移一个应用时，全库备份会带上无关业务和系统授权信息，文件更大、恢复风险更高。应按迁移边界选择单库或多库。

---

## 43.3 single-transaction 保持 InnoDB 一致

**一致性快照（consistent snapshot）**让导出过程中读取到同一事务视图。否则导出大库时，前面表和后面表可能来自不同业务时刻。

![一致性快照](images/ch43-03-一致性快照.png)

*图 43-3　业务继续提交，mysqldump 仍读取开始时的 InnoDB 视图*

```powershell
mysqldump -u backup_user -p `
  --single-transaction `
  --databases ch43_shop `
  --result-file=ch43_shop.sql
```

该选项在导出前开启一致性事务，适合 InnoDB；它避免为整个导出长期锁住业务表。它不保证 MyISAM 等非事务表的一致性，也不能保护导出期间发生的 `ALTER TABLE`、`DROP TABLE`、`RENAME TABLE` 等结构变更。

备份窗口仍应暂停 DDL 发布，并监控导出时长。长时间读取快照可能让 InnoDB 旧版本不能及时清理，增加 undo 压力。

`--single-transaction` 是导出过程的读取方式，不一定在生成文件中出现一条供恢复执行的 `START TRANSACTION`。检查它是否使用，应看实际备份命令和任务日志，不能只 grep SQL 文件。

### 改坏一处试试：同时写 --lock-all-tables

`--lock-all-tables` 与 `--single-transaction` 目标冲突，前者会锁住所有库的表。不要机械堆叠选项；根据存储引擎和一致性要求选择方案。

### 什么时候不该依赖 single-transaction

库里仍有关键 MyISAM 表，或备份期间必须进行 DDL 时，不能声称已得到全库一致快照。应停写、锁表或改用经过设计的物理备份方案。

---

## 43.4 把过程、触发器和事件一起备份

表数据完整不代表应用能正常运行。存储过程、函数、触发器和事件也是恢复对象。

![对象完整性](images/ch43-04-对象完整性.png)

*图 43-4　表、数据和数据库对象共同组成可运行的库*

```powershell
mysqldump -u backup_user -p `
  --single-transaction `
  --routines --triggers --events `
  --databases ch43_shop `
  --result-file=ch43_shop.sql
```

| 选项 | 导出内容 |
|---|---|
| `--routines` | 存储过程和函数 |
| `--triggers` | 触发器；通常默认启用，但显式写出便于审查 |
| `--events` | Event Scheduler 事件 |

本章建立一张 product 表、一个触发器、一个过程和一个事件。8.4.13 生成的 7160 字节单库文件中，实测同时找到：

```text
CREATE TABLE `product`
INSERT INTO `product` VALUES ...
CREATE ... TRIGGER `trg_product_bu`
CREATE ... EVENT `e_daily_mark`
CREATE DEFINER=... PROCEDURE `p_product_count`
```

对象定义可能带 `DEFINER`。迁移到另一台服务器时，如果目标没有该账号，恢复或对象执行可能失败。第 44 章会在恢复后逐项核对。

### 改坏一处试试：只看文件大小

文件大于 0 只能说明写出了一些字节，不能证明过程、事件和结束标记都在。命令中漏选项时，数据可能完整而业务对象缺失。

### 什么时候不该原样保留 DEFINER

源服务器的高权限账号不存在于目标环境，或不应出现在目标环境时，不能直接照搬 DEFINER。应在受审查的迁移步骤中改为目标环境的最小权限账号，而不是临时创建同名高权限用户应付恢复。

---

## 43.5 打开备份文件检查什么

SQL 文件是恢复输入，也是本次备份的证据。检查头部版本、目标库、关键对象、结束标记和命令退出码。

![文件结构](images/ch43-05-文件结构.png)

*图 43-5　完整 dump 从会话设置开始，以完成时间结束*

实测文件头部：

```text
-- MySQL dump 10.13  Distrib 8.4.13, for Linux (x86_64)
-- Host: 127.0.0.1    Database: ch43_shop
-- Server version  8.4.13
```

尾部：

```text
-- Dump completed on 2027-01-01 21:31:27
```

检查清单：

1. 任务退出码必须为 0，标准错误没有失败信息。
2. 文件存在且大小符合数据量趋势，不能是 0 字节。
3. 头部服务器版本和目标库正确。
4. 关键表、数据、过程、触发器和事件都能找到。
5. 尾部存在 `Dump completed`。
6. 记录校验和，传输后再次核对。

![备份验收](images/ch43-06-备份验收.png)

*图 43-6　生成文件只是开始，恢复演练才证明备份可用*

本章测试脚本为便于隔离实例自动执行，密码放在临时命令参数中，因此出现不安全警告。生产脚本不能照搬；第 46 章改用 `mysql_config_editor`，并捕获退出码和日志。

### 改坏一处试试：忽略退出码

磁盘写满时可能留下一个非空但截断的 SQL 文件。若任务只判断“文件存在”，会把失败文件当成成功备份并继续轮换旧备份。

### 什么时候不该把人工查看当作最终验收

文本检查发现明显遗漏，但不能证明 SQL 可以完整恢复。真正的可用性标准是第 44 章的隔离恢复、对象核对和业务查询。

---

## ⚠ 常见问题

### mysqldump 报权限不足

- **现象**：表能导出，但视图、事件或表空间相关步骤报 Access denied。
- **原因**：备份账号缺少当前选项和对象需要的权限。
- **处理步骤**：保留完整错误；确认失败对象；按 8.4 文档补最小权限或调整明确不需要的选项；重新全量导出。
- **怎样算处理好**：退出码为 0，关键对象和完成标记存在，隔离恢复通过。
- **怎样预防**：固定备份账号和命令，在版本升级前运行恢复演练。

### 备份文件没有存储过程或事件

- **现象**：表和数据存在，恢复后过程或定时事件缺失。
- **原因**：命令漏写 `--routines` 或 `--events`。
- **处理步骤**：补齐选项重新导出；在文件中查对象名；恢复到测试库核对。
- **怎样算处理好**：SHOW PROCEDURE STATUS、SHOW TRIGGERS、SHOW EVENTS 都与清单一致。
- **怎样预防**：命令模板固定写出三个对象选项，任务后自动检查关键对象。

### 文件生成了但尾部没有完成标记

- **现象**：SQL 文件非空，尾部没有 Dump completed，任务日志有写盘错误。
- **原因**：磁盘满、进程中断或输出路径异常。
- **处理步骤**：停止轮换旧备份；查退出码和磁盘；修复后重新导出；删除或隔离失败文件。
- **怎样算处理好**：新任务退出码 0，尾部完整，文件可恢复。
- **怎样预防**：先检查空间，临时文件成功后再原子改名，失败立即告警。

## 🎯 动手练习

### 练习 1：生成三种范围的备份

运行 `tools/ch43/run.sh`，生成单库、多库和全库文件。

**验收标准**：三个命令退出码为 0；多库文件出现 ch43_shop、ch43_log；全库文件包含 mysql 和用户库。

### 练习 2：核对单库文件对象

在单库文件中查 product 表数据、过程、触发器、事件和完成标记。

**验收标准**：五类内容全部存在；文件头显示服务器 8.4.13；尾部有 Dump completed。

卡住了看文末参考答案。

## 📌 一句话总结

备份要选对范围、保持一致，并包含全部对象。

## 和 SQL Server 不同的地方

| SQL Server | MySQL 8.4 | 要注意什么 |
|---|---|---|
| `BACKUP DATABASE` 生成原生备份 | mysqldump 生成 SQL 文本 | 逻辑恢复会重新执行 DDL 和 INSERT |
| 完整备份通常包含数据库对象 | mysqldump 的 routines/events 要显式选 | 不能只检查表数据 |
| COPY_ONLY 等控制备份链 | `--single-transaction` 控制一致读取 | 它不是差异备份或日志链 |
| `.bak` 通常不可直接阅读 | `.sql` 可查看和筛选 | 可读不等于已验证可恢复 |

## 下一章

下一章把本章 SQL 恢复到隔离库，并完成迁移后的数据与对象核对。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

`run.sh` 实测生成 one.sql 7160 字节、multi.sql 8164 字节、all.sql 1263241 字节。多库清单包含两个练习库，全库清单包含 mysql、shop 和练习库。文件大小会随实例数据变化，不应把这些数字当固定阈值。

### 练习 2

实测 one.sql 含 `CREATE TABLE product`、两行 INSERT、`p_product_count`、`trg_product_bu`、`e_daily_mark`，头部为 mysqldump/服务器 8.4.13，尾部有 `Dump completed`。
