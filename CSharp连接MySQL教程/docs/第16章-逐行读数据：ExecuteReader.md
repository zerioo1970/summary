# 第 16 章 逐行读数据：ExecuteReader

> 第四部分 执行 SQL

## 这一章学什么

第 15 章只取一个值。本章要读取多行、多列，只引入三个新概念：只向前读的 `MySqlDataReader`、类型化读取、Reader 对连接的占用。学完能做到：

- 用 `ExecuteReader()` 和 `Read()` 逐行处理结果。
- 用 `GetOrdinal` 找列，再用 `GetString`、`GetDecimal` 读取。
- 用 `IsDBNull` 安全处理可空列。
- 知道 Reader 打开时同一连接能不能执行另一条命令，并在读完后及时 Dispose。

## 开始之前

- 已完成第 15 章，能打开连接并执行命令。
- 练习库仍是第 2 章的 10 张发票，其中发票 `25310002` 的 `remark` 为 NULL。
- 新建「控制台应用(.NET Framework)」`Ch16Reader`，目标框架 .NET Framework 4.8，安装 MySql.Data 26.10.0。⚠ Visual Studio 2026 界面未实机验证。
- 本章输出在 MySQL 8.4.13 + MySql.Data 26.10.0 上实测；代码另以 net48 目标编译通过。

## 原理

### 16.1 DataReader 怎样向前读

`ExecuteReader()` 返回 `MySqlDataReader`。刚返回时，它位于第一行之前，当前没有可读取的行。每调用一次 `Read()`，光标向前移动一行：

![DataReader 向前读取](images/ch16-01-DataReader向前读取.png)

*图 16-1 DataReader 从第一行之前逐行向前移动*

标准结构是：

```csharp
using (MySqlDataReader reader = cmd.ExecuteReader())
{
    while (reader.Read())
    {
        // 只在这里读取当前行
    }
}
```

- 有下一行时，`Read()` 返回 `true`。
- 最后一行之后再调用，返回 `false`。
- Reader 不能退回上一行。
- 不调用 `Read()` 就直接取字段，会报没有当前行。

DataReader 适合边读取边处理，不必先把全部结果复制到内存。它不是「永远只占一行内存」的绝对保证，驱动和网络层可能缓冲数据，但应用代码不需要建立完整 DataTable。

### 16.2 Reader 为什么占用连接

结果还在读取时，连接正在为这条命令传送结果。MySql.Data 26.10.0 不允许在同一个 `MySqlConnection` 上同时执行另一条命令。

![Reader 占用连接](images/ch16-02-Reader占用连接.png)

*图 16-2 Reader 未关闭时同一连接不能执行另一条命令*

本章真实实验在读第一行时执行 `SELECT COUNT(*)`，得到：

```text
There is already an open DataReader associated with this Connection which must be closed first.
```

这不是 SQL 语法错误。要么先把 Reader 读完并 Dispose，再执行下一条命令；要么重新设计成 JOIN、一次返回需要的数据。不要在循环里为每一行另开连接做查询，这会形成 N+1 查询并增加连接压力。

### 16.3 按列名与类型读取

Reader 同时支持：

```csharp
object value = reader["invoice_no"];
```

和类型化方法：

```csharp
int noIndex = reader.GetOrdinal("invoice_no");
string invoiceNo = reader.GetString(noIndex);
```

![按列读取](images/ch16-03-按列读取.png)

*图 16-3 先按名称定位，再按真实类型读取*

`reader["列名"]` 简短，但返回 `object`。`GetString`、`GetDecimal` 返回明确类型，适合业务代码。循环外取得列序号，可以避免每一行重复按名称查找。

本章不用 `SELECT *`。明确列名和别名能让代码知道结果形状，也避免表新增列后序号发生意外变化。

### 16.4 可空列先判断 IsDBNull

数据库 NULL 不是空字符串。对 NULL 直接调用 `GetString` 会抛异常。

![读取 NULL](images/ch16-04-读取NULL.png)

*图 16-4 可空字段先用 IsDBNull 分支*

正确写法：

```csharp
string remark = reader.IsDBNull(remarkIndex)
    ? "（NULL）"
    : reader.GetString(remarkIndex);
```

显示成「（NULL）」只是本章为了看清差异。业务中可能保留为 `string remark = null`、显示空白，或使用其他提示，应按字段含义决定。

## 功能和目的

### 16.5 什么时候用 DataReader

适合：

- 按顺序处理多行，比如导出、逐行计算、写文本。
- 不需要在内存里反复筛选或绑定整个结果表。
- 希望用类型化方法明确读取字段。

什么时候不该用：

- WebForm 的 GridView 需要一个可反复枚举的数据源时，第 17 章的 DataTable 更直接。
- 读取中还要在同一连接执行其他查询时，应先改变 SQL 或先完成读取。
- 结果很小但代码需要随机访问行，集合或 DataTable 更方便。

DataReader 不是自动的性能答案。SQL 返回几百万行时，即使客户端逐行读，数据库、网络和处理时间仍很大。应该先筛选和分页。

## 方法

### 16.6 本章如何验证关键行为

完整程序查询发票 1、2、7，并做四项取证：

1. 同时用 `invoice_no` 和 `INVOICE_NO` 调用 `GetOrdinal`，记录当前驱动的大小写行为。
2. 用 `GetString`、`GetDecimal` 读取三行。
3. 对 NULL remark 使用 `IsDBNull`。
4. Reader 未关闭时执行第二命令，记录准确异常；Dispose 后再执行同一查询。

大小写实验只是记录 MySql.Data 26.10.0 当前行为。项目代码仍应使用 SQL 返回的准确列名或明确别名，不能把大小写容错当成跨驱动约定。

## 操作步骤

### 16.7 写完整程序

把 `Program.cs` 替换为：

```csharp
// code/ch16/Ch16Reader/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch16Reader
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            {
                conn.Open();
                const string sql =
                    "SELECT invoice_no, seller_name, amount, remark " +
                    "FROM input_invoice " +
                    "WHERE invoice_id IN (1, 2, 7) " +
                    "ORDER BY invoice_id";

                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    int noIndex = reader.GetOrdinal("invoice_no");
                    int upperNoIndex = reader.GetOrdinal("INVOICE_NO");
                    int sellerIndex = reader.GetOrdinal("seller_name");
                    int amountIndex = reader.GetOrdinal("amount");
                    int remarkIndex = reader.GetOrdinal("remark");

                    Console.WriteLine("列序号 invoice_no：" + noIndex);
                    Console.WriteLine("列序号 INVOICE_NO：" + upperNoIndex);
                    Console.WriteLine("读取时连接状态：" + conn.State);
                    Console.WriteLine();

                    int rowNumber = 0;
                    while (reader.Read())
                    {
                        rowNumber++;
                        string invoiceNo = reader.GetString(noIndex);
                        string seller = reader.GetString(sellerIndex);
                        decimal amount = reader.GetDecimal(amountIndex);
                        string remark = reader.IsDBNull(remarkIndex)
                            ? "（NULL）"
                            : reader.GetString(remarkIndex);

                        Console.WriteLine(
                            rowNumber + " | " + invoiceNo + " | " + seller +
                            " | " + amount.ToString("0.00") + " | " + remark);

                        if (rowNumber == 1)
                        {
                            TrySecondCommand(conn);
                        }
                    }
                    Console.WriteLine("Read 再调用一次：" + reader.Read());
                }

                Console.WriteLine();
                Console.WriteLine("Reader Dispose 后连接状态：" + conn.State);
                using (MySqlCommand countCmd = new MySqlCommand(
                    "SELECT COUNT(*) FROM input_invoice", conn))
                {
                    Console.WriteLine("Dispose 后同连接查询：" +
                        countCmd.ExecuteScalar());
                }
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }

        static void TrySecondCommand(MySqlConnection conn)
        {
            try
            {
                using (MySqlCommand countCmd = new MySqlCommand(
                    "SELECT COUNT(*) FROM input_invoice", conn))
                {
                    countCmd.ExecuteScalar();
                }
            }
            catch (MySqlException ex)
            {
                Console.WriteLine("读取中执行另一命令：" +
                    ex.GetType().Name + "，Number=" + ex.Number);
                Console.WriteLine("消息：" + ex.Message);
            }
        }
    }
}
```

两个 `using` 连写：

```csharp
using (MySqlCommand cmd = new MySqlCommand(sql, conn))
using (MySqlDataReader reader = cmd.ExecuteReader())
{
    // ...
}
```

作用域结束时先 Dispose Reader，再 Dispose Command。外层连接仍保持 Open，直到最外层 using 结束。

### 16.8 运行并核对完整输出

按 `Ctrl+F5`。实测输出：

```text
列序号 invoice_no：0
列序号 INVOICE_NO：0
读取时连接状态：Open

1 | 25310001 | 上海虹桥宾馆有限公司 | 368.00 | 上海出差住宿
读取中执行另一命令：MySqlException，Number=0
消息：There is already an open DataReader associated with this Connection which must be closed first.
2 | 25310002 | 中国东方航空股份有限公司 | 553.00 | （NULL）
3 | 25310007 | 杭州西湖国宾馆 | 420.00 | 还没分类
Read 再调用一次：False

Reader Dispose 后连接状态：Open
Dispose 后同连接查询：10
按回车键退出
```

**看到什么算做对**：

- 三行按 invoice_id 顺序输出。
- 第二行 remark 显示 `（NULL）`，程序没有中断。
- Reader 中执行第二命令准确报 `MySqlException`、Number 0。
- Reader 读完后 `Read()` 返回 False。
- Reader Dispose 后连接仍为 Open，COUNT 查询返回 10。

### 16.9 准确理解列名大小写实测

当前实验：

```text
GetOrdinal("invoice_no")  -> 0
GetOrdinal("INVOICE_NO")  -> 0
```

说明 MySql.Data 26.10.0 在本结果集中对这两个写法都找到了同一列。不要由此写出大小写随意的代码，原因有三点：

- 数据库对象名和结果列名的大小写规则受服务器、操作系统和别名影响。
- 换驱动或换查询方式时行为可能不同。
- 准确大小写能让代码审查者直接对照 SQL。

推荐给表达式写固定别名：

```sql
SELECT SUM(amount) AS total_amount
FROM input_invoice;
```

然后只使用 `reader.GetOrdinal("total_amount")`。

### 16.10 Reader 读完不等于已经 Dispose

循环结束意味着结果读完，但仍应使用 using 释放 Reader。Dispose 会释放读取器相关资源，并让连接明确恢复到可执行下一命令的状态。

如果需要提前停止：

```csharp
using (MySqlDataReader reader = cmd.ExecuteReader())
{
    if (reader.Read())
    {
        Console.WriteLine(reader.GetString(0));
    }
} // 即使只读第一行，也在这里 Dispose
```

不要手写多个 return 路径再指望每条路径都调用 `reader.Close()`；using 更可靠。

### 16.11 故意改错一处：不判断 NULL

把：

```csharp
string remark = reader.IsDBNull(remarkIndex)
    ? "（NULL）"
    : reader.GetString(remarkIndex);
```

改成：

```csharp
string remark = reader.GetString(remarkIndex);
```

读到发票 `25310002` 时，MySql.Data 26.10.0 实测抛：

```text
System.Data.SqlTypes.SqlNullValueException: Data is Null. This method or property cannot be called on Null values.
```

恢复 `IsDBNull` 判断。不要用 `Convert.ToString(reader[remarkIndex])` 偷偷把 DBNull 变成空字符串，除非业务明确认为 NULL 与空字符串相同。

### 16.12 故意改错二处：Reader 打开时执行命令

本章程序已经捕获并打印该错误。如果删除 try/catch，第一行之后程序中止：

```text
MySqlException: There is already an open DataReader associated with this Connection which must be closed first.
```

正确处理不是打开所谓「允许多个活动结果集」的连接参数。MySQL 驱动没有可照搬 SQL Server MARS 的通用设置。应先关闭 Reader，或重写查询。

## ⚠ 常见问题

### There is already an open DataReader associated with this Connection

**现象**：在 `while (reader.Read())` 中用同一个连接执行另一条命令，MySqlException Number 0。

**原因**：当前 Reader 尚未关闭，MySql.Data 不允许这个连接同时执行第二条命令。

**处理步骤**：

1. 找出仍在作用域内的 Reader。
2. 优先把所需数据用 JOIN 一次查出。
3. 或先完成读取、退出 using，再执行下一命令。
4. 不要在每行循环中随意新开连接。

**怎样算处理好**：Reader Dispose 后第二命令成功，查询次数没有随行数增长。

**怎样预防**：缩短 Reader 作用域；代码评审时检查循环内数据库调用。

### Data is Null

**现象**：`GetString`、`GetDecimal` 等方法在某一行抛 `SqlNullValueException`。

**原因**：当前单元格是数据库 NULL，类型化读取方法不能把它直接变成非空 C# 值。

**处理步骤**：

1. 查表定义和 SQL，确认哪些结果列可空。
2. 在读取前调用 `reader.IsDBNull(index)`。
3. 按业务含义保留 null、显示空白或使用默认值。

**怎样算处理好**：含 NULL 和不含 NULL 的行都能读取，空值含义没有被误改。

**怎样预防**：查询结果模型明确标记可空列；测试数据至少包含一条 NULL。

### 读取前忘了调用 Read

**现象**：ExecuteReader 后立即取列，报读取器没有当前行或无效读取尝试。

**原因**：Reader 初始位置在第一行之前，必须由 `Read()` 移到数据行。

**处理步骤**：

1. 多行结果使用 `while (reader.Read())`。
2. 最多一行时使用 `if (reader.Read())`。
3. 为 false 分支处理「查不到」。

**怎样算处理好**：所有字段访问都位于 Read 返回 true 的分支内。

**怎样预防**：固定使用 if/while 骨架，不把字段读取放在 ExecuteReader 紧后面。

### 列名写错或依赖大小写容错

**现象**：`GetOrdinal` 报找不到列，或换 SQL/驱动后原来大小写混用的代码失败。

**原因**：代码中的名称与结果集列名或别名不一致；当前驱动的容错被误当成保证。

**处理步骤**：

1. 对照 SELECT 列表和 `AS` 别名。
2. 使用完全相同的拼写和大小写。
3. 不用 `SELECT *`，为表达式指定稳定别名。

**怎样算处理好**：列名可直接从 SQL 对照，换列顺序不影响读取。

**怎样预防**：把列名集中在读取代码开头；集成测试验证结果形状。

### Reader 或连接没有及时释放

**现象**：后续命令持续报 Reader 已打开，或高并发时连接池逐渐耗尽。

**原因**：异常、提前 return 或遗漏 Close 使 Reader/Connection 的生命周期过长。

**处理步骤**：

1. 给 Connection、Command、Reader 都加 using。
2. 删除不必要的外部长生命周期字段。
3. 检查异常路径和提前返回路径。

**怎样算处理好**：每次读取离开 using 后连接可复用，压力测试不再累积占用。

**怎样预防**：资源在创建位置立即进入 using；不要依靠垃圾回收器关闭数据库资源。

### 一次读取太多行，程序仍然很慢

**现象**：使用 DataReader 后内存可能较低，但页面或导出仍耗时很长。

**原因**：SQL 返回的数据量过大，数据库扫描、网络传输和逐行业务处理仍需时间。

**处理步骤**：

1. 只 SELECT 所需列。
2. 增加业务筛选和合理索引。
3. 页面使用第 20 章分页。
4. 导出任务设置明确上限或后台处理。

**怎样算处理好**：返回行数和耗时符合业务上限，不靠延长超时掩盖问题。

**怎样预防**：上线前用接近生产的数据量测试；监控返回行数和执行时间。

## 🎯 动手练习

**练习 1**：查询 `zhangsan` 的未使用发票，读取 `invoice_no`、`amount`、`folder_name`。folder_name 为 NULL 时输出「未分类」。

验收标准：使用 `GetOrdinal`、`GetString`、`GetDecimal` 和 `IsDBNull`；示例数据能看到发票 `25310007` 的「未分类」。

**练习 2**：只读取查询结果的第一行，随后在同一连接统计总数。

验收标准：第一条 Reader 放在 using 中，即使只调用一次 Read 也能 Dispose；离开 using 后 COUNT 返回 10，不出现打开 Reader 的异常。

卡住了看文末参考答案。

## 📌 一句话总结

在 `Read()` 返回 true 时按真实类型读取当前行，对可空列先用 `IsDBNull`，并在执行同连接下一条命令前 Dispose Reader。

## 和 SqlClient 的对照

| 项 | SQL Server（SqlClient） | MySQL（MySql.Data） | 要注意什么 |
|---|---|---|---|
| 创建读取器 | `SqlCommand.ExecuteReader()` | `MySqlCommand.ExecuteReader()` | 都从第一行之前开始 |
| 向前读 | `SqlDataReader.Read()` | `MySqlDataReader.Read()` | false 表示读完 |
| 列序号 | `GetOrdinal` | `GetOrdinal` | 使用准确列名/别名 |
| 类型化读取 | `GetString` / `GetDecimal` | 同名方法 | 先确认类型和 NULL |
| NULL | `IsDBNull` | `IsDBNull` | DBNull 不能直接类型化读取 |
| 同连接第二命令 | 默认会受活动 Reader 限制；SQL Server 有 MARS 选项 | 本环境直接报已有打开 Reader | 不照搬 MARS 参数，优先重写流程 |

## 下一章

逐行处理已经完成。下一章用 `MySqlDataAdapter.Fill` 把结果装进 `DataTable`，实测 Fill 对 Closed/Open 连接状态的处理，并比较两种读取方式。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->

































## 参考答案

**练习 1**

```csharp
const string sql =
    "SELECT invoice_no, amount, folder_name " +
    "FROM input_invoice " +
    "WHERE submit_by = 'zhangsan' AND apply_status = 0 " +
    "ORDER BY invoice_id";
using (MySqlCommand cmd = new MySqlCommand(sql, conn))
using (MySqlDataReader reader = cmd.ExecuteReader())
{
    int noIndex = reader.GetOrdinal("invoice_no");
    int amountIndex = reader.GetOrdinal("amount");
    int folderIndex = reader.GetOrdinal("folder_name");
    while (reader.Read())
    {
        string folder = reader.IsDBNull(folderIndex)
            ? "未分类"
            : reader.GetString(folderIndex);
        Console.WriteLine(reader.GetString(noIndex) + " | " +
            reader.GetDecimal(amountIndex).ToString("0.00") + " | " + folder);
    }
}
```

`25310007` 的 folder_name 是 NULL，应显示「未分类」。

**练习 2**

```csharp
using (MySqlCommand firstCmd = new MySqlCommand(
    "SELECT invoice_no FROM input_invoice ORDER BY invoice_id", conn))
using (MySqlDataReader reader = firstCmd.ExecuteReader())
{
    if (reader.Read())
    {
        Console.WriteLine(reader.GetString(0));
    }
}

using (MySqlCommand countCmd = new MySqlCommand(
    "SELECT COUNT(*) FROM input_invoice", conn))
{
    Console.WriteLine(countCmd.ExecuteScalar());
}
```

第一个 using 结束时 Reader 被 Dispose，因此第二条命令在同一连接上成功返回 10。
