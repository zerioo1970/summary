# 第 23 章 程序查不出数据怎么办：看实际执行的 SQL

> 第四部分 执行 SQL

## 这一章学什么

DBeaver 能查到、程序却查不到时，先比较事实，不要反复改 SQL 猜原因。本章只引入三个新概念：安全诊断输出、服务器查询日志、EXPLAIN 入门。学完能做到：

- 确认程序连接的库，并查看 CommandText、参数名、类型和值。
- 用不会泄露密码的模板输出诊断信息，而不是拼一条伪 SQL。
- 仅在测试环境短时开启 general_log 和 slow_query_log，复现后立即关闭。
- 从 general_log 看 MySql.Data 实际发给服务器的值。
- 用 EXPLAIN 的 type、key、rows 初步判断索引使用情况。

## 开始之前

- 已完成第 18–20 章，理解参数化、多条件和分页。
- 重跑 `code/sql/01-create-invoice-demo.sql`，保持 10 行初始数据。
- 新建 net48 控制台项目 `Ch23Diagnostics`，安装 MySql.Data 26.10.0。
- 开关服务器日志需要管理员权限；程序账号故意没有该权限。
- Visual Studio 2026 断点界面无法在写作环境实机验证，标为「⚠ 未实机验证」。C#、general_log、slow_query_log 和 EXPLAIN 已在 MySQL 8.4.13 实测。

## 原理

### 23.1 固定排查顺序

![排查顺序](images/ch23-01-排查顺序.png)

*图 23-1 从连接目标和参数开始，最后再看计划*

建议按顺序取证：

1. `SELECT DATABASE()`：程序连的是不是预期库。
2. CommandText：条件、括号和 ORDER BY 是否正确。
3. Parameters：名称、MySqlDbType、Value，尤其空格、日期和 DBNull。
4. general_log：服务器实际收到什么。
5. 慢时再查 slow_log 和 EXPLAIN。

如果第 1 步已经连到测试库，继续调索引没有意义。若参数多了空格，修改服务器配置也不会解决。

### 23.2 参数化查询没有一条应手工拼出的“最终 SQL”

驱动接收 SQL 模板和类型化参数，再按协议执行。诊断时分别打印：

```text
SQL：SELECT ... WHERE submit_by=@submit
参数：@submit，Type=VarChar，Value=zhangsan
```

不要写一个通用方法用字符串替换 `@submit`，再把值加引号。它很容易在参数名重叠、NULL、日期、二进制和引号上生成错误文本，还可能把敏感值写进日志。要看服务器收到的语句，使用受控的 general_log。

### 23.3 安全诊断输出的边界

![安全诊断输出](images/ch23-02-安全诊断输出.png)

*图 23-2 记录解决问题所需信息，不记录秘密*

本章模板：

- 打印开发者控制的 CommandText。
- 打印参数名、类型和 Size。
- 参数名含 password、pwd、token、secret、authorization 时输出 `[REDACTED]`。
- DateTime 用不受区域设置影响的格式。
- 换行转义，普通值最多 80 字符。
- 不打印 ConnectionString。

名称规则只是最低保护。身份证号、银行卡、手机号等业务敏感字段即使参数名不含 secret，也应按数据分类脱敏或完全不记。生产日志还要做访问控制、保留期限和删除策略。

MySql.Data 的 `MySqlParameter.Size` 运行时值不一定等于代码 Add 时写的列最大长度。本章明确 Add 30 后，在打印时实测 @submit Size 为当前字符串长度 8；因此诊断要同时看代码中的声明、MySqlDbType 和实际值，不能只凭 Size 判断列定义。

### 23.4 general_log 看服务器收到的语句

MySQL general_log 会记录连接和几乎每条语句。MySql.Data 26.10.0 本章实测，参数化查询在日志表中显示为：

```sql
SELECT COUNT(*) FROM input_invoice
WHERE submit_by='zhangsan'
  AND invoice_date>=timestamp('2026-12-01')
```

这证明当前驱动把本例参数处理后，服务器日志看到了实际值。日志也可能看到密码之外的大量敏感业务值，所以不能在生产环境长期打开，更不能把整个日志发到公开工单。

### 23.5 slow_query_log 只收达到阈值的查询

slow_query_log 用 `long_query_time` 控制时间阈值。本章测试设为 0.1 秒并执行参数化 `SELECT SLEEP(0.2)`，mysql.slow_log 实测：

```text
query_time       sql_text
00:00:00.200297  SELECT SLEEP(0.2)
```

具体微秒每次会不同。slow log 说明「哪条慢」，不直接说明「为什么慢」。找到语句后，再看锁等待、数据量、索引和 EXPLAIN。

### 23.6 EXPLAIN 先看三列

对 SELECT 前加 EXPLAIN，不执行返回业务结果，而是显示优化器计划。本章只看：

- `type`：访问方式。`ref` 表示通过非唯一索引等值定位的一类方式；`ALL` 表示扫描全表。
- `key`：实际选中的索引，NULL 表示没有选择。
- `rows`：估计要检查的行数，不是精确计数。

本章组合索引查询实测 `type=ref, key=ix_submit, rows=3`；前置通配 `%得力%` 实测 `type=ALL, key=NULL, rows=10`。

10 行表全扫很正常，不能把 ALL 一律判为故障。生产优化应结合真实数据规模和耗时。EXPLAIN 估计也会随统计信息变化，不要把 rows=3 写成固定断言。

## 功能和目的

### 23.7 各工具解决哪一层

| 工具 | 回答的问题 | 不该做什么 |
|---|---|---|
| 断点/安全打印 | 程序准备了什么 SQL 和参数 | 不打印连接密码 |
| general_log | 服务器实际收到什么 | 不在生产长期启用 |
| slow_query_log | 哪些语句超过阈值 | 不单凭入日志就加索引 |
| EXPLAIN | 优化器计划怎样访问表 | 不把估计 rows 当精确结果 |

### 23.8 最常见的两类结果不同

**连错库**：开发程序连 invoice_demo_test，DBeaver 看 invoice_demo。先打印 DATABASE()，再核对 Server 和账号；不要打印完整连接字符串。

**参数有不可见差异**：文本框输入前后空格，日期时分秒不同，空字符串误当 NULL。本章传入「 得力办公用品有限公司 」返回 0，Trim 后返回 2。

Trim 不是所有字段的通用答案。密码、固定宽度编码或允许首尾空格的业务字段不能擅自 Trim。应按字段规则规范化。

## 方法

### 23.9 本章实测设计

C# 程序：

1. 打印当前数据库 invoice_demo。
2. 对比带空格和 Trim 后卖方参数。
3. 安全打印一条日期查询的模板和参数。
4. 对索引查询和前置通配查询执行 EXPLAIN。
5. 执行 SLEEP(0.2)，供慢日志捕获。

管理员脚本在单次 MySQL 启动中：关闭日志、清空测试表、设置 TABLE 输出、开启日志、运行 C#、立即关闭，再读取目标行。脚本用 trap 保证异常时也尝试关闭。

## 操作步骤

### 23.10 写诊断程序

```csharp
// code/ch23/Ch23Diagnostics/Program.cs
using System;
using System.Globalization;
using MySql.Data.MySqlClient;

namespace Ch23Diagnostics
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
                Console.WriteLine("当前数据库：" + Scalar(conn, "SELECT DATABASE()"));
                CompareWhitespace(conn);
                RunAndPrint(conn);
                Explain(conn,
                    "SELECT invoice_id FROM input_invoice " +
                    "WHERE submit_by=@submit AND apply_status=@status " +
                    "AND folder_name=@folder", true);
                Explain(conn,
                    "SELECT invoice_id FROM input_invoice " +
                    "WHERE seller_name LIKE @keyword", false);
                using (MySqlCommand slow = new MySqlCommand(
                    "SELECT SLEEP(@seconds)", conn))
                {
                    slow.Parameters.Add("@seconds", MySqlDbType.Decimal).Value = 0.2m;
                    slow.ExecuteScalar();
                    Console.WriteLine("SLEEP(0.2) 已执行");
                }
            }
        }

        static object Scalar(MySqlConnection conn, string sql)
        {
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                return cmd.ExecuteScalar();
        }

        static void CompareWhitespace(MySqlConnection conn)
        {
            const string sql =
                "SELECT COUNT(*) FROM input_invoice WHERE seller_name=@seller";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                MySqlParameter p = cmd.Parameters.Add(
                    "@seller", MySqlDbType.VarChar, 100);
                p.Value = " 得力办公用品有限公司 ";
                Console.WriteLine("带空格参数：" + cmd.ExecuteScalar());
                p.Value = ((string)p.Value).Trim();
                Console.WriteLine("Trim 后参数：" + cmd.ExecuteScalar());
            }
        }

        static void RunAndPrint(MySqlConnection conn)
        {
            const string sql =
                "SELECT COUNT(*) FROM input_invoice " +
                "WHERE submit_by=@submit AND invoice_date>=@from";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@submit", MySqlDbType.VarChar, 30).Value = "zhangsan";
                cmd.Parameters.Add("@from", MySqlDbType.Date).Value =
                    new DateTime(2026, 12, 1);
                PrintCommandSafely(cmd);
                Console.WriteLine("查询数量：" + cmd.ExecuteScalar());
            }
        }

        static void PrintCommandSafely(MySqlCommand cmd)
        {
            Console.WriteLine("SQL：" + cmd.CommandText);
            foreach (MySqlParameter p in cmd.Parameters)
            {
                Console.WriteLine("参数：{0}，Type={1}，Size={2}，Value={3}",
                    p.ParameterName, p.MySqlDbType, p.Size, SafeValue(p));
            }
        }

        static string SafeValue(MySqlParameter p)
        {
            string name = p.ParameterName.ToLowerInvariant();
            if (name.Contains("password") || name.Contains("pwd") ||
                name.Contains("token") || name.Contains("secret") ||
                name.Contains("authorization"))
                return "[REDACTED]";
            if (p.Value == null) return "[C# null]";
            if (p.Value == DBNull.Value) return "[DB NULL]";
            if (p.Value is DateTime)
                return ((DateTime)p.Value).ToString("yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture);
            string text = Convert.ToString(p.Value, CultureInfo.InvariantCulture)
                .Replace("\r", "\\r").Replace("\n", "\\n");
            return text.Length <= 80 ? text : text.Substring(0, 80) + "...";
        }

        static void Explain(MySqlConnection conn, string selectSql, bool indexed)
        {
            using (MySqlCommand cmd = new MySqlCommand("EXPLAIN " + selectSql, conn))
            {
                if (indexed)
                {
                    cmd.Parameters.Add("@submit", MySqlDbType.VarChar, 30).Value = "zhangsan";
                    cmd.Parameters.Add("@status", MySqlDbType.Byte).Value = 0;
                    cmd.Parameters.Add("@folder", MySqlDbType.VarChar, 50).Value = "办公用品";
                }
                else
                {
                    cmd.Parameters.Add("@keyword", MySqlDbType.VarChar, 102).Value = "%得力%";
                }
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    Console.WriteLine((indexed ? "索引查询" : "前置通配查询") +
                        "：type=" + reader["type"] + ", key=" +
                        (reader["key"] == DBNull.Value ? "NULL" : reader["key"]) +
                        ", rows=" + reader["rows"]);
                }
            }
        }
    }
}
```

`SafeValue` 是教学起点，不是完整的数据防泄漏产品。项目应按自己的字段分级扩展。

### 23.11 运行并核对程序输出

实测：

```text
当前数据库：invoice_demo
带空格参数：0
Trim 后参数：2
SQL：SELECT COUNT(*) FROM input_invoice WHERE submit_by=@submit AND invoice_date>=@from
参数：@submit，Type=VarChar，Size=8，Value=zhangsan
参数：@from，Type=Date，Size=0，Value=2026-12-01 00:00:00
查询数量：3
索引查询：type=ref, key=ix_submit, rows=3
前置通配查询：type=ALL, key=NULL, rows=10
SLEEP(0.2) 已执行
```

### 23.12 在 Visual Studio 看参数（⚠ 未实机验证）

1. 在 `cmd.ExecuteScalar()` 行左侧设置断点。
2. 用「调试 → 开始调试」运行。
3. 在“局部变量”或“监视”查看 `cmd.CommandText`。
4. 展开 `cmd.Parameters`，逐个查看 ParameterName、MySqlDbType、Value。
5. 特别检查字符串长度、首尾空格、DBNull 和 DateTime 的时分秒。

Visual Studio 版本和窗口布局可能有差异。即使使用断点，也不要截图或复制包含密码的对象到公开渠道。

### 23.13 测试环境开启 general_log

用管理员在测试环境执行：

```sql
SET GLOBAL general_log = OFF;
SET GLOBAL log_output = 'TABLE';
TRUNCATE TABLE mysql.general_log;
SET GLOBAL general_log = ON;
```

运行一次 C# 复现，然后**立即**：

```sql
SET GLOBAL general_log = OFF;
```

筛选本程序的 Query。mysql.general_log 是管理表，程序账号不应有读取权限。实测目标行：

```text
command_type  argument
Query         SELECT COUNT(*) ... submit_by='zhangsan' ...
```

若服务器配置输出到 FILE，应让 DBA 按服务器日志规范读取；不要临时扩大网站账号权限。

### 23.14 测试环境开启 slow_query_log

本地测试使用：

```sql
SET GLOBAL slow_query_log = OFF;
SET GLOBAL log_output = 'TABLE';
TRUNCATE TABLE mysql.slow_log;
SET GLOBAL long_query_time = 0.1;
SET GLOBAL slow_query_log = ON;
```

新建连接运行 SLEEP 测试，随后立即关闭：

```sql
SET GLOBAL slow_query_log = OFF;
```

long_query_time 的 GLOBAL 新值影响之后建立的会话，所以要先设置，再运行本章程序。生产环境阈值、输出位置和保留期由 DBA 决定，不要照抄 0.1 秒。

### 23.15 日志安全与性能

![日志开关](images/ch23-03-日志开关.png)

*图 23-3 确认环境、短时复现、立即关闭*

general_log 记录量很大，会增加 I/O 和存储。TABLE 输出也会增长 mysql 库表。启用前确认：目标确实是测试环境、有磁盘空间、已有审批；启用后只复现必要操作；finally 或运维脚本保证关闭。

日志中可能出现个人信息、业务金额和登录名。限制访问，不将原始日志提交 Git，不长期保存。清理日志也是删除数据操作，应由管理员确认目标表和保留要求后执行。

### 23.16 故意改错：连接另一个库

临时把 Database 改为一个账号有权访问但数据不同的测试库，`SELECT DATABASE()` 会立即暴露差异。恢复 invoice_demo。若库不存在或无权访问，第 14 章的 1049/1044 排查优先。

### 23.17 故意改错：只记录 ex.Message

只记录「查询数量为 0」或泛化异常无法比较参数。恢复结构化诊断：关联编号、页面/操作名、SQL 模板标识、参数元数据、耗时和完整异常链。秘密值继续脱敏。

## ⚠ 常见问题

### DBeaver 有数据，程序返回 0

**现象**：手工 SQL 能查到，C# COUNT 为 0。

**原因**：常见是连接库不同、账号可见范围不同、参数空格/大小写/日期边界不同。

**处理步骤**：查 DATABASE()；打印模板和参数元数据；把同样值在 DBeaver 参数化验证；必要时短开 general_log。

**怎样算处理好**：明确找出一个可复现差异，修正后两边结果一致。

**怎样预防**：日志记录环境名和数据库名，输入按字段规则规范化。

### 参数前后有空格

**现象**：视觉上卖方相同，精确等值查询却返回 0。

**原因**：文本框值含首尾空格，参数完整保留了它们。

**处理步骤**：在安全诊断中记录长度或转义后的值；按该字段规则 Trim；不要对密码等字段统一 Trim。

**怎样算处理好**：本章带空格返回 0，规范化后返回 2，规则有测试覆盖。

**怎样预防**：输入边界集中做字段级规范化和验证。

### general_log 忘了关闭

**现象**：mysql.general_log 或日志文件快速增长，服务器 I/O 增加。

**原因**：临时诊断没有关闭步骤或异常中断。

**处理步骤**：立即确认环境并关闭；检查大小和磁盘；按 DBA 保留策略归档或清理；复盘开启人和时间。

**怎样算处理好**：general_log=OFF，磁盘稳定，敏感日志访问受控。

**怎样预防**：使用带 trap/finally 的短时脚本和变更工单到期提醒。

### 慢日志没有记录 SLEEP

**现象**：执行 0.2 秒语句，slow_log 为空。

**原因**：日志没开、输出到 FILE、阈值仍高于 0.2，或连接在修改 GLOBAL 阈值前已建立。

**处理步骤**：查 slow_query_log、log_output、long_query_time；设置后新建连接；查正确输出位置；测试后关闭。

**怎样算处理好**：受控测试中看到 SELECT SLEEP(0.2) 和约 0.2 秒 query_time。

**怎样预防**：诊断前记录相关变量，脚本按固定顺序设置和恢复。

### EXPLAIN 显示 ALL 就盲目加索引

**现象**：看到 type=ALL 立即创建多个索引。

**原因**：忽略表只有少量行、前置通配无法普通索引定位，或优化器判断全扫更便宜。

**处理步骤**：先确认真实耗时和数据规模；看筛选、排序和现有索引；在测试副本评估新索引对读写的影响。

**怎样算处理好**：优化有测量依据，查询变快且写入成本可接受。

**怎样预防**：把 slow log、EXPLAIN 和业务访问频率一起评审。

## 🎯 动手练习

**练习 1**：扩展安全输出：参数名含 phone 时只保留后四位，普通字符串继续限制 80 字符。

验收标准：password 仍完全 REDACTED；短手机号不会因 Substring 越界；日志不包含完整手机号。

**练习 2**：对第 20 章分页查询执行 EXPLAIN，分别记录筛选办公用品与不筛票夹的 type/key/rows。

验收标准：使用实际参数；只解释三列；注明 rows 是估计且练习库仅 10 行；不为了练习修改生产索引。

## 📌 一句话总结

先确认当前库、SQL 模板和参数，再短时用服务器日志核对实际语句；慢查询结合 EXPLAIN 分析，所有诊断都要限制敏感值和日志开启时间。

## 和 SqlClient 的对照

| 项 | SQL Server（SqlClient） | MySQL（MySql.Data） | 要注意什么 |
|---|---|---|---|
| 程序参数 | SqlParameter | MySqlParameter | 都分别看模板和值 |
| 当前库 | DB_NAME() | DATABASE() | 先排除连错库 |
| 服务端语句跟踪 | Extended Events 等 | general_log | 工具和开销不同 |
| 慢查询 | Query Store/扩展事件等 | slow_query_log | 由 DBA 管理 |
| 执行计划 | 实际/估计计划 | EXPLAIN | 本章只看 type/key/rows |
| 敏感信息 | 都需脱敏 | 都需脱敏 | 不记录连接字符串 |

## 下一章

SQL 执行章节到这里结束。下一章转到 MySQL 存储过程，先在数据库里定义带 IN 参数的 get_input_invoice_info，再由第 25 章的 C# 调用。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

```csharp
if (name.Contains("phone"))
{
    string phone = Convert.ToString(p.Value, CultureInfo.InvariantCulture);
    if (phone.Length <= 4) return new string('*', phone.Length);
    return new string('*', phone.Length - 4) +
        phone.Substring(phone.Length - 4);
}
```

这段分支应放在普通字符串截断之前。真实项目还要处理格式符和国家码，并遵守日志规范。

**练习 2**

给原 SELECT 前加 EXPLAIN，保持 WHERE、ORDER BY 和参数不变。逐行读取 type、key、rows。办公用品条件可能使用 ix_submit；不筛票夹时计划可能变化。练习数据太少，最终以你当次输出为准，不把某个 key 写成跨环境保证。
