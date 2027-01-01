// code/ch18/Ch18QuestionMarkConnector/Program.cs
using System;
using MySqlConnector;

namespace Ch18QuestionMarkConnector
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
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM input_invoice WHERE submit_by = ?user",
                conn))
            {
                cmd.Parameters.Add(
                    "?user", MySqlDbType.VarChar, 30).Value = "lisi";
                conn.Open();
                Console.WriteLine("MySqlConnector ? 命名参数数量：" +
                    cmd.ExecuteScalar());
            }
        }
    }
}
