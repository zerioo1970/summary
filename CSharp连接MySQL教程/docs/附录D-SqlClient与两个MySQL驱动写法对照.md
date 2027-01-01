# 附录 D SqlClient、MySql.Data、MySqlConnector 写法对照

> 示例面向 .NET Framework 4.8、C# 7.3。每个代码块给出完整方法，不用省略号代替资源释放、参数或异常处理。实际项目一次只选一个 MySQL 驱动。

## D.1 命名空间和类型

| 用途 | SqlClient | MySql.Data 26.10.0 | MySqlConnector 3.1.1 |
|---|---|---|---|
| 命名空间 | `System.Data.SqlClient` | `MySql.Data.MySqlClient` | `MySqlConnector` |
| Connection | `SqlConnection` | `MySqlConnection` | `MySqlConnection` |
| Command | `SqlCommand` | `MySqlCommand` | `MySqlCommand` |
| Parameter 类型枚举 | `SqlDbType` | `MySqlDbType` | `MySqlDbType` |
| Reader | `SqlDataReader` | `MySqlDataReader` | `MySqlDataReader` |
| DataAdapter | `SqlDataAdapter` | `MySqlDataAdapter` | `MySqlDataAdapter` |
| Transaction | `SqlTransaction` | `MySqlTransaction` | `MySqlTransaction` |
| Exception | `SqlException` | `MySqlException` | `MySqlException` |

只使用一种 MySQL 驱动时：

```csharp
using MySql.Data.MySqlClient;
```

或：

```csharp
using MySqlConnector;
```

迁移期必须同时引用时，用别名避免 CS0104：

```csharp
using OracleMySqlConnection = MySql.Data.MySqlClient.MySqlConnection;
using CommunityMySqlConnection = MySqlConnector.MySqlConnection;
```

不要在同一业务方法混用两个驱动的 Connection、Command 和 Transaction。

## D.2 打开连接并查一个值

### SqlClient

```csharp
public static int CountEmployees(string connectionString, bool isActive)
{
    const string sql = @"
SELECT COUNT(*)
FROM dbo.Employee
WHERE is_active = @isActive;";

    using (SqlConnection conn = new SqlConnection(connectionString))
    using (SqlCommand cmd = new SqlCommand(sql, conn))
    {
        cmd.Parameters.Add("@isActive", SqlDbType.Bit).Value = isActive;
        conn.Open();
        object value = cmd.ExecuteScalar();
        return Convert.ToInt32(value);
    }
}
```

### MySql.Data

```csharp
public static long CountInvoicesData(string connectionString, string submitBy)
{
    const string sql = @"
SELECT COUNT(*)
FROM input_invoice
WHERE submit_by = @submitBy
  AND apply_status = @status;";

    using (MySql.Data.MySqlClient.MySqlConnection conn =
        new MySql.Data.MySqlClient.MySqlConnection(connectionString))
    using (MySql.Data.MySqlClient.MySqlCommand cmd =
        new MySql.Data.MySqlClient.MySqlCommand(sql, conn))
    {
        cmd.Parameters.Add("@submitBy",
            MySql.Data.MySqlClient.MySqlDbType.VarChar, 30).Value = submitBy;
        cmd.Parameters.Add("@status",
            MySql.Data.MySqlClient.MySqlDbType.Byte).Value = 0;
        conn.Open();
        object value = cmd.ExecuteScalar();
        return Convert.ToInt64(value);
    }
}
```

### MySqlConnector

```csharp
public static long CountInvoicesConnector(string connectionString, string submitBy)
{
    const string sql = @"
SELECT COUNT(*)
FROM input_invoice
WHERE submit_by = @submitBy
  AND apply_status = @status;";

    using (MySqlConnector.MySqlConnection conn =
        new MySqlConnector.MySqlConnection(connectionString))
    using (MySqlConnector.MySqlCommand cmd =
        new MySqlConnector.MySqlCommand(sql, conn))
    {
        cmd.Parameters.Add("@submitBy",
            MySqlConnector.MySqlDbType.VarChar, 30).Value = submitBy;
        cmd.Parameters.Add("@status",
            MySqlConnector.MySqlDbType.Byte).Value = 0;
        conn.Open();
        object value = cmd.ExecuteScalar();
        return Convert.ToInt64(value);
    }
}
```

三个版本都不要直接写 `(int)cmd.ExecuteScalar()`。SQL Server 和 MySQL 的 COUNT 常返回 64 位整数；先看类型再做受检查转换。

## D.3 参数和 SQL NULL

| 项目 | SqlClient | 两个 MySQL 驱动 |
|---|---|---|
| 参数占位符 | `@name` | 教程统一 `@name` |
| 字符串类型 | `SqlDbType.NVarChar` / `VarChar` | `MySqlDbType.VarChar` |
| 金额 | `SqlDbType.Decimal` | `MySqlDbType.Decimal` |
| 日期 | `SqlDbType.DateTime2` / `Date` | `MySqlDbType.DateTime` / `Date` |
| SQL NULL | `DBNull.Value` | `DBNull.Value` |

完整参数方法：

```csharp
public static void AddCommonMySqlParameters(
    MySql.Data.MySqlClient.MySqlCommand cmd,
    string sellerName,
    decimal amount,
    DateTime invoiceDate,
    string remark)
{
    cmd.Parameters.Add("@sellerName",
        MySql.Data.MySqlClient.MySqlDbType.VarChar, 100).Value = sellerName;

    MySql.Data.MySqlClient.MySqlParameter amountParameter =
        cmd.Parameters.Add("@amount",
            MySql.Data.MySqlClient.MySqlDbType.Decimal);
    amountParameter.Precision = 12;
    amountParameter.Scale = 2;
    amountParameter.Value = amount;

    cmd.Parameters.Add("@invoiceDate",
        MySql.Data.MySqlClient.MySqlDbType.Date).Value = invoiceDate.Date;

    cmd.Parameters.Add("@remark",
        MySql.Data.MySqlClient.MySqlDbType.VarChar, 200).Value =
        string.IsNullOrWhiteSpace(remark)
            ? (object)DBNull.Value
            : remark.Trim();
}
```

MySqlConnector 版本只把上例的命名空间前缀改为 `MySqlConnector`；参数的业务类型、长度和 DBNull 规则不变。

## D.4 DataReader 逐行读取

### SqlClient

```csharp
public static List<string> ReadEmployeeAccounts(string connectionString)
{
    const string sql = @"
SELECT account
FROM dbo.Employee
WHERE is_active = @isActive
ORDER BY account;";
    List<string> accounts = new List<string>();

    using (SqlConnection conn = new SqlConnection(connectionString))
    using (SqlCommand cmd = new SqlCommand(sql, conn))
    {
        cmd.Parameters.Add("@isActive", SqlDbType.Bit).Value = true;
        conn.Open();
        using (SqlDataReader reader = cmd.ExecuteReader())
        {
            int accountOrdinal = reader.GetOrdinal("account");
            while (reader.Read())
                accounts.Add(reader.GetString(accountOrdinal));
        }
    }
    return accounts;
}
```

### MySql.Data

```csharp
public static List<string> ReadInvoiceNumbersData(string connectionString)
{
    const string sql = @"
SELECT invoice_no
FROM input_invoice
WHERE apply_status = @status
ORDER BY invoice_id;";
    List<string> numbers = new List<string>();

    using (MySql.Data.MySqlClient.MySqlConnection conn =
        new MySql.Data.MySqlClient.MySqlConnection(connectionString))
    using (MySql.Data.MySqlClient.MySqlCommand cmd =
        new MySql.Data.MySqlClient.MySqlCommand(sql, conn))
    {
        cmd.Parameters.Add("@status",
            MySql.Data.MySqlClient.MySqlDbType.Byte).Value = 0;
        conn.Open();
        using (MySql.Data.MySqlClient.MySqlDataReader reader = cmd.ExecuteReader())
        {
            int numberOrdinal = reader.GetOrdinal("invoice_no");
            while (reader.Read())
                numbers.Add(reader.GetString(numberOrdinal));
        }
    }
    return numbers;
}
```

### MySqlConnector

```csharp
public static List<string> ReadInvoiceNumbersConnector(string connectionString)
{
    const string sql = @"
SELECT invoice_no
FROM input_invoice
WHERE apply_status = @status
ORDER BY invoice_id;";
    List<string> numbers = new List<string>();

    using (MySqlConnector.MySqlConnection conn =
        new MySqlConnector.MySqlConnection(connectionString))
    using (MySqlConnector.MySqlCommand cmd =
        new MySqlConnector.MySqlCommand(sql, conn))
    {
        cmd.Parameters.Add("@status",
            MySqlConnector.MySqlDbType.Byte).Value = 0;
        conn.Open();
        using (MySqlConnector.MySqlDataReader reader = cmd.ExecuteReader())
        {
            int numberOrdinal = reader.GetOrdinal("invoice_no");
            while (reader.Read())
                numbers.Add(reader.GetString(numberOrdinal));
        }
    }
    return numbers;
}
```

可空列在类型化读取前调用 `reader.IsDBNull(ordinal)`。Reader 未 Dispose 时，不在同一连接执行另一命令。

## D.5 DataAdapter 填充 DataTable

### SqlClient

```csharp
public static DataTable LoadEmployees(string connectionString)
{
    const string sql = @"
SELECT account, display_name, department
FROM dbo.Employee
WHERE is_active = @isActive
ORDER BY account;";
    DataTable table = new DataTable();

    using (SqlConnection conn = new SqlConnection(connectionString))
    using (SqlCommand cmd = new SqlCommand(sql, conn))
    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
    {
        cmd.Parameters.Add("@isActive", SqlDbType.Bit).Value = true;
        adapter.Fill(table);
    }
    return table;
}
```

### MySql.Data

```csharp
public static DataTable LoadInvoicesData(string connectionString)
{
    const string sql = @"
SELECT invoice_id, invoice_no, invoice_date, amount
FROM input_invoice
WHERE apply_status = @status
ORDER BY invoice_date DESC, invoice_id DESC;";
    DataTable table = new DataTable();

    using (MySql.Data.MySqlClient.MySqlConnection conn =
        new MySql.Data.MySqlClient.MySqlConnection(connectionString))
    using (MySql.Data.MySqlClient.MySqlCommand cmd =
        new MySql.Data.MySqlClient.MySqlCommand(sql, conn))
    using (MySql.Data.MySqlClient.MySqlDataAdapter adapter =
        new MySql.Data.MySqlClient.MySqlDataAdapter(cmd))
    {
        cmd.Parameters.Add("@status",
            MySql.Data.MySqlClient.MySqlDbType.Byte).Value = 0;
        adapter.Fill(table);
    }
    return table;
}
```

### MySqlConnector

```csharp
public static DataTable LoadInvoicesConnector(string connectionString)
{
    const string sql = @"
SELECT invoice_id, invoice_no, invoice_date, amount
FROM input_invoice
WHERE apply_status = @status
ORDER BY invoice_date DESC, invoice_id DESC;";
    DataTable table = new DataTable();

    using (MySqlConnector.MySqlConnection conn =
        new MySqlConnector.MySqlConnection(connectionString))
    using (MySqlConnector.MySqlCommand cmd =
        new MySqlConnector.MySqlCommand(sql, conn))
    using (MySqlConnector.MySqlDataAdapter adapter =
        new MySqlConnector.MySqlDataAdapter(cmd))
    {
        cmd.Parameters.Add("@status",
            MySqlConnector.MySqlDbType.Byte).Value = 0;
        adapter.Fill(table);
    }
    return table;
}
```

Fill 在传入 Closed 连接时会临时打开并恢复 Closed。不要修改 DataRow 后误以为数据库自动更新。

## D.6 本地事务

### SqlClient

```csharp
public static void TransferSqlServer(
    string connectionString, int fromId, int toId, decimal amount)
{
    using (SqlConnection conn = new SqlConnection(connectionString))
    {
        conn.Open();
        using (SqlTransaction tx = conn.BeginTransaction())
        {
            try
            {
                using (SqlCommand debit = new SqlCommand(
                    "UPDATE dbo.Account SET balance=balance-@amount WHERE account_id=@id;",
                    conn, tx))
                {
                    debit.Parameters.Add("@amount", SqlDbType.Decimal).Value = amount;
                    debit.Parameters.Add("@id", SqlDbType.Int).Value = fromId;
                    if (debit.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException("扣款账号不存在");
                }
                using (SqlCommand credit = new SqlCommand(
                    "UPDATE dbo.Account SET balance=balance+@amount WHERE account_id=@id;",
                    conn, tx))
                {
                    credit.Parameters.Add("@amount", SqlDbType.Decimal).Value = amount;
                    credit.Parameters.Add("@id", SqlDbType.Int).Value = toId;
                    if (credit.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException("入账账号不存在");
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
```

### MySql.Data

```csharp
public static void MarkUsedData(
    string connectionString, int invoiceId, string user, string purpose)
{
    using (MySql.Data.MySqlClient.MySqlConnection conn =
        new MySql.Data.MySqlClient.MySqlConnection(connectionString))
    {
        conn.Open();
        using (MySql.Data.MySqlClient.MySqlTransaction tx = conn.BeginTransaction())
        {
            try
            {
                using (MySql.Data.MySqlClient.MySqlCommand update =
                    new MySql.Data.MySqlClient.MySqlCommand(@"
UPDATE input_invoice
SET apply_status=1
WHERE invoice_id=@id AND submit_by=@user AND apply_status=0;", conn, tx))
                {
                    update.Parameters.Add("@id",
                        MySql.Data.MySqlClient.MySqlDbType.Int32).Value = invoiceId;
                    update.Parameters.Add("@user",
                        MySql.Data.MySqlClient.MySqlDbType.VarChar, 30).Value = user;
                    if (update.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException("发票不存在或已使用");
                }
                using (MySql.Data.MySqlClient.MySqlCommand insert =
                    new MySql.Data.MySqlClient.MySqlCommand(@"
INSERT INTO invoice_use_log(invoice_id, used_by, purpose)
VALUES(@id, @user, @purpose);", conn, tx))
                {
                    insert.Parameters.Add("@id",
                        MySql.Data.MySqlClient.MySqlDbType.Int32).Value = invoiceId;
                    insert.Parameters.Add("@user",
                        MySql.Data.MySqlClient.MySqlDbType.VarChar, 30).Value = user;
                    insert.Parameters.Add("@purpose",
                        MySql.Data.MySqlClient.MySqlDbType.VarChar, 100).Value = purpose;
                    insert.ExecuteNonQuery();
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
```

### MySqlConnector

MySqlConnector 对活动事务检查更严格。每个 Command 显式绑定 `tx`：

```csharp
public static void MarkUsedConnector(
    string connectionString, int invoiceId, string user, string purpose)
{
    using (MySqlConnector.MySqlConnection conn =
        new MySqlConnector.MySqlConnection(connectionString))
    {
        conn.Open();
        using (MySqlConnector.MySqlTransaction tx = conn.BeginTransaction())
        {
            try
            {
                using (MySqlConnector.MySqlCommand update =
                    new MySqlConnector.MySqlCommand(@"
UPDATE input_invoice
SET apply_status=1
WHERE invoice_id=@id AND submit_by=@user AND apply_status=0;", conn, tx))
                {
                    update.Parameters.Add("@id", MySqlConnector.MySqlDbType.Int32).Value = invoiceId;
                    update.Parameters.Add("@user", MySqlConnector.MySqlDbType.VarChar, 30).Value = user;
                    if (update.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException("发票不存在或已使用");
                }
                using (MySqlConnector.MySqlCommand insert =
                    new MySqlConnector.MySqlCommand(@"
INSERT INTO invoice_use_log(invoice_id, used_by, purpose)
VALUES(@id, @user, @purpose);", conn, tx))
                {
                    insert.Parameters.Add("@id", MySqlConnector.MySqlDbType.Int32).Value = invoiceId;
                    insert.Parameters.Add("@user", MySqlConnector.MySqlDbType.VarChar, 30).Value = user;
                    insert.Parameters.Add("@purpose", MySqlConnector.MySqlDbType.VarChar, 100).Value = purpose;
                    insert.ExecuteNonQuery();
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
```

上面的空 Rollback catch 只用于保留原始异常；生产日志可另记回滚失败，但不能覆盖第一异常。两个普通数据库连接不能组成一个本地原子事务，见第 36 章。

## D.7 调用存储过程

### SqlClient

```csharp
public static DataTable CallEmployeeProcedure(string connectionString, string department)
{
    DataTable table = new DataTable();
    using (SqlConnection conn = new SqlConnection(connectionString))
    using (SqlCommand cmd = new SqlCommand("dbo.GetEmployees", conn))
    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
    {
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.Parameters.Add("@department", SqlDbType.NVarChar, 50).Value =
            string.IsNullOrWhiteSpace(department)
                ? (object)DBNull.Value : department;
        adapter.Fill(table);
    }
    return table;
}
```

### MySql.Data

```csharp
public static DataTable CallInvoiceProcedureData(
    string connectionString, string submitBy, byte status, string folder)
{
    DataTable table = new DataTable();
    using (MySql.Data.MySqlClient.MySqlConnection conn =
        new MySql.Data.MySqlClient.MySqlConnection(connectionString))
    using (MySql.Data.MySqlClient.MySqlCommand cmd =
        new MySql.Data.MySqlClient.MySqlCommand("get_input_invoice_info", conn))
    using (MySql.Data.MySqlClient.MySqlDataAdapter adapter =
        new MySql.Data.MySqlClient.MySqlDataAdapter(cmd))
    {
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.Parameters.Add("p_submit_by",
            MySql.Data.MySqlClient.MySqlDbType.VarChar, 30).Value = submitBy;
        cmd.Parameters.Add("p_apply_status",
            MySql.Data.MySqlClient.MySqlDbType.Byte).Value = status;
        cmd.Parameters.Add("p_folder_name",
            MySql.Data.MySqlClient.MySqlDbType.VarChar, 50).Value =
            string.IsNullOrWhiteSpace(folder) ? (object)DBNull.Value : folder;
        adapter.Fill(table);
    }
    return table;
}
```

### MySqlConnector

```csharp
public static DataTable CallInvoiceProcedureConnector(
    string connectionString, string submitBy, byte status, string folder)
{
    DataTable table = new DataTable();
    using (MySqlConnector.MySqlConnection conn =
        new MySqlConnector.MySqlConnection(connectionString))
    using (MySqlConnector.MySqlCommand cmd =
        new MySqlConnector.MySqlCommand("get_input_invoice_info", conn))
    using (MySqlConnector.MySqlDataAdapter adapter =
        new MySqlConnector.MySqlDataAdapter(cmd))
    {
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.Parameters.Add("p_submit_by", MySqlConnector.MySqlDbType.VarChar, 30).Value = submitBy;
        cmd.Parameters.Add("p_apply_status", MySqlConnector.MySqlDbType.Byte).Value = status;
        cmd.Parameters.Add("p_folder_name", MySqlConnector.MySqlDbType.VarChar, 50).Value =
            string.IsNullOrWhiteSpace(folder) ? (object)DBNull.Value : folder;
        adapter.Fill(table);
    }
    return table;
}
```

过程参数名、顺序和派生行为在两驱动间有差异。教程明确加入全部参数，不依赖自动派生。

## D.8 新增并取得自增 ID

### SqlClient

SQL Server 没有 `SqlCommand.LastInsertedId`，在同一命令中返回 `SCOPE_IDENTITY()`：

```csharp
public static int InsertEmployee(string connectionString, string account, string displayName)
{
    const string sql = @"
INSERT INTO dbo.Employee(account, display_name, is_active)
VALUES(@account, @displayName, 1);
SELECT CAST(SCOPE_IDENTITY() AS int);";
    using (SqlConnection conn = new SqlConnection(connectionString))
    using (SqlCommand cmd = new SqlCommand(sql, conn))
    {
        cmd.Parameters.Add("@account", SqlDbType.VarChar, 30).Value = account;
        cmd.Parameters.Add("@displayName", SqlDbType.NVarChar, 100).Value = displayName;
        conn.Open();
        return Convert.ToInt32(cmd.ExecuteScalar());
    }
}
```

### MySql.Data

```csharp
public static long InsertInvoiceData(
    string connectionString, string invoiceNo, DateTime date,
    decimal amount, string seller, string user)
{
    const string sql = @"
INSERT INTO input_invoice
(invoice_no, invoice_date, amount, seller_name, submit_by, apply_status)
VALUES(@no, @date, @amount, @seller, @user, 0);";
    using (MySql.Data.MySqlClient.MySqlConnection conn =
        new MySql.Data.MySqlClient.MySqlConnection(connectionString))
    using (MySql.Data.MySqlClient.MySqlCommand cmd =
        new MySql.Data.MySqlClient.MySqlCommand(sql, conn))
    {
        cmd.Parameters.Add("@no", MySql.Data.MySqlClient.MySqlDbType.VarChar, 20).Value = invoiceNo;
        cmd.Parameters.Add("@date", MySql.Data.MySqlClient.MySqlDbType.Date).Value = date.Date;
        MySql.Data.MySqlClient.MySqlParameter p =
            cmd.Parameters.Add("@amount", MySql.Data.MySqlClient.MySqlDbType.Decimal);
        p.Precision = 12; p.Scale = 2; p.Value = amount;
        cmd.Parameters.Add("@seller", MySql.Data.MySqlClient.MySqlDbType.VarChar, 100).Value = seller;
        cmd.Parameters.Add("@user", MySql.Data.MySqlClient.MySqlDbType.VarChar, 30).Value = user;
        conn.Open();
        cmd.ExecuteNonQuery();
        return cmd.LastInsertedId;
    }
}
```

### MySqlConnector

```csharp
public static long InsertInvoiceConnector(
    string connectionString, string invoiceNo, DateTime date,
    decimal amount, string seller, string user)
{
    const string sql = @"
INSERT INTO input_invoice
(invoice_no, invoice_date, amount, seller_name, submit_by, apply_status)
VALUES(@no, @date, @amount, @seller, @user, 0);";
    using (MySqlConnector.MySqlConnection conn = new MySqlConnector.MySqlConnection(connectionString))
    using (MySqlConnector.MySqlCommand cmd = new MySqlConnector.MySqlCommand(sql, conn))
    {
        cmd.Parameters.Add("@no", MySqlConnector.MySqlDbType.VarChar, 20).Value = invoiceNo;
        cmd.Parameters.Add("@date", MySqlConnector.MySqlDbType.Date).Value = date.Date;
        MySqlConnector.MySqlParameter p = cmd.Parameters.Add("@amount", MySqlConnector.MySqlDbType.Decimal);
        p.Precision = 12; p.Scale = 2; p.Value = amount;
        cmd.Parameters.Add("@seller", MySqlConnector.MySqlDbType.VarChar, 100).Value = seller;
        cmd.Parameters.Add("@user", MySqlConnector.MySqlDbType.VarChar, 30).Value = user;
        conn.Open();
        cmd.ExecuteNonQuery();
        return cmd.LastInsertedId;
    }
}
```

不要用 `MAX(id)`，并发时可能取得别人的记录。

## D.9 分页

### SqlClient

```csharp
public static DataTable PageEmployees(string connectionString, int pageNumber, int pageSize)
{
    if (pageNumber < 1) throw new ArgumentOutOfRangeException("pageNumber");
    if (pageSize < 1 || pageSize > 100) throw new ArgumentOutOfRangeException("pageSize");
    int offset = checked((pageNumber - 1) * pageSize);
    const string sql = @"
SELECT employee_id, account, display_name
FROM dbo.Employee
WHERE is_active = @isActive
ORDER BY account, employee_id
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;";
    DataTable table = new DataTable();
    using (SqlConnection conn = new SqlConnection(connectionString))
    using (SqlCommand cmd = new SqlCommand(sql, conn))
    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
    {
        cmd.Parameters.Add("@isActive", SqlDbType.Bit).Value = true;
        cmd.Parameters.Add("@offset", SqlDbType.Int).Value = offset;
        cmd.Parameters.Add("@pageSize", SqlDbType.Int).Value = pageSize;
        adapter.Fill(table);
    }
    return table;
}
```

### MySql.Data

```csharp
public static DataTable PageInvoicesData(string connectionString, int pageNumber, int pageSize)
{
    if (pageNumber < 1) throw new ArgumentOutOfRangeException("pageNumber");
    if (pageSize < 1 || pageSize > 100) throw new ArgumentOutOfRangeException("pageSize");
    int offset = checked((pageNumber - 1) * pageSize);
    const string sql = @"
SELECT invoice_id, invoice_no, invoice_date, amount
FROM input_invoice
WHERE apply_status = @status
ORDER BY invoice_date DESC, invoice_id DESC
LIMIT @pageSize OFFSET @offset;";
    DataTable table = new DataTable();
    using (MySql.Data.MySqlClient.MySqlConnection conn = new MySql.Data.MySqlClient.MySqlConnection(connectionString))
    using (MySql.Data.MySqlClient.MySqlCommand cmd = new MySql.Data.MySqlClient.MySqlCommand(sql, conn))
    using (MySql.Data.MySqlClient.MySqlDataAdapter adapter = new MySql.Data.MySqlClient.MySqlDataAdapter(cmd))
    {
        cmd.Parameters.Add("@status", MySql.Data.MySqlClient.MySqlDbType.Byte).Value = 0;
        cmd.Parameters.Add("@pageSize", MySql.Data.MySqlClient.MySqlDbType.Int32).Value = pageSize;
        cmd.Parameters.Add("@offset", MySql.Data.MySqlClient.MySqlDbType.Int32).Value = offset;
        adapter.Fill(table);
    }
    return table;
}
```

### MySqlConnector

MySqlConnector 版本的 SQL、参数和稳定排序相同：

```csharp
public static DataTable PageInvoicesConnector(string connectionString, int pageNumber, int pageSize)
{
    if (pageNumber < 1) throw new ArgumentOutOfRangeException("pageNumber");
    if (pageSize < 1 || pageSize > 100) throw new ArgumentOutOfRangeException("pageSize");
    int offset = checked((pageNumber - 1) * pageSize);
    const string sql = @"
SELECT invoice_id, invoice_no, invoice_date, amount
FROM input_invoice
WHERE apply_status = @status
ORDER BY invoice_date DESC, invoice_id DESC
LIMIT @pageSize OFFSET @offset;";
    DataTable table = new DataTable();
    using (MySqlConnector.MySqlConnection conn = new MySqlConnector.MySqlConnection(connectionString))
    using (MySqlConnector.MySqlCommand cmd = new MySqlConnector.MySqlCommand(sql, conn))
    using (MySqlConnector.MySqlDataAdapter adapter = new MySqlConnector.MySqlDataAdapter(cmd))
    {
        cmd.Parameters.Add("@status", MySqlConnector.MySqlDbType.Byte).Value = 0;
        cmd.Parameters.Add("@pageSize", MySqlConnector.MySqlDbType.Int32).Value = pageSize;
        cmd.Parameters.Add("@offset", MySqlConnector.MySqlDbType.Int32).Value = offset;
        adapter.Fill(table);
    }
    return table;
}
```

分页必须有唯一稳定排序。总条数另用相同 WHERE 的 COUNT 查询。

## D.10 异常

```csharp
public static void ExecuteSqlServerWithLogging(
    Action work, Action<string, int, string> log)
{
    try
    {
        work();
    }
    catch (SqlException ex)
    {
        log("SqlServer", ex.Number, ex.Message);
        throw;
    }
}
```

```csharp
public static void ExecuteMySqlDataWithLogging(
    Action work, Action<string, int, string> log)
{
    try
    {
        work();
    }
    catch (MySql.Data.MySqlClient.MySqlException ex)
    {
        log("MySql.Data", ex.Number, ex.Message);
        throw;
    }
}
```

```csharp
public static void ExecuteMySqlConnectorWithLogging(
    Action work, Action<string, int, string> log)
{
    try
    {
        work();
    }
    catch (MySqlConnector.MySqlException ex)
    {
        log("MySqlConnector", ex.Number, ex.Message);
        throw;
    }
}
```

`Number` 只在对应数据库/驱动上下文解释。SQL Server 2601 与 MySQL 1062 都可表示唯一性问题，但不能混成一个硬编码数字。日志方法不得记录密码或完整连接字符串。

## D.11 配置

```xml
<configuration>
  <connectionStrings>
    <add name="HrSqlServer"
         providerName="System.Data.SqlClient"
         connectionString="Server=sql01;Database=HrDemo;Integrated Security=true;" />
    <add name="InvoiceMySqlData"
         providerName="MySql.Data.MySqlClient"
         connectionString="Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=从私密配置读取;SslMode=Required;" />
    <add name="InvoiceMySqlConnector"
         providerName="MySqlConnector"
         connectionString="Server=192.168.1.60;Port=3306;Database=invoice_demo;User ID=app_invoice;Password=从私密配置读取;SslMode=Required;" />
  </connectionStrings>
</configuration>
```

读取方法一致：

```csharp
public static string ReadConnectionString(string name)
{
    ConnectionStringSettings item = ConfigurationManager.ConnectionStrings[name];
    if (item == null)
        throw new ConfigurationErrorsException("缺少连接字符串：" + name);
    return item.ConnectionString;
}
```

真实项目只保留实际选用的 MySQL 项，私密值使用 `configSource` 或组织密钥方案。

## D.12 迁移检查单

- 包和 using 是否只指向目标驱动。
- 每个参数类型、长度、Precision、Scale 是否明确。
- 每个事务内 Command 是否绑定同一 Connection 和 Transaction。
- `SslMode`、`Logging`、`AllowBatch`、`CharSet` 等驱动差异是否逐项处理。
- Reader 的实际 CLR 类型、零日期、TINYINT(1) 和 GUID 是否实测。
- 异常捕获是否换成目标驱动类型，错误号逻辑是否回归。
- 发布包是否包含目标驱动及其全部依赖，没有残留另一驱动。
- 查询、分页、新增、自增 ID、事务回滚和存储过程是否全部回归。
