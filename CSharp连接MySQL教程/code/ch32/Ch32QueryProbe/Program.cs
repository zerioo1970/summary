using System;
using InvoiceWeb;

namespace Ch32QueryProbe
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            InvoiceQueryService service = new InvoiceQueryService(ConnStr);
            Console.WriteLine("zhangsan 票夹数：{0}", service.GetFolders("zhangsan").Count);

            InvoicePageResult all = service.Search(new InvoiceFilter
            {
                SubmitBy = "zhangsan"
            }, 1, 5);
            Console.WriteLine("全部未使用：{0}，第 1 页：{1}",
                all.TotalCount, all.Items.Rows.Count);

            InvoicePageResult filtered = service.Search(new InvoiceFilter
            {
                SubmitBy = "zhangsan",
                FolderName = "办公用品",
                SellerName = "得力",
                FromDate = new DateTime(2026, 11, 1),
                ToExclusive = new DateTime(2026, 12, 1)
            }, 1, 5);
            Console.WriteLine("11 月办公用品中销售方含“得力”：{0}",
                filtered.TotalCount);
        }
    }
}
