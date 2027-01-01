// code/ch09/Answer1/Program.cs
using System;
using System.Threading.Tasks;
using MySqlConnector;

namespace Ch09Async
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            string connStr = "Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;";

            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                await conn.OpenAsync();

                MySqlCommand cmd1 = new MySqlCommand(
                    "SELECT COUNT(*) FROM input_invoice WHERE submit_by = @user AND apply_status = 0", conn);
                cmd1.Parameters.AddWithValue("@user", "zhangsan");
                object count = await cmd1.ExecuteScalarAsync();

                MySqlCommand cmd2 = new MySqlCommand(
                    "SELECT SUM(amount) FROM input_invoice WHERE submit_by = @user AND apply_status = 0", conn);
                cmd2.Parameters.AddWithValue("@user", "zhangsan");
                object total = await cmd2.ExecuteScalarAsync();

                Console.WriteLine("zhangsan 未使用的发票：" + count + " 张");
                Console.WriteLine("合计金额：" + total);
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
