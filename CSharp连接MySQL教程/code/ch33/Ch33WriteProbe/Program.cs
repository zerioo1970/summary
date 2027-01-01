using System;
using System.Collections.Generic;
using InvoiceWeb;
using MySql.Data.MySqlClient;

namespace Ch33WriteProbe
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            Cleanup();
            InvoiceWriteService service = new InvoiceWriteService(ConnStr);
            long id1 = 0;
            long id2 = 0;
            try
            {
                id1 = service.Insert(CreateInvoice("CH33T001", 10.00m));
                id2 = service.Insert(CreateInvoice("CH33T002", 20.00m));
                Console.WriteLine("新增 ID：{0}、{1}", id1, id2);

                try
                {
                    service.Insert(CreateInvoice("CH33T001", 30.00m));
                }
                catch (MySqlException ex)
                {
                    Console.WriteLine("重复发票号错误：{0}", ex.Number);
                }

                try
                {
                    service.MarkUsed(new List<long> { id1, 999999999 },
                        "zhangsan", "CH33 回滚测试");
                }
                catch (InvalidOperationException)
                {
                    Console.WriteLine("并发检查触发回滚：status={0}，log={1}",
                        Scalar("SELECT apply_status FROM input_invoice " +
                            "WHERE invoice_id=" + id1),
                        Scalar("SELECT COUNT(*) FROM invoice_use_log " +
                            "WHERE invoice_id=" + id1));
                }

                int count = service.MarkUsed(new List<long> { id1, id2 },
                    "zhangsan", "CH33 成功测试");
                Console.WriteLine("成功处理：{0}，status合计={1}，log={2}", count,
                    Scalar("SELECT SUM(apply_status) FROM input_invoice " +
                        "WHERE invoice_id IN (" + id1 + "," + id2 + ")"),
                    Scalar("SELECT COUNT(*) FROM invoice_use_log " +
                        "WHERE invoice_id IN (" + id1 + "," + id2 + ")"));
            }
            finally
            {
                Cleanup();
                Console.WriteLine("清理后临时发票：{0}",
                    Scalar("SELECT COUNT(*) FROM input_invoice " +
                        "WHERE invoice_no LIKE 'CH33T%'") );
            }
        }

        private static NewInvoice CreateInvoice(string number, decimal amount)
        {
            return new NewInvoice
            {
                InvoiceNo = number,
                InvoiceDate = new DateTime(2026, 12, 20),
                Amount = amount,
                SellerName = "CH33 测试销售方",
                FolderName = "办公用品",
                SubmitBy = "zhangsan"
            };
        }

        private static object Scalar(string sql)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                conn.Open();
                return cmd.ExecuteScalar();
            }
        }

        private static void Cleanup()
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            {
                conn.Open();
                using (MySqlCommand logs = new MySqlCommand(
                    "DELETE l FROM invoice_use_log l " +
                    "JOIN input_invoice i ON i.invoice_id=l.invoice_id " +
                    "WHERE i.invoice_no LIKE 'CH33T%'", conn))
                {
                    logs.ExecuteNonQuery();
                }
                using (MySqlCommand invoices = new MySqlCommand(
                    "DELETE FROM input_invoice WHERE invoice_no LIKE 'CH33T%'", conn))
                {
                    invoices.ExecuteNonQuery();
                }
            }
        }
    }
}
