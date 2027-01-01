// code/ch12/ConfigSourceDemo/Program.cs
using System;
using System.Configuration;
using MySql.Data.MySqlClient;

namespace ConfigSourceDemo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            ConnectionStringSettings setting =
                ConfigurationManager.ConnectionStrings["InvoiceMySql"];

            if (setting == null)
            {
                throw new ConfigurationErrorsException(
                    "没有找到名为 InvoiceMySql 的连接字符串。");
            }

            MySqlConnectionStringBuilder safe =
                new MySqlConnectionStringBuilder(setting.ConnectionString);
            Console.WriteLine("已从外部文件读取：" +
                safe.Server + "/" + safe.Database + "/" + safe.UserID);

            using (MySqlConnection conn =
                new MySqlConnection(setting.ConnectionString))
            {
                conn.Open();
                Console.WriteLine("连接状态：" + conn.State);
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
