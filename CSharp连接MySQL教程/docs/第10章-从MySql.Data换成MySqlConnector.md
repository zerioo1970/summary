# 第 10 章 从 MySql.Data 换成 MySqlConnector

> 第二部分 驱动的安装和使用　📖 遇到时再看：决定换驱动、或者接手的项目里两个驱动都有时再读。

## 这一章学什么

第 9 章看到，MySqlConnector 只要换一行 using 就能跑起来。但「能跑」不等于「行为一样」。这一章：

- 用同一个程序分别在两个驱动上运行，实测对照它们的行为差异。
- 列出换驱动要改的地方和步骤。
- 判断什么时候值得换，什么时候不要换。

## 开始之前

- 第 9 章你已经会装 MySqlConnector，知道两个驱动报错文字不同、连接参数不完全通用。
- 本章用到一个临时库 `lab`，用 root 账号建，10.4 节给出建法。

## 原理

### 10.1 为什么类名相同，行为会不同

两个驱动是不同的人各自从头写的。它们遵守同一套 ADO.NET 接口（方法名、参数一样），但接口没有规定的细节，各自有各自的做法：

- **默认值不同**：同一个连接参数，不写的时候两个驱动可能取不同的默认值。
- **检查严格程度不同**：MySqlConnector 对一些「用错了的写法」直接报错，MySql.Data 会默默接受。
- **没有对应的功能**：MySql.Data 有一些自己加的类和方法（比如 `MySqlHelper.ExecuteDataset`、`MySqlTrace`），MySqlConnector 没有。

MySqlConnector 官方网站有一篇专门的迁移说明（mysqlconnector.net 上的「MySqlConnector vs MySql.Data」），列了几十条差异。本章挑日常开发会碰到的，能实测的都实测了。

## 功能和目的

| 情况 | 建议 |
|---|---|
| 老项目用 MySql.Data，运行稳定 | **不换**。换驱动的收益（性能、许可证）在一般 WebForm 网站里感觉不出来，风险却要全部页面回归测试 |
| 老项目因为驱动的问题频繁出错（比如 MySql.Data 的异步方法卡死、连接池问题），升级 MySql.Data 也解决不了 | 可以考虑换，按 10.5 节的步骤做 |
| 要把软件卖给客户，许可证有顾虑 | 先问法务，需要时换成 MIT 许可证的 MySqlConnector |
| 新项目 | 两个都行，和公司其他项目保持一致 |

## 方法

写一个对照程序 `Ch10Compare`，代码里用 `using MySql.Data.MySqlClient;`，装 MySql.Data 运行一次；再把 using 换成 `using MySqlConnector;`、换装 MySqlConnector 运行一次，比较输出。

## 操作步骤

### 10.2 对照程序：返回值类型、影响行数、事务

新建项目 `Ch10Compare`，装 MySql.Data 26.10.0，`Program.cs` 换成：

```csharp
// code/ch10/Ch10Compare/Program.cs
using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace Ch10Compare
{
    internal class Program
    {
        static string connStr = "Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;";

        static void Main(string[] args)
        {
            Console.WriteLine("驱动：" + typeof(MySqlConnection).Assembly.GetName().Name);

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                // 1. 各种查询结果在 C# 里是什么类型
                ShowType(conn, "SELECT COUNT(*) FROM input_invoice");
                ShowType(conn, "SELECT SUM(amount) FROM input_invoice");
                ShowType(conn, "SELECT 1");
                ShowType(conn, "SELECT apply_status FROM input_invoice LIMIT 1");
                ShowType(conn, "SELECT CAST(1 AS UNSIGNED)");

                // 2. UPDATE 成同样的值，影响行数是几
                MySqlCommand upd = new MySqlCommand("UPDATE input_invoice SET remark = remark WHERE invoice_id = 1", conn);
                Console.WriteLine("UPDATE 成同样的值，返回的行数：" + upd.ExecuteNonQuery());

                // 3. 连接上有事务时，命令没有设置 Transaction 属性
                MySqlTransaction tx = conn.BeginTransaction();
                try
                {
                    MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM input_invoice", conn);
                    Console.WriteLine("事务中不设 Transaction 执行：" + cmd.ExecuteScalar());
                }
                catch (Exception ex)
                {
                    Console.WriteLine("事务中不设 Transaction 执行：" + ex.GetType().Name + "：" + ex.Message);
                }
                tx.Rollback();
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }

        static void ShowType(MySqlConnection conn, string sql)
        {
            object v = new MySqlCommand(sql, conn).ExecuteScalar();
            Console.WriteLine(sql + "  →  " + v.GetType().Name + "（" + v + "）");
        }
    }
}
```

程序做了三件事：

1. 执行几条查询，打印返回值在 C# 里的类型。
2. 把一行的 `remark` 更新成它原来的值，看 `ExecuteNonQuery` 返回几。
3. 开一个事务，但新建的命令**不设置** `cmd.Transaction`，看能不能执行。

**第一次运行（MySql.Data）**，实测输出：

```text
驱动：MySql.Data
SELECT COUNT(*) FROM input_invoice  →  Int64（10）
SELECT SUM(amount) FROM input_invoice  →  Decimal（4422.40）
SELECT 1  →  Int64（1）
SELECT apply_status FROM input_invoice LIMIT 1  →  SByte（0）
SELECT CAST(1 AS UNSIGNED)  →  UInt64（1）
UPDATE 成同样的值，返回的行数：1
事务中不设 Transaction 执行：10
按回车键退出
```

**第二次运行（MySqlConnector）**：卸载 MySql.Data（`Uninstall-Package MySql.Data -RemoveDependencies`），装 MySqlConnector 3.1.1，把第 3 行改成 `using MySqlConnector;`，运行：

```text
驱动：MySqlConnector
SELECT COUNT(*) FROM input_invoice  →  Int64（10）
SELECT SUM(amount) FROM input_invoice  →  Decimal（4422.40）
SELECT 1  →  Int64（1）
SELECT apply_status FROM input_invoice LIMIT 1  →  SByte（0）
SELECT CAST(1 AS UNSIGNED)  →  UInt64（1）
UPDATE 成同样的值，返回的行数：1
事务中不设 Transaction 执行：InvalidOperationException：The transaction associated with this command is not the connection's active transaction; see https://mysqlconnector.net/trans
按回车键退出
```

拆解：

- **返回值类型两个驱动一样**。顺便记住几个以后会碰到的：`COUNT(*)` 是 `long`（Int64），不是 `int`；`TINYINT` 列是 `sbyte`（SByte）；无符号数是 `ulong`。直接写 `(int)cmd.ExecuteScalar()` 会报错，第 15 章详讲。
- **UPDATE 成同样的值，两个驱动都返回 1**。MySQL 服务器默认报告的是「找到了几行」，不是「实际改了几行」。两个驱动的 `UseAffectedRows` 默认都是 false，第 21 章详讲。
- **事务这一项不同**。MySql.Data 让没设 `Transaction` 的命令照样执行；MySqlConnector 直接报错。MySqlConnector 这样做是为了防止「你以为在事务里，其实不在」的错误。从 MySql.Data 换过来的老代码，最常在这里出问题。

### 10.3 更多差异：日期、参数、存储过程

下面这些差异要用 root 建一张特殊的测试表，写在写作工具 `tools/ch10/Diff2/Program.cs` 里，不要求你照做，看结果就行。测试表 `lab.t` 里有一个零日期 `0000-00-00 00:00:00`、一个 `TINYINT(1)` 列（值为 2）、一个 `CHAR(36)` 列（存的是一个 GUID 字符串）；还有一个存储过程 `lab.p(IN p_a INT, IN p_b VARCHAR(10))`。

两个驱动的实测结果：

| 测试 | MySql.Data 26.10.0 | MySqlConnector 3.1.1 |
|---|---|---|
| 读零日期 `0000-00-00` | `MySqlConversionException`：Unable to convert MySQL date/time value to System.DateTime | `InvalidCastException`：Unable to convert MySQL date/time to System.DateTime, set AllowZeroDateTime=True or ConvertZeroDateTime=True in the connection string. |
| 加 `Convert Zero Datetime=true` 再读 | `DateTime`（0001-01-01 00:00:00） | 相同 |
| 加 `Allow Zero Datetime=true` 再读 | `MySqlDateTime` 类型 | `MySqlDateTime` 类型 |
| `TINYINT(1)` 列，值是 2 | `Boolean`（True） | 相同 |
| `CHAR(36)` 列 | `Guid` | 相同 |
| 存储过程少传一个参数 | `ArgumentException`：Parameter 'p_b' not found in the collection. | 相同 |
| 存储过程参数名前面加 `@` | 正常 | 正常 |
| SQL 里用 `?` 作参数占位符 | 正常 | 正常 |
| SQL 里用了没有定义的 `@x` | `MySqlException`：Fatal error encountered during command execution（内部异常才说 Parameter '@x' must be defined） | `MySqlException`：Parameter '@x' must be defined. To use this as a variable, set 'Allow User Variables=true' in the connection string. |
| `SslMode=None` | 报 Requested value 'None' was not found（第 8 章） | 正常，等同 Disabled |
| `SslMode=Disabled`，不加 `AllowPublicKeyRetrieval` | 报 Retrieval of the RSA public key is not enabled for insecure connections | 写作环境里能连上（第 9 章练习 2） |
| `Logging=true` | 正常（打开跟踪） | 报 Option 'logging' not supported. |

可以看出：大部分日常写法两个驱动结果相同；不同的地方，MySqlConnector 的报错通常更直接，还会告诉你该怎么改。

### 10.4 官方迁移说明里的其他要点

以下摘自 MySqlConnector 官方迁移说明，本书没有逐条实测：

| 方面 | MySql.Data | MySqlConnector |
|---|---|---|
| 字符集 `CharSet` 参数 | 按设置使用 | 忽略这个参数，永远用 utf8mb4 |
| 从连接池取出连接时 | 默认不重置连接状态 | 默认重置（`ConnectionReset` 默认 true） |
| `GetString()` 读数字列 | 老版本会自动转成字符串 | 报 `InvalidCastException`，要用 `GetInt32` 等对应方法，或 `GetValue(i).ToString()` |
| 没起名字的参数 | 自动起名 `@Parameter1`、`@Parameter2` | 必须起名字 |
| 参数值是不认识的类型 | 调用 `ToString()` 转成字符串 | 报错 |
| 连接对象 Dispose 后再用 | 允许 | 不允许，要新建 |
| `MySqlDataAdapter.FillAsync` | 有（其实是同步执行） | 没有，用 `Fill` |
| `TransactionScope` | 普通数据库事务 | 分布式事务（XA），要老的行为加 `UseXaTransactions=false` |
| .NET Framework 的 `DbProviderFactories` 配置 | `MySql.Data.MySqlClient.MySqlClientFactory` | 类名是 `MySqlConnector.MySqlConnectorFactory` |

还有 MySql.Data 特有的类：`MySqlHelper` 在 MySqlConnector 里只剩 `EscapeString` 一个方法。实测用 MySqlConnector 编译 `MySqlHelper.ExecuteDataset(...)`：

```text
error CS0117: 'MySqlHelper' does not contain a definition for 'ExecuteDataset'
```

### 10.5 换驱动的步骤

![切换步骤](images/ch10-01-切换步骤.png)

*图 10-1 从 MySql.Data 换成 MySqlConnector 的步骤*

第 ⑤ 步按下面的清单在代码里搜索、检查：

| 搜索 | 检查什么 |
|---|---|
| `BeginTransaction` | 事务里的每个命令都设置了 `cmd.Transaction = tx;` |
| `GetString(` | 读的列确实是文本列；数字列改用 `GetInt32` 等 |
| `MySqlHelper` | 改用普通的 `MySqlCommand` / `MySqlDataAdapter` 写法 |
| `new MySqlParameter()` | 每个参数都有名字 |
| `FillAsync` | 改成 `Fill` |
| `TransactionScope` | 确认要不要加 `UseXaTransactions=false` |
| 连接字符串 | 逐个参数对照附录 A，删掉 MySqlConnector 不支持的 |

**看到什么算做对**：编译通过；所有页面测一遍，没有新的报错。

## ⚠ 常见问题

### 换驱动后，事务里的命令报 not the connection's active transaction

**现象**：换成 MySqlConnector 后，原来正常的保存功能报（实测）：

```text
InvalidOperationException：The transaction associated with this command is not the connection's active transaction; see https://mysqlconnector.net/trans
```

**原因**：代码开了事务（`conn.BeginTransaction()`），但执行命令时没有设 `cmd.Transaction`。MySql.Data 不检查这一点，MySqlConnector 检查。

**处理步骤**：

1. 找到报错的那个命令。
2. 在执行前加 `cmd.Transaction = tx;`（`tx` 是 `BeginTransaction()` 返回的对象）。或者创建命令时就传进去：`new MySqlCommand(sql, conn, tx)`。
3. 检查同一个事务里的其他命令，都加上。

**怎样算处理好**：保存功能正常，出错时能回滚。

**怎样预防**：不管用哪个驱动，事务里的命令都设置 `Transaction`。第 22 章就按这个写法。

### 换驱动后，读数字列的 GetString 报 InvalidCastException

**现象**：`reader.GetString(0)` 读一个 INT 或 DECIMAL 列时报 `InvalidCastException`。

**原因**：MySqlConnector 不做隐式转换（10.4 节）。老代码里用 `GetString` 读数字，在 MySql.Data 老版本上能用，是因为它偷偷做了转换，还和 Windows 的区域设置有关（比如小数点是 `.` 还是 `,`）。

**处理步骤**：

1. 数字列改用对应的方法：`GetInt32`、`GetInt64`、`GetDecimal`。
2. 确实要字符串，用 `reader.GetValue(0).ToString()` 或 `Convert.ToString(reader[0])`。

**怎样算处理好**：不再报错，显示的数字和原来一致。

**怎样预防**：读取时按列的类型用对应的 `GetXxx` 方法（第 16 章）。

## 🎯 动手练习

**练习 1**：在 `Ch10Compare`（MySqlConnector 版本）里，修改事务那一段，让它在 MySqlConnector 下也能执行成功。

验收标准：输出 `事务中不设 Transaction 执行：10`（文字可以改成「设置了 Transaction」）。

**练习 2**：下面这段老代码换成 MySqlConnector 后会出什么问题？怎么改？

```csharp
MySqlCommand cmd = new MySqlCommand("SELECT amount FROM input_invoice WHERE invoice_id = 1", conn);
using (MySqlDataReader reader = cmd.ExecuteReader())
{
    reader.Read();
    string amount = reader.GetString(0);
    Console.WriteLine(amount);
}
```

验收标准：说出报什么异常，给出改好的一行代码。

卡住了看文末参考答案。

## 📌 一句话总结

两个驱动日常结果大多相同，差别在事务检查、隐式转换和连接参数；稳定的老项目不必换。

## 和 SqlClient 的对照

| 项 | SqlClient | MySql.Data | MySqlConnector |
|---|---|---|---|
| 事务中命令没设 Transaction | 报错 | 照样执行 | 报错 |
| `GetString` 读数字列 | 报 InvalidCastException | 老版本自动转换 | 报 InvalidCastException |
| `COUNT(*)` 的类型 | `int`（SQL Server 的 COUNT 是 int） | `long` | `long` |

MySqlConnector 在这几点上和你熟悉的 SqlClient 一样严格。

## 下一章

第二部分到此结束。下一章回到主线，逐项讲解 MySql.Data 的连接字符串。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

把事务那一段改成：

```csharp
MySqlTransaction tx = conn.BeginTransaction();
try
{
    MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM input_invoice", conn);
    cmd.Transaction = tx;   // 告诉命令它属于哪个事务
    Console.WriteLine("事务中设置了 Transaction 执行：" + cmd.ExecuteScalar());
}
catch (Exception ex)
{
    Console.WriteLine("事务中设置了 Transaction 执行：" + ex.GetType().Name + "：" + ex.Message);
}
tx.Rollback();
```

写作环境里用 MySqlConnector 实测输出 `事务中设置了 Transaction 执行：10`。这个写法在 MySql.Data 下同样正确。

**练习 2**

`amount` 是 `DECIMAL(12,2)` 列，MySqlConnector 下 `reader.GetString(0)` 报（实测）：

```text
InvalidCastException: Can't convert NewDecimal to String for column 'amount' (ordinal 0)
```

改成：

```csharp
string amount = reader.GetDecimal(0).ToString();
```

或者要保留两位小数显示：`reader.GetDecimal(0).ToString("0.00")`。
