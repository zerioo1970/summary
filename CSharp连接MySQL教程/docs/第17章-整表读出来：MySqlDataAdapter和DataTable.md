# 第 17 章 整表读出来：MySqlDataAdapter 和 DataTable

> 第四部分 执行 SQL

## 这一章学什么

第 16 章在连接打开时逐行读取。本章把查询结果一次装进内存，只引入三个新概念：`MySqlDataAdapter.Fill`、`DataTable` 的行列结构、内存副本。学完能做到：

- 用 `Fill` 把多行多列装进 `DataTable`。
- 说明连接原来 Closed 或 Open 时，Fill 后分别是什么状态。
- 查看 DataColumn 的真实 CLR 类型，并遍历 DataRow。
- 在 DataReader 和 DataTable 之间做选择，知道大结果集的内存代价。
- 说明修改 DataTable 为什么不会自动修改数据库。

## 开始之前

- 已完成第 16 章，理解 Reader 与 Connection 的生命周期。
- 练习库中仍有第 2 章建立的发票数据。
- 新建「控制台应用(.NET Framework)」`Ch17DataTable`，目标框架 .NET Framework 4.8，安装 MySql.Data 26.10.0。⚠ Visual Studio 2026 界面未实机验证。
- 本章行为在 MySQL 8.4.13 + MySql.Data 26.10.0 上实测；代码另以 net48 目标编译通过。

## 原理

### 17.1 DataAdapter 在中间做什么

`MySqlDataAdapter` 用一个 SELECT 命令从数据库取结果，`Fill(DataTable)` 建立列并复制每一行。最短写法：

```csharp
DataTable table = new DataTable();
using (MySqlDataAdapter adapter = new MySqlDataAdapter(sql, conn))
{
    adapter.Fill(table);
}
```

Fill 返回本次成功添加或刷新的行数。它不是数据库总行数的专用统计方法；分页总数仍应执行 `COUNT(*)`。

### 17.2 Fill 怎样处理连接状态

Fill 会检查传入连接的状态。实测规则：

![Fill 连接状态](images/ch17-01-Fill连接状态.png)

*图 17-1 Fill 前后保留调用方原来的连接状态*

| Fill 前 | Fill 为查询所做的事 | Fill 后 |
|---|---|---|
| `Closed` | 临时 Open，执行查询 | `Closed` |
| `Open` | 直接执行查询 | `Open` |

所以常见的单次 Fill 不要求手工 `conn.Open()`。但如果调用方已经打开连接，Fill 不会替你关闭。连接的所有者仍要用 using 管理生命周期。

不要把「Fill 会自动打开」扩展成「所有命令都会自动打开」。第 15、16 章的 `ExecuteScalar`、`ExecuteReader` 都要求连接已经 Open。本章程序也实测：Fill 后连接恢复 Closed，紧接着直接 ExecuteScalar 会报 `Connection must be valid and open`，所以验证数据库原值前明确调用 Open。

### 17.3 DataTable 的行列结构

DataTable 包含：

- `Columns`：列名、CLR 数据类型、是否允许 DBNull 等元数据。
- `Rows`：每个 `DataRow` 保存各列的值。

![DataTable 结构](images/ch17-02-DataTable结构.png)

*图 17-2 DataTable 同时保存列定义和全部结果行*

Fill 完成后，数据已经在进程内存中。即使 Connection 已 Closed，仍可遍历：

```csharp
foreach (DataRow row in table.Rows)
{
    Console.WriteLine(row["invoice_no"]);
}
```

索引器返回 object。金额可强转为 decimal，日期可强转为 DateTime。NULL 在 DataRow 中仍是 `DBNull.Value`，可用 `row.IsNull("remark")` 判断。

### 17.4 DataColumn 类型来自查询结果

本章查询实测类型：

| 结果列 | DataColumn.DataType |
|---|---|
| `invoice_id`（INT） | `System.Int32` |
| `invoice_no`（VARCHAR） | `System.String` |
| `invoice_date`（DATE） | `System.DateTime` |
| `amount`（DECIMAL） | `System.Decimal` |
| `apply_status`（TINYINT） | `System.SByte` |
| `remark`（VARCHAR） | `System.String` |

一个容易误解的实测结果是，本次普通 Fill 的 7 个 `DataColumn.AllowDBNull` 全部为 `True`，包括表定义中 NOT NULL 的列。默认 Fill 主要按查询结果建立列，不等于把数据库全部约束完整复制到 DataTable。不能用这里的 AllowDBNull 替代数据库表定义或业务校验。

### 17.5 DataTable 是内存副本

![内存修改不回库](images/ch17-03-内存修改不回库.png)

*图 17-3 修改 DataRow 只改变内存中的 DataTable*

执行：

```csharp
table.Rows[0]["seller_name"] = "只改了内存";
```

只改变 DataTable。没有 UPDATE SQL，数据库不知道这次修改。本章再次 SELECT，数据库仍是「上海虹桥宾馆有限公司」。

DataAdapter 确实有 Update 机制，但需要主键、UpdateCommand 和并发规则，隐式行为不适合本教程主线。第 21 章用明确参数化 UPDATE，让 SQL、条件和影响行数都可见。

## 功能和目的

### 17.6 DataReader 和 DataTable 怎么选

![Reader 和 DataTable](images/ch17-04-Reader和DataTable.png)

*图 17-4 DataReader 与 DataTable 的使用方式对照*

| 维度 | DataReader | DataTable |
|---|---|---|
| 读取方式 | 只向前逐行 | Fill 后可按行列访问 |
| 连接 | 读取期间占用 | Fill 完成后可关闭 |
| 应用内存 | 不建立完整结果表 | 保存全部行和列及元数据 |
| WebForm 绑定 | 可以，但生命周期要小心 | GridView 绑定直接 |
| 修改 | 当前行只读式消费 | 可改内存 DataRow，但不会自动回库 |

什么时候不该用 DataTable：

- 查询可能返回几十万行，却只需逐行导出。
- 只要一个值，应该用 ExecuteScalar。
- 页面只显示一页，却先 Fill 全表再在内存截取。

DataTable 方便不等于可以忽略结果大小。它除了字段值，还保存行对象、列元数据和状态，实际内存通常高于原始数据字节数。

## 方法

### 17.7 本章采用的验证步骤

程序做两次 Fill：

1. Connection 初始 Closed，记录 Fill 前后状态。
2. 打印行列数量、每个 DataColumn 类型和 AllowDBNull。
3. 遍历三行，处理 remark 的 DBNull。
4. 修改内存中的 seller_name，再打开连接查数据库原值。
5. 手工 Open 后做第二次 Fill，记录 Fill 后仍 Open。

这比只写一句「Fill 自动开关连接」更准确：它只关闭由它打开的连接。

## 操作步骤

### 17.8 写完整程序

把 `Program.cs` 替换为：

```csharp
// code/ch17/Ch17DataTable/Program.cs
using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace Ch17DataTable
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        private const string Sql =
            "SELECT invoice_id, invoice_no, invoice_date, amount, " +
            "seller_name, apply_status, remark " +
            "FROM input_invoice WHERE invoice_id <= 3 ORDER BY invoice_id";

        static void Main(string[] args)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlDataAdapter adapter = new MySqlDataAdapter(Sql, conn))
            {
                DataTable table = new DataTable();
                Console.WriteLine("第一次 Fill 前：" + conn.State);
                int added = adapter.Fill(table);
                Console.WriteLine("第一次 Fill 后：" + conn.State);
                Console.WriteLine("Fill 返回：" + added + "，Rows：" +
                    table.Rows.Count + "，Columns：" + table.Columns.Count);

                Console.WriteLine();
                Console.WriteLine("DataColumn 类型");
                foreach (DataColumn column in table.Columns)
                {
                    Console.WriteLine(column.ColumnName + " -> " +
                        column.DataType.FullName +
                        "，AllowDBNull=" + column.AllowDBNull);
                }

                Console.WriteLine();
                Console.WriteLine("遍历 DataTable");
                foreach (DataRow row in table.Rows)
                {
                    string remark = row.IsNull("remark")
                        ? "（NULL）"
                        : (string)row["remark"];
                    Console.WriteLine(row["invoice_no"] + " | " +
                        ((DateTime)row["invoice_date"]).ToString("yyyy-MM-dd") +
                        " | " + ((decimal)row["amount"]).ToString("0.00") +
                        " | " + remark);
                }

                table.Rows[0]["seller_name"] = "只改了内存";
                Console.WriteLine();
                Console.WriteLine("DataTable 中：" +
                    table.Rows[0]["seller_name"]);
                conn.Open();
                using (MySqlCommand verifyCmd = new MySqlCommand(
                    "SELECT seller_name FROM input_invoice WHERE invoice_id = 1",
                    conn))
                {
                    Console.WriteLine("数据库中：" +
                        verifyCmd.ExecuteScalar());
                }
                conn.Close();

                conn.Open();
                DataTable secondTable = new DataTable();
                Console.WriteLine();
                Console.WriteLine("第二次 Fill 前：" + conn.State);
                adapter.Fill(secondTable);
                Console.WriteLine("第二次 Fill 后：" + conn.State);
                conn.Close();
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
```

程序用了 `System.Data.DataTable` 和 `DataRow`。如果 Visual Studio 报找不到类型，确认项目引用中有 `System.Data`；.NET Framework 控制台模板通常已经可用。⚠ Visual Studio 引用界面未实机验证。

### 17.9 运行并核对完整输出

按 `Ctrl+F5`。实测输出：

```text
第一次 Fill 前：Closed
第一次 Fill 后：Closed
Fill 返回：3，Rows：3，Columns：7

DataColumn 类型
invoice_id -> System.Int32，AllowDBNull=True
invoice_no -> System.String，AllowDBNull=True
invoice_date -> System.DateTime，AllowDBNull=True
amount -> System.Decimal，AllowDBNull=True
seller_name -> System.String，AllowDBNull=True
apply_status -> System.SByte，AllowDBNull=True
remark -> System.String，AllowDBNull=True

遍历 DataTable
25310001 | 2026-11-03 | 368.00 | 上海出差住宿
25310002 | 2026-11-04 | 553.00 | （NULL）
25310003 | 2026-11-10 | 86.50 | 打印纸两箱

DataTable 中：只改了内存
数据库中：上海虹桥宾馆有限公司

第二次 Fill 前：Open
第二次 Fill 后：Open
按回车键退出
```

**看到什么算做对**：

- Closed 传入时，Fill 后回到 Closed。
- Open 传入时，Fill 后仍为 Open。
- Rows=3、Columns=7，Fill 返回 3。
- amount 是 Decimal，apply_status 是 SByte。
- NULL remark 被明确识别。
- DataTable 修改后的文字与数据库原值不同。

### 17.10 在 WebForm 绑定 GridView 的基本形状

⚠ **未实机验证（WebForm）**：第 32 章会给完整页面。本章只看数据访问部分：

```csharp
private DataTable LoadInvoices()
{
    string sql =
        "SELECT invoice_no, invoice_date, amount, seller_name " +
        "FROM input_invoice ORDER BY invoice_id";
    DataTable table = new DataTable();
    using (MySqlConnection conn = new MySqlConnection(connStr))
    using (MySqlDataAdapter adapter = new MySqlDataAdapter(sql, conn))
    {
        adapter.Fill(table);
    }
    return table;
}
```

页面代码再做：

```csharp
GridView1.DataSource = LoadInvoices();
GridView1.DataBind();
```

不要为了让页面后续还能用 DataTable 而保持连接打开。Fill 完成后的表已经独立存在内存中。

### 17.11 故意改错一处：把 DBNull 强转 string

把遍历中的判断改成：

```csharp
string remark = (string)row["remark"];
```

读到发票 `25310002` 时实测会抛 `InvalidCastException`，因为对象实际是 `System.DBNull`，不是 String。

恢复：

```csharp
string remark = row.IsNull("remark")
    ? "（NULL）"
    : (string)row["remark"];
```

也可判断 `row["remark"] == DBNull.Value`。`row.IsNull` 更直接表达 DataRow 的意图。

### 17.12 故意误解一次：改完 DataRow 就重新查库

本章已经做了这个实验。内存显示「只改了内存」，数据库仍显示原卖方名称。要写回数据库，必须在第 21 章执行参数化 UPDATE，并检查影响行数。

不要在新手代码里调用自动生成命令的 `MySqlCommandBuilder` 来隐藏 UPDATE。明确 SQL 更容易检查 WHERE 条件，避免误更新整表。

### 17.13 大数据量怎样控制内存

如果每行平均包含 1 KB 数据，10 万行原始字段就约 100 MB，DataTable 的对象和状态还会增加额外开销。不要把这个估算当成固定倍数；字段类型、字符串长度和运行时都会改变结果。

处理顺序：

1. SELECT 只要的列，不用 `SELECT *`。
2. WHERE 只取业务需要的数据。
3. 页面使用第 20 章数据库分页，不是 Fill 全部后 `Skip/Take`。
4. 导出大量数据时考虑 DataReader 逐行写出。
5. 用接近生产的数据量测内存和耗时。

## ⚠ 常见问题

### Fill 后连接为什么还是 Closed

**现象**：没有调用 `conn.Open()`，Fill 成功，但随后 ExecuteScalar 报连接必须有效且打开。

**原因**：Fill 发现连接原来 Closed，会临时打开并在完成后恢复 Closed。其他命令不会自动继承 Fill 的打开阶段。

**处理步骤**：

1. 记录 Fill 前后的 `conn.State`。
2. 后续直接命令前明确调用 Open。
3. 或让单次 Fill 独立完成，不在后面复用连接。

**怎样算处理好**：连接状态由代码明确管理，后续命令不再依赖错误假设。

**怎样预防**：记住「恢复原状态」，不要简化成「DataAdapter 永远负责连接」。

### 连接本来 Open，Fill 后忘记关闭

**现象**：多次操作后连接长时间保持 Open，甚至耗尽连接池。

**原因**：Fill 不会关闭调用方已经打开的连接；所有者仍负责 Dispose。

**处理步骤**：

1. 把 Connection 放进 using。
2. 缩小 Open 到最后一次数据库操作之间的范围。
3. 检查异常路径是否也会退出 using。

**怎样算处理好**：离开操作作用域后连接被 Dispose，连接池不再持续增长。

**怎样预防**：谁 Open 谁负责生命周期；所有数据库资源创建后立即放进 using。

### DataColumn 的 AllowDBNull 与表定义不一致

**现象**：数据库列是 NOT NULL，但默认 Fill 后 DataColumn.AllowDBNull 显示 True。

**原因**：普通 Fill 建立的是查询结果结构，不保证复制数据库全部键和约束元数据。

**处理步骤**：

1. 以 `SHOW CREATE TABLE` 或迁移脚本为数据库约束依据。
2. 业务输入仍做服务器端验证。
3. 不用 DataTable 的 AllowDBNull 替代数据库约束。

**怎样算处理好**：代码不再根据这个属性误判数据库允许 NULL。

**怎样预防**：区分「结果容器元数据」和「数据库完整模式」。

### 修改 DataTable 后数据库没有变化

**现象**：DataRow 中能看到新值，重新 SELECT 却仍是旧值。

**原因**：DataTable 是内存副本；没有执行 UPDATE SQL。

**处理步骤**：

1. 确认是否真的需要持久化。
2. 使用第 21 章参数化 UPDATE。
3. 检查 WHERE 条件和影响行数。

**怎样算处理好**：明确 UPDATE 成功后重新查询得到新值；只想改显示时则不执行数据库写入。

**怎样预防**：不把 DataRow 编辑与数据库写入混为一谈；写操作集中在明确方法中。

### DBNull 强制转换失败

**现象**：`(string)row["remark"]` 在部分行抛 InvalidCastException。

**原因**：数据库 NULL 在 DataRow 中是 `DBNull.Value`，不是 string null 或空字符串。

**处理步骤**：

1. 用 `row.IsNull("remark")` 判断。
2. 非 NULL 分支再转换。
3. 按业务定义显示或保存空值。

**怎样算处理好**：含 NULL 的行可以遍历，NULL 与空字符串没有被无意合并。

**怎样预防**：测试数据覆盖可空列；读取代码显式写空值分支。

### Fill 大表导致内存升高

**现象**：开发库正常，生产数据增大后网站进程内存和响应时间明显上升。

**原因**：DataTable 保存整个结果及对象元数据；查询没有筛选或数据库分页。

**处理步骤**：

1. 记录实际返回行数和列数。
2. 减少 SELECT 列，增加 WHERE。
3. 页面改成数据库分页。
4. 大导出改用 DataReader 流式处理。

**怎样算处理好**：单次结果规模有上限，内存和响应时间在目标范围内。

**怎样预防**：用生产规模压测；代码评审禁止无边界 Fill 全表。

## 🎯 动手练习

**练习 1**：查询所有未使用发票的 `invoice_no`、`amount`、`folder_name` 到 DataTable，遍历并把 NULL folder_name 显示为「未分类」。

验收标准：Fill 前后连接都是 Closed；Rows 为 9；`25310007` 显示未分类；金额按 Decimal 读取。

**练习 2**：Fill 后把第一行 amount 改成 0，再重新 SELECT 数据库中的 amount。

验收标准：DataTable 第一行是 0，数据库仍是 368.00；能解释必须执行 UPDATE 才会持久化。

卡住了看文末参考答案。

## 📌 一句话总结

Fill 把查询结果复制进 DataTable 并恢复连接原状态；表可离线遍历，但占用内存，修改 DataRow 也不会自动写回数据库。

## 和 SqlClient 的对照

| 项 | SQL Server（SqlClient） | MySQL（MySql.Data） | 要注意什么 |
|---|---|---|---|
| 适配器 | `SqlDataAdapter` | `MySqlDataAdapter` | 都可 Fill DataTable |
| 内存表 | `System.Data.DataTable` | 同一个 DataTable | 行列 API 相同 |
| Closed 连接 Fill | 临时打开后恢复 | 临时打开后恢复 | 其他 Execute 方法仍要求 Open |
| Open 连接 Fill | Fill 后保持 Open | Fill 后保持 Open | 调用方负责关闭 |
| NULL | `DBNull.Value` / `DataRow.IsNull` | 相同 | 不能直接强转 |
| 修改 Row | 不自动写回 | 不自动写回 | 主线使用明确 UPDATE |

## 下一章

整表查询已经能读取。下一章把用户输入放进 SQL：先演示本地练习库中的字符串拼接风险，再用明确类型的参数、动态 IN 参数和正确 LIKE 写法修复。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->

































## 参考答案

**练习 1**

```csharp
const string sql =
    "SELECT invoice_no, amount, folder_name " +
    "FROM input_invoice WHERE apply_status = 0 ORDER BY invoice_id";
DataTable table = new DataTable();
using (MySqlConnection conn = new MySqlConnection(ConnStr))
using (MySqlDataAdapter adapter = new MySqlDataAdapter(sql, conn))
{
    Console.WriteLine(conn.State);
    adapter.Fill(table);
    Console.WriteLine(conn.State);
}
foreach (DataRow row in table.Rows)
{
    string folder = row.IsNull("folder_name")
        ? "未分类"
        : (string)row["folder_name"];
    Console.WriteLine(row["invoice_no"] + " | " +
        ((decimal)row["amount"]).ToString("0.00") + " | " + folder);
}
```

示例数据中 10 张发票有 1 张已使用，所以 Rows 为 9；`25310007` 没有票夹。

**练习 2**

```csharp
table.Rows[0]["amount"] = 0m;
Console.WriteLine("内存：" + table.Rows[0]["amount"]);
using (MySqlConnection conn = new MySqlConnection(ConnStr))
using (MySqlCommand cmd = new MySqlCommand(
    "SELECT amount FROM input_invoice WHERE invoice_id = 1", conn))
{
    conn.Open();
    Console.WriteLine("数据库：" + cmd.ExecuteScalar());
}
```

输出内存为 0，数据库为 368.00。给 DataRow 赋值没有向 MySQL 发送 UPDATE。
