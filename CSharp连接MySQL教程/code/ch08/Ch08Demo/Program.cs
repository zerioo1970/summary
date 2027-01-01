// code/ch08/Ch08Demo/Program.cs
using System;
using System.Diagnostics;
using MySql.Data.MySqlClient;

namespace Ch08Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // 把驱动的跟踪信息输出到控制台窗口。正式程序里不要打开，原因见 8.6 节
            MySqlTrace.Listeners.Add(new ConsoleTraceListener());
            MySqlTrace.Switch.Level = SourceLevels.All;

            // Logging=true：让这个连接把执行过的每条 SQL 写进跟踪信息
            string connStr = "Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;Logging=true;";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM input_invoice WHERE submit_by = @user", conn);
                cmd.Parameters.AddWithValue("@user", "zhangsan");
                Console.WriteLine("zhangsan 的发票张数：" + cmd.ExecuteScalar());
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
