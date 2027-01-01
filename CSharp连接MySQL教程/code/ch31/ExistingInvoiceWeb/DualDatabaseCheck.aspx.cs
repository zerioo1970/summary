using System;
using System.Configuration;
using System.Data;
using SqlConnection = System.Data.SqlClient.SqlConnection;
using SqlCommand = System.Data.SqlClient.SqlCommand;
using SqlParameter = System.Data.SqlClient.SqlParameter;
using SqlException = System.Data.SqlClient.SqlException;
using MySqlConnection = MySql.Data.MySqlClient.MySqlConnection;
using MySqlCommand = MySql.Data.MySqlClient.MySqlCommand;
using MySqlDbType = MySql.Data.MySqlClient.MySqlDbType;
using MySqlException = MySql.Data.MySqlClient.MySqlException;

namespace ExistingInvoiceWeb
{
    public partial class DualDatabaseCheck : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            try
            {
                lblEmployee.Text = LoadEmployeeName(User.Identity.Name);
            }
            catch (SqlException)
            {
                // 第 34 章会把异常详情写入服务端日志；页面只显示所属数据源。
                lblEmployee.Text = "SQL Server 查询失败";
            }

            try
            {
                lblInvoiceCount.Text = LoadUnusedInvoiceCount("zhangsan").ToString();
            }
            catch (MySqlException)
            {
                lblInvoiceCount.Text = "MySQL 查询失败";
            }
        }

        private static string LoadEmployeeName(string loginName)
        {
            ConnectionStringSettings setting =
                ConfigurationManager.ConnectionStrings["HrSqlServer"];
            if (setting == null)
            {
                return "未配置 HrSqlServer";
            }

            const string sql =
                "SELECT EmpName FROM HRDB.dbo.Employee WHERE LoginName = @loginName";
            using (SqlConnection conn = new SqlConnection(setting.ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add(new SqlParameter("@loginName", SqlDbType.NVarChar, 50))
                    .Value = NormalizeLoginName(loginName);
                conn.Open();
                object value = cmd.ExecuteScalar();
                return value == null || value == DBNull.Value
                    ? "未找到员工" : Convert.ToString(value);
            }
        }

        private static long LoadUnusedInvoiceCount(string submitBy)
        {
            ConnectionStringSettings setting =
                ConfigurationManager.ConnectionStrings["InvoiceMySql"];
            if (setting == null)
            {
                throw new ConfigurationErrorsException(
                    "找不到 InvoiceMySql 连接字符串。");
            }

            const string sql =
                "SELECT COUNT(*) FROM input_invoice " +
                "WHERE submit_by = @submitBy AND apply_status = 0";
            using (MySqlConnection conn = new MySqlConnection(setting.ConnectionString))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@submitBy", MySqlDbType.VarChar, 30).Value = submitBy;
                conn.Open();
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }

        private static string NormalizeLoginName(string identityName)
        {
            string value = identityName ?? "";
            int slash = value.LastIndexOf('\\');
            return slash >= 0 ? value.Substring(slash + 1) : value;
        }
    }
}
