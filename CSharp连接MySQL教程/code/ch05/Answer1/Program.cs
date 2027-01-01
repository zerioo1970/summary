// code/ch05/Answer1/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch05Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            string connStr = "Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                MySqlCommand cmd1 = new MySqlCommand("SELECT VERSION()", conn);
                Console.WriteLine("MySQL 版本：" + cmd1.ExecuteScalar());

                // CURRENT_USER() 是 MySQL 匹配到的账号，权限按它算
                MySqlCommand cmd2 = new MySqlCommand("SELECT CURRENT_USER()", conn);
                Console.WriteLine("当前账号：" + cmd2.ExecuteScalar());

                // DATABASE() 是当前所在的库，也就是连接字符串里 Database 的值
                MySqlCommand cmd3 = new MySqlCommand("SELECT DATABASE()", conn);
                Console.WriteLine("当前库：" + cmd3.ExecuteScalar());
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
