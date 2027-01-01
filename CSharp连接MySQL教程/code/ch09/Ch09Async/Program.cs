// code/ch09/Ch09Async/Program.cs
using System;
using System.Threading.Tasks;
using MySqlConnector;

namespace Ch09Async
{
    internal class Program
    {
        // async Task Main：C# 7.1 起控制台程序的 Main 可以写成异步的，C# 7.3 能用
        static async Task Main(string[] args)
        {
            string connStr = "Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                // await：等待打开连接，等待期间当前线程可以去做别的事
                await conn.OpenAsync();

                MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM input_invoice", conn);
                object count = await cmd.ExecuteScalarAsync();
                Console.WriteLine("发票张数：" + count);
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
