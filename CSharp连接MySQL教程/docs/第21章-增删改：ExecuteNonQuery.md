# 第 21 章 增删改：ExecuteNonQuery

> 第四部分 执行 SQL

## 这一章学什么

查询读取结果，增删改则关注数据库改变了多少行。本章只引入三个新概念：ExecuteNonQuery 影响行数、自增 ID、批量插入。学完能做到：

- 用参数化 INSERT、UPDATE、DELETE，并正确解释返回行数。
- 用 LastInsertedId 或同一连接的 LAST_INSERT_ID() 取得自增 ID。
- 说清 MySql.Data 默认 `UseAffectedRows=false` 时，同值 UPDATE 为什么返回 1。
- 根据 MySqlException.Number 识别重复键 1062 和数据过长 1406。
- 比较循环 INSERT 与一条多值 INSERT，并在实验后清理数据。

## 开始之前

- 已完成第 18 章的参数化查询。
- 先重跑 `code/sql/01-create-invoice-demo.sql`，确保练习库是初始状态。
- 新建 net48 控制台项目 `Ch21ExecuteNonQuery`，安装 MySql.Data 26.10.0。
- 程序只创建 `CH21-` 开头的临时发票，并在 finally 中删除。不要把这种清理条件照搬到业务库。
- 本章已用 MySQL 8.4.13 实测，并以 .NET Framework 4.8、C# 7.3 编译通过。

## 原理

### 21.1 ExecuteNonQuery 返回什么

![非查询返回值](images/ch21-01-非查询返回值.png)

*图 21-1 INSERT、UPDATE、DELETE 都返回一个行数*

```csharp
int rows = cmd.ExecuteNonQuery();
```

它不返回新增对象，也不返回 DataTable。rows 通常这样理解：

- INSERT：成功插入的行数。
- DELETE：实际删除的行数；条件未命中返回 0。
- UPDATE：取决于 UseAffectedRows，可能是匹配行数，也可能是真正改变行数。

不要把 rows 只当「成功/失败」。例如更新发票状态时，`WHERE apply_status=0` 返回 0 可以表示这张票已被别人处理，属于并发业务结果。

### 21.2 UseAffectedRows 的真实行为

名称容易看反。MySql.Data 26.10.0 实测：

| 连接设置 | 同值 UPDATE（`SET amount=amount`）返回 |
|---|---:|
| 默认 `UseAffectedRows=false` | 1 |
| `UseAffectedRows=true` | 0 |

默认 false 表示使用 MySQL 的 FOUND_ROWS 客户端标志，返回符合 WHERE 的匹配行数，即使值没有变化。true 则返回真正改变的行数。

因此「UPDATE 返回 1」不能证明值从旧值变成新值；它只证明在当前连接设置下有一行匹配。项目应固定连接设置，并按业务语义写 WHERE。例如防重复处理使用：

```sql
UPDATE input_invoice
SET apply_status = 1
WHERE invoice_id = @id AND apply_status = 0
```

第一次匹配并改变，第二次不再匹配，两个设置下都能用 1/0 判断抢占结果。

### 21.3 正确取自增 ID

![自增ID](images/ch21-02-自增ID.png)

*图 21-2 LastInsertedId 与同连接 LAST_INSERT_ID()*

INSERT 后：

```csharp
cmd.ExecuteNonQuery();
long id = cmd.LastInsertedId;
```

也可立刻在**同一个连接**执行 `SELECT LAST_INSERT_ID()`。本章两种方式实测相同。LAST_INSERT_ID 是连接级状态，换连接不能保证拿到原结果。

不要用 `SELECT MAX(invoice_id)`。另一个用户可能在你的 INSERT 后、MAX 前插入，导致拿到别人的 ID。

### 21.4 约束错误是数据库的最终裁决

应用可以提前检查发票号是否存在，但「先查再插」之间仍可能有另一个请求插入。唯一索引 `uk_invoice_no` 才能在并发下最终保证唯一。

捕获 MySqlException 后看 Number：

- 1062：Duplicate entry，违反唯一键。
- 1406：Data too long for column，严格模式下值超过列长度。

错误号适合程序分支；Message 适合诊断，但不要依赖完整英文句子做逻辑，因为文字可能随版本变化。

### 21.5 批量插入的两种方法

![批量插入](images/ch21-03-批量插入.png)

*图 21-3 循环命令与多值 INSERT 的取舍*

循环：执行 N 次单行参数化 INSERT。容易知道哪一行失败，也容易配合事务；网络往返多。

多值：

```sql
INSERT INTO t (a,b) VALUES (@a1,@b1), (@a2,@b2), (@a3,@b3)
```

一次发送，通常更省往返。参数仍是每个值一个，不能拼用户值。批次太大会遇到 SQL 长度、参数数量、`max_allowed_packet` 和锁持有时间问题，应按实测选合理批次。

## 功能和目的

### 21.6 什么时候不只看影响行数

以下情况还要进一步处理：

- 新增后要跳转详情页：读取 LastInsertedId。
- 更新必须存在：rows=0 时区分「不存在」和「状态已变化」，可再查询或把旧状态放进 WHERE。
- 多步修改必须一起成功：第 22 章使用事务。
- 删除有外键：可能收到约束错误，不能只显示「删除失败」。

### 21.7 测试数据怎样避免污染

本章在开始前和 finally 都删除 `CH21-%`。双重清理处理上次异常退出留下的数据，也处理本次中途异常。

业务系统不能用宽泛 LIKE 自动删除真实数据。可靠的集成测试应使用独立测试库、唯一测试标记，并在确认目标环境后清理。本章固定前缀只适用于 invoice_demo。

## 方法

### 21.8 本章实测顺序

1. 插入 CH21-ONE，返回 1；比较两种自增 ID。
2. 对该行做同值 UPDATE，默认返回 1，UseAffectedRows=true 返回 0。
3. 尝试重复 25310001，得到 1062。
4. 给 VARCHAR(20) 传 21 字符，得到 1406。
5. 插入后 DELETE 两次，返回 1、0。
6. 循环插 3 行与一条多值插 3 行。
7. finally 删除全部 CH21 数据，确认数量为 0。

## 操作步骤

### 21.9 写完整程序

```csharp
// code/ch21/Ch21ExecuteNonQuery/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch21ExecuteNonQuery
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            Cleanup();
            try
            {
                long id;
                using (MySqlConnection conn = new MySqlConnection(ConnStr))
                {
                    conn.Open();
                    id = InsertOne(conn, "CH21-ONE");
                    TestSameValueUpdate(conn, id);
                    TestErrors(conn);
                    TestDelete(conn);
                    TestLoopInsert(conn);
                    TestMultiValueInsert(conn);
                    Console.WriteLine("临时数据数量：" + CountTemporary(conn));
                }
                TestUseAffectedRowsTrue(id);
            }
            finally
            {
                Cleanup();
                Console.WriteLine("清理后临时数据数量：" + CountTemporary());
            }
        }

        static long InsertOne(MySqlConnection conn, string invoiceNo)
        {
            const string sql =
                "INSERT INTO input_invoice " +
                "(invoice_no, invoice_date, amount, seller_name, submit_by) " +
                "VALUES (@no, @date, @amount, @seller, @submit)";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                AddInvoiceParameters(cmd, invoiceNo, 21.00m);
                int rows = cmd.ExecuteNonQuery();
                long id = cmd.LastInsertedId;
                using (MySqlCommand scalar = new MySqlCommand(
                    "SELECT LAST_INSERT_ID()", conn))
                {
                    long scalarId = Convert.ToInt64(scalar.ExecuteScalar());
                    Console.WriteLine("INSERT 影响行数：" + rows);
                    Console.WriteLine("两种自增 ID 相同：" + (id == scalarId));
                }
                return id;
            }
        }

        static void TestSameValueUpdate(MySqlConnection conn, long id)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "UPDATE input_invoice SET amount = amount WHERE invoice_id = @id", conn))
            {
                cmd.Parameters.Add("@id", MySqlDbType.Int64).Value = id;
                Console.WriteLine("默认 UseAffectedRows，同值 UPDATE：" +
                    cmd.ExecuteNonQuery());
            }
        }

        static void TestUseAffectedRowsTrue(long id)
        {
            using (MySqlConnection conn = new MySqlConnection(
                ConnStr + "UseAffectedRows=true;"))
            using (MySqlCommand cmd = new MySqlCommand(
                "UPDATE input_invoice SET amount = amount WHERE invoice_id = @id", conn))
            {
                cmd.Parameters.Add("@id", MySqlDbType.Int64).Value = id;
                conn.Open();
                Console.WriteLine("UseAffectedRows=true，同值 UPDATE：" +
                    cmd.ExecuteNonQuery());
            }
        }

        static void TestErrors(MySqlConnection conn)
        {
            try
            {
                InsertOne(conn, "25310001");
            }
            catch (MySqlException ex)
            {
                Console.WriteLine("重复发票号：Number=" + ex.Number);
            }

            try
            {
                InsertOne(conn, new string('X', 21));
            }
            catch (MySqlException ex)
            {
                Console.WriteLine("发票号过长：Number=" + ex.Number);
            }
        }

        static void TestDelete(MySqlConnection conn)
        {
            long id = InsertOne(conn, "CH21-DELETE");
            using (MySqlCommand cmd = new MySqlCommand(
                "DELETE FROM input_invoice WHERE invoice_id = @id", conn))
            {
                cmd.Parameters.Add("@id", MySqlDbType.Int64).Value = id;
                Console.WriteLine("DELETE 第一次影响行数：" + cmd.ExecuteNonQuery());
                Console.WriteLine("DELETE 第二次影响行数：" + cmd.ExecuteNonQuery());
            }
        }

        static void TestLoopInsert(MySqlConnection conn)
        {
            int total = 0;
            for (int i = 1; i <= 3; i++)
            {
                using (MySqlCommand cmd = new MySqlCommand(
                    "INSERT INTO input_invoice " +
                    "(invoice_no, invoice_date, amount, seller_name, submit_by) " +
                    "VALUES (@no, '2026-12-20', @amount, '第21章测试', 'zhangsan')", conn))
                {
                    cmd.Parameters.Add("@no", MySqlDbType.VarChar, 20).Value =
                        "CH21-LOOP-" + i;
                    cmd.Parameters.Add("@amount", MySqlDbType.Decimal).Value = i;
                    total += cmd.ExecuteNonQuery();
                }
            }
            Console.WriteLine("循环 INSERT 影响行数：" + total);
        }

        static void TestMultiValueInsert(MySqlConnection conn)
        {
            const string sql =
                "INSERT INTO input_invoice " +
                "(invoice_no, invoice_date, amount, seller_name, submit_by) VALUES " +
                "(@no1, '2026-12-21', 1, '第21章测试', 'zhangsan'), " +
                "(@no2, '2026-12-21', 2, '第21章测试', 'zhangsan'), " +
                "(@no3, '2026-12-21', 3, '第21章测试', 'zhangsan')";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@no1", MySqlDbType.VarChar, 20).Value = "CH21-MULTI-1";
                cmd.Parameters.Add("@no2", MySqlDbType.VarChar, 20).Value = "CH21-MULTI-2";
                cmd.Parameters.Add("@no3", MySqlDbType.VarChar, 20).Value = "CH21-MULTI-3";
                Console.WriteLine("多值 INSERT 影响行数：" + cmd.ExecuteNonQuery());
            }
        }

        static void AddInvoiceParameters(MySqlCommand cmd, string invoiceNo,
            decimal amount)
        {
            cmd.Parameters.Add("@no", MySqlDbType.VarChar, 20).Value = invoiceNo;
            cmd.Parameters.Add("@date", MySqlDbType.Date).Value = new DateTime(2026, 12, 20);
            cmd.Parameters.Add("@amount", MySqlDbType.Decimal).Value = amount;
            cmd.Parameters.Add("@seller", MySqlDbType.VarChar, 100).Value = "第21章测试";
            cmd.Parameters.Add("@submit", MySqlDbType.VarChar, 30).Value = "zhangsan";
        }

        static int CountTemporary(MySqlConnection openConnection = null)
        {
            bool ownsConnection = openConnection == null;
            MySqlConnection conn = openConnection ?? new MySqlConnection(ConnStr);
            try
            {
                if (ownsConnection) conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(
                    "SELECT COUNT(*) FROM input_invoice WHERE invoice_no LIKE 'CH21-%'", conn))
                    return Convert.ToInt32(cmd.ExecuteScalar());
            }
            finally
            {
                if (ownsConnection) conn.Dispose();
            }
        }

        static void Cleanup()
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = new MySqlCommand(
                "DELETE FROM input_invoice WHERE invoice_no LIKE 'CH21-%'", conn))
            {
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }
}
```

Cleanup 使用固定测试前缀。生产代码应让删除条件针对明确主键，并在重要删除前做权限和业务校验。

### 21.10 运行并核对输出

自增 ID 会随运行次数变化，所以程序只打印两种 ID 是否相同。实测：

```text
INSERT 影响行数：1
两种自增 ID 相同：True
默认 UseAffectedRows，同值 UPDATE：1
重复发票号：Number=1062
发票号过长：Number=1406
INSERT 影响行数：1
两种自增 ID 相同：True
DELETE 第一次影响行数：1
DELETE 第二次影响行数：0
循环 INSERT 影响行数：3
多值 INSERT 影响行数：3
临时数据数量：7
UseAffectedRows=true，同值 UPDATE：0
清理后临时数据数量：0
```

两个「INSERT」输出中，第二组来自为 DELETE 实验创建的临时行。最终 7 行是 CH21-ONE、循环 3 行、多值 3 行；DELETE 实验行已删。

### 21.11 INSERT 参数逐项检查

金额参数使用 Decimal，不把 21.00 拼成受区域格式影响的文字。可空 remark 若要插 NULL，应明确类型后赋 DBNull.Value。日期传 DateTime，不先 ToString。

数据库的 VARCHAR 长度按字符定义；本章用 21 个 ASCII X 超过 VARCHAR(20)，稳定触发 1406。中文字符与字节上限还受字符集和包大小影响，但列长度检查仍按该类型规则处理。

### 21.12 LastInsertedId 的边界

单行 INSERT 后直接读最清楚。多值 INSERT 的 LastInsertedId 是该语句生成的第一个自动值；不要推断后续 ID 必然连续，因为并发、配置和失败都会造成空洞。需要每一行 ID 时，逐行插入，或设计业务键再查询确认。

### 21.13 故意改错：用 MAX 取 ID

把读取方式改成：

```sql
SELECT MAX(invoice_id) FROM input_invoice
```

单用户练习可能看似正确，却没有并发归属保证。恢复 LastInsertedId；不要用一次本地成功证明并发安全。

### 21.14 故意改错：移除 finally 清理

让程序在批量插入后抛异常。下次运行会因为固定发票号触发 1062。恢复开始前清理和 finally。真实自动化测试最好每个测试使用事务回滚或独立数据标识。

### 21.15 UPDATE 和 DELETE 的防误操作

执行前先确认 WHERE：

```sql
DELETE FROM input_invoice WHERE invoice_id = @id
```

不要动态省略 WHERE。高风险管理功能可先 SELECT 展示目标、要求确认，并记录操作者。数据库账号也应只授予必要库的权限。

## ⚠ 常见问题

### Duplicate entry，Number 1062

**现象**：新增发票时报重复键，Message 指出 uk_invoice_no。

**原因**：invoice_no 的唯一索引已存在相同值，并发下即使提前查询也可能发生。

**处理步骤**：捕获 1062；给用户明确的重复提示；不要删除唯一索引；按业务决定跳转已有记录还是改正输入。

**怎样算处理好**：重复请求不产生第二行，用户看见可理解的提示。

**怎样预防**：数据库唯一约束作为最终保证，应用校验只改善体验。

### Data too long，Number 1406

**现象**：插入过长发票号时报 Data too long for column。

**原因**：值超过 VARCHAR(20)，且严格 SQL 模式拒绝截断。

**处理步骤**：在页面按业务长度校验；保留数据库列约束；确认是否业务确实需要扩列，而不是盲目截断。

**怎样算处理好**：无效输入在页面被提示，数据库中没有被截断的错误数据。

**怎样预防**：UI、服务端和数据库三层长度规则一致。

### 同值 UPDATE 返回 1，以为数据改变了

**现象**：SET amount=amount 返回 1。

**原因**：MySql.Data 默认 UseAffectedRows=false 返回匹配行数。

**处理步骤**：确认连接设置；按业务把旧状态写入 WHERE；需要真实改变行数时明确 UseAffectedRows=true 并做回归测试。

**怎样算处理好**：代码对 0/1 的解释与连接设置一致，不把匹配误说成改变。

**怎样预防**：连接字符串模板固定该选项，并为同值更新写集成测试。

### DELETE 返回 0

**现象**：执行没有异常，但影响行数为 0。

**原因**：目标不存在、已被别人删除，或 WHERE 值错误。

**处理步骤**：检查主键参数；根据业务把 0 当幂等成功或提示不存在；必要时另查审计记录。

**怎样算处理好**：重复删除不会误报数据库故障，且不会删除其他行。

**怎样预防**：DELETE 使用主键和权限范围，检查返回值。

### 批量插入一半成功

**现象**：循环前几行已写入，后面一行报错，数据库留下部分数据。

**原因**：每条语句默认独立提交，没有事务包住整个批次。

**处理步骤**：先确定业务是否要求全有或全无；需要原子性时使用第 22 章事务；失败后不要盲目重试造成重复。

**怎样算处理好**：批次失败后的数据库状态符合事先定义，重试不会重复。

**怎样预防**：为批处理明确原子性和幂等策略，并测试中间错误。

## 🎯 动手练习

**练习 1**：新增一张 `CH21-EXERCISE` 发票，打印影响行数和 LastInsertedId，再按该 ID 把 remark 改成「已核对」。

验收标准：INSERT 和 UPDATE 各返回 1；所有值参数化；finally 按该 ID 删除；初始 10 行不变。

**练习 2**：用一条多值 INSERT 插入 5 行，其中一行故意使用已存在的 25310001，观察整条语句结果并清理。

验收标准：记录 1062；确认这条多值 INSERT 没留下其他四行；不要假设循环单行 INSERT 也有相同原子边界。

## 📌 一句话总结

ExecuteNonQuery 的行数要结合语句和 UseAffectedRows 解释；自增 ID 立即从当前命令或同连接读取，多步写入的原子性留给事务。

## 和 SqlClient 的对照

| 项 | SQL Server（SqlClient） | MySQL（MySql.Data） | 要注意什么 |
|---|---|---|---|
| 增删改 | ExecuteNonQuery | ExecuteNonQuery | 都返回 int |
| 自增 ID | `SCOPE_IDENTITY()` 或 OUTPUT | LastInsertedId / LAST_INSERT_ID() | 不用 MAX |
| 同值 UPDATE | 行数语义按 SQL Server 行为 | 受 UseAffectedRows 影响 | 必须实测连接设置 |
| 重复键 | SqlException Number 2601/2627 等 | MySqlException Number 1062 | 错误号不同 |
| 数据过长 | 常见 2628/8152 | 1406 | 不按 Message 分支 |
| 多值 INSERT | 支持 | 支持 | 参数仍逐值添加 |

## 下一章

一条 ExecuteNonQuery 自己可以成功或失败。下一章把「更新发票状态」和「写使用日志」放进同一事务，让两步要么都提交，要么都回滚。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

```csharp
long id;
using (MySqlCommand insert = new MySqlCommand(insertSql, conn))
{
    // 按正文方式添加参数
    Console.WriteLine(insert.ExecuteNonQuery());
    id = insert.LastInsertedId;
}
using (MySqlCommand update = new MySqlCommand(
    "UPDATE input_invoice SET remark=@remark WHERE invoice_id=@id", conn))
{
    update.Parameters.Add("@remark", MySqlDbType.VarChar, 200).Value = "已核对";
    update.Parameters.Add("@id", MySqlDbType.Int64).Value = id;
    Console.WriteLine(update.ExecuteNonQuery());
}
```

finally 中按 id 参数删除，不使用广泛条件。

**练习 2**

InnoDB 中一条多值 INSERT 是一个语句。唯一键冲突使该语句失败，其他四行也不应留下。用 SELECT COUNT 验证，而不是只看异常。循环执行五条独立 INSERT 时，每次是独立语句；没有事务时，冲突前的行已经提交。
