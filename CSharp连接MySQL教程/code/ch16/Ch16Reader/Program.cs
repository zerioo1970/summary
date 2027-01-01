// code/ch16/Ch16Reader/Program.cs
using System;
using MySql.Data.MySqlClient;

namespace Ch16Reader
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
            {
                conn.Open();
                const string sql =
                    "SELECT invoice_no, seller_name, amount, remark " +
                    "FROM input_invoice " +
                    "WHERE invoice_id IN (1, 2, 7) " +
                    "ORDER BY invoice_id";

                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    int noIndex = reader.GetOrdinal("invoice_no");
                    int upperNoIndex = reader.GetOrdinal("INVOICE_NO");
                    int sellerIndex = reader.GetOrdinal("seller_name");
                    int amountIndex = reader.GetOrdinal("amount");
                    int remarkIndex = reader.GetOrdinal("remark");

                    Console.WriteLine("列序号 invoice_no：" + noIndex);
                    Console.WriteLine("列序号 INVOICE_NO：" + upperNoIndex);
                    Console.WriteLine("读取时连接状态：" + conn.State);
                    Console.WriteLine();

                    int rowNumber = 0;
                    while (reader.Read())
                    {
                        rowNumber++;
                        string invoiceNo = reader.GetString(noIndex);
                        string seller = reader.GetString(sellerIndex);
                        decimal amount = reader.GetDecimal(amountIndex);
                        string remark = reader.IsDBNull(remarkIndex)
                            ? "（NULL）"
                            : reader.GetString(remarkIndex);

                        Console.WriteLine(
                            rowNumber + " | " + invoiceNo + " | " + seller +
                            " | " + amount.ToString("0.00") + " | " + remark);

                        if (rowNumber == 1)
                        {
                            TrySecondCommand(conn);
                        }
                    }
                    Console.WriteLine("Read 再调用一次：" + reader.Read());
                }

                Console.WriteLine();
                Console.WriteLine("Reader Dispose 后连接状态：" + conn.State);
                using (MySqlCommand countCmd = new MySqlCommand(
                    "SELECT COUNT(*) FROM input_invoice", conn))
                {
                    Console.WriteLine("Dispose 后同连接查询：" +
                        countCmd.ExecuteScalar());
                }
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }

        static void TrySecondCommand(MySqlConnection conn)
        {
            try
            {
                using (MySqlCommand countCmd = new MySqlCommand(
                    "SELECT COUNT(*) FROM input_invoice", conn))
                {
                    countCmd.ExecuteScalar();
                }
            }
            catch (MySqlException ex)
            {
                Console.WriteLine("读取中执行另一命令：" +
                    ex.GetType().Name + "，Number=" + ex.Number);
                Console.WriteLine("消息：" + ex.Message);
            }
        }
    }
}
