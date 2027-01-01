using System;
using MySql.Data.MySqlClient;

namespace Ch30VersionProbe
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = new MySqlCommand("SELECT VERSION()", conn))
            {
                conn.Open();
                Console.WriteLine("连接成功，MySQL 版本：{0}", cmd.ExecuteScalar());
            }
        }
    }
}
