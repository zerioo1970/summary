using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;

namespace InvoiceWeb
{
    public sealed class NewInvoice
    {
        public string InvoiceNo { get; set; }
        public DateTime InvoiceDate { get; set; }
        public decimal Amount { get; set; }
        public string SellerName { get; set; }
        public string FolderName { get; set; }
        public string SubmitBy { get; set; }
    }

    public sealed class InvoiceWriteService
    {
        private readonly string connectionString;

        public InvoiceWriteService(string connectionString)
        {
            this.connectionString = connectionString;
        }

        public long Insert(NewInvoice invoice)
        {
            const string sql =
                "INSERT INTO input_invoice " +
                "(invoice_no, invoice_date, amount, seller_name, folder_name, " +
                "submit_by, apply_status) VALUES " +
                "(@invoiceNo, @invoiceDate, @amount, @sellerName, @folderName, " +
                "@submitBy, 0)";
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@invoiceNo", MySqlDbType.VarChar, 20)
                    .Value = invoice.InvoiceNo;
                cmd.Parameters.Add("@invoiceDate", MySqlDbType.Date)
                    .Value = invoice.InvoiceDate.Date;
                MySqlParameter amountParameter =
                    cmd.Parameters.Add("@amount", MySqlDbType.Decimal);
                amountParameter.Precision = 12;
                amountParameter.Scale = 2;
                amountParameter.Value = invoice.Amount;
                cmd.Parameters.Add("@sellerName", MySqlDbType.VarChar, 100)
                    .Value = invoice.SellerName;
                cmd.Parameters.Add("@folderName", MySqlDbType.VarChar, 50)
                    .Value = string.IsNullOrEmpty(invoice.FolderName)
                        ? (object)DBNull.Value : invoice.FolderName;
                cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30)
                    .Value = invoice.SubmitBy;
                conn.Open();
                cmd.ExecuteNonQuery();
                return cmd.LastInsertedId;
            }
        }

        public int MarkUsed(IList<long> invoiceIds, string submitBy, string purpose)
        {
            if (invoiceIds == null || invoiceIds.Count == 0)
            {
                throw new ArgumentException("至少选择一张发票。", "invoiceIds");
            }

            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                using (MySqlTransaction tx = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (long invoiceId in invoiceIds)
                        {
                            int changed = UpdateStatus(conn, tx, invoiceId, submitBy);
                            if (changed != 1)
                            {
                                throw new InvalidOperationException(
                                    "发票已被处理或不属于当前用户，全部操作已取消。");
                            }
                            InsertUseLog(conn, tx, invoiceId, submitBy, purpose);
                        }
                        tx.Commit();
                        return invoiceIds.Count;
                    }
                    catch
                    {
                        try
                        {
                            tx.Rollback();
                        }
                        catch
                        {
                            // 保留导致业务失败的原异常；生产日志应另外记录回滚失败。
                        }
                        throw;
                    }
                }
            }
        }

        public IList<string> GetFolders(string submitBy)
        {
            List<string> result = new List<string>();
            const string sql =
                "SELECT folder_name FROM invoice_folder " +
                "WHERE submit_by=@submitBy ORDER BY folder_name";
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result.Add(reader.GetString(0));
                    }
                }
            }
            return result;
        }

        public DataTable GetUnusedInvoices(string submitBy)
        {
            const string sql =
                "SELECT invoice_id, invoice_no, invoice_date, amount, seller_name " +
                "FROM input_invoice WHERE submit_by=@submitBy AND apply_status=0 " +
                "ORDER BY invoice_date DESC, invoice_id DESC";
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
                DataTable table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        private static int UpdateStatus(MySqlConnection conn, MySqlTransaction tx,
            long invoiceId, string submitBy)
        {
            const string sql =
                "UPDATE input_invoice SET apply_status=1 " +
                "WHERE invoice_id=@invoiceId AND submit_by=@submitBy " +
                "AND apply_status=0";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add("@invoiceId", MySqlDbType.Int64).Value = invoiceId;
                cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
                return cmd.ExecuteNonQuery();
            }
        }

        private static void InsertUseLog(MySqlConnection conn, MySqlTransaction tx,
            long invoiceId, string usedBy, string purpose)
        {
            const string sql =
                "INSERT INTO invoice_use_log (invoice_id, used_by, purpose) " +
                "VALUES (@invoiceId, @usedBy, @purpose)";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add("@invoiceId", MySqlDbType.Int64).Value = invoiceId;
                cmd.Parameters.Add("@usedBy", MySqlDbType.VarChar, 30).Value = usedBy;
                cmd.Parameters.Add("@purpose", MySqlDbType.VarChar, 100).Value = purpose;
                cmd.ExecuteNonQuery();
            }
        }
    }
}
