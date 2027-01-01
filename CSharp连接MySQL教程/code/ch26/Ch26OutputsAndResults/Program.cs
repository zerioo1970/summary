// code/ch26/Ch26OutputsAndResults/Program.cs
using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace Ch26OutputsAndResults
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            ReadWithReader("zhangsan", 0, null);
            Console.WriteLine();
            FillDataSet("zhangsan", 0, "办公用品");
        }

        static void ReadWithReader(
            string submitBy, byte applyStatus, string folderName)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = CreateCommand(
                conn, submitBy, applyStatus, folderName))
            {
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    Console.WriteLine("第 1 个结果集：发票明细");
                    while (reader.Read())
                    {
                        Console.WriteLine("{0} | {1:F2}",
                            reader["invoice_no"], reader["amount"]);
                    }

                    if (reader.NextResult() && reader.Read())
                    {
                        Console.WriteLine("第 2 个结果集：{0} 张，合计 {1:F2}",
                            reader["total_count"], reader["total_amount"]);
                    }

                    while (reader.NextResult())
                    {
                        while (reader.Read()) { }
                    }
                }

                Console.WriteLine("OUT：{0} 张，合计 {1:F2}",
                    cmd.Parameters["p_total_count"].Value,
                    cmd.Parameters["p_total_amount"].Value);
            }
        }

        static void FillDataSet(
            string submitBy, byte applyStatus, string folderName)
        {
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = CreateCommand(
                conn, submitBy, applyStatus, folderName))
            using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
            {
                DataSet data = new DataSet();
                adapter.Fill(data);
                data.Tables[0].TableName = "Invoices";
                data.Tables[1].TableName = "Summary";

                Console.WriteLine("DataSet 表：{0}、{1}",
                    data.Tables[0].TableName, data.Tables[1].TableName);
                Console.WriteLine("办公用品：{0} 张，合计 {1:F2}",
                    data.Tables["Summary"].Rows[0]["total_count"],
                    data.Tables["Summary"].Rows[0]["total_amount"]);
                Console.WriteLine("Fill 后 OUT：{0} 张，合计 {1:F2}",
                    cmd.Parameters["p_total_count"].Value,
                    cmd.Parameters["p_total_amount"].Value);
            }
        }

        static MySqlCommand CreateCommand(
            MySqlConnection conn, string submitBy,
            byte applyStatus, string folderName)
        {
            MySqlCommand cmd = new MySqlCommand("get_invoice_report", conn);
            cmd.CommandType = CommandType.StoredProcedure;

            AddInput(cmd, "p_submit_by", MySqlDbType.VarChar, 30, submitBy);
            AddInput(cmd, "p_apply_status", MySqlDbType.Byte, 0, applyStatus);
            AddInput(cmd, "p_folder_name", MySqlDbType.VarChar, 50,
                string.IsNullOrEmpty(folderName)
                    ? (object)DBNull.Value
                    : folderName);

            MySqlParameter pCount = cmd.Parameters.Add(
                "p_total_count", MySqlDbType.Int32);
            pCount.Direction = ParameterDirection.Output;

            MySqlParameter pAmount = cmd.Parameters.Add(
                "p_total_amount", MySqlDbType.Decimal);
            pAmount.Precision = 14;
            pAmount.Scale = 2;
            pAmount.Direction = ParameterDirection.Output;
            return cmd;
        }

        static void AddInput(
            MySqlCommand cmd, string name, MySqlDbType type,
            int size, object value)
        {
            MySqlParameter parameter = size > 0
                ? cmd.Parameters.Add(name, type, size)
                : cmd.Parameters.Add(name, type);
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = value;
        }
    }
}
