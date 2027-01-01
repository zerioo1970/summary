using System;
using System.Configuration;
using System.Globalization;
using MySql.Data.MySqlClient;

namespace InvoiceWeb
{
    public partial class UnusedInvoices : System.Web.UI.Page
    {
        private const int PageSize = 5;

        private int CurrentPage
        {
            get { return ViewState["CurrentPage"] == null ? 1 : (int)ViewState["CurrentPage"]; }
            set { ViewState["CurrentPage"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            lblMessage.Text = "";
            string submitBy = GetSubmitBy();
            lblUser.Text = Server.HtmlEncode(submitBy);

            if (string.IsNullOrEmpty(submitBy))
            {
                lblMessage.Text = "未取得登录账号，请启用 Windows 身份验证并关闭匿名身份验证。";
                btnSearch.Enabled = false;
                return;
            }

            if (!IsPostBack)
            {
                LoadFolders(submitBy);
                CurrentPage = 1;
                BindGrid();
            }
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            CurrentPage = 1;
            BindGrid();
        }

        protected void btnPrev_Click(object sender, EventArgs e)
        {
            if (CurrentPage > 1)
            {
                CurrentPage--;
                BindGrid();
            }
        }

        protected void btnNext_Click(object sender, EventArgs e)
        {
            CurrentPage++;
            BindGrid();
        }

        private void LoadFolders(string submitBy)
        {
            ddlFolder.Items.Clear();
            ddlFolder.Items.Add(new System.Web.UI.WebControls.ListItem("全部", ""));
            try
            {
                foreach (string folder in CreateService().GetFolders(submitBy))
                {
                    ddlFolder.Items.Add(new System.Web.UI.WebControls.ListItem(folder, folder));
                }
            }
            catch (MySqlException)
            {
                lblMessage.Text = "票夹加载失败，请记录操作时间并联系管理员。";
            }
        }

        private void BindGrid()
        {
            InvoiceFilter filter;
            if (!TryBuildFilter(out filter))
            {
                return;
            }

            try
            {
                InvoicePageResult result = CreateService().Search(
                    filter, CurrentPage, PageSize);
                int pageCount = Math.Max(1,
                    (int)Math.Ceiling(result.TotalCount / (double)PageSize));
                if (CurrentPage > pageCount)
                {
                    CurrentPage = pageCount;
                    result = CreateService().Search(filter, CurrentPage, PageSize);
                }

                gvInvoices.DataSource = result.Items;
                gvInvoices.DataBind();
                lblPage.Text = string.Format("第 {0} / {1} 页", CurrentPage, pageCount);
                lblTotal.Text = string.Format("共 {0} 条", result.TotalCount);
                btnPrev.Enabled = CurrentPage > 1;
                btnNext.Enabled = CurrentPage < pageCount;
            }
            catch (MySqlException)
            {
                lblMessage.Text = "查询失败，请记录操作时间并联系管理员。";
            }
        }

        private bool TryBuildFilter(out InvoiceFilter filter)
        {
            filter = null;
            DateTime fromDate;
            DateTime toDate;
            if (!TryReadDate(txtFrom.Text, "开始日期", out fromDate) ||
                !TryReadDate(txtTo.Text, "结束日期", out toDate))
            {
                return false;
            }
            if (fromDate != DateTime.MinValue && toDate != DateTime.MinValue &&
                fromDate > toDate)
            {
                lblMessage.Text = "开始日期不能晚于结束日期。";
                return false;
            }

            filter = new InvoiceFilter
            {
                SubmitBy = GetSubmitBy(),
                FolderName = ddlFolder.SelectedValue,
                SellerName = txtSeller.Text,
                FromDate = fromDate == DateTime.MinValue ? (DateTime?)null : fromDate,
                ToExclusive = toDate == DateTime.MinValue
                    ? (DateTime?)null : toDate.AddDays(1)
            };
            return true;
        }

        private bool TryReadDate(string text, string fieldName, out DateTime value)
        {
            value = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(text))
            {
                return true;
            }
            if (DateTime.TryParseExact(text, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
            {
                return true;
            }
            lblMessage.Text = fieldName + "格式不正确，请使用 yyyy-MM-dd。";
            return false;
        }

        private InvoiceQueryService CreateService()
        {
            ConnectionStringSettings setting =
                ConfigurationManager.ConnectionStrings["InvoiceMySql"];
            if (setting == null)
            {
                throw new ConfigurationErrorsException(
                    "找不到 InvoiceMySql 连接字符串。");
            }
            return new InvoiceQueryService(setting.ConnectionString);
        }

        private string GetSubmitBy()
        {
            string identityName = User.Identity.Name ?? "";
            int slash = identityName.LastIndexOf('\\');
            return slash >= 0 ? identityName.Substring(slash + 1) : identityName;
        }
    }
}
