# 第 28 章 中文和 utf8mb4

> 第六部分 数据类型、中文和日期

## 这一章学什么

本章只讲三个新概念：utf8mb3 与 utf8mb4、页面/连接/列三处编码、拒绝写入与已经损坏的区别。学完能做到：

- 解释普通中文能写进 utf8mb3，而 emoji 不能。
- 用 `SHOW CREATE TABLE` 和字符集变量确认实际配置。
- 正确设置表和列、MySql.Data 连接、WebForm 页面三处编码。
- 根据错误号 1366 和 `Incorrect string value` 定位不兼容列。
- 判断 `???` 是否已丢失原始信息。

## 开始之前

- 已完成第 11、18、27 章。
- 管理员执行 `code/ch28/01-create-charset-probe.sql`。
- 新建 .NET Framework 4.8 控制台项目 `Ch28Utf8mb4`，安装 MySql.Data 26.10.0。
- 数据库与 C# 在 MySQL 8.4.13 + MySql.Data 26.10.0 实测；WebForm 的 meta、Response 编码设置标为未实机验证。

## 原理

### 28.1 utf8mb3 和 utf8mb4 只差在哪里

![字符集容量](images/ch28-02-字符集容量.png)

*图 28-1 utf8mb3 最多三字节，utf8mb4 最多四字节*

MySQL 历史上的 `utf8` 实际最多使用 3 字节，现在明确称为 `utf8mb3`。普通常用中文通常在 3 字节范围内，所以“中文能保存”不能证明列支持完整 Unicode。

emoji `😀` 的 UTF-8 编码是 `F0 9F 98 80`，需要 4 字节。`utf8mb3` 无法表示，`utf8mb4` 可以。MySQL 8.4 已弃用 `utf8` 这个含混别名；新建库、表和列直接写 `utf8mb4`。

本章不展开排序规则细节。排序规则控制比较和排序；字符集先决定一个字符能不能编码。

### 28.2 三处编码必须分别确认

![三个编码位置](images/ch28-01-三个编码位置.png)

*图 28-2 页面、连接、表或列是三处独立边界*

1. **表和列**决定服务器最终能保存哪些字符。列级声明会覆盖表默认值。
2. **连接**告诉服务器客户端发送的字节是什么字符集，也影响结果解码。
3. **WebForm 页面**把浏览器请求字节解码成 .NET 字符串，再把响应编码成字节。

只在 HTML 加 meta 不能改变数据库列。只把列改成 utf8mb4，也不能修复页面已错误解码的请求。排查时逐处读取当前值，不靠猜。

### 28.3 报错比静默变成问号更安全

![拒绝和损坏](images/ch28-03-拒绝和损坏.png)

*图 28-3 错误 1366 保住原值，而问号可能代表信息已经丢失*

严格模式下，服务器不能把字符转换到目标列时拒绝语句，返回错误 1366。应用保留原输入，修正列后可以重试。

如果某一层已把中文替换成字面值 `???`，数据库收到的只是三个普通问号。问号不包含原字符信息，改成 utf8mb4 后也无法自动恢复。只能从原始系统、备份、日志或人工来源重新取得正确文本。

### 28.4 MySql.Data 的 CharSet 行为

本环境两条连接分别省略 `CharSet` 和明确写 `CharSet=utf8mb4`，MySql.Data 26.10.0 实测：

```text
未写 CharSet：client=utf8mb4, connection=utf8mb4, results=NULL
明确 utf8mb4：client=utf8mb4, connection=utf8mb4, results=NULL
```

`character_set_results=NULL` 表示服务器不先把结果转换成另一套字符集，驱动按协议元数据处理结果。本版本即使省略 CharSet 也协商为 utf8mb4。

教程仍建议项目统一明确写 `CharSet=utf8mb4`，因为它表达意图，也减少旧驱动、旧项目配置与当前行为不同造成的歧义。不要把这个实测结论推广为所有驱动版本都相同。

## 功能和目的

### 28.5 utf8mb4 解决什么

它让文本列能保存完整 Unicode，包括常用中文、生僻字和 emoji。它不负责修复已经存成问号或乱码的数据，也不替代参数化查询和输入校验。

### 28.6 什么时候不该盲目改字符集

生产表字符集转换会重建表或长时间持锁，具体取决于表结构和版本。先备份、在测试环境评估空间与耗时，再安排迁移。不要在网站报错时直接对大表执行未经评估的 `ALTER TABLE`。

二进制文件应放 BLOB，不要为了“避免乱码”把任意字节伪装成文本。第 27 章已经说明两者用途不同。

## 方法

### 28.7 固定排查顺序

1. 保留原输入样本和异常 Number / Message。
2. `SHOW CREATE TABLE` 看目标列，不只看数据库默认值。
3. 在程序当前连接查询 `@@character_set_client`、`connection`、`results`。
4. WebForm 检查请求和响应编码。
5. 用参数化最小程序写入普通中文和一个 4 字节字符。
6. 只有定位后才改结构或配置。

## 操作步骤

### 28.8 创建三种字符集的探针列

```sql
-- code/ch28/01-create-charset-probe.sql
-- 仅供第 28 章实测；三列故意使用不同字符集。
USE invoice_demo;
DROP TABLE IF EXISTS ch28_charset_probe;
CREATE TABLE ch28_charset_probe (
  probe_id  INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
  latin_text VARCHAR(40) CHARACTER SET latin1 NULL,
  mb3_text   VARCHAR(40) CHARACTER SET utf8mb3 NULL,
  mb4_text   VARCHAR(40) CHARACTER SET utf8mb4 NULL
) DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
```

表默认 utf8mb4，但 `latin_text` 和 `mb3_text` 有列级覆盖。这正是为什么只查数据库或表默认值不够。

### 28.9 用 SHOW CREATE TABLE 看真实定义

```sql
SHOW CREATE TABLE invoice_demo.ch28_charset_probe\G
```

实测关键输出：

```text
`latin_text` varchar(40) CHARACTER SET latin1 ...
`mb3_text` varchar(40) CHARACTER SET utf8mb3 ...
`mb4_text` varchar(40) CHARACTER SET utf8mb4 ...
DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci
```

`SHOW FULL COLUMNS FROM ch28_charset_probe` 也能逐列看 Collation。以 `SHOW CREATE TABLE` 为主，因为它同时展示表默认和列覆盖。

### 28.10 查看服务器和当前会话变量

管理员在 mysql 客户端执行：

```sql
SHOW VARIABLES LIKE 'character_set%';
```

本环境新会话实测主要值：

```text
character_set_client      utf8mb4
character_set_connection  utf8mb4
character_set_database    utf8mb4
character_set_results     utf8mb4
character_set_server      utf8mb4
character_set_system      utf8mb3
```

`character_set_system=utf8mb3` 是 MySQL 内部元数据字符集，不代表业务表只能存三字节字符，不要据此修改服务器。程序应在自己的连接里查询会话变量，因为 mysql 客户端会话与程序会话可能不同。

### 28.11 写完整 C# 程序

```csharp
// code/ch28/Ch28Utf8mb4/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch28Utf8mb4
{
    internal class Program
    {
        private const string BaseConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            PrintConnectionCharsets(BaseConnStr, "未写 CharSet");
            PrintConnectionCharsets(BaseConnStr + "CharSet=utf8mb4;", "明确 utf8mb4");

            using (MySqlConnection conn = new MySqlConnection(
                BaseConnStr + "CharSet=utf8mb4;"))
            {
                conn.Open();
                Execute(conn, "DELETE FROM ch28_charset_probe");
                TryInsert(conn, "latin_text", "中文");
                TryInsert(conn, "mb3_text", "中文");
                TryInsert(conn, "mb3_text", "发票😀");
                TryInsert(conn, "mb4_text", "发票😀");
                TryInsert(conn, "mb4_text", "???");
                PrintRows(conn);
                Execute(conn, "DELETE FROM ch28_charset_probe");
            }
        }

        static void PrintConnectionCharsets(string connectionString, string title)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT @@character_set_client, @@character_set_connection, " +
                "@@character_set_results", conn))
            {
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    Console.WriteLine("{0}：client={1}, connection={2}, results={3}",
                        title, Value(reader, 0), Value(reader, 1), Value(reader, 2));
                }
            }
        }

        static void TryInsert(MySqlConnection conn, string column, string value)
        {
            string[] allowed = { "latin_text", "mb3_text", "mb4_text" };
            if (Array.IndexOf(allowed, column) < 0)
                throw new ArgumentException("不允许的列名。", "column");

            using (MySqlCommand cmd = new MySqlCommand(
                "INSERT INTO ch28_charset_probe (" + column + ") VALUES (@value)", conn))
            {
                cmd.Parameters.Add("@value", MySqlDbType.VarChar, 40).Value = value;
                try
                {
                    cmd.ExecuteNonQuery();
                    Console.WriteLine("成功：{0} <- {1}", column, value);
                }
                catch (MySqlException ex)
                {
                    Console.WriteLine("失败：{0} <- {1}", column, value);
                    Console.WriteLine("Number={0}", ex.Number);
                    Console.WriteLine("Message={0}", ex.Message);
                }
            }
        }

        static void PrintRows(MySqlConnection conn)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT probe_id, latin_text, mb3_text, mb4_text " +
                "FROM ch28_charset_probe ORDER BY probe_id", conn))
            using (MySqlDataReader reader = cmd.ExecuteReader())
            {
                int rowNumber = 0;
                while (reader.Read())
                {
                    rowNumber++;
                    Console.WriteLine("行 {0}：{1} | {2} | {3}", rowNumber,
                        Text(reader, 1), Text(reader, 2), Text(reader, 3));
                }
            }
        }

        static string Value(MySqlDataReader reader, int ordinal)
        {
            return reader.IsDBNull(ordinal) ? "NULL" : Convert.ToString(reader.GetValue(ordinal));
        }

        static string Text(MySqlDataReader reader, int ordinal)
        {
            return reader.IsDBNull(ordinal) ? "NULL" : reader.GetString(ordinal);
        }

        static void Execute(MySqlConnection conn, string sql)
        {
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                cmd.ExecuteNonQuery();
        }
    }
}
```

动态列名不能参数化，所以示例先用固定白名单验证，再拼接程序内部列名。用户输入的值始终放在 `@value` 参数中。

### 28.12 实测 latin1 写中文

utf8mb4 连接向 latin1 列写 `中文`，实测：

```text
失败：latin_text <- 中文
Number=1366
Message=Incorrect string value: '\xE4\xB8\xAD\xE6\x96\x87' for column 'latin_text' at row 1
```

十六进制字节正是输入的一部分。错误明确指向 `latin_text`，不是整个数据库都坏了。

### 28.13 实测 utf8mb3 写中文和 emoji

普通中文成功：

```text
成功：mb3_text <- 中文
```

同一列写 `发票😀` 失败：

```text
Number=1366
Message=Incorrect string value: '\xF0\x9F\x98\x80' for column 'mb3_text' at row 1
```

错误字节 `F0 9F 98 80` 对应 emoji。这个对照证明 utf8mb3 不是“完全不能存中文”，而是不能表示 4 字节 Unicode 字符。

### 28.14 实测 utf8mb4

```text
成功：mb4_text <- 发票😀
```

参数直接传 C# string，不需要手工转 UTF-8 byte[]，也不要对字符串做 URL 编码或 Base64 后再存文本列。

### 28.15 证明问号无法自动恢复

程序把字面值 `???` 写进 utf8mb4 列，再读回仍是：

```text
行 3：NULL | NULL | ???
```

数据库无法知道它原先是姓名、公司名还是 emoji。若线上已有问号，先阻止继续损坏，再从可信来源恢复历史数据。

### 28.16 生产表转换模板

先备份并评估，再在测试环境执行类似：

```sql
ALTER TABLE input_invoice
  CONVERT TO CHARACTER SET utf8mb4
  COLLATE utf8mb4_0900_ai_ci;
```

`CONVERT TO` 会转换文本列及表默认值。执行后重新 `SHOW CREATE TABLE`，再用普通中文、4 字节字符和现有数据回归测试。旧系统所需排序语义可能不同，不要仅因本教程示例就强制采用同一 collation。

### 28.17 连接字符串模板

```text
Server=192.168.1.60;Port=3306;Database=invoice_demo;
Uid=app_invoice;Pwd=...;CharSet=utf8mb4;SslMode=Preferred;
```

MySql.Data 26.10.0 省略时也实测协商 utf8mb4，但明确写出便于检查配置。若旧项目看到 `utf8`，先确认驱动版本和实际会话变量，再改为 utf8mb4 并回归测试。

### 28.18 WebForm 页面设置（⚠ 未实机验证）

ASPX 页头可明确：

```aspx
<%@ Page Language="C#" ResponseEncoding="utf-8" %>
<meta charset="utf-8" />
```

代码中如需明确响应编码：

```csharp
Response.ContentEncoding = System.Text.Encoding.UTF8;
Response.Charset = "utf-8";
```

`web.config` 可统一：

```xml
<globalization requestEncoding="utf-8"
               responseEncoding="utf-8"
               fileEncoding="utf-8" />
```

这些界面和 IIS / WebForm 行为在当前 Linux 写作环境无法实机验证。实际部署要用浏览器开发者工具检查响应 `Content-Type` charset，并提交中文和 emoji 后从数据库原样读回。meta 主要声明 HTML 文档编码，不能替代 HTTP 请求解码和数据库设置。

### 28.19 清理

程序会删除测试行。全部完成后管理员执行：

```sql
DROP TABLE invoice_demo.ch28_charset_probe;
```

## ⚠ 常见问题

### Incorrect string value，错误号 1366

**现象**：写中文或 emoji 时 MySqlException.Number 为 1366。

**原因**：目标列字符集不能表示输入字符；常见是 latin1 写中文或 utf8mb3 写 4 字节字符。

**处理步骤**：保留 Message；SHOW CREATE TABLE 查具体列；查询程序连接变量；备份并在测试环境改为 utf8mb4；重试原样本。

**怎样算处理好**：普通中文和 `😀` 都能参数化写入并原样读回。

**怎样预防**：新库和文本列统一 utf8mb4，部署测试包含 4 字节字符。

### 页面或数据库显示问号

**现象**：值已经是 `???`，改字符集后仍不恢复。

**原因**：上游编码或历史导入已用问号替换无法表示的字符，原信息丢失。

**处理步骤**：先修正页面、连接、列；确认新数据不再损坏；从备份或源系统恢复旧值。

**怎样算处理好**：新写入数据原样保存，历史问号有可追溯的恢复结果或明确无法恢复清单。

**怎样预防**：禁止忽略转换错误；迁移前后用校验样本和备份比对。

### SHOW VARIABLES 是 utf8mb4，仍然报错

**现象**：服务器变量看起来正确，写某一列仍报 1366。

**原因**：列级字符集覆盖表和数据库默认值，或查询的是另一个客户端会话。

**处理步骤**：SHOW CREATE TABLE 查列；在报错程序的同一连接查 `@@character_set_*`；核对实际库名。

**怎样算处理好**：找到具体非 utf8mb4 列或会话差异，并用同一程序复测成功。

**怎样预防**：迁移检查逐列定义，不只检查 server 默认值。

### 改了 meta 仍乱码

**现象**：HTML 声明 UTF-8 后，提交的数据仍错误。

**原因**：meta 只覆盖页面声明的一部分，连接或数据库列仍不匹配，或者请求在进入页面代码前已错误解码。

**处理步骤**：按页面、连接、列三处分别取证；检查 HTTP Content-Type；打印进入数据层前的 .NET 字符串；最小程序直写数据库。

**怎样算处理好**：浏览器提交、C# 接收、数据库存储和页面返回四处文本一致。

**怎样预防**：端到端集成测试同时包含中文和 emoji。

## 🎯 动手练习

**练习 1**：给三列分别写 `A`、`中文`、`😀`，记录每次成功或 1366。

验收标准：能解释 latin1、utf8mb3、utf8mb4 各自结果；记录错误号和原文，不只写“乱码”。

**练习 2**：在当前程序连接中打印三个会话字符集变量，并与 mysql 客户端比较。

验收标准：明确两组值来自不同会话；省略和明确 CharSet 的实测结果有记录；不根据 server 默认值猜程序连接。

## 📌 一句话总结

utf8mb4 要在文本列、MySql.Data 连接和 WebForm 页面三处端到端验证，已经变成 `???` 的原文不能靠改编码恢复。

## 和 SqlClient 的对照

| 项 | SQL Server（SqlClient） | MySQL（MySql.Data） | 要注意什么 |
|---|---|---|---|
| Unicode 文本列 | 常用 nvarchar | varchar/text + utf8mb4 | MySQL 字符集属于列定义 |
| 连接字符集 | 驱动通常按 TDS 处理 | 可用 CharSet，查会话变量 | 26.10 省略时实测 utf8mb4 |
| 4 字节字符 | nvarchar 可表示代理对 | utf8mb3 不可，utf8mb4 可 | 测试要包含 emoji |
| 错误诊断 | 看类型和转换错误 | 1366 Incorrect string value | Message 含失败字节和列名 |
| Web 页面 | 与数据库层分开 | 与数据库层分开 | meta 不能改变数据库列 |

## 下一章

下一章区分 DATE、DATETIME、TIMESTAMP，继续用 C# DateTime 参数和半开区间查询，并实测零日期与会话时区。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

ASCII `A` 三列都成功。普通中文在 latin1 失败、utf8mb3 和 utf8mb4 成功。`😀` 在 latin1 和 utf8mb3 失败，在 utf8mb4 成功。本环境两类失败都是 MySqlException 1366；失败字节分别反映实际不兼容字符。

**练习 2**

使用本章 `PrintConnectionCharsets`，不要另开连接后声称它代表报错连接。MySql.Data 26.10.0 在本环境省略与明确 utf8mb4 时，client 和 connection 都是 utf8mb4，results 为 NULL；mysql 命令行新会话的 results 实测为 utf8mb4。不同客户端会话出现差异是正常的，关键是读取应用自己的会话。
