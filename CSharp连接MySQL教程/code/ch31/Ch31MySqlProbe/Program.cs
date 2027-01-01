using System;
using MySql.Data.MySqlClient;

namespace Ch31MySqlProbe
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            const string sql =
                "SELECT COUNT(*) FROM input_invoice " +
                "WHERE submit_by = @submitBy AND apply_status = 0";
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30)
                    .Value = "zhangsan";
                conn.Open();
                Console.WriteLine("zhangsan 未使用发票：{0}", cmd.ExecuteScalar());
            }
        }
    }
}
