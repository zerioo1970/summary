using System;
using System.Configuration;
using MySql.Data.MySqlClient;

namespace InvoiceWeb
{
    public partial class SafeQuery : System.Web.UI.Page
    {
        protected void btnQuery_Click(object sender, EventArgs e)
        {
            try
            {
                long count = QueryCount();
                lblResult.Text = "未使用发票：" + count;
            }
            catch (MySqlException ex)
            {
                string correlationId = Guid.NewGuid().ToString("N");
                try
                {
                    string directory = Server.MapPath("~/App_Data/Logs");
                    ErrorLogger.WriteMySql(directory, Request.AppRelativeCurrentExecutionFilePath,
                        correlationId, ex);
                }
                catch (Exception logException)
                {
                    // 日志失败不能覆盖数据库异常；Trace 是最后的诊断退路。
                    System.Diagnostics.Trace.TraceError(
                        "MySQL 日志写入失败：{0}", logException);
                }
                lblResult.Text = "查询失败，请联系管理员。错误编号：" +
                    Server.HtmlEncode(correlationId);
            }
        }

        private static long QueryCount()
        {
            ConnectionStringSettings setting =
                ConfigurationManager.ConnectionStrings["InvoiceMySql"];
            if (setting == null)
            {
                throw new ConfigurationErrorsException(
                    "找不到 InvoiceMySql 连接字符串。");
            }

            const string sql =
                "SELECT COUNT(*) FROM input_invoice WHERE apply_status=0";
            using (MySqlConnection conn = new MySqlConnection(setting.ConnectionString))
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                conn.Open();
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }
    }
}
