# 第 26 章 OUT 参数和多个结果集

> 第五部分 存储过程

## 这一章学什么

本章创建 `get_invoice_report`，一次返回发票明细、汇总结果集和两个 OUT 参数。学完能做到：

- 在 MySQL 过程里声明和赋值 OUT 参数。
- 用 `MySqlDataReader.NextResult()` 依次读取两个结果集。
- 准确判断 ExecuteReader 调用后 OUT 参数什么时候可读。
- 用 DataAdapter.Fill 把多个结果集放入 DataSet，并重命名 Table、Table1。
- 正确处理无明细、SQL NULL 和金额合计。
- 给 Output 参数明确类型、Precision、Scale 和 Direction。

## 开始之前

- 已完成第 24、25 章，并保留 invoice_demo 的 10 行初始数据。
- 先执行 `code/sql/04-create-get-invoice-report.sql`。
- 新建 net48 控制台项目 `Ch26OutputsAndResults`，安装 MySql.Data 26.10.0。
- SQL 和 C# 均在 MySQL 8.4.13 实测；C# 代码通过 .NET Framework 4.8 编译检查。

## 原理

### 26.1 结果集和 OUT 参数是不同通道

![结果与输出](images/ch26-01-结果与输出.png)

*图 26-1 一个过程可以按顺序返回多个结果集，并另外给 OUT 参数赋值*

`SELECT ... FROM input_invoice` 产生一个结果集。过程里第二个 SELECT 再产生第二个结果集。OUT 参数不是第三个业务结果集；调用方把参数 Direction 设为 Output，驱动在调用结束阶段把值写回参数对象。

本章故意同时返回汇总结果集和同值 OUT 参数，便于比较两种接口。真实项目通常按调用方需要选择一种，避免两个来源以后改得不一致。

### 26.2 过程怎样给 OUT 赋值

MySQL 使用 `SELECT ... INTO`：

```sql
SELECT COUNT(*), COALESCE(SUM(amount), 0)
  INTO p_total_count, p_total_amount
FROM ...;
```

COUNT 无匹配行返回 0；SUM 无匹配行返回 NULL，所以用 COALESCE 变成金额 0。这样 C# 的两个 Output 值在空结果时分别是 `0` 和 `0.00`，无需把“没有任何发票”误写成“合计未知”。

如果业务需要区分“没有数据”和“合计为零”，就不应 COALESCE，应保留 DBNull 并在 C# 判断。选择取决于接口语义。

### 26.3 NextResult 在结果集之间移动

DataReader 开始位于第一个结果集的第一行之前。`Read()` 读当前结果集；当前集结束后，`NextResult()`：

- 返回 true：已经移动到下一个结果集的第一行之前；
- 返回 false：已经没有更多结果集。

第二个结果集仍要调用 Read 才能访问该行。不要写完 NextResult 就直接读取字段。

### 26.4 OUT 参数什么时候能读

![OUT 可读时机](images/ch26-02-OUT可读时机.png)

*图 26-2 MySql.Data 26.10.0 实测 OUT 值在结果流完成后写回*

本章逐点打印 MySqlParameter.Value，实测：

| 时点 | p_total_count / p_total_amount |
|---|---|
| ExecuteReader 前 | null / null |
| ExecuteReader 返回后 | null / null |
| 读完第 1 个结果集 | null / null |
| 读完第 2 个结果集 | null / null |
| 再调用 NextResult，返回 false 后 | 7 / 1870.40 |
| Reader Dispose 后 | 7 / 1870.40 |

因此不要在 `ExecuteReader()` 下一行读 OUT，也不要只读第一集就假定值已写回。代码最清楚的做法是：用 using 完整读取并释放 Reader，然后在 using 外读取 Output 参数。

本版本实测在 `NextResult()` 返回 false 后、Reader 尚未 Dispose 时值已经可读，但教程不依赖这个细节。先关闭 Reader 也能释放连接上的活动结果流，后续代码更不易误用。

### 26.5 Fill(DataSet) 怎样命名表

![DataSet 多表](images/ch26-03-DataSet多表.png)

*图 26-3 默认名称只表示顺序，业务代码应改成明确名称*

DataAdapter.Fill(DataSet) 为第一个结果集创建 `Table`，第二个创建 `Table1`。本章立刻改为：

```csharp
data.Tables[0].TableName = "Invoices";
data.Tables[1].TableName = "Summary";
```

这样调用方不靠 0、1 猜含义。若过程以后调整结果集顺序，集成测试应立即失败，而不是把汇总表误绑定为明细。

### 26.6 Output 参数的 Decimal 元数据

金额 OUT 参数明确设置：

```csharp
pAmount.Precision = 14;
pAmount.Scale = 2;
pAmount.Direction = ParameterDirection.Output;
```

`Precision=14, Scale=2` 对应过程的 DECIMAL(14,2)。输入参数只给 Value；输出参数不需要预先给 Value。执行前 Value 实测为 C# null。

## 功能和目的

### 26.7 多结果集适合什么

适合明细和汇总必须基于同一次调用返回，减少网络往返。它不自动提供事务快照保证；一致性仍受过程事务隔离和语句执行时间影响。

不适合调用方只需要一个简单计数，或客户端框架难以表达多个结果集。接口越复杂，部署和测试成本越高。

### 26.8 OUT 与汇总结果集怎么选

| 需求 | 更直接的选择 |
|---|---|
| C# 只取两个标量 | OUT 参数 |
| GridView 明细旁绑定汇总对象 | 第二结果集或 OUT 均可 |
| DataSet 交给报表组件 | 汇总结果集 |
| 需要多个调用语言一致消费 | 先确认各驱动对 OUT 的行为 |

本章两种都写是为了教学，不建议生产接口长期重复表达同一事实。

## 方法

### 26.9 过程设计

五个参数：三个 IN 与前章相同；两个 OUT 分别返回数量和金额。过程按顺序执行：

1. SELECT INTO 计算 OUT；
2. SELECT 返回明细；
3. SELECT OUT 值返回一行汇总。

筛选条件在计算和明细中必须逐字保持一致。生产代码可以把复杂条件集中到临时表或其他设计，避免复制后漂移；本章条件短，保留直观写法。

### 26.10 C# 演示设计

`ReadWithReader` 展示 NextResult 与 OUT 读取时机；`FillDataSet` 展示多表填充和重命名；`CreateCommand` 集中定义所有参数，避免两个调用方法的签名不同。

## 操作步骤

### 26.11 创建报表过程

```sql
-- code/sql/04-create-get-invoice-report.sql
-- 创建带 OUT 参数和两个结果集的报表过程。先执行 01、02、03；本脚本可重复执行。
USE invoice_demo;

DROP PROCEDURE IF EXISTS get_invoice_report;

DELIMITER $$
CREATE PROCEDURE get_invoice_report(
    IN  p_submit_by VARCHAR(30),
    IN  p_apply_status TINYINT,
    IN  p_folder_name VARCHAR(50),
    OUT p_total_count INT,
    OUT p_total_amount DECIMAL(14,2)
)
SQL SECURITY DEFINER
BEGIN
    SELECT COUNT(*), COALESCE(SUM(amount), 0)
      INTO p_total_count, p_total_amount
    FROM input_invoice
    WHERE submit_by = p_submit_by
      AND apply_status = p_apply_status
      AND (p_folder_name IS NULL OR folder_name = p_folder_name);

    SELECT invoice_id, invoice_no, invoice_date, amount, seller_name,
           folder_name, remark
    FROM input_invoice
    WHERE submit_by = p_submit_by
      AND apply_status = p_apply_status
      AND (p_folder_name IS NULL OR folder_name = p_folder_name)
    ORDER BY invoice_date DESC, invoice_id DESC;

    SELECT p_total_count AS total_count,
           p_total_amount AS total_amount;
END$$
DELIMITER ;

GRANT EXECUTE ON PROCEDURE invoice_demo.get_invoice_report
TO 'app_invoice'@'%';

SHOW CREATE PROCEDURE get_invoice_report;
```

连续执行两次，确认 DROP + CREATE 可重复。管理员 SHOW CREATE 应看到五个参数、两个 SELECT 和 SELECT INTO。

以 app_invoice 测试：

```sql
SET @total_count = NULL;
SET @total_amount = NULL;
CALL invoice_demo.get_invoice_report(
    'zhangsan', 0, NULL, @total_count, @total_amount);
SELECT @total_count, @total_amount;
```

mysql 客户端先显示 7 行明细，再显示 1 行汇总，最后 SELECT 显示 7 和 1870.40。

### 26.12 写完整 C# 程序

```csharp
// code/ch26/Ch26OutputsAndResults/Program.cs
using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace Ch26OutputsAndResults
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            ReadWithReader("zhangsan", 0, null);
            Console.WriteLine();
            FillDataSet("zhangsan", 0, "办公用品");
        }

        static void ReadWithReader(
            string submitBy, byte applyStatus, string folderName)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = CreateCommand(
                conn, submitBy, applyStatus, folderName))
            {
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    Console.WriteLine("第 1 个结果集：发票明细");
                    while (reader.Read())
                    {
                        Console.WriteLine("{0} | {1:F2}",
                            reader["invoice_no"], reader["amount"]);
                    }

                    if (reader.NextResult() && reader.Read())
                    {
                        Console.WriteLine("第 2 个结果集：{0} 张，合计 {1:F2}",
                            reader["total_count"], reader["total_amount"]);
                    }

                    while (reader.NextResult())
                    {
                        while (reader.Read()) { }
                    }
                }

                Console.WriteLine("OUT：{0} 张，合计 {1:F2}",
                    cmd.Parameters["p_total_count"].Value,
                    cmd.Parameters["p_total_amount"].Value);
            }
        }

        static void FillDataSet(
            string submitBy, byte applyStatus, string folderName)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = CreateCommand(
                conn, submitBy, applyStatus, folderName))
            using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
            {
                DataSet data = new DataSet();
                adapter.Fill(data);
                data.Tables[0].TableName = "Invoices";
                data.Tables[1].TableName = "Summary";

                Console.WriteLine("DataSet 表：{0}、{1}",
                    data.Tables[0].TableName, data.Tables[1].TableName);
                Console.WriteLine("办公用品：{0} 张，合计 {1:F2}",
                    data.Tables["Summary"].Rows[0]["total_count"],
                    data.Tables["Summary"].Rows[0]["total_amount"]);
                Console.WriteLine("Fill 后 OUT：{0} 张，合计 {1:F2}",
                    cmd.Parameters["p_total_count"].Value,
                    cmd.Parameters["p_total_amount"].Value);
            }
        }

        static MySqlCommand CreateCommand(
            MySqlConnection conn, string submitBy,
            byte applyStatus, string folderName)
        {
            MySqlCommand cmd = new MySqlCommand("get_invoice_report", conn);
            cmd.CommandType = CommandType.StoredProcedure;

            AddInput(cmd, "p_submit_by", MySqlDbType.VarChar, 30, submitBy);
            AddInput(cmd, "p_apply_status", MySqlDbType.Byte, 0, applyStatus);
            AddInput(cmd, "p_folder_name", MySqlDbType.VarChar, 50,
                string.IsNullOrEmpty(folderName)
                    ? (object)DBNull.Value
                    : folderName);

            MySqlParameter pCount = cmd.Parameters.Add(
                "p_total_count", MySqlDbType.Int32);
            pCount.Direction = ParameterDirection.Output;

            MySqlParameter pAmount = cmd.Parameters.Add(
                "p_total_amount", MySqlDbType.Decimal);
            pAmount.Precision = 14;
            pAmount.Scale = 2;
            pAmount.Direction = ParameterDirection.Output;
            return cmd;
        }

        static void AddInput(
            MySqlCommand cmd, string name, MySqlDbType type,
            int size, object value)
        {
            MySqlParameter parameter = size > 0
                ? cmd.Parameters.Add(name, type, size)
                : cmd.Parameters.Add(name, type);
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = value;
        }
    }
}
```

### 26.13 看 CreateCommand

输入参数用 `AddInput` 统一设置 Direction 和 Value。字符串仍明确长度。票夹 null 转为 DBNull.Value。

输出计数是 Int32；输出金额是 Decimal(14,2)。不要给 Output 参数写 `Value = DBNull.Value` 来“初始化”，Direction 已经表达它由过程写回。

### 26.14 用 ExecuteReader 读两个结果集

第一段 while 读取明细。然后：

```csharp
if (reader.NextResult() && reader.Read())
```

先确认第二结果集存在，再确认它至少一行。最后的 while 会把任何剩余结果流消费到 NextResult=false。当前过程只有两个业务结果集，所以循环体通常不执行；它明确保证结果流结束。

Reader using 结束后才打印 OUT。这样代码不依赖“恰好在哪一次读取时驱动填值”。

### 26.15 用 DataSet 一次填两张表

`adapter.Fill(data)` 会依次填入两个表。实测 zhangsan + 办公用品：

- Invoices：3 行；
- Summary：1 行，total_count=3，total_amount=284.40；
- Fill 返回后两个 OUT 也已是 3 和 284.40。

DataAdapter 已经消费并关闭内部 Reader，所以 Fill 返回后可读 Output。

### 26.16 运行并核对输出

实测摘要：

```text
第 1 个结果集：发票明细
... 共 7 行 ...
第 2 个结果集：7 张，合计 1870.40
OUT：7 张，合计 1870.40

DataSet 表：Invoices、Summary
办公用品：3 张，合计 284.40
Fill 后 OUT：3 张，合计 284.40
```

两种返回通道数值一致。

### 26.17 实测无匹配行

把 submitBy 临时改为 `nobody`。实测：

- 第一个结果集存在，但 Rows.Count 为 0；
- 第二个结果集仍有 1 行，值 0 和 0.00；
- DataSet 仍有两张表；
- OUT 是 Int32 0 和 Decimal 0.00，不是 DBNull。

这来自 COUNT 和 COALESCE。恢复 zhangsan。

### 26.18 故意改错：过早读取 OUT

把 OUT 打印移到 ExecuteReader 下一行。实测 Value 是 null。若直接 Convert.ToInt32，null 可能被转换成 0，反而把时机错误伪装成业务值。

恢复为 Reader using 结束后读取，并保留结果断言。

### 26.19 故意改错：忘记 NextResult

删掉 NextResult，只读第一个结果集。汇总 SELECT 没有被业务代码读取；如果又在 Reader 打开期间访问同一连接，还会遇到已有 DataReader 的限制。

恢复完整结果遍历。只需要第一集时也应关闭 Reader，再执行后续命令或读 OUT。

### 26.20 防止 DataSet 表序号越界

本章过程契约固定返回两张表，但生产代码可以在重命名前验证：

```csharp
if (data.Tables.Count != 2)
    throw new DataException("get_invoice_report 应返回两个结果集。");
```

教程完整代码省略这个额外分支以突出主线。真实系统对跨版本部署应增加契约检查和集成测试。

## ⚠ 常见问题

### OUT 参数一直是 null

**现象**：ExecuteReader 后立即看 Value，得到 null。

**原因**：结果流尚未结束，驱动还没把 OUT 写回参数对象。

**处理步骤**：读取需要的所有结果集；让 NextResult 到 false；关闭或 Dispose Reader；再读参数。

**怎样算处理好**：初始数据得到 7 和 1870.40。

**怎样预防**：统一把 OUT 读取写在 Reader using 之后。

### 只看到第一张表

**现象**：明细有数据，汇总不存在。

**原因**：ExecuteReader 没调用 NextResult，或 Fill 的目标是 DataTable 而不是 DataSet。

**处理步骤**：Reader 调用 NextResult；多表填充使用 DataSet；核对过程确实有第二个 SELECT。

**怎样算处理好**：第二结果集有一行 total_count、total_amount。

**怎样预防**：把结果集数量和列名作为过程契约测试。

### DataSet 的表名是 Table、Table1

**现象**：代码出现大量 `Tables[1]`，含义不清楚。

**原因**：Fill 默认按顺序自动命名，没有业务名称。

**处理步骤**：Fill 后验证数量并重命名 Invoices、Summary；后续按名称访问。

**怎样算处理好**：绑定代码不依赖魔法序号表达业务含义。

**怎样预防**：在数据访问方法出口统一命名。

### 无数据时金额是 DBNull

**现象**：读汇总金额时转换报错。

**原因**：过程直接 SUM，空集合返回 SQL NULL，或接口本来就保留 NULL。

**处理步骤**：若业务定义为空即零，在 SQL 用 COALESCE；否则 C# 先判断 DBNull。

**怎样算处理好**：空数据行为与接口约定一致并有测试。

**怎样预防**：每个聚合字段明确空集合语义。

### 明细与合计不一致

**现象**：明细行数或金额和 OUT 不同。

**原因**：两个查询的 WHERE 漂移，或并发修改发生在两条 SELECT 之间。

**处理步骤**：逐字核对筛选；复现并发；按一致性要求选择事务隔离或一次聚合设计。

**怎样算处理好**：受控测试中两个通道一致，并明确并发语义。

**怎样预防**：集成测试同时断言明细聚合、汇总集和 OUT。

## 🎯 动手练习

**练习 1**：用 `nobody` 调用 DataSet 方法并安全打印结果。

验收标准：两张表仍存在；Invoices 0 行；Summary 1 行且为 0/0.00；不发生索引越界或 DBNull 转换错误。

**练习 2**：给过程增加第三个结果集，按 folder_name 分组统计。

验收标准：Reader 用第二次 NextResult 读到；DataSet 第三表重命名 FolderSummary；空 folder 用明确显示文本；OUT 仍在 Reader 结束后读取。

## 📌 一句话总结

多个结果集用 NextResult 按顺序读取；OUT 参数要等结果流完成，最清楚的写法是在 Reader 释放后再取 Value。

## 和 SqlClient 的对照

| 项 | SQL Server（SqlClient） | MySQL（MySql.Data） | 要注意什么 |
|---|---|---|---|
| OUT 定义 | `@count int OUTPUT` | `OUT p_count INT` | 定义语法不同 |
| C# Direction | `ParameterDirection.Output` | 相同 | 都在执行完成后读 |
| 多结果集 | `SqlDataReader.NextResult()` | `MySqlDataReader.NextResult()` | 都要先 Read 当前集 |
| 多表 Fill | `SqlDataAdapter.Fill(DataSet)` | `MySqlDataAdapter.Fill(DataSet)` | 默认表名都是顺序名 |
| 空 SUM | NULL | NULL | 都要按业务选择 COALESCE |
| 金额类型 | Decimal precision/scale | Decimal precision/scale | 输出元数据应与定义一致 |

## 下一章

第五部分到这里结束。下一章进入数据类型，系统对照 MySQL 整数、无符号数、decimal、tinyint(1)、文本和二进制在 C# 中的真实类型。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->







































## 参考答案

**练习 1**

把 FillDataSet 的 submitBy 改为 nobody。重命名前先断言 `Tables.Count == 2`，然后输出：

```text
Invoices 行数：0
Summary：0 张，0.00
OUT：0 张，0.00
```

当前过程用 COALESCE，所以金额不是 DBNull。

**练习 2**

在过程最后增加：

```sql
SELECT COALESCE(folder_name, '（未分类）') AS folder_name,
       COUNT(*) AS invoice_count,
       COALESCE(SUM(amount), 0) AS total_amount
FROM input_invoice
WHERE submit_by = p_submit_by
  AND apply_status = p_apply_status
  AND (p_folder_name IS NULL OR folder_name = p_folder_name)
GROUP BY folder_name
ORDER BY folder_name;
```

Reader 再调用一次 NextResult 并逐行读取。DataSet 应有三张表，第三张重命名为 FolderSummary。修改后重新运行明细合计、第二结果集、分组结果和 OUT 的一致性测试。
