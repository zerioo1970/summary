// code/ch19/Ch19MultiCondition/Program.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using MySql.Data.MySqlClient;

namespace Ch19MultiCondition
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
                PrintRows("固定片段法", QueryDynamic(conn, "zhangsan", "办公用品",
                    "得力", new DateTime(2026, 11, 1), new DateTime(2026, 12, 15)));
                PrintRows("所有条件为空", QueryDynamic(conn, "zhangsan", "", "", null, null));
                PrintRows("NULL OR 法", QueryNullOr(conn, "zhangsan", null));
                ShowLiteralLike(conn);
                ShowExplain(conn);
            }
        }

        static DataTable QueryDynamic(MySqlConnection conn, string submitBy,
            string folder, string keyword, DateTime? from, DateTime? to)
        {
            StringBuilder sql = new StringBuilder(
                "SELECT invoice_no, invoice_date, seller_name, amount " +
                "FROM input_invoice WHERE submit_by = @submit");
            using (MySqlCommand cmd = conn.CreateCommand())
            {
                cmd.Parameters.Add("@submit", MySqlDbType.VarChar, 30).Value = submitBy;
                if (!string.IsNullOrWhiteSpace(folder))
                {
                    sql.Append(" AND folder_name = @folder");
                    cmd.Parameters.Add("@folder", MySqlDbType.VarChar, 50).Value = folder.Trim();
                }
                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    sql.Append(" AND seller_name LIKE @keyword ESCAPE '='");
                    cmd.Parameters.Add("@keyword", MySqlDbType.VarChar, 202).Value =
                        "%" + EscapeLike(keyword.Trim()) + "%";
                }
                if (from.HasValue)
                {
                    sql.Append(" AND invoice_date >= @from");
                    cmd.Parameters.Add("@from", MySqlDbType.Date).Value = from.Value.Date;
                }
                if (to.HasValue)
                {
                    sql.Append(" AND invoice_date < @toExclusive");
                    cmd.Parameters.Add("@toExclusive", MySqlDbType.Date).Value =
                        to.Value.Date.AddDays(1);
                }
                sql.Append(" ORDER BY invoice_date, invoice_id");
                cmd.CommandText = sql.ToString();
                DataTable table = new DataTable();
                using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
                {
                    adapter.Fill(table);
                }
                return table;
            }
        }

        static DataTable QueryNullOr(MySqlConnection conn, string submitBy, string folder)
        {
            const string sql =
                "SELECT invoice_no, folder_name FROM input_invoice " +
                "WHERE submit_by = @submit " +
                "AND (@folder IS NULL OR folder_name = @folder) " +
                "ORDER BY invoice_id";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@submit", MySqlDbType.VarChar, 30).Value = submitBy;
                cmd.Parameters.Add("@folder", MySqlDbType.VarChar, 50).Value =
                    string.IsNullOrWhiteSpace(folder) ? (object)DBNull.Value : folder.Trim();
                DataTable table = new DataTable();
                using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
                {
                    adapter.Fill(table);
                }
                return table;
            }
        }

        static string EscapeLike(string value)
        {
            return value.Replace("=", "==").Replace("%", "=%").Replace("_", "=_");
        }

        static void ShowLiteralLike(MySqlConnection conn)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM input_invoice " +
                "WHERE remark LIKE @pattern ESCAPE '='", conn))
            {
                cmd.Parameters.Add("@pattern", MySqlDbType.VarChar, 202).Value =
                    "%" + EscapeLike("100%") + "%";
                Console.WriteLine("字面搜索 100%：" + cmd.ExecuteScalar());
            }
        }

        static void ShowExplain(MySqlConnection conn)
        {
            const string sql =
                "EXPLAIN SELECT invoice_id FROM input_invoice " +
                "WHERE submit_by = @submit AND apply_status = @status " +
                "AND folder_name = @folder";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@submit", MySqlDbType.VarChar, 30).Value = "zhangsan";
                cmd.Parameters.Add("@status", MySqlDbType.Byte).Value = 0;
                cmd.Parameters.Add("@folder", MySqlDbType.VarChar, 50).Value = "办公用品";
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    Console.WriteLine("EXPLAIN：type=" + reader["type"] +
                        "，key=" + reader["key"] + "，rows=" + reader["rows"]);
                }
            }
        }

        static void PrintRows(string title, DataTable table)
        {
            Console.WriteLine(title + "：" + table.Rows.Count + " 行");
            foreach (DataRow row in table.Rows)
            {
                Console.WriteLine("  " + row["invoice_no"]);
            }
        }
    }
}
