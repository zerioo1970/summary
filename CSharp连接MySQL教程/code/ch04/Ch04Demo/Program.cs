// code/ch04/Ch04Demo/Program.cs
using System;
using System.Data.SqlClient;

namespace Ch04Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("用 SQL Server 的驱动连 MySQL 的 3306 端口……");

            // SQL Server 的连接字符串里，端口写在服务器地址后面，用逗号隔开
            string connStr = "Server=192.168.1.60,3306;Database=invoice_demo;User ID=app_invoice;Password=Inv#App2027;Connect Timeout=5;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    Console.WriteLine("连接成功");
                }
            }
            catch (Exception ex)
            {
                // 打印异常的类型和消息，看 SqlClient 遇到 MySQL 时说了什么
                Console.WriteLine(ex.GetType().FullName);
                Console.WriteLine(ex.Message);
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
