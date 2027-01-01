// code/ch11/Ch11Demo/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch11Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // 用属性逐项填写，密码里即使有分号或引号，Builder 也会自动转义
            MySqlConnectionStringBuilder builder = new MySqlConnectionStringBuilder();
            builder.Server = "192.168.1.60";
            builder.Port = 3306;
            builder.Database = "invoice_demo";
            builder.UserID = "app_invoice";
            builder.Password = "Inv#App2027";
            builder.CharacterSet = "utf8mb4";
            builder.SslMode = MySqlSslMode.Preferred;
            builder.ConnectionTimeout = 5;
            builder.DefaultCommandTimeout = 30;

            // 不打印 builder.ConnectionString：里面包含明文密码
            Console.WriteLine("服务器：" + builder.Server + ":" + builder.Port);
            Console.WriteLine("数据库：" + builder.Database);
            Console.WriteLine("账号：" + builder.UserID);
            Console.WriteLine("SSL 模式：" + builder.SslMode);

            using (MySqlConnection conn = new MySqlConnection(builder.ConnectionString))
            {
                conn.Open();
                Console.WriteLine("连接状态：" + conn.State);
                Console.WriteLine("当前库：" + conn.Database);

                MySqlCommand cmd = new MySqlCommand(
                    "SELECT @@character_set_client", conn);
                Console.WriteLine("连接字符集：" + cmd.ExecuteScalar());

                // PersistSecurityInfo 默认是 false；连接打开后，ConnectionString 不再含密码
                Console.WriteLine("打开后的连接字符串：" + conn.ConnectionString);
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
