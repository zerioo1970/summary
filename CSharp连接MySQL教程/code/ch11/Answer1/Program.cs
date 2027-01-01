// code/ch11/Answer1/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch11Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            MySqlConnectionStringBuilder builder = new MySqlConnectionStringBuilder();
            builder.Server = "192.168.1.60";
            builder.Port = 3306;
            builder.Database = "invoice_demo";
            builder.UserID = "app_invoice";
            builder.Password = "Ab;12#x\"'";

            Console.WriteLine("Builder 生成：" + builder.ConnectionString);

            // 再解析一次，证明转义后的字符串能还原成原密码
            MySqlConnectionStringBuilder readBack =
                new MySqlConnectionStringBuilder(builder.ConnectionString);
            Console.WriteLine("读回密码：" + readBack.Password);

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
