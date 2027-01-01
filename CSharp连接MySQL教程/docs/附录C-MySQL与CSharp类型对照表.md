# 附录 C MySQL 与 C# 类型对照表

> 本表与第 27–29 章一致。核心整数、DECIMAL、DOUBLE、TINYINT(1)、文本和 BLOB 映射已用 MySQL 8.4.13、MySql.Data 26.10.0 实测。Reader 的实际类型由列定义、signed/unsigned 和连接选项共同决定。

## 使用原则

1. 先看完整 MySQL 列定义，不只看类型名称。`UNSIGNED`、精度、小数位、NULL 和字符集都会影响代码。
2. 参数使用明确的 `MySqlDbType`、长度、Precision 和 Scale，不让值偶然推断数据库契约。
3. Reader 先 `IsDBNull`，再调用匹配的类型化方法。SQL NULL 在 ADO.NET 结果中是 `DBNull.Value`，不是 C# `null`。
4. 模型中的可空值类型使用 `T?`，例如 `DateTime?`、`decimal?`。数据库参数要写 SQL NULL 时赋 `DBNull.Value`。
5. `GetValue().GetType()` 可用于探针，不应代替正式类型设计。

## C.1 整数

| MySQL 列类型 | 参数 `MySqlDbType` | `GetValue()` 常见 CLR 类型 | 推荐 C# / Reader | NULL 处理 | 无符号与范围注意 |
|---|---|---|---|---|---|
| `TINYINT` | `Byte` | `SByte` | `sbyte` / `GetSByte` | `sbyte?` 或先 IsDBNull | -128 到 127；`TINYINT(1)` 默认例外见下表 |
| `TINYINT UNSIGNED` | `UByte` | `Byte` | `byte` / `GetByte` | `byte?` | 0 到 255 |
| `SMALLINT` | `Int16` | `Int16` | `short` / `GetInt16` | `short?` | -32,768 到 32,767 |
| `SMALLINT UNSIGNED` | `UInt16` | `UInt16` | `ushort` / `GetUInt16` | `ushort?` | 不直接强转 short |
| `MEDIUMINT` | `Int24` | `Int32` | `int` / `GetInt32` | `int?` | CLR 没有 24 位整数 |
| `MEDIUMINT UNSIGNED` | `UInt24` | `UInt32` | `uint` / `GetUInt32` | `uint?` | 最大 16,777,215 |
| `INT` / `INTEGER` | `Int32` | `Int32` | `int` / `GetInt32` | `int?` | 常用于主键，但先看实际范围 |
| `INT UNSIGNED` | `UInt32` | `UInt32` | `uint` / `GetUInt32` | `uint?` | 可到 4,294,967,295，超过 int |
| `BIGINT` | `Int64` | `Int64` | `long` / `GetInt64` | `long?` | COUNT(*) 在本书实测也是 Int64 |
| `BIGINT UNSIGNED` | `UInt64` | `UInt64` | `ulong` / `GetUInt64` | `ulong?` | 可超过 long 最大值；JSON/JavaScript 也可能失真 |

参数示例：

```csharp
cmd.Parameters.Add("@invoiceId", MySqlDbType.Int32).Value = invoiceId;
cmd.Parameters.Add("@externalId", MySqlDbType.UInt32).Value = externalId;
```

不要写：

```csharp
int value = (int)reader.GetValue(ordinal); // UInt32 或 Int64 会 InvalidCastException
```

需要缩小范围时先检查：

```csharp
long count64 = reader.GetInt64(ordinal);
int count = checked((int)count64);
```

## C.2 布尔、BIT 和状态列

| MySQL 列类型 | 参数 `MySqlDbType` | 默认 CLR 类型 | 推荐 C# / Reader | NULL 处理 | 注意事项 |
|---|---|---|---|---|---|
| `TINYINT(1)`，`TreatTinyAsBoolean=true` | `Byte` | `Boolean` | `bool` / `GetBoolean` | `bool?` | MySQL 仍能保存 2；任何非零值会读成 True |
| `TINYINT(1)`，`TreatTinyAsBoolean=false` | `Byte` | `SByte` | `sbyte` / `GetSByte` | `sbyte?` | 适合 0/1/2 等多状态列 |
| `BOOLEAN` / `BOOL` | `Byte` | 通常 `Boolean` | `bool` / `GetBoolean` | `bool?` | MySQL 是 `TINYINT(1)` 的语法别名，不是独立存储类型 |
| `BIT(1)` | `Bit` | 本书表探针为 `UInt64` | 先实测后选 `ulong`/转换 | `ulong?` | 不等同于 TINYINT(1) |
| `BIT(n)` | `Bit` | 取决于宽度和驱动读取方式 | 按位宽实测 | 先 IsDBNull | 不要把多位 BIT 当 bool |

若数据库要求严格 0/1，应增加数据库约束和服务端验证，不能依赖读取时“非零为 true”隐藏非法值。

## C.3 精确数、近似数

| MySQL 列类型 | 参数 `MySqlDbType` | CLR 类型 | 推荐 C# / Reader | NULL 处理 | 注意事项 |
|---|---|---|---|---|---|
| `DECIMAL(p,s)` / `NUMERIC` | `Decimal` | `Decimal` | `decimal` / `GetDecimal` | `decimal?` | 金额首选；参数设置 Precision/Scale |
| `FLOAT` | `Float` | `Single` | `float` / `GetFloat` | `float?` | 近似数，不用于金额 |
| `DOUBLE` / `REAL` | `Double` | `Double` | `double` / `GetDouble` | `double?` | 近似数；比较时考虑误差 |

金额参数：

```csharp
MySqlParameter amount = cmd.Parameters.Add("@amount", MySqlDbType.Decimal);
amount.Precision = 12;
amount.Scale = 2;
amount.Value = invoiceAmount;
```

`SUM(DECIMAL)` 在本书实测返回 `Decimal`。没有匹配输入时聚合行仍存在，但值可能是 `DBNull.Value`；可在 SQL 使用 `COALESCE(SUM(amount), 0)`。

## C.4 日期和时间

| MySQL 列类型 | 参数 `MySqlDbType` | 常见 CLR 类型 | 推荐 C# / Reader | NULL 处理 | 注意事项 |
|---|---|---|---|---|---|
| `DATE` | `Date` | `DateTime` | `DateTime` / `GetDateTime` | `DateTime?` | 业务上只用 `.Date`；不要先转本地化字符串 |
| `DATETIME` | `DateTime` | `DateTime` | `DateTime` / `GetDateTime` | `DateTime?` | 不随会话时区自动转换 |
| `TIMESTAMP` | `Timestamp` | `DateTime` | `DateTime` / `GetDateTime` | `DateTime?` | 写入和读取会按 MySQL 会话时区转换 |
| `TIME` | `Time` | `TimeSpan`（常规范围） | `TimeSpan` / `GetTimeSpan` 或先实测 | `TimeSpan?` | MySQL TIME 可表示持续时间和负值，不只是一天内时刻 |
| `YEAR` | `Year` | 整数类型 | 先用探针确认，再按年份范围转换 | 可空整数 | 不要用两位年份写新数据 |

日期范围使用半开区间：

```csharp
cmd.Parameters.Add("@from", MySqlDbType.DateTime).Value = from.Date;
cmd.Parameters.Add("@toExclusive", MySqlDbType.DateTime).Value = to.Date.AddDays(1);
```

历史零日期不能表示为正常 `DateTime`。默认读取会失败；`AllowZeroDateTime` 和 `ConvertZeroDateTime` 的临时兼容语义见第 29 章和附录 A。

## C.5 字符、枚举和 JSON

| MySQL 列类型 | 参数 `MySqlDbType` | CLR 类型 | 推荐 C# / Reader | NULL 处理 | 注意事项 |
|---|---|---|---|---|---|
| `CHAR(n)` | `String` | `String` | `string` / `GetString` | C# null，读取前 IsDBNull | 定长语义；尾随空格行为先按业务测试 |
| `VARCHAR(n)` | `VarChar` | `String` | `string` / `GetString` | 同上 | 参数明确长度；n 是字符上限，不是 C# 字节数组长度 |
| `TINYTEXT` | `TinyText` | `String` | `string` / `GetString` | 同上 | 大字段不要无条件读入列表页 |
| `TEXT` | `Text` | `String` | `string` / `GetString` | 同上 | 字符集决定可表示字符 |
| `MEDIUMTEXT` | `MediumText` | `String` | `string` / `GetString` | 同上 | 注意网络和内存 |
| `LONGTEXT` | `LongText` | `String` | `string` / `GetString` | 同上 | 可考虑流式/分段方案 |
| `ENUM` | `Enum` | `String` | `string` / `GetString` | 同上 | C# enum 映射要显式验证未知值 |
| `SET` | `Set` | `String` | `string` 后按业务解析 | 同上 | 值中逗号语义由数据库定义，不当作普通 CSV 猜测 |
| `JSON` | `JSON` | `String` | `string`，再交 JSON 库解析 | 同上 | MySQL 校验 JSON 语法；应用仍要验证对象结构 |

MySQL 的 `utf8` 在 8.4 是 utf8mb3 弃用别名。新表和连接统一 utf8mb4。已经存成 `???` 的原字符无法靠改列字符集恢复。

## C.6 二进制和 GUID

| MySQL 列类型 | 参数 `MySqlDbType` | CLR 类型 | 推荐 C# / Reader | NULL 处理 | 注意事项 |
|---|---|---|---|---|---|
| `BINARY(n)` | `Binary` | `Byte[]` | `byte[]` / `GetBytes` | C# null，先 IsDBNull | 固定长度，可能有填充字节 |
| `VARBINARY(n)` | `VarBinary` | `Byte[]` | `byte[]` / `GetBytes` | 同上 | 原始字节，不用 GetString 猜编码 |
| `TINYBLOB` | `TinyBlob` | `Byte[]` | `byte[]` / `GetBytes` | 同上 | 大小上限由 MySQL 类型决定 |
| `BLOB` | `Blob` | `Byte[]` | `byte[]` / `GetBytes` | 同上 | 大对象可分段读取，避免列表页加载全部 |
| `MEDIUMBLOB` | `MediumBlob` | `Byte[]` | `byte[]` / `GetBytes` | 同上 | 注意网络与内存 |
| `LONGBLOB` | `LongBlob` | `Byte[]` | `byte[]` / `GetBytes` | 同上 | 评估是否应存对象存储而非数据库 |
| `CHAR(36)` GUID 文本 | `VarChar` / 驱动 GUID 选项 | 驱动设置相关 | 明确用 string 或经验证的 Guid | 先 IsDBNull | 两驱动 GUID 行为有差异，迁移前实测 |
| `BINARY(16)` GUID | `Binary` / 驱动 GUID 选项 | `Byte[]` 或 Guid | 固定一种字节顺序 | 先 IsDBNull | 不同布局不能直接互换 |

MySqlConnector 提供 `Guid Format`；MySql.Data 有 `Old Guids` 等兼容行为。不要只改连接参数而不核对现有列中真实字节布局。

## C.7 SQL NULL、C# null 和 DBNull

三者用途不同：

| 值 | 出现位置 | 正确处理 |
|---|---|---|
| SQL `NULL` | 数据库列和 SQL 表达式 | 用 `IS NULL` 判断，不用 `= NULL` |
| `DBNull.Value` | ADO.NET 参数与 DataRow/DataReader 的数据库空值 | 参数赋 DBNull；读取先 IsDBNull / DataRow.IsNull |
| C# `null` | 引用或可空类型没有对象/值 | 转成数据库参数时显式改为 `DBNull.Value` |

参数模板：

```csharp
MySqlParameter remark = cmd.Parameters.Add("@remark", MySqlDbType.VarChar, 200);
remark.Value = string.IsNullOrWhiteSpace(remarkText)
    ? (object)DBNull.Value
    : remarkText.Trim();
```

Reader 模板：

```csharp
int remarkOrdinal = reader.GetOrdinal("remark");
string remark = reader.IsDBNull(remarkOrdinal)
    ? null
    : reader.GetString(remarkOrdinal);
```

对值类型：

```csharp
int dateOrdinal = reader.GetOrdinal("paid_at");
DateTime? paidAt = reader.IsDBNull(dateOrdinal)
    ? (DateTime?)null
    : reader.GetDateTime(dateOrdinal);
```

## C.8 参数检查清单

- 整数的 signed/unsigned 与 C# 类型一致。
- 金额全链路保持 decimal，Precision/Scale 与列一致。
- 字符串参数写长度，服务端也验证业务长度。
- 日期传 DateTime，不传 `ToString()` 结果。
- SQL NULL 传 `DBNull.Value`。
- 二进制传 byte[]，不经过文本编码往返。
- 状态列若不只 0/1，关闭 `TreatTinyAsBoolean` 或改用更明确的列设计。
- 换驱动后重新运行第 27–29 章探针，尤其检查 GUID、零日期和 Reader 类型。
