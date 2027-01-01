// code/ch36/Ch36MergeDemo/Program.cs
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using MySql.Data.MySqlClient;

namespace Ch36MergeDemo
{
    internal sealed class Employee
    {
        public string Account { get; set; }
        public string DisplayName { get; set; }
        public string Department { get; set; }
    }

    internal sealed class InvoiceSummary
    {
        public string Account { get; set; }
        public long InvoiceCount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    internal static class Program
    {
        private static void Main()
        {
            // SQL Server 环境无法在写作环境实测。这里用固定员工代替，
            // 实际 WebForm 页面应改为：LoadEmployees(sqlServerConnectionString)。
            List<Employee> employees = new List<Employee>
            {
                new Employee { Account = "zhangsan", DisplayName = "张三", Department = "财务部" },
                new Employee { Account = "lisi", DisplayName = "李四", Department = "销售部" },
                new Employee { Account = "wangwu", DisplayName = "王五", Department = "采购部" }
            };

            string mySqlConnectionString = ConfigurationManager
                .ConnectionStrings["InvoiceMySql"].ConnectionString;
            List<InvoiceSummary> summaries = LoadInvoiceSummaries(mySqlConnectionString);
            DataTable result = MergeByAccount(employees, summaries);

            foreach (DataRow row in result.Rows)
            {
                Console.WriteLine("{0} | {1} | {2} | {3} | {4:F2}",
                    row["Account"], row["DisplayName"], row["Department"],
                    row["InvoiceCount"], row["TotalAmount"]);
            }
        }

        // 要改：把 Employee 表名、列名和在职条件改成公司的实际结构。
        internal static List<Employee> LoadEmployees(string connectionString)
        {
            const string sql = @"
SELECT account, display_name, department
FROM dbo.Employee
WHERE is_active = @isActive
ORDER BY account;";

            List<Employee> result = new List<Employee>();
            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@isActive", SqlDbType.Bit).Value = true;
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    int accountOrdinal = reader.GetOrdinal("account");
                    int nameOrdinal = reader.GetOrdinal("display_name");
                    int departmentOrdinal = reader.GetOrdinal("department");
                    while (reader.Read())
                    {
                        result.Add(new Employee
                        {
                            Account = reader.GetString(accountOrdinal),
                            DisplayName = reader.GetString(nameOrdinal),
                            Department = reader.IsDBNull(departmentOrdinal)
                                ? "" : reader.GetString(departmentOrdinal)
                        });
                    }
                }
            }
            return result;
        }

        // 要改：若页面只显示一个员工，增加 submit_by=@account 条件和参数。
        internal static List<InvoiceSummary> LoadInvoiceSummaries(string connectionString)
        {
            const string sql = @"
SELECT submit_by,
       COUNT(*) AS invoice_count,
       COALESCE(SUM(amount), 0) AS total_amount
FROM input_invoice
WHERE apply_status = @status
GROUP BY submit_by
ORDER BY submit_by;";

            List<InvoiceSummary> result = new List<InvoiceSummary>();
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@status", MySqlDbType.Byte).Value = 0;
                conn.Open();
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    int accountOrdinal = reader.GetOrdinal("submit_by");
                    int countOrdinal = reader.GetOrdinal("invoice_count");
                    int amountOrdinal = reader.GetOrdinal("total_amount");
                    while (reader.Read())
                    {
                        result.Add(new InvoiceSummary
                        {
                            Account = reader.GetString(accountOrdinal),
                            InvoiceCount = reader.GetInt64(countOrdinal),
                            TotalAmount = reader.GetDecimal(amountOrdinal)
                        });
                    }
                }
            }
            return result;
        }

        internal static DataTable MergeByAccount(
            IList<Employee> employees, IList<InvoiceSummary> summaries)
        {
            Dictionary<string, InvoiceSummary> byAccount =
                new Dictionary<string, InvoiceSummary>(StringComparer.OrdinalIgnoreCase);
            foreach (InvoiceSummary summary in summaries)
            {
                byAccount[summary.Account] = summary;
            }

            DataTable table = new DataTable();
            table.Columns.Add("Account", typeof(string));
            table.Columns.Add("DisplayName", typeof(string));
            table.Columns.Add("Department", typeof(string));
            table.Columns.Add("InvoiceCount", typeof(long));
            table.Columns.Add("TotalAmount", typeof(decimal));

            foreach (Employee employee in employees)
            {
                InvoiceSummary summary;
                bool found = byAccount.TryGetValue(employee.Account, out summary);
                table.Rows.Add(
                    employee.Account,
                    employee.DisplayName,
                    employee.Department,
                    found ? summary.InvoiceCount : 0L,
                    found ? summary.TotalAmount : 0m);
            }
            return table;
        }
    }
}
