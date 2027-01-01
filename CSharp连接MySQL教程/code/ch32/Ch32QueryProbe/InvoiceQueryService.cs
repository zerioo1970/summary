using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using MySql.Data.MySqlClient;

namespace InvoiceWeb
{
    public sealed class InvoiceFilter
    {
        public string SubmitBy { get; set; }
        public string FolderName { get; set; }
        public string SellerName { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToExclusive { get; set; }
    }

    public sealed class InvoicePageResult
    {
        public DataTable Items { get; set; }
        public long TotalCount { get; set; }
    }

    public sealed class InvoiceQueryService
    {
        private readonly string connectionString;

        public InvoiceQueryService(string connectionString)
        {
            this.connectionString = connectionString;
        }

        public IList<string> GetFolders(string submitBy)
        {
            List<string> folders = new List<string>();
            const string sql =
                "SELECT folder_name FROM invoice_folder " +
                "WHERE submit_by = @submitBy ORDER BY folder_name";
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        folders.Add(reader.GetString(0));
                    }
                }
            }
            return folders;
        }

        public InvoicePageResult Search(InvoiceFilter filter, int pageNumber, int pageSize)
        {
            if (filter == null || string.IsNullOrWhiteSpace(filter.SubmitBy))
            {
                throw new ArgumentException("必须提供提交人账号。", "filter");
            }
            if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
            {
                throw new ArgumentOutOfRangeException("分页参数不在允许范围内。");
            }

            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                long total = Count(conn, filter);
                DataTable items = LoadPage(conn, filter, pageNumber, pageSize);
                return new InvoicePageResult { Items = items, TotalCount = total };
            }
        }

        private static long Count(MySqlConnection conn, InvoiceFilter filter)
        {
            StringBuilder sql = new StringBuilder(
                "SELECT COUNT(*) FROM input_invoice " +
                "WHERE submit_by = @submitBy AND apply_status = 0");
            using (MySqlCommand cmd = new MySqlCommand())
            {
                cmd.Connection = conn;
                AddFilters(cmd, sql, filter);
                cmd.CommandText = sql.ToString();
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }

        private static DataTable LoadPage(MySqlConnection conn, InvoiceFilter filter,
            int pageNumber, int pageSize)
        {
            StringBuilder sql = new StringBuilder(
                "SELECT invoice_id, invoice_no, invoice_date, amount, " +
                "seller_name, folder_name FROM input_invoice " +
                "WHERE submit_by = @submitBy AND apply_status = 0");
            using (MySqlCommand cmd = new MySqlCommand())
            {
                cmd.Connection = conn;
                AddFilters(cmd, sql, filter);
                sql.Append(" ORDER BY invoice_date DESC, invoice_id DESC");
                sql.Append(" LIMIT @pageSize OFFSET @offset");
                cmd.Parameters.Add("@pageSize", MySqlDbType.Int32).Value = pageSize;
                cmd.Parameters.Add("@offset", MySqlDbType.Int32).Value =
                    checked((pageNumber - 1) * pageSize);
                cmd.CommandText = sql.ToString();

                DataTable table = new DataTable();
                using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
                {
                    adapter.Fill(table);
                }
                return table;
            }
        }

        private static void AddFilters(MySqlCommand cmd, StringBuilder sql,
            InvoiceFilter filter)
        {
            cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30)
                .Value = filter.SubmitBy;
            if (!string.IsNullOrWhiteSpace(filter.FolderName))
            {
                sql.Append(" AND folder_name = @folderName");
                cmd.Parameters.Add("@folderName", MySqlDbType.VarChar, 50)
                    .Value = filter.FolderName;
            }
            if (!string.IsNullOrWhiteSpace(filter.SellerName))
            {
                sql.Append(" AND seller_name LIKE @sellerName");
                cmd.Parameters.Add("@sellerName", MySqlDbType.VarChar, 102)
                    .Value = "%" + filter.SellerName.Trim() + "%";
            }
            if (filter.FromDate.HasValue)
            {
                sql.Append(" AND invoice_date >= @fromDate");
                cmd.Parameters.Add("@fromDate", MySqlDbType.Date)
                    .Value = filter.FromDate.Value.Date;
            }
            if (filter.ToExclusive.HasValue)
            {
                sql.Append(" AND invoice_date < @toExclusive");
                cmd.Parameters.Add("@toExclusive", MySqlDbType.Date)
                    .Value = filter.ToExclusive.Value.Date;
            }
        }
    }
}
