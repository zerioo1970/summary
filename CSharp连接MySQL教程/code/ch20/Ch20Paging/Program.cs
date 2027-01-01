// code/ch20/Ch20Paging/Program.cs
using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace Ch20Paging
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
                const int pageSize = 3;
                int total = CountInvoices(conn, "zhangsan");
                int pageCount = GetPageCount(total, pageSize);
                Console.WriteLine("总条数：" + total + "，总页数：" + pageCount);
                PrintPage("第 2 页（分别查询）", LoadPage(conn, "zhangsan", 2, pageSize));
                PrintPage("最后一页", LoadPage(conn, "zhangsan", pageCount, pageSize));
                RunBatch(conn, "zhangsan", 2, pageSize);
            }
        }

        static int CountInvoices(MySqlConnection conn, string submitBy)
        {
            const string sql =
                "SELECT COUNT(*) FROM input_invoice " +
                "WHERE submit_by = @submit AND apply_status = 0";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@submit", MySqlDbType.VarChar, 30).Value = submitBy;
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        static List<string> LoadPage(MySqlConnection conn, string submitBy,
            int pageNumber, int pageSize)
        {
            if (pageNumber < 1) throw new ArgumentOutOfRangeException("pageNumber");
            if (pageSize < 1 || pageSize > 100)
                throw new ArgumentOutOfRangeException("pageSize");

            const string sql =
                "SELECT invoice_no FROM input_invoice " +
                "WHERE submit_by = @submit AND apply_status = 0 " +
                "ORDER BY invoice_date DESC, invoice_id DESC " +
                "LIMIT @pageSize OFFSET @offset";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@submit", MySqlDbType.VarChar, 30).Value = submitBy;
                cmd.Parameters.Add("@pageSize", MySqlDbType.Int32).Value = pageSize;
                cmd.Parameters.Add("@offset", MySqlDbType.Int32).Value =
                    checked((pageNumber - 1) * pageSize);
                List<string> result = new List<string>();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read()) result.Add(reader.GetString(0));
                }
                return result;
            }
        }

        static void RunBatch(MySqlConnection conn, string submitBy,
            int pageNumber, int pageSize)
        {
            const string sql =
                "SELECT COUNT(*) FROM input_invoice " +
                "WHERE submit_by = @submit AND apply_status = 0; " +
                "SELECT invoice_no FROM input_invoice " +
                "WHERE submit_by = @submit AND apply_status = 0 " +
                "ORDER BY invoice_date DESC, invoice_id DESC " +
                "LIMIT @pageSize OFFSET @offset;";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@submit", MySqlDbType.VarChar, 30).Value = submitBy;
                cmd.Parameters.Add("@pageSize", MySqlDbType.Int32).Value = pageSize;
                cmd.Parameters.Add("@offset", MySqlDbType.Int32).Value =
                    checked((pageNumber - 1) * pageSize);
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    Console.WriteLine("同一 Command 总条数：" + reader.GetInt64(0));
                    if (!reader.NextResult())
                        throw new InvalidOperationException("缺少分页结果集");
                    Console.WriteLine("同一 Command 第 2 页：");
                    while (reader.Read()) Console.WriteLine("  " + reader.GetString(0));
                }
            }
        }

        static int GetPageCount(int total, int pageSize)
        {
            if (pageSize <= 0) throw new ArgumentOutOfRangeException("pageSize");
            return total == 0 ? 0 : ((total - 1) / pageSize) + 1;
        }

        static void PrintPage(string title, List<string> rows)
        {
            Console.WriteLine(title + "：" + rows.Count + " 行");
            foreach (string value in rows) Console.WriteLine("  " + value);
        }
    }
}
