using System;
using System.IO;
using InvoiceWeb;
using MySql.Data.MySqlClient;

namespace Ch34LoggerProbe
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            string directory = Path.Combine(Directory.GetCurrentDirectory(),
                "App_Data", "Logs");
            Directory.CreateDirectory(directory);
            string expectedPath = Path.Combine(directory,
                "mysql-errors-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
            if (File.Exists(expectedPath))
            {
                File.Delete(expectedPath);
            }

            try
            {
                using (MySqlConnection conn = new MySqlConnection(ConnStr))
                using (MySqlCommand cmd = new MySqlCommand(
                    "SELECT * FROM ch34_table_does_not_exist", conn))
                {
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (MySqlException ex)
            {
                string path = ErrorLogger.WriteMySql(directory, "~/SafeQuery.aspx",
                    "test-correlation-id", ex);
                string content = File.ReadAllText(path);
                Console.WriteLine("日志文件：{0}", Path.GetFileName(path));
                Console.WriteLine(content.Trim());
                Console.WriteLine("包含密码或连接串：{0}",
                    content.IndexOf("Inv#App2027", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    content.IndexOf("Server=", StringComparison.OrdinalIgnoreCase) >= 0);
            }
        }
    }
}
