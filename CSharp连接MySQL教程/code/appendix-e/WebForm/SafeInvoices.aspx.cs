// code/appendix-e/WebForm/SafeInvoices.aspx.cs
using System;
using System.Configuration;
using System.Diagnostics;
using System.Web.UI;
using System.Web.UI.WebControls;
using AppendixETemplates;
using MySql.Data.MySqlClient;

namespace AppendixEWebForm
{
    public partial class SafeInvoices : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;
            LoadInvoices();
        }

        private void LoadInvoices()
        {
            string correlationId = Guid.NewGuid().ToString("N");
            try
            {
                ConnectionStringSettings item =
                    ConfigurationManager.ConnectionStrings["InvoiceMySql"];
                if (item == null)
                    throw new ConfigurationErrorsException("缺少 InvoiceMySql 连接字符串");

                // 要改：从已验证身份取得账号，不从 QueryString/Form 取得。
                string submitBy = GetSubmitBy(User == null ? null : User.Identity.Name);
                if (string.IsNullOrEmpty(submitBy))
                    throw new InvalidOperationException("无法取得已验证账号");

                gvInvoices.DataSource = InvoiceTemplates.LoadList(
                    item.ConnectionString, submitBy);
                gvInvoices.DataBind();
                lblMessage.Text = "";
            }
            catch (MySqlException ex)
            {
                try
                {
                    ErrorLogger.WriteMySql(Server.MapPath("~/App_Data/Logs"),
                        Request.AppRelativeCurrentExecutionFilePath, correlationId, ex);
                }
                catch (Exception logException)
                {
                    System.Diagnostics.Trace.TraceError("MySQL 日志写入失败: {0}", logException);
                }
                lblMessage.Text = "数据库操作失败，请联系管理员。关联编号：" + correlationId;
            }
        }

        private static string GetSubmitBy(string identityName)
        {
            if (string.IsNullOrWhiteSpace(identityName)) return null;
            int slash = identityName.LastIndexOf('\\');
            return (slash >= 0 ? identityName.Substring(slash + 1) : identityName).Trim();
        }
    }

    public partial class SafeInvoices
    {
        protected Label lblMessage;
        protected GridView gvInvoices;
    }
}
