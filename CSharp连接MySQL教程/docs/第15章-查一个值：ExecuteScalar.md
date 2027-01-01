# 第 15 章 查一个值：ExecuteScalar

> 第四部分 执行 SQL

## 这一章学什么

连接已经能稳定打开。本章开始执行 SQL，只引入三个新概念：`ExecuteScalar`、返回值的真实 CLR 类型、`null` 与 `DBNull.Value`。学完能做到：

- 用 `ExecuteScalar()` 读取查询结果的第一行第一列。
- 正确接收 MySQL 8.4 的 `COUNT(*)` 和 `SUM(DECIMAL)`。
- 分清「结果没有行」和「结果单元格是 SQL NULL」。
- 根据真实类型选择强制转换或 `Convert`，避免 `InvalidCastException`。

## 开始之前

- 已完成第 2 章的建库脚本，`invoice_demo.input_invoice` 中有 10 张示例发票。
- 已完成第 11–14 章，连接字符串和网络问题已经排除。
- 新建「控制台应用(.NET Framework)」`Ch15Scalar`，目标框架 .NET Framework 4.8，安装 MySql.Data 26.10.0。⚠ Visual Studio 2026 的界面步骤未实机验证。
- 本章输出在 MySQL 8.4.13 + MySql.Data 26.10.0 上实测；同一份代码另用 .NET Framework 4.8 目标编译通过。

## 原理

### 15.1 ExecuteScalar 取哪一个值

`MySqlCommand.ExecuteScalar()` 执行命令，并返回结果集的第一行第一列。返回类型是 `object`，因为驱动在执行前不知道 SQL 会返回整数、小数、文字、日期还是 NULL。

![ExecuteScalar 取值范围](images/ch15-01-ExecuteScalar取值范围.png)

*图 15-1 ExecuteScalar 只返回结果左上角*

例如：

```sql
SELECT invoice_no, amount
FROM input_invoice
ORDER BY invoice_id;
```

即使 SQL 返回 10 行两列，`ExecuteScalar()` 也只返回第一行的 `invoice_no`，即 `25310001`。它适合：

- `COUNT(*)` 统计数量。
- `SUM(amount)`、`MAX(invoice_date)` 等聚合结果。
- 按主键查询一个字段。
- `SELECT VERSION()` 这类服务器信息。

它不适合读取一行中的多个字段或多行明细。第 16 章用 `ExecuteReader` 逐行读，第 17 章用 `DataTable` 接整张结果表。

### 15.2 object 里面仍然有真实类型

变量声明为 `object` 不表示值没有类型。驱动会按 MySQL 字段类型创建对应的 CLR 对象：

| SQL 表达式 | MySql.Data 26.10.0 实测 CLR 类型 | 推荐接收 |
|---|---|---|
| `COUNT(*)` | `System.Int64` | `long` |
| `SUM(amount)`，amount 是 `DECIMAL(12,2)` | `System.Decimal` | `decimal` |
| `SELECT amount` | `System.Decimal` | `decimal` |
| `SELECT invoice_no` | `System.String` | `string` |

![返回类型和转换](images/ch15-03-返回类型和转换.png)

*图 15-2 聚合结果的真实类型和 C# 转换*

类型由 SQL 表达式和驱动决定，不能因为数量当前很小就假设它是 `int`。可在练习时用 `value.GetType().FullName` 取证。

### 15.3 null 和 DBNull.Value 不相同

C# 的 `null` 表示没有对象。`DBNull.Value` 表示数据库结果中确实有一个单元格，但该单元格是 SQL `NULL`。

![null 和 DBNull](images/ch15-02-null和DBNull.png)

*图 15-3 没有结果行与 SQL NULL 的区别*

这两条 SQL 的结果不同：

```sql
-- 聚合查询仍返回一行；SUM 的单元格为 SQL NULL
SELECT SUM(amount)
FROM input_invoice
WHERE submit_by = 'nobody';

-- WHERE 没匹配，结果集一行也没有
SELECT amount
FROM input_invoice
WHERE invoice_id = -1;
```

第一条的 `ExecuteScalar()` 返回 `DBNull.Value`，第二条返回 C# `null`。安全顺序是：

```csharp
object value = cmd.ExecuteScalar();
if (value == null)
{
    // 没有结果行
}
else if (value == DBNull.Value)
{
    // 第一行第一列是 SQL NULL
}
else
{
    // 才转换普通值
}
```

`COUNT(*)` 是一个例外但很常用：聚合查询会返回一行，没有匹配时数量是 0，不是 NULL。

## 功能和目的

### 15.4 什么时候用 ExecuteScalar

当业务只需要一个值时，`ExecuteScalar` 直接表达意图，也不用写 `reader.Read()`。例如页面顶部显示「未使用发票 7 张」或「合计 2,290.40 元」。

什么时候不该用：

- 需要第一行的多个字段：用 `ExecuteReader` 或 `DataTable`。
- 需要多行：用 `ExecuteReader` 或 `DataAdapter.Fill`。
- 执行 INSERT、UPDATE、DELETE 并关心影响行数：用第 21 章的 `ExecuteNonQuery`。
- 不应为了使用 `ExecuteScalar` 而反复执行多条 SQL，每次各取一列；能合理放在同一行返回的字段，应一次查询。

### 15.5 强制转换和 Convert 怎么选

强制转换检查对象的实际类型：

```csharp
long count = (long)value;
decimal total = (decimal)value;
```

这能尽早暴露 SQL 类型变化，但必须与驱动返回的类型完全兼容。装箱的 `Int64` 不能直接强转成 `Int32`：

```csharp
int wrong = (int)value; // InvalidCastException
```

`Convert.ToInt32(value)` 会做数值转换：

```csharp
int count = Convert.ToInt32(value);
```

它方便，但还要考虑：

- 值超过 `Int32` 范围时抛 `OverflowException`。
- `DBNull.Value` 不能转换成数字。
- 金额不要转成 `double` 或 `int`，保持 `decimal`。

数量如果后续 API 必须接收 `int`，先确认业务上限，再使用 `Convert.ToInt32`。否则直接保留 `long` 最清楚。

## 方法

### 15.6 本章采用的验证方法

本章把五种情况放在一个程序中：

1. `COUNT(*)`，打印类型和值。
2. `SUM(amount)`，打印类型和值。
3. 无匹配行的 `SUM`，验证 `DBNull.Value`。
4. 普通 SELECT 无行，验证 `null`。
5. 对同一个 `Int64` 分别使用 `(long)`、`Convert.ToInt32` 和错误的 `(int)`。

示例 SQL 使用固定练习值，目的是隔离返回值行为。实际查询条件要从用户输入时，必须按第 18 章参数化。

## 操作步骤

### 15.7 写完整程序

把 `Program.cs` 替换为：

```csharp
// code/ch15/Ch15Scalar/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch15Scalar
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

                ShowScalar(conn, "COUNT(*)",
                    "SELECT COUNT(*) FROM input_invoice " +
                    "WHERE submit_by = 'zhangsan'");

                ShowScalar(conn, "SUM(amount)",
                    "SELECT SUM(amount) FROM input_invoice " +
                    "WHERE submit_by = 'zhangsan'");

                ShowScalar(conn, "无匹配行的 SUM",
                    "SELECT SUM(amount) FROM input_invoice " +
                    "WHERE submit_by = 'nobody'");

                ShowScalar(conn, "SELECT 没有行",
                    "SELECT amount FROM input_invoice " +
                    "WHERE invoice_id = -1");

                Console.WriteLine();
                Console.WriteLine("Convert 和强制转换");
                using (MySqlCommand cmd = new MySqlCommand(
                    "SELECT COUNT(*) FROM input_invoice", conn))
                {
                    object value = cmd.ExecuteScalar();
                    long count = (long)value;
                    int converted = Convert.ToInt32(value);
                    Console.WriteLine("(long)value：" + count);
                    Console.WriteLine("Convert.ToInt32(value)：" + converted);
                    try
                    {
                        int wrong = (int)value;
                        Console.WriteLine(wrong);
                    }
                    catch (InvalidCastException ex)
                    {
                        Console.WriteLine("(int)value：" +
                            ex.GetType().Name + "：" + ex.Message);
                    }
                }
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }

        static void ShowScalar(MySqlConnection conn, string title, string sql)
        {
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                object value = cmd.ExecuteScalar();
                Console.WriteLine();
                Console.WriteLine(title);
                Console.WriteLine("对象状态：" + Describe(value));
                if (value != null && value != DBNull.Value)
                {
                    Console.WriteLine("CLR 类型：" + value.GetType().FullName);
                    Console.WriteLine("值：" + value);
                }
            }
        }

        static string Describe(object value)
        {
            if (value == null)
            {
                return "null";
            }
            if (value == DBNull.Value)
            {
                return "DBNull.Value";
            }
            return "普通值";
        }
    }
}
```

程序中的 `Describe` 必须先判断 `null`。如果先调用 `value.GetType()`，SELECT 无行时会抛 `NullReferenceException`。

连接字符串只用于本地教程。真实项目按第 12 章放进配置文件，不提交真实密码。

### 15.8 运行并核对完整输出

按 `Ctrl+F5` 运行。MySQL 8.4.13 + MySql.Data 26.10.0 实测：

```text
COUNT(*)
对象状态：普通值
CLR 类型：System.Int64
值：8

SUM(amount)
对象状态：普通值
CLR 类型：System.Decimal
值：3150.40

无匹配行的 SUM
对象状态：DBNull.Value

SELECT 没有行
对象状态：null

Convert 和强制转换
(long)value：10
Convert.ToInt32(value)：10
(int)value：InvalidCastException：Unable to cast object of type 'System.Int64' to type 'System.Int32'.
按回车键退出
```

为什么第一个 COUNT 是 8，而最后一个是 10：第一个 SQL只统计 `zhangsan` 的发票，最后一个统计整张表。这也提醒我们，类型相同不表示查询条件相同。

**看到什么算做对**：

- COUNT 的类型是 `System.Int64`。
- SUM 的类型是 `System.Decimal`，值保留两位小数。
- 无匹配 SUM 是 `DBNull.Value`。
- 普通 SELECT 无行是 `null`。
- `(int)value` 抛 `InvalidCastException`，程序捕获后继续运行。

### 15.9 写业务代码时缩短为必要判断

统计数量的 SQL 总会返回一行普通值，可写：

```csharp
using (MySqlCommand cmd = new MySqlCommand(
    "SELECT COUNT(*) FROM input_invoice WHERE apply_status = 0", conn))
{
    long count = (long)cmd.ExecuteScalar();
    Console.WriteLine("未使用：" + count + " 张");
}
```

SUM 需要处理 NULL：

```csharp
using (MySqlCommand cmd = new MySqlCommand(
    "SELECT SUM(amount) FROM input_invoice WHERE apply_status = 0", conn))
{
    object value = cmd.ExecuteScalar();
    decimal total = value == DBNull.Value ? 0m : (decimal)value;
    Console.WriteLine("合计：" + total.ToString("0.00"));
}
```

这里查询本身保证有一行，所以只需判断 `DBNull.Value`。如果改成普通 SELECT，还要判断 `null`。

### 15.10 故意改错一处

把：

```csharp
long count = (long)value;
```

改成：

```csharp
int count = (int)value;
```

如果不放在 try/catch 中，实测程序在这一行终止：

```text
System.InvalidCastException: Unable to cast object of type 'System.Int64' to type 'System.Int32'.
```

原因不是数值 10 太大，而是对象内部装的是 `System.Int64`。强制转换不会执行 `Int64 → Int32` 的数值转换。

恢复为 `long`，或明确使用 `Convert.ToInt32` 并确认范围。

## ⚠ 常见问题

### COUNT 很小，强转 int 仍报 InvalidCastException

**现象**：`(int)cmd.ExecuteScalar()` 报 `Unable to cast object of type 'System.Int64' to type 'System.Int32'.`。

**原因**：MySql.Data 26.10.0 把 `COUNT(*)` 返回为 `Int64`。强制转换要求对象实际装着 `Int32`，与数值大小无关。

**处理步骤**：

1. 临时打印 `value.GetType().FullName`。
2. 用 `long count = (long)value` 接收。
3. 只有调用方明确要求 int 时，确认范围后用 `Convert.ToInt32`。

**怎样算处理好**：COUNT 用 `long` 正常输出，代码不依赖当前测试数据很少。

**怎样预防**：为每类 SQL 记录实测返回类型；不要凭列名或显示值猜 C# 类型。

### SUM 没有匹配数据时转换失败

**现象**：`Convert.ToDecimal(cmd.ExecuteScalar())` 在没有匹配数据时报 `InvalidCastException: Object cannot be cast from DBNull to other types.`。

**原因**：`SUM` 对空集合返回 SQL NULL，驱动把该单元格表示为 `DBNull.Value`。

**处理步骤**：

1. 先把结果保存到 `object value`。
2. 判断 `value == DBNull.Value`。
3. 由业务决定显示空白还是当作 0，不要未经确认就改变含义。

**怎样算处理好**：有数据时得到 Decimal，无数据时走明确的空值分支。

**怎样预防**：使用 SUM、AVG、MIN、MAX 时设计空集合行为并写测试。

### 把 null 和 DBNull.Value 当成同一件事

**现象**：只判断 `value == null` 后仍在转换时报错，或只判断 DBNull 后调用空对象方法报错。

**原因**：普通 SELECT 无结果行返回 `null`；有结果行但第一列是 SQL NULL 返回 `DBNull.Value`。

**处理步骤**：

1. 先判断 `value == null`。
2. 再判断 `value == DBNull.Value`。
3. 最后读取类型和转换。

**怎样算处理好**：本章两个无结果实验分别输出 `null` 和 `DBNull.Value`。

**怎样预防**：封装转换时保留两种分支，不用 `value.ToString()` 掩盖差别。

### ExecuteScalar 只拿到一个字段

**现象**：SQL 明明查询多列多行，程序却只有第一个字段。

**原因**：这是 ExecuteScalar 的定义，它只返回第一行第一列。

**处理步骤**：

1. 核对业务是否只要一个值。
2. 需要逐行处理时改用第 16 章 ExecuteReader。
3. 需要绑定表格时用第 17 章 DataTable。

**怎样算处理好**：API 与结果形状匹配，没有为了取其他列重复执行同一查询。

**怎样预防**：写 SQL 前先标明期望结果是「单值」「逐行」还是「整表」。

### Convert.ToInt32 出现 OverflowException

**现象**：小数据测试正常，数据增长后转换 COUNT 失败。

**原因**：COUNT 的 Int64 值超过 Int32 的最大值 2,147,483,647。

**处理步骤**：

1. 保留 `long`，检查为什么调用方要求 int。
2. 如果分页组件只接收 int，在转换前验证上限并定义错误处理。
3. 不要捕获后返回错误的截断值。

**怎样算处理好**：大值仍用 Int64 表示，或边界超限时给出明确业务错误。

**怎样预防**：数据库计数默认按 long 设计；只在明确边界处缩小类型。

## 🎯 动手练习

**练习 1**：统计 `apply_status = 0` 的发票数，并打印返回值 CLR 类型与数量。

验收标准：类型是 `System.Int64`，示例数据结果是 9；代码用 `long` 接收。

**练习 2**：查询一个不存在提交人的发票总金额。分别输出「没有结果行」「金额为空」或金额值，不把两种空误认为一种。

验收标准：SUM 走 `DBNull.Value` 分支并显示「金额为空」；把 SQL 改成普通 `SELECT amount ...` 后走 `null` 分支。

卡住了看文末参考答案。

## 📌 一句话总结

`ExecuteScalar` 返回第一行第一列；先分清 `null`、`DBNull.Value` 和普通值，再按驱动的真实 CLR 类型转换。

## 和 SqlClient 的对照

| 项 | SQL Server（SqlClient） | MySQL（MySql.Data） | 要注意什么 |
|---|---|---|---|
| 单值方法 | `SqlCommand.ExecuteScalar()` | `MySqlCommand.ExecuteScalar()` | 都返回 object |
| COUNT 常见类型 | 通常 `Int32`，`COUNT_BIG` 是 `Int64` | 本环境 `COUNT(*)` 是 `Int64` | 不要照搬 `(int)` |
| DECIMAL 的 SUM | `System.Decimal` | `System.Decimal` | 金额保持 decimal |
| 第一格 SQL NULL | `DBNull.Value` | `DBNull.Value` | 转换前判断 |
| 没有结果行 | `null` | `null` | 与 DBNull 不同 |

## 下一章

单值已经能安全读取。下一章用 `ExecuteReader` 逐行读取发票的多个字段，处理 NULL，并实测读取期间同一连接能否执行另一条命令。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->

































## 参考答案

**练习 1**

```csharp
using (MySqlCommand cmd = new MySqlCommand(
    "SELECT COUNT(*) FROM input_invoice WHERE apply_status = 0", conn))
{
    object value = cmd.ExecuteScalar();
    Console.WriteLine(value.GetType().FullName);
    long count = (long)value;
    Console.WriteLine(count);
}
```

示例数据只有 invoice_id 4 的状态为 1，所以结果为 9。

**练习 2**

```csharp
using (MySqlCommand cmd = new MySqlCommand(
    "SELECT SUM(amount) FROM input_invoice WHERE submit_by = 'nobody'", conn))
{
    object value = cmd.ExecuteScalar();
    if (value == null)
    {
        Console.WriteLine("没有结果行");
    }
    else if (value == DBNull.Value)
    {
        Console.WriteLine("金额为空");
    }
    else
    {
        Console.WriteLine(((decimal)value).ToString("0.00"));
    }
}
```

SUM 的结果是「一行一列，单元格为 NULL」，所以输出「金额为空」。把命令改成 `SELECT amount ...` 后结果集没有行，输出「没有结果行」。
