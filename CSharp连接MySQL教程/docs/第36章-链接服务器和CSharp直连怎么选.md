# 第 36 章 链接服务器和 C# 直连怎么选

> 第八部分 对照和进阶

## 这一章学什么

一个页面可能同时需要 SQL Server 中的员工资料和 MySQL 中的发票。已有系统也可能通过 SQL Server 链接服务器间接访问 MySQL。本章说明数据实际经过哪里、各自承担什么风险，以及本教程为什么在页面直接读写 MySQL。

学完能做到：

- 看懂“C# → SQL Server → 链接服务器 → MySQL”和“C# 分别直连两个数据库”两条路径。
- 从性能、参数化、事务、排错、权限和部署六个方面选择路径。
- 分别查询 SQL Server 员工与 MySQL 发票，再在 C# 中按账号合并结果。

本章只有三个新概念：链接服务器的间接路径、应用层合并、跨库原子性边界。

## 开始之前

- 已完成第 12、18、22、31 章，能从配置读取两个连接字符串，并会参数化与本地事务。
- 示例代码在 `code/ch36/Ch36MergeDemo/`。
- 写作环境没有 SQL Server 和已配置的 MySQL ODBC 链接服务器，因此 `EXECUTE (...) AT inputiv`、`OPENQUERY` 和 `SqlConnection` 查询均标为 **⚠ 未实机验证**。
- MySQL 汇总查询和 C# 合并逻辑已在 MySQL 8.4.13、MySql.Data 26.10.0 上运行；同一份代码通过 .NET Framework 4.8、C# 7.3 编译。
- 本章只讲已有系统中可能见到的链接服务器调用形式，不提供 ODBC 驱动、MSDASQL Provider 或链接服务器安装步骤。不同驱动和服务器策略应由 DBA 在测试环境验证。

## 原理

### 36.1 两条路径的差别在数据经过哪里

![链接服务器与直连两条路径](images/ch36-01-两条访问路径.png)

*图 36-1 链接服务器间接访问与 C# 分别直连*

路径一中，页面只连接 SQL Server。SQL Server 再通过名为 `inputiv` 的链接服务器把命令交给 MySQL。应用日志通常先看到 SQL Server 这一跳；MySQL 的驱动、账号和网络位于 SQL Server 所在环境。

路径二中，页面持有两个独立连接字符串。员工查询使用 `SqlConnection`，发票查询使用 `MySqlConnection`。两次查询在 C# 中得到两个结果集合，再按双方约定的账号键合并。

“少一个连接字符串”不等于少一层依赖。链接服务器把 MySQL 驱动、Provider、映射账号和网络配置移到了 SQL Server 主机，并没有消除它们。

### 36.2 应用层合并不是数据库 JOIN

两个普通连接返回的数据分别存在 C# 内存中。示例先把 MySQL 汇总放进 `Dictionary<string, InvoiceSummary>`，再遍历员工，用 `Account` 查对应汇总。这是左连接语义：员工没有未使用发票时仍保留，数量和金额为零。

合并键必须有明确约定。本例使用不区分大小写的账号比较，但这只是示例选择。公司账号若允许前后空格、Unicode 变体或历史别名，应先由业务定义标准化规则，不能靠 `Trim().ToLower()` 猜。

应用层合并适合页面所需的小结果集。若先把数十万员工和数百万发票全拉到 Web 进程再合并，网络、内存和等待时间都会变差。应先在各自数据库按权限和筛选条件缩小结果，再合并。

### 36.3 两个普通连接没有共同的本地事务

`SqlConnection.BeginTransaction()` 只控制该 SQL Server 连接上的命令；`MySqlConnection.BeginTransaction()` 只控制该 MySQL 连接上的命令。即使两个变量都叫 `transaction`，其中一个提交后另一个失败，也不能靠调用前一个的 `Rollback()` 撤销已经提交的数据。

因此，两个普通连接不能放进一个**本地事务**实现原子提交。本章不展开 MSDTC、XA 或其他分布式事务。跨库写入应先明确一致性要求，再由架构设计幂等、补偿、消息或受控的分布式事务方案。不要把两次 `Commit()` 写在相邻两行就称为原子操作。

## 功能和目的

链接服务器适合已有 SQL Server 存储过程只需少量读取 MySQL，并且组织已经维护好 Provider、账号映射、监控和变更流程的场景。它也可让现有 SQL Server 任务在不修改调用方的情况下访问远端数据。

C# 直连适合页面直接查询或写入 MySQL、需要明确参数类型和 MySQL 错误号、希望连接池和权限归属跟随网站部署的场景。本教程第 30–35 章属于这种情况。

以下场景不应仅为“少改几行 C#”就新建链接服务器：

- 页面频繁或大量读写 MySQL。
- 动态条件很多，需要可靠参数化。
- 开发团队无法查看 SQL Server 到 MySQL 这一跳的配置与日志。
- 操作要求 SQL Server 与 MySQL 同时成功或同时失败，却没有跨库一致性设计。

## 方法

| 维度 | SQL Server 链接服务器 | C# 直连 MySQL |
|---|---|---|
| 性能 | 多一跳；远端谓词是否下推取决于 Provider 和写法，必须看实际计划与耗时 | 网站直达 MySQL；仍需分页、索引和连接池 |
| 参数化 | Provider 能力有差异；把值拼入动态 SQL 有转义和注入风险；`OPENQUERY` 查询文本本身是字符串常量 | `MySqlParameter` 明确类型和值，和第 18、19 章一致 |
| 事务 | SQL Server 本地事务不自动变成 MySQL 原子事务 | 两个本地事务彼此独立，不能保证跨库原子提交 |
| 排错 | 查页面、SQL Server、Provider、账号映射、SQL Server 到 MySQL 网络和 MySQL 日志 | 查页面、驱动、IIS 到 MySQL 网络和 MySQL 日志，路径较短 |
| 权限 | 远端账号映射集中在 SQL Server；共享映射可能扩大权限 | 网站使用独立 MySQL 账号，可按 IIS IP 与库权限控制 |
| 部署 | SQL Server 主机维护匹配位数的 Provider/ODBC 驱动和链接配置 | 网站发布 MySql.Data 及依赖，IIS 能访问 3306 |

选择时先确认链接服务器是否由 DBA 支持。页面直接读写 MySQL 时优先 C# 直连；只在既有 SQL Server 存储过程中顺带读取少量 MySQL 数据时，可以评估链接服务器。涉及跨库写入时，先设计失败恢复，不以路径选择代替一致性设计。

## 操作步骤

### 36.4 识别已有的 `EXECUTE (...) AT inputiv`

⚠ 以下是已有系统中常见的调用形态，写作环境未实机验证。`inputiv` 是示例链接服务器名，不保证你的服务器存在。

```sql
EXECUTE ('SELECT invoice_id, invoice_no
          FROM invoice_demo.input_invoice
          WHERE apply_status = 0
          ORDER BY invoice_id
          LIMIT 10') AT inputiv;
```

这里的字符串会交给远端 Provider。表名、分页语法和函数按远端 MySQL 语法写。有些 Provider 支持 `?` 占位并在 `AT` 后传值：

```sql
DECLARE @status int = 0;
EXECUTE ('SELECT invoice_id, invoice_no
          FROM invoice_demo.input_invoice
          WHERE apply_status = ?
          ORDER BY invoice_id
          LIMIT 10', @status) AT inputiv;
```

⚠ 是否可用、参数类型怎样映射，取决于 Provider。必须在目标 SQL Server 和目标驱动上验证。

下面是错误示例：

```sql
-- 不要把页面输入直接拼进远端 SQL。
SET @sql = 'SELECT * FROM invoice_demo.input_invoice '
         + 'WHERE seller_name = ''' + @sellerName + '''';
EXECUTE (@sql) AT inputiv;
```

输入含单引号时文本会断裂，还可能形成 SQL 注入。即使使用 `REPLACE` 处理单引号，也容易遗漏反斜杠、字符集、数字、日期和结构片段的边界。优先使用经目标 Provider 实测的参数机制。表名、列名或排序方向不能当普通值参数传入，只能从程序写死的白名单选择。

### 36.5 识别 `OPENQUERY`

```sql
SELECT invoice_id, invoice_no, amount
FROM OPENQUERY(inputiv,
  'SELECT invoice_id, invoice_no, amount
   FROM invoice_demo.input_invoice
   WHERE apply_status = 0
   ORDER BY invoice_id
   LIMIT 10');
```

⚠ 未实机验证。远端查询边界较直观，但查询文本是字面量，不能直接把 T-SQL 变量放进内部。为了动态条件再拼完整 `OPENQUERY` 字符串，会出现多层引号转义，审查难度和注入风险都上升。

本书不把 `OPENQUERY` 描述成总是更快。实际性能取决于返回行数、谓词下推、Provider、网络和两端计划。应记录参数、行数、两端耗时与执行计划后判断。

### 36.6 为两个数据库分别准备连接字符串

真实密码应按第 12、35 章放进私密配置。示例 SQL Server 使用集成身份。

```xml
<!-- code/ch36/Ch36MergeDemo/App.config -->
<configuration>
  <connectionStrings>
    <!-- 要改：SQL Server 地址、库、账号和密码；优先使用受控私密配置。 -->
    <add name="HrSqlServer"
         providerName="System.Data.SqlClient"
         connectionString="Server=sqlserver.example.local;Database=HrDemo;Integrated Security=true;" />
    <!-- 要改：MySQL 地址和生产私密账号；不要提交真实密码。 -->
    <add name="InvoiceMySql"
         providerName="MySql.Data.MySqlClient"
         connectionString="Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;SslMode=Preferred;" />
  </connectionStrings>
</configuration>
```

两个名称必须不同。读取时先检查配置项是否为 `null`，生产代码不要把完整连接字符串写进日志。

### 36.7 分别查询再按账号合并

下面是完整最简控制台程序。实际 WebForm 可在首次请求或按钮事件中调用同样的三个方法，再把返回的 `DataTable` 绑定到 GridView。

```csharp
// code/ch36/Ch36MergeDemo/Program.cs
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using MySql.Data.MySqlClient;

namespace Ch36MergeDemo
{
    internal sealed class Employee
    {
        public string Account { get; set; }
        public string DisplayName { get; set; }
        public string Department { get; set; }
    }

    internal sealed class InvoiceSummary
    {
        public string Account { get; set; }
        public long InvoiceCount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    internal static class Program
    {
        private static void Main()
        {
            // SQL Server 环境无法在写作环境实测。这里用固定员工代替，
            // 实际 WebForm 页面应改为：LoadEmployees(sqlServerConnectionString)。
            List<Employee> employees = new List<Employee>
            {
                new Employee { Account = "zhangsan", DisplayName = "张三", Department = "财务部" },
                new Employee { Account = "lisi", DisplayName = "李四", Department = "销售部" },
                new Employee { Account = "wangwu", DisplayName = "王五", Department = "采购部" }
            };

            string mySqlConnectionString = ConfigurationManager
                .ConnectionStrings["InvoiceMySql"].ConnectionString;
            List<InvoiceSummary> summaries = LoadInvoiceSummaries(mySqlConnectionString);
            DataTable result = MergeByAccount(employees, summaries);

            foreach (DataRow row in result.Rows)
            {
                Console.WriteLine("{0} | {1} | {2} | {3} | {4:F2}",
                    row["Account"], row["DisplayName"], row["Department"],
                    row["InvoiceCount"], row["TotalAmount"]);
            }
        }

        // 要改：把 Employee 表名、列名和在职条件改成公司的实际结构。
        internal static List<Employee> LoadEmployees(string connectionString)
        {
            const string sql = @"
SELECT account, display_name, department
FROM dbo.Employee
WHERE is_active = @isActive
ORDER BY account;";

            List<Employee> result = new List<Employee>();
            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@isActive", SqlDbType.Bit).Value = true;
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    int accountOrdinal = reader.GetOrdinal("account");
                    int nameOrdinal = reader.GetOrdinal("display_name");
                    int departmentOrdinal = reader.GetOrdinal("department");
                    while (reader.Read())
                    {
                        result.Add(new Employee
                        {
                            Account = reader.GetString(accountOrdinal),
                            DisplayName = reader.GetString(nameOrdinal),
                            Department = reader.IsDBNull(departmentOrdinal)
                                ? "" : reader.GetString(departmentOrdinal)
                        });
                    }
                }
            }
            return result;
        }

        // 要改：若页面只显示一个员工，增加 submit_by=@account 条件和参数。
        internal static List<InvoiceSummary> LoadInvoiceSummaries(string connectionString)
        {
            const string sql = @"
SELECT submit_by,
       COUNT(*) AS invoice_count,
       COALESCE(SUM(amount), 0) AS total_amount
FROM input_invoice
WHERE apply_status = @status
GROUP BY submit_by
ORDER BY submit_by;";

            List<InvoiceSummary> result = new List<InvoiceSummary>();
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@status", MySqlDbType.Byte).Value = 0;
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    int accountOrdinal = reader.GetOrdinal("submit_by");
                    int countOrdinal = reader.GetOrdinal("invoice_count");
                    int amountOrdinal = reader.GetOrdinal("total_amount");
                    while (reader.Read())
                    {
                        result.Add(new InvoiceSummary
                        {
                            Account = reader.GetString(accountOrdinal),
                            InvoiceCount = reader.GetInt64(countOrdinal),
                            TotalAmount = reader.GetDecimal(amountOrdinal)
                        });
                    }
                }
            }
            return result;
        }

        internal static DataTable MergeByAccount(
            IList<Employee> employees, IList<InvoiceSummary> summaries)
        {
            Dictionary<string, InvoiceSummary> byAccount =
                new Dictionary<string, InvoiceSummary>(StringComparer.OrdinalIgnoreCase);
            foreach (InvoiceSummary summary in summaries)
            {
                byAccount[summary.Account] = summary;
            }

            DataTable table = new DataTable();
            table.Columns.Add("Account", typeof(string));
            table.Columns.Add("DisplayName", typeof(string));
            table.Columns.Add("Department", typeof(string));
            table.Columns.Add("InvoiceCount", typeof(long));
            table.Columns.Add("TotalAmount", typeof(decimal));

            foreach (Employee employee in employees)
            {
                InvoiceSummary summary;
                bool found = byAccount.TryGetValue(employee.Account, out summary);
                table.Rows.Add(
                    employee.Account,
                    employee.DisplayName,
                    employee.Department,
                    found ? summary.InvoiceCount : 0L,
                    found ? summary.TotalAmount : 0m);
            }
            return table;
        }
    }
}
```

需要按项目修改的位置：

1. `LoadEmployees` 的表名、列名、在职条件与 SQL Server 连接字符串。
2. `LoadInvoiceSummaries` 的状态、账号权限条件和页面筛选条件。
3. `MergeByAccount` 的账号比较规则，以及是否显示“有发票但员工表不存在”的账号。
4. `Main` 中的固定员工仅用于测试；实际页面改为调用 `LoadEmployees`。

员工查询使用 `SqlParameter`，发票查询使用 `MySqlParameter`。两个查询都先在数据库端筛选，不把用户输入拼入 SQL。

### 36.8 运行 MySQL 与合并探针

写作环境的初始数据中，zhangsan 有 7 张未使用发票，金额 1870.40；lisi 有 2 张，金额 1272.00；固定员工 wangwu 没有发票。实测输出：

```text
zhangsan | 张三 | 财务部 | 7 | 1870.40
lisi | 李四 | 销售部 | 2 | 1272.00
wangwu | 王五 | 采购部 | 0 | 0.00
```

`wangwu` 保留且显示零，证明合并以员工为左表。若业务要显示 MySQL 中有发票但员工表已删除的账号，需要明确另一个语义，不能悄悄加入。

### 36.9 在 WebForm 中调用

```csharp
protected void Page_Load(object sender, EventArgs e)
{
    if (IsPostBack) return;

    string sqlServerCs = ConfigurationManager
        .ConnectionStrings["HrSqlServer"].ConnectionString;
    string mySqlCs = ConfigurationManager
        .ConnectionStrings["InvoiceMySql"].ConnectionString;

    List<Employee> employees = Program.LoadEmployees(sqlServerCs);
    List<InvoiceSummary> invoices = Program.LoadInvoiceSummaries(mySqlCs);
    gvResult.DataSource = Program.MergeByAccount(employees, invoices);
    gvResult.DataBind();
}
```

若把代码放入 Web Application，应把 `Program` 和方法改成项目内可访问的服务类。页面继续沿用第 32、34 章的身份约束、异常提示和日志。不要因其中一边失败就静默显示零，这会把“查询失败”误报成“没有数据”。

### 36.10 逐层验证

1. 单独运行员工查询，确认账号无重复、大小写与空格规则明确。⚠ SQL Server 环境需自行实测。
2. 单独运行 MySQL 汇总，确认权限条件、数量和金额。
3. 对双方都有的账号、只有员工的账号验证合并。
4. 故意改错 MySQL 地址，确认页面显示关联编号而不是零条。
5. 记录两次查询各自耗时，不只记录总页面时间。

若使用链接服务器，还要验证页面到 SQL Server、SQL Server 到 MySQL、远端账号映射和 Provider 日志。链接服务器失败时，只测试 IIS 到 MySQL 不能代表实际路径。

### 36.11 故意改错：账号键不一致

把固定员工 `zhangsan` 临时改成 `zhangsan `（末尾多一个空格）。程序会把它视为不同键，显示 0 张。这说明合并键必须由业务数据约束保证。

不要直接在合并处无条件 `Trim()` 掩盖数据质量问题。若规则确认账号不允许首尾空格，应在录入、同步和数据库约束处统一处理，并记录清洗结果。

## ⚠ 常见问题

### 链接服务器查询能运行，但页面很慢

**现象**：SQL Server 能查到 MySQL 数据，页面却等待很久，返回行数也很大。

**原因**：查询多经过一跳，筛选可能没有在远端执行，或写法让 MySQL 无法使用合适索引。

**处理步骤**：记录参数和返回行数；查看 SQL Server 实际计划与远端查询；在 MySQL 用 EXPLAIN 和慢日志核实；比较 C# 直连的同等查询。

**怎样算处理好**：筛选在预期位置执行，返回行数受控，测试环境耗时满足页面目标。

**怎样预防**：上线前用真实数量级测试，不凭调用形式判断性能。

### 动态 SQL 中的姓名含单引号时报错

**现象**：普通姓名能查，输入含 `'` 时出现语法错误或结果异常。

**原因**：值被拼进一层或多层动态 SQL，引号没有在正确层级转义，并可能形成注入入口。

**处理步骤**：停止直接拼值；确认 Provider 是否支持参数；结构从固定白名单选择；增加带单引号的测试。

**怎样算处理好**：输入只作为参数值传递，含引号和中文的值正确匹配，恶意输入不能改变结构。

**怎样预防**：代码审查禁止页面输入进入远端 SQL 字符串拼接。

### 两边各自提交后数据不一致

**现象**：SQL Server 更新成功，MySQL 更新失败，或顺序相反，业务状态只完成一半。

**原因**：两个普通连接各自使用本地事务，没有共同原子提交能力。

**处理步骤**：停止把两个 Commit 当原子事务；确认已提交的一边；按设计执行幂等补偿；保留两边证据；确定长期一致性方案。

**怎样算处理好**：失败路径可识别、可重试或可补偿，并有业务验收。

**怎样预防**：跨库写入前定义一致性和恢复流程；本章页面只做两边读取与内存合并。

### 合并后某员工数量变成零

**现象**：MySQL 单独查询有数据，合并表中员工数量却是零。

**原因**：账号在两边的大小写、空格、域前缀或历史别名不同。

**处理步骤**：分别输出受控账号键；确认标准；检查双方唯一性；按确认规则清洗测试数据并重跑。

**怎样算处理好**：双方账号键一一对应，三类匹配案例结果符合定义。

**怎样预防**：把账号作为受治理的业务键，不在页面临时发明转换规则。

## 🎯 动手练习

**练习 1**：给固定员工增加 `zhaoliu`，不改 MySQL 数据，然后运行程序。

验收标准：zhaoliu 保留，数量为 0、金额为 0.00；zhangsan 和 lisi 的实测值不变。

**练习 2**：给 MySQL 查询增加 `submit_by=@account`，只查 zhangsan，并保留明确参数类型。

验收标准：MySQL 只返回一条汇总；代码中没有字符串拼账号。

## 📌 一句话总结

页面直接用 MySqlConnection 访问 MySQL 通常路径更清楚；链接服务器适合受控的既有间接调用，但两条路都不会自动提供 SQL Server 与 MySQL 的跨库原子事务。

## 和 SqlClient 的对照

| 项 | SQL Server（SqlClient） | MySQL（MySql.Data） | 要注意什么 |
|---|---|---|---|
| 连接对象 | `SqlConnection` | `MySqlConnection` | 是两个独立连接与连接池 |
| 参数 | `SqlParameter` / `SqlDbType` | `MySqlParameter` / `MySqlDbType` | 各自明确类型，不拼用户值 |
| 本地事务 | `SqlTransaction` | `MySqlTransaction` | 只能控制各自连接 |
| 合并 | 查询后得到员工列表 | 查询后得到发票汇总 | 在 C# 按稳定业务键合并 |
| 异常 | `SqlException.Number` | `MySqlException.Number` | 分开记录来源和关联编号 |

## 下一章

下一章排查连接数问题，区分 MySQL 服务器达到 `max_connections` 与网站自己的连接池被借完。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

**练习 1**

在固定员工列表增加：

```csharp
new Employee { Account = "zhaoliu", DisplayName = "赵六", Department = "法务部" }
```

运行后 zhaoliu 应为 `0 | 0.00`。这验证左合并语义，不需要向数据库插入测试数据。

**练习 2**

在 WHERE 中追加 `AND submit_by = @account`，并加入：

```csharp
cmd.Parameters.Add("@account", MySqlDbType.VarChar, 30).Value = "zhangsan";
```

运行前确认 SQL 文本仍是固定片段，账号只出现在参数值中。返回汇总只有 zhangsan。
