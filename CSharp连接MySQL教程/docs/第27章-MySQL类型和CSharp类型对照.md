# 第 27 章 MySQL 类型和 C# 类型对照

> 第六部分 数据类型、中文和日期

## 这一章学什么

本章只讲三个新概念：列定义决定读取类型、精确数与近似数、`TINYINT(1)` 的布尔映射。学完能做到：

- 按 signed / unsigned 选择正确的 C# 整数类型。
- 用 `decimal` 读取金额，用 `double` 读取近似值。
- 判断 `TINYINT(1)` 应读作 `bool` 还是数值。
- 正确读取 varchar、text、char 和 blob。
- 根据完整实用表选择 `MySqlDbType`、C# 类型和 Reader 方法。

## 开始之前

- 已完成第 15、16、18 章，知道 `GetType()`、类型化读取和参数类型。
- 管理员执行 `code/ch27/01-create-type-probe.sql`；它只创建本章探针表。
- 新建 .NET Framework 4.8 控制台项目 `Ch27TypeMap`，安装 MySql.Data 26.10.0。
- 本章 SQL 和程序在 MySQL 8.4.13 + MySql.Data 26.10.0 实测，代码通过 net48 编译。

## 原理

### 27.1 列定义决定返回的 CLR 类型

![类型由列定义决定](images/ch27-01-类型由列定义决定.png)

*图 27-1 unsigned 列不会因为当前值较小就变成有符号类型*

驱动从结果集元数据知道列是 `INT` 还是 `INT UNSIGNED`。`GetValue()` 返回的对象类型由列定义决定，不由开发者希望的类型决定。`INT UNSIGNED` 返回 `System.UInt32`，不能直接 `(int)` 强制转换。

这也解释了为什么只看一条值会误判。值 10 同时能放进 `int` 和 `uint`，但驱动仍按列定义返回固定类型。

### 27.2 signed 和 unsigned

MySQL 整数可声明 `UNSIGNED`，用掉负数范围换取更大的正数上限。C# 对应类型也必须变化：

| MySQL | signed 的 C# 类型 | unsigned 的 C# 类型 |
|---|---|---|
| TINYINT | `sbyte` | `byte` |
| SMALLINT | `short` | `ushort` |
| MEDIUMINT | `int` | `uint` |
| INT | `int` | `uint` |
| BIGINT | `long` | `ulong` |

`MEDIUMINT` 没有专门的 CLR 类型；驱动用能覆盖其范围的 `Int32` / `UInt32`。

### 27.3 精确数和近似数

![精确和近似数](images/ch27-02-精确和近似数.png)

*图 27-2 金额用 DECIMAL 和 C# decimal 保持十进制精度*

`DECIMAL(12,2)` 按十进制精确保存，MySql.Data 返回 `System.Decimal`。金额、税率和需要精确相等比较的业务数字应优先使用它。

`DOUBLE` 是二进制浮点近似值，返回 `System.Double`。它适合测量值、统计计算和允许误差的场景，不适合作为金额主类型。不要因为示例打印 `0.1` 就以为内部一定能精确表示十进制 0.1。

### 27.4 TINYINT(1) 不是只能存 0 和 1

![tinyint布尔开关](images/ch27-03-tinyint布尔开关.png)

*图 27-3 默认设置会把 TINYINT(1) 的非零值 2 读成 True*

MySQL 8.4 中 `(1)` 不限制数值范围。探针表成功写入 2。MySql.Data 默认 `TreatTinyAsBoolean=true`，将 `TINYINT(1)` 返回为 `Boolean`，所以 2 读成 `True`。

如果列是状态码，可能出现 0、1、2，不应让 2 丢失。连接字符串加入：

```text
TreatTinyAsBoolean=false;
```

同一列便返回 `SByte`，值仍为 2。若字段业务上确实只有真假，还应在表上用约束保证只接受 0 和 1，不能只靠驱动转换。

### 27.5 文本和二进制

- `VARCHAR`、`TEXT`、`CHAR` 都返回 `System.String`。
- `CHAR(4)` 里的 4 是字符长度；读取时尾部填充空格通常不会作为值返回。
- `BLOB` 返回 `System.Byte[]`，不要用 `GetString()` 猜编码。
- 文本使用字符集解释字节，BLOB 保留原始字节。字符集问题留到第 28 章。

## 功能和目的

### 27.6 什么时候需要类型表

写参数、调用类型化 Reader 方法、定义 DTO 属性和排查 `InvalidCastException` 时使用。不要把表当作绕过实际列定义的理由；表达式、聚合和驱动设置也可能改变结果类型，必要时打印 `GetType()`。

### 27.7 完整实用对照表

| MySQL 列类型 | `MySqlDbType` | `GetValue()` 常见 CLR 类型 | 推荐 C# 类型 / Reader | 注意事项 |
|---|---|---|---|---|
| TINYINT | `Byte` | `SByte` | `sbyte` / `GetSByte` | `TINYINT(1)` 默认例外为 bool |
| TINYINT UNSIGNED | `UByte` | `Byte` | `byte` / `GetByte` | 0–255 |
| SMALLINT | `Int16` | `Int16` | `short` / `GetInt16` | |
| SMALLINT UNSIGNED | `UInt16` | `UInt16` | `ushort` / `GetUInt16` | |
| MEDIUMINT | `Int24` | `Int32` | `int` / `GetInt32` | CLR 没有 24 位整数 |
| MEDIUMINT UNSIGNED | `UInt24` | `UInt32` | `uint` / `GetUInt32` | |
| INT | `Int32` | `Int32` | `int` / `GetInt32` | |
| INT UNSIGNED | `UInt32` | `UInt32` | `uint` / `GetUInt32` | 不能直接强转 int |
| BIGINT | `Int64` | `Int64` | `long` / `GetInt64` | |
| BIGINT UNSIGNED | `UInt64` | `UInt64` | `ulong` / `GetUInt64` | 可超过 long 最大值 |
| DECIMAL(p,s) | `Decimal` | `Decimal` | `decimal` / `GetDecimal` | 金额首选 |
| FLOAT | `Float` | `Single` | `float` / `GetFloat` | 近似数 |
| DOUBLE | `Double` | `Double` | `double` / `GetDouble` | 近似数 |
| BIT(1) | `Bit` | `UInt64` | 先按实际驱动结果验证 | 不等同 TINYINT(1) |
| TINYINT(1)，默认设置 | `Byte` | `Boolean` | `bool` / `GetBoolean` | 非零都为 True |
| DATE / DATETIME | `Date` / `DateTime` | `DateTime` | `DateTime` / `GetDateTime` | 第 29 章详讲 |
| TIMESTAMP | `Timestamp` | `DateTime` | `DateTime` / `GetDateTime` | 会话时区会转换 |
| CHAR / VARCHAR | `String` / `VarChar` | `String` | `string` / `GetString` | 参数长度要明确 |
| TINYTEXT / TEXT / MEDIUMTEXT / LONGTEXT | 对应 Text 枚举 | `String` | `string` / `GetString` | 大字段注意内存 |
| BINARY / VARBINARY | `Binary` / `VarBinary` | `Byte[]` | `byte[]` / `GetBytes` | 原始字节 |
| TINYBLOB / BLOB / MEDIUMBLOB / LONGBLOB | 对应 Blob 枚举 | `Byte[]` | `byte[]` / `GetBytes` | 大字段可分段读取 |
| JSON | `JSON` | `String` | `string` | 再交给 JSON 库解析 |

可空列在 C# 中先用 `IsDBNull`。表中的 C# 类型只描述非 NULL 值。

## 方法

### 27.8 本章怎样实测

管理员建一张包含边界附近数值、文本和二进制的探针表。程序先按默认连接逐列打印 `GetType().FullName`，再演示错误强转，最后加入 `TreatTinyAsBoolean=false` 重读同一行。

这种方法比仅抄类型表更可靠，因为它同时验证了服务器版本、驱动版本和连接设置。

## 操作步骤

### 27.9 创建探针表

```sql
-- code/ch27/01-create-type-probe.sql
-- 仅供第 27 章实测；管理员创建，章末删除。
USE invoice_demo;
DROP TABLE IF EXISTS ch27_type_probe;
CREATE TABLE ch27_type_probe (
  probe_id       INT NOT NULL PRIMARY KEY,
  tiny_signed    TINYINT NOT NULL,
  tiny_unsigned  TINYINT UNSIGNED NOT NULL,
  small_signed   SMALLINT NOT NULL,
  small_unsigned SMALLINT UNSIGNED NOT NULL,
  medium_signed  MEDIUMINT NOT NULL,
  medium_unsigned MEDIUMINT UNSIGNED NOT NULL,
  int_value      INT NOT NULL,
  uint_value     INT UNSIGNED NOT NULL,
  big_value      BIGINT NOT NULL,
  ubig_value     BIGINT UNSIGNED NOT NULL,
  tiny_flag      TINYINT(1) NOT NULL,
  money_value    DECIMAL(12,2) NOT NULL,
  approx_value   DOUBLE NOT NULL,
  varchar_value  VARCHAR(20) NOT NULL,
  text_value     TEXT NOT NULL,
  char_value     CHAR(4) NOT NULL,
  blob_value     BLOB NOT NULL
);
INSERT INTO ch27_type_probe VALUES
  (1, -12, 250, -1234, 60000, -123456, 16000000,
   -2000000000, 4000000000, -9000000000000000000,
   18000000000000000000, 2, 12345.67, 0.1,
   '中文ABC', '一段文本', 'AB', X'00FF41');
```

看到 INSERT 成功，说明 `TINYINT(1)` 能保存 2，unsigned 边界测试值也在各自范围内。

### 27.10 写完整程序

```csharp
// code/ch27/Ch27TypeMap/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch27TypeMap
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            PrintTypes(ConnStr);
            ShowConversions(ConnStr);
            PrintTypes(ConnStr + "TreatTinyAsBoolean=false;");
        }

        static void PrintTypes(string connectionString)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT * FROM ch27_type_probe WHERE probe_id = 1", conn))
            {
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    Console.WriteLine("TreatTinyAsBoolean={0}",
                        new MySqlConnectionStringBuilder(connectionString)
                            .TreatTinyAsBoolean);
                    for (int i = 1; i < reader.FieldCount; i++)
                    {
                        object value = reader.GetValue(i);
                        string display = value is byte[]
                            ? BitConverter.ToString((byte[])value)
                            : Convert.ToString(value);
                        Console.WriteLine("{0,-12} {1,-14} {2}",
                            reader.GetName(i), value.GetType().FullName, display);
                    }
                }
            }
        }

        static void ShowConversions(string connectionString)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT uint_value, money_value, tiny_flag " +
                "FROM ch27_type_probe WHERE probe_id = 1", conn))
            {
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    object unsignedValue = reader["uint_value"];
                    try
                    {
                        int wrong = (int)unsignedValue;
                        Console.WriteLine(wrong);
                    }
                    catch (InvalidCastException ex)
                    {
                        Console.WriteLine("UInt32 强转 Int32：{0}", ex.GetType().Name);
                    }

                    uint right = reader.GetUInt32(reader.GetOrdinal("uint_value"));
                    decimal money = reader.GetDecimal(reader.GetOrdinal("money_value"));
                    bool flag = reader.GetBoolean(reader.GetOrdinal("tiny_flag"));
                    Console.WriteLine("正确读取：uint={0}，money={1:F2}，tiny_flag={2}",
                        right, money, flag);
                }
            }
        }
    }
}
```

### 27.11 逐列打印真实类型

程序跳过主键，从第 2 列开始读取。`GetValue()` 保留驱动给出的真实对象，再调用 `GetType()`。BLOB 单独转换成十六进制显示，避免把字节数组打印成无意义的类型名。

默认设置的实测摘要：

```text
tiny_signed   System.SByte   -12
small_unsigned System.UInt16 60000
uint_value    System.UInt32  4000000000
ubig_value    System.UInt64  18000000000000000000
tiny_flag     System.Boolean True
money_value   System.Decimal 12345.67
approx_value  System.Double  0.1
varchar_value System.String  中文ABC
blob_value    System.Byte[]  00-FF-41
```

### 27.12 复现 UInt32 强转错误

`uint_value` 的对象实际是 `System.UInt32`。下面代码不是数值转换，只允许对象本来就是装箱的 Int32：

```csharp
int wrong = (int)reader["uint_value"];
```

实测抛出：

```text
System.InvalidCastException
Unable to cast object of type 'System.UInt32' to type 'System.Int32'.
```

正确做法是字段属性使用 `uint` 并调用 `GetUInt32`。如果业务接口必须收 `int`，先检查是否超过 `Int32.MaxValue`，再做受检转换；本例 4,000,000,000 无法放进 int，不能转换。

### 27.13 验证金额和布尔

实测输出：

```text
正确读取：uint=4000000000，money=12345.67，tiny_flag=True
```

金额用 `GetDecimal` 保持 decimal。`tiny_flag=2` 却显示 True，证明默认布尔映射会隐藏具体状态码。

### 27.14 关闭 tinyint 布尔映射

程序第二次连接增加 `TreatTinyAsBoolean=false`。其余列类型不变，关键一行变成：

```text
tiny_flag    System.SByte   2
```

这是连接级行为。同一项目应统一设置，否则不同数据访问方法可能对同一列得到不同属性类型。

### 27.15 参数类型模板

金额参数不要依赖字符串或浮点推断：

```csharp
MySqlParameter amount = cmd.Parameters.Add("@amount", MySqlDbType.Decimal);
amount.Precision = 12;
amount.Scale = 2;
amount.Value = 123.45m;
```

unsigned 参数按列类型声明：

```csharp
cmd.Parameters.Add("@id", MySqlDbType.UInt32).Value = 4000000000U;
```

文本明确类型和长度；BLOB 传 byte[]：

```csharp
cmd.Parameters.Add("@name", MySqlDbType.VarChar, 100).Value = "供应商";
cmd.Parameters.Add("@file", MySqlDbType.Blob).Value = new byte[] { 0, 255, 65 };
```

### 27.16 清理探针表

实测完成后由管理员执行：

```sql
DROP TABLE invoice_demo.ch27_type_probe;
```

教程代码需要再次运行时，重新执行建表脚本即可。

### 27.17 故意改错：把金额读成 double

把 `GetDecimal` 改成 `GetDouble` 可能得到可打印的数，却把精确金额放进近似类型。它不一定立刻抛异常，因此比明显报错更难发现。恢复 `decimal`，并让 DTO、运算和参数都保持 decimal。

## ⚠ 常见问题

### UInt32 无法强转 Int32

**现象**：读取 `INT UNSIGNED` 时抛 `InvalidCastException`。

**原因**：对象实际是装箱的 UInt32，强制类型转换不是数值缩小转换；值还可能超过 Int32 上限。

**处理步骤**：查 `SHOW CREATE TABLE`；打印 GetType；改用 uint 和 GetUInt32；若接口必须为 int，先做范围检查。

**怎样算处理好**：4,000,000,000 能以 uint 原值读取，代码不截断也不溢出。

**怎样预防**：DTO 和参数类型从数据库列的 signed / unsigned 定义推导。

### tinyint 状态值 2 读成 True

**现象**：数据库是 2，C# 得到 bool True。

**原因**：列为 `TINYINT(1)`，MySql.Data 默认启用 TreatTinyAsBoolean。

**处理步骤**：确认字段是布尔还是状态码；状态码连接加入 `TreatTinyAsBoolean=false`；同步修改 DTO。

**怎样算处理好**：程序读取到 SByte 2。

**怎样预防**：布尔字段约束为 0/1；多状态字段不要定义成 `TINYINT(1)`，并统一驱动设置。

### 金额计算出现小数误差

**现象**：合计或相等比较出现意外尾差。

**原因**：数据库用了 DOUBLE，或 C# 中途把 decimal 转为 double。

**处理步骤**：金额列改用合适精度的 DECIMAL；C# 全链路使用 decimal；检查参数类型。

**怎样算处理好**：已知金额测试用例精确相等，数据库与 C# 合计一致。

**怎样预防**：金额模型评审时同时检查列、DTO、计算和参数四处类型。

### BLOB 读成乱码

**现象**：把 BLOB 强行转字符串后出现乱码或异常。

**原因**：BLOB 是原始字节，没有可供驱动自动判断的文本编码。

**处理步骤**：用 byte[] / GetBytes 读取；只有业务协议明确编码时才显式解码。

**怎样算处理好**：示例字节原样得到 `00-FF-41`。

**怎样预防**：文本放文本列，文件和原始数据放二进制列。

## 🎯 动手练习

**练习 1**：给探针表加入 `FLOAT`、`VARBINARY(4)`，打印实际类型和值。

验收标准：FLOAT 为 Single；VARBINARY 为 Byte[]；代码不通过 ToString 猜二进制内容。

**练习 2**：把 tiny_flag 分别设为 0、1、2，在两种 TreatTinyAsBoolean 设置下读取。

验收标准：默认得到 False、True、True；关闭映射后得到 0、1、2，并能解释为什么默认设置会丢失状态信息。

## 📌 一句话总结

先按列定义确认 signed、精度和用途，再选择匹配的 MySqlDbType、C# 类型和 Reader 方法。

## 和 SqlClient 的对照

| 项 | SQL Server（SqlClient） | MySQL（MySql.Data） | 要注意什么 |
|---|---|---|---|
| 无符号整数 | 常用整数类型无 UNSIGNED | 整数可 UNSIGNED | C# 可能得到 UInt16/32/64 |
| 金额 | decimal / money | DECIMAL | C# 都优先 decimal |
| 布尔 | BIT 常读 bool | TINYINT(1) 默认读 bool | 2 也会成为 True |
| 文本 | nvarchar / varchar | varchar + 字符集 | MySQL 字符集见第 28 章 |
| 二进制 | varbinary | blob / varbinary | 都用 byte[] |

## 下一章

下一章处理中文和 emoji：区分 utf8mb3 与 utf8mb4，检查表、连接和 WebForm 页面三处编码，并真实复现 `Incorrect string value`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

增加 `float_value FLOAT` 和 `binary_value VARBINARY(4)`，写入 `1.25` 与 `X'01020304'`。使用本章循环会分别打印 `System.Single` 与 `System.Byte[]`。二进制仍用 `BitConverter.ToString` 显示。

**练习 2**

默认设置把 0 映射为 False，把所有非零值映射为 True。关闭映射后 `TINYINT(1)` 按 SByte 返回，三个原值都保留。状态码需要保留具体数值，因此应关闭映射，或把列定义为不触发布尔映射的形式并在项目中统一约定。
