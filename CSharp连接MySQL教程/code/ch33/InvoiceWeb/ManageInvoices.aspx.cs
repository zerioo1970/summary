using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Web.UI.WebControls;
using MySql.Data.MySqlClient;

namespace InvoiceWeb
{
    public partial class ManageInvoices : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            string submitBy = GetSubmitBy();
            lblUser.Text = Server.HtmlEncode(submitBy);
            if (string.IsNullOrEmpty(submitBy))
            {
                lblMessage.Text = "未取得登录账号，请联系管理员检查身份验证。";
                btnSave.Enabled = false;
                btnMarkUsed.Enabled = false;
                return;
            }

            if (!IsPostBack)
            {
                LoadFolders(submitBy);
                BindInvoices(submitBy);
                ShowRedirectMessage();
            }
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            NewInvoice invoice;
            if (!TryReadInvoice(out invoice))
            {
                return;
            }

            try
            {
                long id = CreateService().Insert(invoice);
                RedirectAfterPost("ManageInvoices.aspx?saved=" + id);
            }
            catch (MySqlException ex)
            {
                if (ex.Number == 1062)
                {
                    lblMessage.Text = "该发票号已经存在，请核对后再保存。";
                }
                else
                {
                    lblMessage.Text = "保存失败，请记录操作时间并联系管理员。";
                }
            }
        }

        protected void btnMarkUsed_Click(object sender, EventArgs e)
        {
            List<long> ids = GetSelectedInvoiceIds();
            string purpose = txtPurpose.Text.Trim();
            if (ids.Count == 0)
            {
                lblMessage.Text = "请至少选择一张发票。";
                return;
            }
            if (purpose.Length == 0 || purpose.Length > 100)
            {
                lblMessage.Text = "用途必填，最多 100 个字符。";
                return;
            }

            try
            {
                int count = CreateService().MarkUsed(ids, GetSubmitBy(), purpose);
                RedirectAfterPost("ManageInvoices.aspx?used=" + count);
            }
            catch (InvalidOperationException ex)
            {
                lblMessage.Text = Server.HtmlEncode(ex.Message);
                BindInvoices(GetSubmitBy());
            }
            catch (MySqlException)
            {
                lblMessage.Text = "处理失败，所有选择均未生效，请联系管理员。";
                BindInvoices(GetSubmitBy());
            }
        }

        private bool TryReadInvoice(out NewInvoice invoice)
        {
            invoice = null;
            string invoiceNo = txtInvoiceNo.Text.Trim();
            string seller = txtSeller.Text.Trim();
            DateTime invoiceDate;
            decimal amount;

            if (invoiceNo.Length == 0 || invoiceNo.Length > 20)
            {
                lblMessage.Text = "发票号必填，最多 20 个字符。";
                return false;
            }
            if (!DateTime.TryParseExact(txtInvoiceDate.Text, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out invoiceDate))
            {
                lblMessage.Text = "日期格式不正确，请使用 yyyy-MM-dd。";
                return false;
            }
            if (!decimal.TryParse(txtAmount.Text, NumberStyles.Number,
                CultureInfo.InvariantCulture, out amount) || amount <= 0 ||
                amount > 9999999999.99m)
            {
                lblMessage.Text = "金额必须大于 0，且不能超过 9,999,999,999.99。";
                return false;
            }
            if (seller.Length == 0 || seller.Length > 100)
            {
                lblMessage.Text = "销售方必填，最多 100 个字符。";
                return false;
            }

            invoice = new NewInvoice
            {
                InvoiceNo = invoiceNo,
                InvoiceDate = invoiceDate,
                Amount = amount,
                SellerName = seller,
                FolderName = ddlFolder.SelectedValue,
                SubmitBy = GetSubmitBy()
            };
            return true;
        }

        private List<long> GetSelectedInvoiceIds()
        {
            List<long> ids = new List<long>();
            for (int i = 0; i < gvInvoices.Rows.Count; i++)
            {
                CheckBox checkBox =
                    (CheckBox)gvInvoices.Rows[i].FindControl("chkUse");
                if (checkBox != null && checkBox.Checked)
                {
                    ids.Add(Convert.ToInt64(gvInvoices.DataKeys[i].Value));
                }
            }
            return ids;
        }

        private void LoadFolders(string submitBy)
        {
            ddlFolder.Items.Clear();
            ddlFolder.Items.Add(new ListItem("未分类", ""));
            foreach (string folder in CreateService().GetFolders(submitBy))
            {
                ddlFolder.Items.Add(new ListItem(folder, folder));
            }
        }

        private void BindInvoices(string submitBy)
        {
            gvInvoices.DataSource = CreateService().GetUnusedInvoices(submitBy);
            gvInvoices.DataBind();
        }

        private void ShowRedirectMessage()
        {
            long id;
            int count;
            if (long.TryParse(Request.QueryString["saved"], out id) && id > 0)
            {
                lblMessage.Text = "保存成功，发票 ID：" + id;
            }
            else if (int.TryParse(Request.QueryString["used"], out count) && count > 0)
            {
                lblMessage.Text = "处理成功，共标记 " + count + " 张发票。";
            }
        }

        private void RedirectAfterPost(string url)
        {
            Response.Redirect(url, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private InvoiceWriteService CreateService()
        {
            ConnectionStringSettings setting =
                ConfigurationManager.ConnectionStrings["InvoiceMySql"];
            if (setting == null)
            {
                throw new ConfigurationErrorsException(
                    "找不到 InvoiceMySql 连接字符串。");
            }
            return new InvoiceWriteService(setting.ConnectionString);
        }

        private string GetSubmitBy()
        {
            string identityName = User.Identity.Name ?? "";
            int slash = identityName.LastIndexOf('\\');
            return slash >= 0 ? identityName.Substring(slash + 1) : identityName;
        }
    }
}
