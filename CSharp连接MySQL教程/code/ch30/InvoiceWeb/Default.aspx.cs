using System;
using System.Configuration;
using MySql.Data.MySqlClient;

namespace InvoiceWeb
{
    public partial class _Default : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            ConnectionStringSettings setting =
                ConfigurationManager.ConnectionStrings["InvoiceMySql"];
            if (setting == null)
            {
                lblResult.Text = "配置错误：找不到 InvoiceMySql 连接字符串。";
                return;
            }

            try
            {
                using (MySqlConnection conn = new MySqlConnection(setting.ConnectionString))
                using (MySqlCommand cmd = new MySqlCommand("SELECT VERSION()", conn))
                {
                    conn.Open();
                    string version = Convert.ToString(cmd.ExecuteScalar());
                    lblResult.Text = "连接成功，MySQL 版本：" +
                        Server.HtmlEncode(version);
                }
            }
            catch (MySqlException ex)
            {
                // 第 34 章会把详细异常写入安全日志；本页先避免向浏览器暴露连接信息。
                lblResult.Text = "连接失败，MySQL 错误号：" + ex.Number;
            }
        }
    }
}
