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
