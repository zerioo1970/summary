// code/appendix-e/AppendixETemplates/Program.cs
using System;
using System.Configuration;
using System.Data;
using MySql.Data.MySqlClient;

namespace AppendixETemplates
{
    internal static class Program
    {
        private static void Main()
        {
            string cs = ConfigurationManager.ConnectionStrings["InvoiceMySql"].ConnectionString;
            Console.WriteLine("查单值: {0}", InvoiceTemplates.CountUnused(cs, "zhangsan"));
            Console.WriteLine("DataTable: {0}", InvoiceTemplates.LoadList(cs, "zhangsan").Rows.Count);
            Console.WriteLine("Reader: {0}", InvoiceTemplates.ReadRows(cs, "zhangsan").Count);
            Console.WriteLine("多条件: {0}", InvoiceTemplates.Search(
                cs, "zhangsan", "得力", new DateTime(2026, 1, 1), new DateTime(2026, 12, 31)).Rows.Count);
            InvoicePageResult page = InvoiceTemplates.LoadPage(cs, "zhangsan", 1, 3);
            Console.WriteLine("分页: total={0}, rows={1}", page.TotalCount, page.Rows.Rows.Count);

            string no = "AE" + DateTime.UtcNow.ToString("MMddHHmmssfff");
            long id = 0;
            try
            {
                id = InvoiceTemplates.InsertInvoice(cs, no, new DateTime(2026, 12, 20),
                    12.34m, "附录测试销售方", null, "zhangsan");
                Console.WriteLine("新增 ID: {0}", id);
                InvoiceTemplates.MarkUsed(cs, checked((int)id), "zhangsan", "附录 E 事务测试");
                Console.WriteLine("事务: status={0}, log={1}",
                    Scalar(cs, "SELECT apply_status FROM input_invoice WHERE invoice_id=@id", id),
                    Scalar(cs, "SELECT COUNT(*) FROM invoice_use_log WHERE invoice_id=@id", id));
                DataTable procedure = InvoiceTemplates.CallInvoiceProcedure(
                    cs, "zhangsan", 0, null);
                Console.WriteLine("存储过程: {0}", procedure.Rows.Count);
            }
            finally
            {
                if (id != 0) Cleanup(cs, id);
            }
        }

        private static long Scalar(string cs, string sql, long id)
        {
            using (MySqlConnection conn = new MySqlConnection(cs))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@id", MySqlDbType.Int32).Value = id;
                conn.Open();
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }

        private static void Cleanup(string cs, long id)
        {
            using (MySqlConnection conn = new MySqlConnection(cs))
            {
                conn.Open();
                using (MySqlCommand log = new MySqlCommand(
                    "DELETE FROM invoice_use_log WHERE invoice_id=@id", conn))
                {
                    log.Parameters.Add("@id", MySqlDbType.Int32).Value = id;
                    log.ExecuteNonQuery();
                }
                using (MySqlCommand invoice = new MySqlCommand(
                    "DELETE FROM input_invoice WHERE invoice_id=@id", conn))
                {
                    invoice.Parameters.Add("@id", MySqlDbType.Int32).Value = id;
                    invoice.ExecuteNonQuery();
                }
            }
        }
    }
}
