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
