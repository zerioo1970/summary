// code/ch15/Ch15Scalar/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch15Scalar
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

                ShowScalar(conn, "COUNT(*)",
                    "SELECT COUNT(*) FROM input_invoice " +
                    "WHERE submit_by = 'zhangsan'");

                ShowScalar(conn, "SUM(amount)",
                    "SELECT SUM(amount) FROM input_invoice " +
                    "WHERE submit_by = 'zhangsan'");

                ShowScalar(conn, "无匹配行的 SUM",
                    "SELECT SUM(amount) FROM input_invoice " +
                    "WHERE submit_by = 'nobody'");

                ShowScalar(conn, "SELECT 没有行",
                    "SELECT amount FROM input_invoice " +
                    "WHERE invoice_id = -1");

                Console.WriteLine();
                Console.WriteLine("Convert 和强制转换");
                using (MySqlCommand cmd = new MySqlCommand(
                    "SELECT COUNT(*) FROM input_invoice", conn))
                {
                    object value = cmd.ExecuteScalar();
                    long count = (long)value;
                    int converted = Convert.ToInt32(value);
                    Console.WriteLine("(long)value：" + count);
                    Console.WriteLine("Convert.ToInt32(value)：" + converted);
                    try
                    {
                        int wrong = (int)value;
                        Console.WriteLine(wrong);
                    }
                    catch (InvalidCastException ex)
                    {
                        Console.WriteLine("(int)value：" +
                            ex.GetType().Name + "：" + ex.Message);
                    }
                }
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }

        static void ShowScalar(MySqlConnection conn, string title, string sql)
        {
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                object value = cmd.ExecuteScalar();
                Console.WriteLine();
                Console.WriteLine(title);
                Console.WriteLine("对象状态：" + Describe(value));
                if (value != null && value != DBNull.Value)
                {
                    Console.WriteLine("CLR 类型：" + value.GetType().FullName);
                    Console.WriteLine("值：" + value);
                }
            }
        }

        static string Describe(object value)
        {
            if (value == null)
            {
                return "null";
            }
            if (value == DBNull.Value)
            {
                return "DBNull.Value";
            }
            return "普通值";
        }
    }
}
