# 第 24 章 在 MySQL 里写存储过程

> 第五部分 存储过程

## 这一章学什么

本章把第 19 章的固定查询保存成 MySQL 存储过程 `get_input_invoice_info`。学完能做到：

- 写带三个 IN 参数的 MySQL 8.4 存储过程。
- 分清 SQL 语句里的分号和 mysql 客户端的 `DELIMITER` 命令。
- 用 `NULL` 表示“不限制票夹”，同时避免参数名和列名相同。
- 用 `DROP PROCEDURE IF EXISTS` + `CREATE PROCEDURE` 重复部署和修改过程。
- 用 `SHOW CREATE PROCEDURE` 核对定义，并把 EXECUTE 权限授给既有程序账号。
- 正式对照 SQL Server 和 MySQL 的过程定义、修改、调用与授权。

## 开始之前

- 已执行 `code/sql/01-create-invoice-demo.sql` 和 `02-create-app-user.sql`。
- 本章部署脚本会删除并重建同名过程，只在练习库执行。
- 创建、删除和授权使用管理员账号；业务程序继续使用 `app_invoice`。
- SQL、权限和错误均在 MySQL 8.4.13 实测。DBeaver 操作依据当前官方文档核实，界面仍标为「⚠ 未实机验证」。

## 原理

### 24.1 存储过程保存的是什么

![存储过程边界](images/ch24-01-存储过程边界.png)

*图 24-1 客户端只传过程名和参数，固定 SQL 保存在服务器*

存储过程是一组有名字、保存在服务器上的 SQL。本章过程接收：

- `p_submit_by`：只看哪个员工的发票；
- `p_apply_status`：0 未使用或 1 已使用；
- `p_folder_name`：具体票夹，或 SQL NULL 表示全部票夹。

过程让多个调用方共用一份固定查询和排序。但它不是把所有 SQL 都搬进数据库的理由。只有一处使用、变化频繁的简单查询，放在 C# 中通常更直观。

### 24.2 IN 参数和列名必须能一眼分开

过程参数统一用 `p_` 前缀：

```sql
WHERE submit_by = p_submit_by
```

不要把参数也叫 `submit_by`，再写：

```sql
WHERE submit_by = submit_by
```

两边可能都被解析为列，条件就对每个非 NULL 值恒真。即使某个数据库的解析优先级能确定含义，这种代码也难审查。`p_` 前缀直接消除歧义。

### 24.3 NULL 表示“全部票夹”

本章约定：

```sql
AND (p_folder_name IS NULL OR folder_name = p_folder_name)
```

传 `'办公用品'` 时只返回该票夹；传 SQL NULL 时，左边成立，不限制票夹。没有票夹的发票也会包含在“全部”里。

空字符串不是 NULL。传 `''` 会查票夹名为空字符串的行，不表示全部。C# 第 25 章必须传 `DBNull.Value`，而不是 `null` 或 `""`。

### 24.4 DELIMITER 是客户端命令

![DELIMITER 处理](images/ch24-02-DELIMITER处理.png)

*图 24-2 mysql 客户端先切出完整 CREATE，再发给服务器*

过程体内每条 SQL 仍以 `;` 结束。如果 mysql 命令行继续把第一个 `;` 当作整个输入的结束，它会过早发送半截 CREATE。因此脚本临时把客户端语句结束标记改成 `$$`：

```sql
DELIMITER $$
CREATE PROCEDURE ...
BEGIN
    SELECT ...;
END$$
DELIMITER ;
```

`DELIMITER` 不属于 MySQL 服务器 SQL 语法。mysql 命令行客户端读取它并调整切分规则，不把这两行发送到服务器。MySQL 8.4 官方文档也把 delimiter 列为 mysql client command。

DBeaver 不是 mysql 命令行。普通“执行 SQL 脚本”由 DBeaver 自己按语句分隔符解析，再逐条交给 JDBC 驱动。当前 DBeaver 文档说明默认分隔符是 `;`，并提供“忽略原生分隔符”等设置；Alt+N 的“原生执行”则调用本机 MySQL 客户端。对本仓库脚本，稳妥做法是：

1. 优先用 Alt+N 原生执行，让 mysql 客户端处理 `DELIMITER`；需要本机已配置 MySQL 客户端。
2. 或在 DBeaver 中确认 SQL Processing 的 delimiter 设置未忽略 MySQL 原生分隔符，再用 Alt+X 执行整段脚本。
3. 不要只把 `CREATE ... BEGIN` 中的一小段按 Ctrl+Enter 发送；那会绕开脚本切分上下文。

不同 DBeaver 版本和团队设置会改变快捷键或解析选项，因此部署验收以 `SHOW CREATE PROCEDURE` 和 `CALL` 为准。

### 24.5 修改过程为什么 DROP + CREATE

MySQL 8.4 的 `CREATE PROCEDURE` 语法没有 `OR REPLACE`。本章实测：

```sql
CREATE OR REPLACE PROCEDURE invoice_demo.p_test() SELECT 1;
```

返回 1064，错误位置在 `PROCEDURE` 附近。`ALTER PROCEDURE` 只能改过程特征，不能替换过程体。因此修改定义采用：

```sql
DROP PROCEDURE IF EXISTS get_input_invoice_info;
CREATE PROCEDURE ...
```

这中间存在过程短暂不存在的窗口。生产部署要在维护窗口执行，保留旧定义，并准备回滚脚本。不要把练习库的直接 DROP 流程不加评审地照搬到高并发生产系统。

### 24.6 DEFINER、SQL SECURITY 和 EXECUTE

本章由 root 创建，实测 DEFINER 为 `root@localhost`。`SQL SECURITY DEFINER` 表示调用时按定义者权限执行过程体；调用者仍需要过程的 EXECUTE 权限。

这不等于程序账号可以任意读表。它只能调用获准的过程，并执行定义者允许过程执行的固定 SQL。定义者账号必须长期存在，生产环境通常使用专门部署账号，避免绑定个人账号。

## 功能和目的

### 24.7 本过程适合什么

适合：多个页面共享相同筛选规则；希望集中授权；需要由 DBA 管理稳定查询接口。

不适合：每个页面选择列和条件都不同；部署数据库对象比发布程序更慢；团队没有过程版本管理。存储过程不会自动防止慢查询，也不会替代参数验证。

### 24.8 脚本可重复执行的边界

![修改和授权](images/ch24-03-修改和授权.png)

*图 24-3 重复部署仍要求账号先存在并在正确环境执行*

脚本中的 DROP、CREATE、GRANT 和 SHOW 可以重复执行。但“可重复”不表示“可在任何环境随便执行”：

- `USE invoice_demo` 固定目标库；
- DROP 会替换现有定义；
- `GRANT ... TO 'app_invoice'@'%'` 要求这个账号已经存在；
- MySQL 8.4 的 GRANT 不负责隐式创建账号。

如果先运行本脚本而没运行 02，GRANT 会失败。不要为了让脚本“成功”而在过程脚本中偷偷创建账号或写入另一套密码。

## 方法

### 24.9 本章采用的定义

查询按员工和状态强制过滤；票夹可选；排序使用 `invoice_date DESC, invoice_id DESC` 保证并列日期稳定。返回明确列，不使用 `SELECT *`。

### 24.10 验收方法

管理员连续运行脚本两次，确认第二次也成功。然后：

1. 传 NULL，zhangsan 未使用发票应为 7 行；
2. 传办公用品，应为 3 行；
3. app_invoice 可以 CALL；
4. root 的 SHOW CREATE 可看到完整定义；
5. app_invoice 只有 EXECUTE 时可执行 SHOW，但实测 `Create Procedure` 列为 NULL，不应把 EXECUTE 当查看源码权限。

## 操作步骤

### 24.11 保存并执行部署脚本

```sql
-- code/sql/03-create-get-input-invoice-info.sql
-- 创建查询发票的存储过程。先执行 01 和 02；本脚本可重复执行。
USE invoice_demo;

DROP PROCEDURE IF EXISTS get_input_invoice_info;

DELIMITER $$
CREATE PROCEDURE get_input_invoice_info(
    IN p_submit_by VARCHAR(30),
    IN p_apply_status TINYINT,
    IN p_folder_name VARCHAR(50)
)
SQL SECURITY DEFINER
BEGIN
    SELECT invoice_id, invoice_no, invoice_date, amount, seller_name,
           folder_name, submit_by, apply_status, remark, created_at
    FROM input_invoice
    WHERE submit_by = p_submit_by
      AND apply_status = p_apply_status
      AND (p_folder_name IS NULL OR folder_name = p_folder_name)
    ORDER BY invoice_date DESC, invoice_id DESC;
END$$
DELIMITER ;

-- 02-create-app-user.sql 已建好账号；GRANT 不会代替 CREATE USER。
GRANT EXECUTE ON PROCEDURE invoice_demo.get_input_invoice_info
TO 'app_invoice'@'%';

SHOW CREATE PROCEDURE get_input_invoice_info;
```

mysql 命令行执行：

```powershell
PS D:\mysql-study> mysql -h 192.168.1.60 -u root -p < code/sql/03-create-get-input-invoice-info.sql
```

PowerShell 本身不处理传统 `<` 重定向时，使用：

```powershell
PS D:\mysql-study> cmd /c "mysql -h 192.168.1.60 -u root -p < code\sql\03-create-get-input-invoice-info.sql"
```

不要把密码写在命令行参数中。看到 SHOW CREATE 的一行结果且没有 ERROR，说明定义完成。

### 24.12 为什么脚本能重复执行

再次运行同一文件。`DROP PROCEDURE IF EXISTS` 先删除旧过程；不存在时只给 Note，不中断。随后创建新过程并重新授予相同权限。

实测连续执行两次都成功。若 CREATE 中途失败，旧过程已经删除，所以应先在测试环境验证脚本并保留旧版本回滚定义。

### 24.13 调用具体票夹和全部票夹

以程序账号登录：

```sql
CALL invoice_demo.get_input_invoice_info('zhangsan', 0, '办公用品');
```

应返回 3 行，发票号为 25310010、25310006、25310003。

再执行：

```sql
CALL invoice_demo.get_input_invoice_info('zhangsan', 0, NULL);
```

应返回 7 行，包括 `folder_name` 为 NULL 的 25310007。这里的 NULL 没有引号；`'NULL'` 只是四个字符。

### 24.14 用 SHOW CREATE 核对服务器定义

管理员执行：

```sql
SHOW CREATE PROCEDURE invoice_demo.get_input_invoice_info;
```

核对：参数类型和长度、`SQL SECURITY DEFINER`、WHERE、ORDER BY、字符集和 DEFINER。图形工具可能把多列折叠显示，要展开 `Create Procedure` 列。

只授予 EXECUTE 的 app_invoice 在 MySQL 8.4.13 实测可以执行 SHOW CREATE，但定义列返回 NULL。需要审查源码时使用有 SHOW_ROUTINE、全局 SELECT、CREATE ROUTINE、ALTER ROUTINE 等适当权限的管理账号，不要扩大网站账号权限。

### 24.15 核对授权

管理员执行：

```sql
SHOW GRANTS FOR 'app_invoice'@'%';
```

02 脚本已经有数据库级 EXECUTE；03 又给出过程级 EXECUTE。真实项目二选一即可。最小权限通常只授予需要调用的具体过程：

```sql
REVOKE EXECUTE ON invoice_demo.* FROM 'app_invoice'@'%';
GRANT EXECUTE ON PROCEDURE invoice_demo.get_input_invoice_info
TO 'app_invoice'@'%';
```

本教程保留 02 的库级 EXECUTE，因为后续还会新增第 26 章过程。生产权限应按实际过程清单收窄。

### 24.16 故意改错：使用 CREATE OR REPLACE

把 CREATE 改成 CREATE OR REPLACE。MySQL 8.4.13 实测：

```text
ERROR 1064 (42000): You have an error in your SQL syntax; ... near 'PROCEDURE ...'
```

恢复 DROP + CREATE。不要根据其他数据库的语法猜 MySQL 也支持。

### 24.17 故意改错：参数和列同名

把 `p_submit_by` 改名为 `submit_by`，并写 `submit_by = submit_by`。这个条件失去员工隔离能力。立即恢复 `p_` 前缀，并用 lisi 与 zhangsan 两组数据验收。

## ⚠ 常见问题

### ERROR 1064，错误指向 BEGIN 或 SELECT

**现象**：创建过程时在过程体中间报语法错误。

**原因**：客户端在第一个分号提前切断 CREATE，或 DBeaver 用了不匹配的分隔符设置。

**处理步骤**：用完整脚本；确认 DELIMITER 成对；DBeaver 用原生执行或核对 SQL Processing；再用 SHOW CREATE 验收。

**怎样算处理好**：过程存在，SHOW CREATE 完整，CALL 返回预期行。

**怎样预防**：过程定义始终保存为脚本，不在编辑器里零散执行半个定义。

### ERROR 1304 PROCEDURE already exists

**现象**：再次 CREATE 报同名过程已存在。

**原因**：漏掉 DROP，或 DROP 在错误的数据库执行。

**处理步骤**：确认当前库；使用限定名称或先 USE；执行 `DROP PROCEDURE IF EXISTS` 后再 CREATE。

**怎样算处理好**：同一部署脚本连续运行两次都成功。

**怎样预防**：把 DROP 和 CREATE 放在同一受版本控制的脚本中。

### 参数名和列名相同导致查出别人的数据

**现象**：传 zhangsan 却也返回 lisi 的行。

**原因**：`submit_by = submit_by` 比较了列本身，没有使用参数。

**处理步骤**：参数统一改为 p_ 前缀；逐个检查 WHERE；用不同员工数据回归测试。

**怎样算处理好**：zhangsan 与 lisi 的结果严格隔离。

**怎样预防**：建立参数命名规范，并把租户或用户边界加入自动化验收。

### 传 NULL 却没有得到全部票夹

**现象**：选择“全部”后返回 0 行。

**原因**：传了空字符串或 `'NULL'`，或 WHERE 仍写成 `folder_name = p_folder_name`。

**处理步骤**：SQL 客户端传无引号 NULL；C# 传 DBNull.Value；核对 NULL OR 条件。

**怎样算处理好**：本章初始数据返回 7 行，并包含无票夹发票。

**怎样预防**：在接口约定中明确 null、空字符串和具体值三种语义。

### GRANT 报账号不存在

**现象**：CREATE 成功，GRANT 失败。

**原因**：尚未执行 02 脚本，或账号 Host 部分不是 `%`。

**处理步骤**：用 `mysql.user` 或 SHOW CREATE USER 由管理员核对精确的 user@host；按账号脚本创建；再对同一主体授权。

**怎样算处理好**：SHOW GRANTS 出现目标权限，app_invoice 能 CALL。

**怎样预防**：账号生命周期和数据库对象部署分开管理，部署前检查依赖。

## 🎯 动手练习

**练习 1**：传 zhangsan、状态 1、NULL，确认只返回已使用发票。

验收标准：只返回 25310004；说明 NULL 只放开票夹，不会放开员工和状态条件。

**练习 2**：给过程增加可选销售方参数 `p_seller_name`，NULL 表示不筛选。

验收标准：参数有 p_ 前缀；NULL 与具体名称各测一次；脚本仍可连续执行两次。

## 📌 一句话总结

用 p_ 参数名和明确的 NULL 语义写过程；DELIMITER 只控制客户端切分，MySQL 8.4 修改过程使用经过验证的 DROP + CREATE。

## 和 SqlClient 的对照

| 项 | SQL Server | MySQL 8.4 | 要注意什么 |
|---|---|---|---|
| 定义 | `CREATE PROCEDURE dbo.p @x varchar(30) AS ...` | `CREATE PROCEDURE p(IN p_x VARCHAR(30)) BEGIN ... END` | 参数声明和块语法不同 |
| 批处理分隔 | SSMS 常用 `GO` | mysql 客户端用 `DELIMITER` | 都是客户端处理，不是过程体 SQL |
| 修改过程体 | `CREATE OR ALTER PROCEDURE` | `DROP PROCEDURE IF EXISTS` + `CREATE PROCEDURE` | MySQL 8.4 不支持 CREATE OR REPLACE PROCEDURE |
| 调用 | `EXEC dbo.p @x=...` | `CALL p(...)` | MySQL CALL 使用参数位置 |
| 查看定义 | `OBJECT_DEFINITION` / SSMS | `SHOW CREATE PROCEDURE` | 权限不足可能看不到正文 |
| 授权 | `GRANT EXECUTE ON OBJECT::dbo.p TO user` | `GRANT EXECUTE ON PROCEDURE db.p TO 'user'@'host'` | MySQL 主体含 Host |
| 参数前缀 | 常用 `@x` | 本书定义参数用 `p_x` | C# 参数标记与过程参数名是不同层次 |

## 下一章

下一章用 MySql.Data 的 `CommandType.StoredProcedure` 调用本过程，实测参数名、顺序、DBNull、权限和 CheckParameters 行为，再把结果填入 DataTable。

### 资料核实

- [MySQL 8.4：Defining Stored Programs](https://dev.mysql.com/doc/refman/8.4/en/stored-programs-defining.html)
- [MySQL 8.4：mysql Client Commands](https://dev.mysql.com/doc/refman/8.4/en/mysql-commands.html)
- [MySQL 8.4：SHOW CREATE PROCEDURE](https://dev.mysql.com/doc/refman/8.4/en/show-create-procedure.html)
- [DBeaver：SQL execution 与 delimiters](https://dbeaver.com/docs/dbeaver/SQL-Execution/)

以上外部资料内容已转述；语法与行为另在 MySQL 8.4.13 实测。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->







































## 参考答案

**练习 1**

```sql
CALL invoice_demo.get_input_invoice_info('zhangsan', 1, NULL);
```

返回发票号 25310004。因为 `submit_by = p_submit_by` 和 `apply_status = p_apply_status` 始终存在，NULL 只让 `(p_folder_name IS NULL OR ...)` 左边成立。

**练习 2**

在参数列表增加 `IN p_seller_name VARCHAR(100)`，在 WHERE 增加：

```sql
AND (p_seller_name IS NULL OR seller_name = p_seller_name)
```

分别用 NULL 和 `'得力办公用品有限公司'` 调用。修改参数签名后，第 25 章 C# 调用方也必须同步增加参数。
