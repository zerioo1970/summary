// code/ch18/Ch18Parameters/Program.cs
using System;
using System.Collections.Generic;
using System.Text;
using MySql.Data.MySqlClient;

namespace Ch18Parameters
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
                string localTestInput = "不存在' OR '1'='1";
                CompareUnsafeAndParameterized(conn, localTestInput);
                ShowAddWithValue(conn);
                QueryIds(conn, new int[] { 1, 3, 7 });
                QueryLike(conn, "得力");
                TestQuestionMark(conn);
                TestMissingParameter(conn);
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }

        static void CompareUnsafeAndParameterized(
            MySqlConnection conn, string input)
        {
            string unsafeSql =
                "SELECT COUNT(*) FROM input_invoice " +
                "WHERE seller_name = '" + input + "'";
            using (MySqlCommand cmd = new MySqlCommand(unsafeSql, conn))
            {
                Console.WriteLine("拼接查询数量：" + cmd.ExecuteScalar());
            }

            const string safeSql =
                "SELECT COUNT(*) FROM input_invoice WHERE seller_name = @seller";
            using (MySqlCommand cmd = new MySqlCommand(safeSql, conn))
            {
                cmd.Parameters.Add(
                    "@seller", MySqlDbType.VarChar, 100).Value = input;
                Console.WriteLine("参数查询数量：" + cmd.ExecuteScalar());
            }
        }

        static void ShowAddWithValue(MySqlConnection conn)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM input_invoice WHERE seller_name = @seller",
                conn))
            {
                MySqlParameter p = cmd.Parameters.AddWithValue(
                    "@seller", "得力办公用品有限公司");
                Console.WriteLine();
                Console.WriteLine("AddWithValue 推断类型：" + p.MySqlDbType +
                    "，Size=" + p.Size);
                Console.WriteLine("AddWithValue 查询数量：" +
                    cmd.ExecuteScalar());
            }
        }

        static void QueryIds(MySqlConnection conn, int[] ids)
        {
            StringBuilder sql = new StringBuilder(
                "SELECT invoice_no FROM input_invoice WHERE invoice_id IN (");
            using (MySqlCommand cmd = new MySqlCommand())
            {
                cmd.Connection = conn;
                List<string> names = new List<string>();
                for (int i = 0; i < ids.Length; i++)
                {
                    string name = "@id" + i;
                    names.Add(name);
                    cmd.Parameters.Add(name, MySqlDbType.Int32).Value = ids[i];
                }
                sql.Append(string.Join(", ", names));
                sql.Append(") ORDER BY invoice_id");
                cmd.CommandText = sql.ToString();

                Console.WriteLine();
                Console.WriteLine("动态 IN：" + string.Join(", ", names));
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Console.WriteLine(reader.GetString(0));
                    }
                }
            }
        }

        static void QueryLike(MySqlConnection conn, string keyword)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM input_invoice " +
                "WHERE seller_name LIKE @keyword", conn))
            {
                cmd.Parameters.Add(
                    "@keyword", MySqlDbType.VarChar, 102).Value =
                    "%" + keyword + "%";
                Console.WriteLine();
                Console.WriteLine("LIKE 查询数量：" + cmd.ExecuteScalar());
            }
        }

        static void TestQuestionMark(MySqlConnection conn)
        {
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM input_invoice WHERE submit_by = ?user",
                conn))
            {
                cmd.Parameters.Add(
                    "?user", MySqlDbType.VarChar, 30).Value = "lisi";
                Console.WriteLine("? 命名参数数量：" + cmd.ExecuteScalar());
            }
        }

        static void TestMissingParameter(MySqlConnection conn)
        {
            try
            {
                using (MySqlCommand cmd = new MySqlCommand(
                    "SELECT COUNT(*) FROM input_invoice " +
                    "WHERE submit_by = @missing", conn))
                {
                    cmd.ExecuteScalar();
                }
            }
            catch (MySqlException ex)
            {
                Console.WriteLine();
                Console.WriteLine("未定义参数：" + ex.Message);
                if (ex.InnerException != null)
                {
                    Console.WriteLine("内部异常：" +
                        ex.InnerException.Message);
                }
            }
        }
    }
}
