# 附录 E 常用代码模板

> 这些模板使用 MySql.Data 26.10.0、.NET Framework 4.8、C# 7.3。代码落在 `code/appendix-e/`，控制台模板已连接 MySQL 8.4.13 运行，WebForm 模板已按 net48 编译。

## 使用前先改什么

每段代码都能复制，但不能不看注释直接投产。至少修改：

- 连接字符串名称、服务器和私密账号。
- 表名、列名、固定权限条件和登录账号来源。
- 字符串长度、DECIMAL Precision/Scale 和业务校验。
- 页面错误提示、日志目录和日志保留策略。
- 存储过程定义与授权。

所有模板遵守同一边界：用户值只进参数；Connection、Command、Reader、Transaction 及时 Dispose；日志不记录密码和完整连接字符串。

## E.1 完整模板类

下面一个类包含查单值、DataTable 列表、Reader、动态多条件、分页、新增取 ID、事务和存储过程。每个 public 方法都能单独复制，依赖的模型和私有辅助方法也在同一文件中。

```csharp
// code/appendix-e/AppendixETemplates/InvoiceTemplates.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using MySql.Data.MySqlClient;

namespace AppendixETemplates
{
    public sealed class InvoiceRow
    {
        public int InvoiceId { get; set; }
        public string InvoiceNo { get; set; }
        public DateTime InvoiceDate { get; set; }
        public decimal Amount { get; set; }
        public string SellerName { get; set; }
    }

    public sealed class InvoicePageResult
    {
        public long TotalCount { get; set; }
        public DataTable Rows { get; set; }
    }

    public static class InvoiceTemplates
    {
        // 要改：固定权限条件、状态值和返回类型。
        public static long CountUnused(string connectionString, string submitBy)
        {
            const string sql = @"
SELECT COUNT(*)
FROM input_invoice
WHERE submit_by=@submitBy AND apply_status=@status;";
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
                cmd.Parameters.Add("@status", MySqlDbType.Byte).Value = 0;
                conn.Open();
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }

        // 要改：SELECT 列和固定权限条件。适合直接绑定 GridView。
        public static DataTable LoadList(string connectionString, string submitBy)
        {
            const string sql = @"
SELECT invoice_id, invoice_no, invoice_date, amount, seller_name
FROM input_invoice
WHERE submit_by=@submitBy AND apply_status=@status
ORDER BY invoice_date DESC, invoice_id DESC;";
            DataTable table = new DataTable();
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
                cmd.Parameters.Add("@status", MySqlDbType.Byte).Value = 0;
                adapter.Fill(table);
            }
            return table;
        }

        // 要改：模型字段和 SELECT 列。适合逐行转换成业务对象。
        public static List<InvoiceRow> ReadRows(string connectionString, string submitBy)
        {
            const string sql = @"
SELECT invoice_id, invoice_no, invoice_date, amount, seller_name
FROM input_invoice
WHERE submit_by=@submitBy AND apply_status=@status
ORDER BY invoice_id;";
            List<InvoiceRow> result = new List<InvoiceRow>();
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
                cmd.Parameters.Add("@status", MySqlDbType.Byte).Value = 0;
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    int id = reader.GetOrdinal("invoice_id");
                    int no = reader.GetOrdinal("invoice_no");
                    int date = reader.GetOrdinal("invoice_date");
                    int amount = reader.GetOrdinal("amount");
                    int seller = reader.GetOrdinal("seller_name");
                    while (reader.Read())
                    {
                        result.Add(new InvoiceRow
                        {
                            InvoiceId = reader.GetInt32(id),
                            InvoiceNo = reader.GetString(no),
                            InvoiceDate = reader.GetDateTime(date),
                            Amount = reader.GetDecimal(amount),
                            SellerName = reader.GetString(seller)
                        });
                    }
                }
            }
            return result;
        }

        // 要改：可选条件和 LIKE 语义；只追加程序写死的 SQL 片段。
        public static DataTable Search(
            string connectionString, string submitBy, string sellerKeyword,
            DateTime? fromDate, DateTime? toDate)
        {
            StringBuilder sql = new StringBuilder(@"
SELECT invoice_id, invoice_no, invoice_date, amount, seller_name
FROM input_invoice
WHERE submit_by=@submitBy AND apply_status=@status");
            DataTable table = new DataTable();
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand())
            {
                cmd.Connection = conn;
                cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
                cmd.Parameters.Add("@status", MySqlDbType.Byte).Value = 0;
                if (!string.IsNullOrWhiteSpace(sellerKeyword))
                {
                    sql.Append(" AND seller_name LIKE @seller");
                    cmd.Parameters.Add("@seller", MySqlDbType.VarChar, 102).Value =
                        "%" + sellerKeyword.Trim() + "%";
                }
                if (fromDate.HasValue)
                {
                    sql.Append(" AND invoice_date >= @fromDate");
                    cmd.Parameters.Add("@fromDate", MySqlDbType.Date).Value = fromDate.Value.Date;
                }
                if (toDate.HasValue)
                {
                    sql.Append(" AND invoice_date < @toExclusive");
                    cmd.Parameters.Add("@toExclusive", MySqlDbType.Date).Value =
                        toDate.Value.Date.AddDays(1);
                }
                sql.Append(" ORDER BY invoice_date DESC, invoice_id DESC;");
                cmd.CommandText = sql.ToString();
                using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
                    adapter.Fill(table);
            }
            return table;
        }

        // 要改：WHERE 必须在 COUNT 和明细中保持一致；pageSize 设置业务上限。
        public static InvoicePageResult LoadPage(
            string connectionString, string submitBy, int pageNumber, int pageSize)
        {
            if (pageNumber < 1) throw new ArgumentOutOfRangeException("pageNumber");
            if (pageSize < 1 || pageSize > 100) throw new ArgumentOutOfRangeException("pageSize");
            int offset = checked((pageNumber - 1) * pageSize);
            const string where = " submit_by=@submitBy AND apply_status=@status ";
            DataTable rows = new DataTable();
            long total;
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                using (MySqlCommand count = new MySqlCommand(
                    "SELECT COUNT(*) FROM input_invoice WHERE" + where + ";", conn))
                {
                    AddListParameters(count, submitBy);
                    total = Convert.ToInt64(count.ExecuteScalar());
                }
                using (MySqlCommand page = new MySqlCommand(@"
SELECT invoice_id, invoice_no, invoice_date, amount, seller_name
FROM input_invoice
WHERE" + where + @"
ORDER BY invoice_date DESC, invoice_id DESC
LIMIT @pageSize OFFSET @offset;", conn))
                using (MySqlDataAdapter adapter = new MySqlDataAdapter(page))
                {
                    AddListParameters(page, submitBy);
                    page.Parameters.Add("@pageSize", MySqlDbType.Int32).Value = pageSize;
                    page.Parameters.Add("@offset", MySqlDbType.Int32).Value = offset;
                    adapter.Fill(rows);
                }
            }
            return new InvoicePageResult { TotalCount = total, Rows = rows };
        }

        // 要改：输入验证应在调用前完成；数据库唯一键仍保留。
        public static long InsertInvoice(
            string connectionString, string invoiceNo, DateTime invoiceDate,
            decimal amount, string sellerName, string folderName, string submitBy)
        {
            const string sql = @"
INSERT INTO input_invoice
(invoice_no, invoice_date, amount, seller_name, folder_name, submit_by, apply_status)
VALUES(@no, @date, @amount, @seller, @folder, @submitBy, 0);";
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@no", MySqlDbType.VarChar, 20).Value = invoiceNo;
                cmd.Parameters.Add("@date", MySqlDbType.Date).Value = invoiceDate.Date;
                MySqlParameter amountParameter = cmd.Parameters.Add("@amount", MySqlDbType.Decimal);
                amountParameter.Precision = 12;
                amountParameter.Scale = 2;
                amountParameter.Value = amount;
                cmd.Parameters.Add("@seller", MySqlDbType.VarChar, 100).Value = sellerName;
                cmd.Parameters.Add("@folder", MySqlDbType.VarChar, 50).Value =
                    string.IsNullOrWhiteSpace(folderName) ? (object)DBNull.Value : folderName;
                cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
                conn.Open();
                cmd.ExecuteNonQuery();
                return cmd.LastInsertedId;
            }
        }

        // 要改：purpose 的业务校验；所有命令必须绑定同一个 conn 和 tx。
        public static void MarkUsed(
            string connectionString, int invoiceId, string submitBy, string purpose)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                using (MySqlTransaction tx = conn.BeginTransaction())
                {
                    try
                    {
                        using (MySqlCommand update = new MySqlCommand(@"
UPDATE input_invoice SET apply_status=1
WHERE invoice_id=@id AND submit_by=@submitBy AND apply_status=0;", conn, tx))
                        {
                            update.Parameters.Add("@id", MySqlDbType.Int32).Value = invoiceId;
                            update.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
                            if (update.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("发票不存在、无权操作或已使用");
                        }
                        using (MySqlCommand log = new MySqlCommand(@"
INSERT INTO invoice_use_log(invoice_id, used_by, purpose)
VALUES(@id, @submitBy, @purpose);", conn, tx))
                        {
                            log.Parameters.Add("@id", MySqlDbType.Int32).Value = invoiceId;
                            log.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
                            log.Parameters.Add("@purpose", MySqlDbType.VarChar, 100).Value = purpose;
                            log.ExecuteNonQuery();
                        }
                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        // 要改：过程名、参数定义和返回列必须与数据库脚本一致。
        public static DataTable CallInvoiceProcedure(
            string connectionString, string submitBy, byte status, string folderName)
        {
            DataTable table = new DataTable();
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand("get_input_invoice_info", conn))
            using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("p_submit_by", MySqlDbType.VarChar, 30).Value = submitBy;
                cmd.Parameters.Add("p_apply_status", MySqlDbType.Byte).Value = status;
                cmd.Parameters.Add("p_folder_name", MySqlDbType.VarChar, 50).Value =
                    string.IsNullOrWhiteSpace(folderName) ? (object)DBNull.Value : folderName;
                adapter.Fill(table);
            }
            return table;
        }

        private static void AddListParameters(MySqlCommand cmd, string submitBy)
        {
            cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
            cmd.Parameters.Add("@status", MySqlDbType.Byte).Value = 0;
        }
    }
}
```

### 查单值：`CountUnused`

要改：固定权限条件 `submit_by`、状态值和返回类型。COUNT 在本书实测为 Int64，因此方法返回 `long`。

调用：

```csharp
long count = InvoiceTemplates.CountUnused(connectionString, "zhangsan");
```

不要把账号从 QueryString 直接传入。WebForm 应从已验证身份取得账号，并在身份为空时停止查询。

### 列表 DataTable：`LoadList`

要改：SELECT 列与 WHERE 权限条件。该模板适合直接绑定 GridView：

```csharp
gvInvoices.DataSource = InvoiceTemplates.LoadList(connectionString, submitBy);
gvInvoices.DataBind();
```

DataAdapter 会在连接原为 Closed 时临时打开并恢复 Closed。大结果集先加分页，不把整表读入内存。

### Reader：`ReadRows`

要改：`InvoiceRow` 模型和列读取。模板用列名取得 ordinal，再用类型化方法读取。若增加可空列，先调用 `IsDBNull`。

```csharp
List<InvoiceRow> rows = InvoiceTemplates.ReadRows(connectionString, submitBy);
foreach (InvoiceRow row in rows)
    Console.WriteLine("{0}: {1:F2}", row.InvoiceNo, row.Amount);
```

Reader 在 using 结束前占用连接。不要在循环中使用同一连接执行另一条命令。

### 多条件：`Search`

要改：可选字段和 LIKE 产品语义。模板只把程序写死的 SQL 片段追加到 StringBuilder，用户值仍通过参数传入。

```csharp
DataTable found = InvoiceTemplates.Search(
    connectionString,
    submitBy,
    "得力",
    new DateTime(2026, 1, 1),
    new DateTime(2026, 12, 31));
```

当前 LIKE 允许输入中的 `%` 和 `_` 作为通配符。若产品要求字面搜索，应按第 19 章统一转义。结束日转换成次日排他上界，包含结束日期当天。

### 分页：`LoadPage`

要改：WHERE、排序和 pageSize 上限。COUNT 和明细必须使用相同筛选条件。

```csharp
InvoicePageResult page = InvoiceTemplates.LoadPage(
    connectionString, submitBy, pageNumber: 1, pageSize: 20);
long total = page.TotalCount;
DataTable currentRows = page.Rows;
```

排序同时使用 `invoice_date DESC, invoice_id DESC`，主键打破日期并列。深 OFFSET 的性能边界见第 20 章。

### 新增并取 ID：`InsertInvoice`

要改：调用前的服务端验证、列和唯一性处理。

```csharp
long invoiceId = InvoiceTemplates.InsertInvoice(
    connectionString,
    "AE202612200001",
    new DateTime(2026, 12, 20),
    123.45m,
    "示例销售方",
    null,
    submitBy);
```

`LastInsertedId` 属于刚执行 INSERT 的 Command，不用 `MAX(invoice_id)`。捕获 MySqlException 1062 时给用户“发票号已存在”等固定提示，详细信息只进服务端日志。

### 事务：`MarkUsed`

要改：purpose 校验和业务并发条件。UPDATE 用 `apply_status=0` 防止重复标记，影响行数不是 1 时整笔回滚。

```csharp
InvoiceTemplates.MarkUsed(
    connectionString, checked((int)invoiceId), submitBy, "报销单 BX2026120001");
```

两条命令绑定同一个 Connection 和 Transaction。不要在事务中等待用户输入或调用外部接口。空的 Rollback catch 只用于保留原异常，生产日志可以另记回滚失败。

### 存储过程：`CallInvoiceProcedure`

要改：过程名、参数和返回列。查“全部票夹”传 `DBNull.Value`，方法已经把空 folderName 转换成数据库 NULL。

```csharp
DataTable procedureRows = InvoiceTemplates.CallInvoiceProcedure(
    connectionString, submitBy, 0, null);
```

数据库准备脚本如下：

```sql
-- code/appendix-e/setup-procedure.sql
USE invoice_demo;
DROP PROCEDURE IF EXISTS get_input_invoice_info;
DELIMITER $$
CREATE PROCEDURE get_input_invoice_info(
  IN p_submit_by VARCHAR(30),
  IN p_apply_status TINYINT,
  IN p_folder_name VARCHAR(50)
)
BEGIN
  SELECT invoice_id, invoice_no, invoice_date, amount, seller_name,
         folder_name, submit_by, apply_status
  FROM input_invoice
  WHERE submit_by = p_submit_by
    AND apply_status = p_apply_status
    AND (p_folder_name IS NULL OR folder_name = p_folder_name)
  ORDER BY invoice_date DESC, invoice_id DESC;
END$$
DELIMITER ;
GRANT EXECUTE ON PROCEDURE invoice_demo.get_input_invoice_info
  TO 'app_invoice'@'%';
```

生产授权要按真实 Host，不要照抄练习环境 `%`。本书部署章节使用精确 IIS IP。

## E.2 配置模板

```xml
<!-- code/appendix-e/AppendixETemplates/App.config -->
<configuration>
  <connectionStrings>
    <!-- 要改：地址、账号和私密密码。 -->
    <add name="InvoiceMySql"
         providerName="MySql.Data.MySqlClient"
         connectionString="Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;SslMode=Preferred;" />
  </connectionStrings>
</configuration>
```

真实项目使用第 12、35 章的 `configSource` 私密文件，仓库只提交 `.example`。`SslMode=Preferred` 是练习环境设置；生产按 TLS 策略改成 Required 或校验证书的模式。

## E.3 可运行验收程序

下面程序依次运行所有数据库模板。它生成唯一的 AE 测试发票，事务标记后验证状态与日志，最后在 finally 清理。不要把测试探针直接放进网站启动代码。

```csharp
// code/appendix-e/AppendixETemplates/Program.cs
using System;
using System.Configuration;
using System.Data;
using MySql.Data.MySqlClient;

namespace AppendixETemplates
{
    internal static class Program
    {
        private static void Main()
        {
            string cs = ConfigurationManager.ConnectionStrings["InvoiceMySql"].ConnectionString;
            Console.WriteLine("查单值: {0}", InvoiceTemplates.CountUnused(cs, "zhangsan"));
            Console.WriteLine("DataTable: {0}", InvoiceTemplates.LoadList(cs, "zhangsan").Rows.Count);
            Console.WriteLine("Reader: {0}", InvoiceTemplates.ReadRows(cs, "zhangsan").Count);
            Console.WriteLine("多条件: {0}", InvoiceTemplates.Search(
                cs, "zhangsan", "得力", new DateTime(2026, 1, 1), new DateTime(2026, 12, 31)).Rows.Count);
            InvoicePageResult page = InvoiceTemplates.LoadPage(cs, "zhangsan", 1, 3);
            Console.WriteLine("分页: total={0}, rows={1}", page.TotalCount, page.Rows.Rows.Count);

            string no = "AE" + DateTime.UtcNow.ToString("MMddHHmmssfff");
            long id = 0;
            try
            {
                id = InvoiceTemplates.InsertInvoice(cs, no, new DateTime(2026, 12, 20),
                    12.34m, "附录测试销售方", null, "zhangsan");
                Console.WriteLine("新增 ID: {0}", id);
                InvoiceTemplates.MarkUsed(cs, checked((int)id), "zhangsan", "附录 E 事务测试");
                Console.WriteLine("事务: status={0}, log={1}",
                    Scalar(cs, "SELECT apply_status FROM input_invoice WHERE invoice_id=@id", id),
                    Scalar(cs, "SELECT COUNT(*) FROM invoice_use_log WHERE invoice_id=@id", id));
                DataTable procedure = InvoiceTemplates.CallInvoiceProcedure(
                    cs, "zhangsan", 0, null);
                Console.WriteLine("存储过程: {0}", procedure.Rows.Count);
            }
            finally
            {
                if (id != 0) Cleanup(cs, id);
            }
        }

        private static long Scalar(string cs, string sql, long id)
        {
            using (MySqlConnection conn = new MySqlConnection(cs))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@id", MySqlDbType.Int32).Value = id;
                conn.Open();
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }

        private static void Cleanup(string cs, long id)
        {
            using (MySqlConnection conn = new MySqlConnection(cs))
            {
                conn.Open();
                using (MySqlCommand log = new MySqlCommand(
                    "DELETE FROM invoice_use_log WHERE invoice_id=@id", conn))
                {
                    log.Parameters.Add("@id", MySqlDbType.Int32).Value = id;
                    log.ExecuteNonQuery();
                }
                using (MySqlCommand invoice = new MySqlCommand(
                    "DELETE FROM input_invoice WHERE invoice_id=@id", conn))
                {
                    invoice.Parameters.Add("@id", MySqlDbType.Int32).Value = id;
                    invoice.ExecuteNonQuery();
                }
            }
        }
    }
}
```

MySQL 8.4.13 实测输出：

```text
查单值: 7
DataTable: 7
Reader: 7
多条件: 2
分页: total=7, rows=3
新增 ID: 18
事务: status=1, log=1
存储过程: 7
```

自增 ID 每次运行不同。finally 清理测试发票和使用日志；基础数据仍是 zhangsan 7 张未使用。

## E.4 WebForm try/catch 和日志

页面只向用户显示固定文字与关联编号。服务端日志记录异常类型上下文、Number 和受限长度的 Message，不记录连接字符串和 SQL 参数。

### 日志类

```csharp
// code/appendix-e/WebForm/ErrorLogger.cs
using System;
using System.IO;
using System.Text;
using MySql.Data.MySqlClient;

namespace AppendixEWebForm
{
    public static class ErrorLogger
    {
        private static readonly object SyncRoot = new object();
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static void WriteMySql(string directory, string page,
            string correlationId, MySqlException exception)
        {
            if (exception == null) throw new ArgumentNullException("exception");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory,
                "mysql-errors-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
            string line = string.Format(
                "Time={0:o}\tPage={1}\tCorrelationId={2}\tNumber={3}\tMessage={4}",
                DateTimeOffset.Now, OneLine(page, 200), OneLine(correlationId, 64),
                exception.Number, OneLine(exception.Message, 2000));
            lock (SyncRoot)
                File.AppendAllText(path, line + Environment.NewLine, Utf8NoBom);
        }

        private static string OneLine(string value, int maxLength)
        {
            string result = (value ?? "").Replace("\r", "\\r")
                .Replace("\n", "\\n").Replace("\t", "\\t");
            return result.Length <= maxLength
                ? result : result.Substring(0, maxLength) + "…";
        }
    }
}
```

要改：生产日志应接入组织的集中日志、访问控制、保留和告警规则。文件模板用于单机入门。`App_Data/Logs` 只给应用池身份修改权限，浏览器不能下载。

### 页面后台

```csharp
// code/appendix-e/WebForm/SafeInvoices.aspx.cs
using System;
using System.Configuration;
using System.Diagnostics;
using System.Web.UI;
using System.Web.UI.WebControls;
using AppendixETemplates;
using MySql.Data.MySqlClient;

namespace AppendixEWebForm
{
    public partial class SafeInvoices : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;
            LoadInvoices();
        }

        private void LoadInvoices()
        {
            string correlationId = Guid.NewGuid().ToString("N");
            try
            {
                ConnectionStringSettings item =
                    ConfigurationManager.ConnectionStrings["InvoiceMySql"];
                if (item == null)
                    throw new ConfigurationErrorsException("缺少 InvoiceMySql 连接字符串");

                // 要改：从已验证身份取得账号，不从 QueryString/Form 取得。
                string submitBy = GetSubmitBy(User == null ? null : User.Identity.Name);
                if (string.IsNullOrEmpty(submitBy))
                    throw new InvalidOperationException("无法取得已验证账号");

                gvInvoices.DataSource = InvoiceTemplates.LoadList(
                    item.ConnectionString, submitBy);
                gvInvoices.DataBind();
                lblMessage.Text = "";
            }
            catch (MySqlException ex)
            {
                try
                {
                    ErrorLogger.WriteMySql(Server.MapPath("~/App_Data/Logs"),
                        Request.AppRelativeCurrentExecutionFilePath, correlationId, ex);
                }
                catch (Exception logException)
                {
                    System.Diagnostics.Trace.TraceError("MySQL 日志写入失败: {0}", logException);
                }
                lblMessage.Text = "数据库操作失败，请联系管理员。关联编号：" + correlationId;
            }
        }

        private static string GetSubmitBy(string identityName)
        {
            if (string.IsNullOrWhiteSpace(identityName)) return null;
            int slash = identityName.LastIndexOf('\\');
            return (slash >= 0 ? identityName.Substring(slash + 1) : identityName).Trim();
        }
    }

    public partial class SafeInvoices
    {
        protected Label lblMessage;
        protected GridView gvInvoices;
    }
}
```

要改：

- `GetSubmitBy` 要匹配网站现有认证。Forms Authentication 网站不要强改 Windows Authentication。
- 业务验证异常与数据库异常可以分开给固定提示，但不能把堆栈输出到浏览器。
- `ConfigurationErrorsException` 等非数据库异常应由全局错误页和统一日志继续处理。本模板只展示 MySQL catch 的边界。
- 日志失败转 Trace，不能覆盖原始数据库异常。

页面标记：

```aspx
<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="SafeInvoices.aspx.cs" Inherits="AppendixEWebForm.SafeInvoices" %>
<!DOCTYPE html>
<html><head runat="server"><meta charset="utf-8" /><title>发票查询</title></head>
<body><form id="form1" runat="server">
  <asp:Label ID="lblMessage" runat="server" />
  <asp:GridView ID="gvInvoices" runat="server" AutoGenerateColumns="true" />
</form></body></html>
```

生产配置片段：

```xml
<!-- code/appendix-e/WebForm/Web.config.fragment -->
<configuration>
  <connectionStrings configSource="ConnectionStrings.private.config" />
  <system.web>
    <compilation debug="false" targetFramework="4.8" />
    <httpRuntime targetFramework="4.8" />
    <customErrors mode="On" defaultRedirect="~/Error.aspx" />
  </system.web>
</configuration>
```

`customErrors=On` 不会处理 IIS 在 ASP.NET 启动前产生的 500.19。500.19 要看 IIS Error Code、Config Source 和事件日志。

## E.5 编译和实测方法

仓库检查脚本：

```bash
bash tools/check-appendix-e.sh
```

脚本按顺序完成：

1. 用 root 在本地练习库重建并授权存储过程。
2. 复制控制台源码，用 MySql.Data 26.10.0 分别按 net48/C# 7.3 和 net8/C# 7.3 编译。
3. 启动 MySQL，运行所有模板并清理测试数据。
4. 把模板类、ErrorLogger 和 WebForm 页面按 net48/C# 7.3 编译。

验收末行：

```text
WebForm net48 编译通过
```

写作环境不是 IIS，因此 `.aspx` 页面生命周期、身份验证、ACL 和页面显示仍标为 ⚠ 未实机验证；后台 C# 已用 System.Web 引用程序集编译。

## E.6 复制前检查单

| 检查 | 通过标准 |
|---|---|
| 权限条件 | 每条业务查询都有不可省略的当前用户/组织条件 |
| 参数 | 用户值没有字符串拼接；类型、长度、精度明确 |
| NULL | SQL NULL 使用 DBNull.Value；Reader 先 IsDBNull |
| 连接 | 创建即 using；没有 static/Session 连接 |
| Reader | 最小范围 Dispose；不与同连接命令重叠 |
| 分页 | COUNT 与明细 WHERE 一致；排序稳定唯一；pageSize 有上限 |
| 新增 | LastInsertedId；唯一键防重复；1062 有固定提示 |
| 事务 | 全部命令绑定同一 conn/tx；失败回滚；并发条件在 WHERE |
| 存储过程 | 参数名、类型、Direction、NULL 语义与定义一致 |
| 日志 | 浏览器只有关联编号；日志无密码、连接字符串和参数值 |
| 配置 | 私密值不进 Git；发布包包含驱动依赖 |
| 测试 | 正常、空结果、边界、并发和故意错误路径都通过 |
