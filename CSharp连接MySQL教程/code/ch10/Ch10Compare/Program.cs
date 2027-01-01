// code/ch10/Ch10Compare/Program.cs
using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace Ch10Compare
{
    internal class Program
    {
        static string connStr = "Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;";

        static void Main(string[] args)
        {
            Console.WriteLine("驱动：" + typeof(MySqlConnection).Assembly.GetName().Name);

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                // 1. 各种查询结果在 C# 里是什么类型
                ShowType(conn, "SELECT COUNT(*) FROM input_invoice");
                ShowType(conn, "SELECT SUM(amount) FROM input_invoice");
                ShowType(conn, "SELECT 1");
                ShowType(conn, "SELECT apply_status FROM input_invoice LIMIT 1");
                ShowType(conn, "SELECT CAST(1 AS UNSIGNED)");

                // 2. UPDATE 成同样的值，影响行数是几
                MySqlCommand upd = new MySqlCommand("UPDATE input_invoice SET remark = remark WHERE invoice_id = 1", conn);
                Console.WriteLine("UPDATE 成同样的值，返回的行数：" + upd.ExecuteNonQuery());

                // 3. 连接上有事务时，命令没有设置 Transaction 属性
                MySqlTransaction tx = conn.BeginTransaction();
                try
                {
                    MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM input_invoice", conn);
                    Console.WriteLine("事务中不设 Transaction 执行：" + cmd.ExecuteScalar());
                }
                catch (Exception ex)
                {
                    Console.WriteLine("事务中不设 Transaction 执行：" + ex.GetType().Name + "：" + ex.Message);
                }
                tx.Rollback();
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }

        static void ShowType(MySqlConnection conn, string sql)
        {
            object v = new MySqlCommand(sql, conn).ExecuteScalar();
            Console.WriteLine(sql + "  →  " + v.GetType().Name + "（" + v + "）");
        }
    }
}
