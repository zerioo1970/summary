// code/ch17/Ch17DataTable/Program.cs
using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace Ch17DataTable
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        private const string Sql =
            "SELECT invoice_id, invoice_no, invoice_date, amount, " +
            "seller_name, apply_status, remark " +
            "FROM input_invoice WHERE invoice_id <= 3 ORDER BY invoice_id";

        static void Main(string[] args)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlDataAdapter adapter = new MySqlDataAdapter(Sql, conn))
            {
                DataTable table = new DataTable();
                Console.WriteLine("第一次 Fill 前：" + conn.State);
                int added = adapter.Fill(table);
                Console.WriteLine("第一次 Fill 后：" + conn.State);
                Console.WriteLine("Fill 返回：" + added + "，Rows：" +
                    table.Rows.Count + "，Columns：" + table.Columns.Count);

                Console.WriteLine();
                Console.WriteLine("DataColumn 类型");
                foreach (DataColumn column in table.Columns)
                {
                    Console.WriteLine(column.ColumnName + " -> " +
                        column.DataType.FullName +
                        "，AllowDBNull=" + column.AllowDBNull);
                }

                Console.WriteLine();
                Console.WriteLine("遍历 DataTable");
                foreach (DataRow row in table.Rows)
                {
                    string remark = row.IsNull("remark")
                        ? "（NULL）"
                        : (string)row["remark"];
                    Console.WriteLine(row["invoice_no"] + " | " +
                        ((DateTime)row["invoice_date"]).ToString("yyyy-MM-dd") +
                        " | " + ((decimal)row["amount"]).ToString("0.00") +
                        " | " + remark);
                }

                table.Rows[0]["seller_name"] = "只改了内存";
                Console.WriteLine();
                Console.WriteLine("DataTable 中：" +
                    table.Rows[0]["seller_name"]);
                conn.Open();
                using (MySqlCommand verifyCmd = new MySqlCommand(
                    "SELECT seller_name FROM input_invoice WHERE invoice_id = 1",
                    conn))
                {
                    Console.WriteLine("数据库中：" +
                        verifyCmd.ExecuteScalar());
                }
                conn.Close();

                conn.Open();
                DataTable secondTable = new DataTable();
                Console.WriteLine();
                Console.WriteLine("第二次 Fill 前：" + conn.State);
                adapter.Fill(secondTable);
                Console.WriteLine("第二次 Fill 后：" + conn.State);
                conn.Close();
            }

            Console.WriteLine("按回车键退出");
            Console.ReadLine();
        }
    }
}
