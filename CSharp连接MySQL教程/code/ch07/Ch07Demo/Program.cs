// code/ch07/Ch07Demo/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch07Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // 连接 MySQL 需要的五项信息：服务器、端口、库名、账号、密码
            string connStr = "Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                Console.WriteLine("连接状态：" + conn.State);

                MySqlCommand cmd = new MySqlCommand("SELECT VERSION()", conn);
                object version = cmd.ExecuteScalar();
                Console.WriteLine("MySQL 版本：" + version);
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
