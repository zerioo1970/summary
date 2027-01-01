// code/ch09/Ch09Demo/Program.cs
using System;
using MySqlConnector;

namespace Ch09Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // 和第 5 章的代码相比，只改了文件开头的 using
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
