// code/ch12/Ch12Demo/Program.cs
using System;
using System.Configuration;
using MySql.Data.MySqlClient;

namespace Ch12Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            ConnectionStringSettings setting =
                ConfigurationManager.ConnectionStrings["InvoiceMySql"];

            if (setting == null)
            {
                Console.WriteLine("没有找到名为 InvoiceMySql 的连接字符串。");
                Console.WriteLine("按回车键退出");
                Console.ReadLine();
                return;
            }

            Console.WriteLine("配置名称：" + setting.Name);
            Console.WriteLine("驱动名称：" + setting.ProviderName);

            // 不打印 setting.ConnectionString，它含有明文密码
            MySqlConnectionStringBuilder safe =
                new MySqlConnectionStringBuilder(setting.ConnectionString);
            Console.WriteLine("服务器：" + safe.Server + ":" + safe.Port);
            Console.WriteLine("数据库：" + safe.Database);
            Console.WriteLine("账号：" + safe.UserID);

            using (MySqlConnection conn =
                new MySqlConnection(setting.ConnectionString))
            {
                conn.Open();
                Console.WriteLine("连接状态：" + conn.State);
                Console.WriteLine("MySQL 版本：" + conn.ServerVersion);
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
