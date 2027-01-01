// code/ch25/Ch25StoredProcedure/Program.cs
using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace Ch25StoredProcedure
{
    internal class Program
    {
        private const string ConnStr =
            "Server=192.168.1.60;Port=3306;Database=invoice_demo;" +
            "Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;" +
            "SslMode=Preferred;Pooling=false;";

        static void Main(string[] args)
        {
            string submitBy = GetAccountName(@"COMPANY\zhangsan");
            DataTable table = GetInvoices(submitBy, 0, null);

            Console.WriteLine("账号：" + submitBy);
            Console.WriteLine("全部票夹，共 " + table.Rows.Count + " 行");
            foreach (DataRow row in table.Rows)
            {
                Console.WriteLine("{0} | {1:yyyy-MM-dd} | {2,8:F2} | {3}",
                    row["invoice_no"], row["invoice_date"],
                    row["amount"],
                    row.IsNull("folder_name") ? "（未分类）" : row["folder_name"]);
            }
        }

        static DataTable GetInvoices(
            string submitBy, byte applyStatus, string folderName)
        {
            DataTable table = new DataTable();
            using (MySqlConnection conn = new MySqlConnection(ConnStr))
            using (MySqlCommand cmd = new MySqlCommand(
                "get_input_invoice_info", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                MySqlParameter pSubmit = cmd.Parameters.Add(
                    "p_submit_by", MySqlDbType.VarChar, 30);
                pSubmit.Direction = ParameterDirection.Input;
                pSubmit.Value = submitBy;

                MySqlParameter pStatus = cmd.Parameters.Add(
                    "p_apply_status", MySqlDbType.Byte);
                pStatus.Direction = ParameterDirection.Input;
                pStatus.Value = applyStatus;

                MySqlParameter pFolder = cmd.Parameters.Add(
                    "p_folder_name", MySqlDbType.VarChar, 50);
                pFolder.Direction = ParameterDirection.Input;
                pFolder.Value = string.IsNullOrEmpty(folderName)
                    ? (object)DBNull.Value
                    : folderName;

                using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
                    adapter.Fill(table);
            }
            return table;
        }

        static string GetAccountName(string identityName)
        {
            if (string.IsNullOrWhiteSpace(identityName))
                throw new InvalidOperationException("当前登录名为空。");

            int slash = identityName.LastIndexOf('\\');
            string account = slash >= 0
                ? identityName.Substring(slash + 1)
                : identityName;

            if (string.IsNullOrWhiteSpace(account))
                throw new InvalidOperationException("当前登录名中没有账号部分。");
            return account;
        }
    }
}
