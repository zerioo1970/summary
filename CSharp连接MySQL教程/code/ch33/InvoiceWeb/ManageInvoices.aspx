<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="ManageInvoices.aspx.cs" Inherits="InvoiceWeb.ManageInvoices" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta charset="utf-8" />
    <title>录入和使用发票</title>
    <style>
        body { font-family: "Microsoft YaHei", sans-serif; margin: 24px; }
        fieldset { margin-bottom: 22px; max-width: 900px; }
        label { display: inline-block; margin: 8px; }
        .message { display: block; margin: 12px 0; color: #b42318; }
        table { border-collapse: collapse; }
        th, td { border: 1px solid #ccc; padding: 7px 10px; }
    </style>
</head>
<body>
<form id="form1" runat="server">
    <h1>录入和使用发票</h1>
    <p>当前账号：<asp:Label ID="lblUser" runat="server" /></p>
    <asp:Label ID="lblMessage" runat="server" CssClass="message" />
    <fieldset>
        <legend>录入新发票</legend>
        <label>发票号 <asp:TextBox ID="txtInvoiceNo" runat="server" MaxLength="20" /></label>
        <label>日期 <asp:TextBox ID="txtInvoiceDate" runat="server" TextMode="Date" /></label>
        <label>金额 <asp:TextBox ID="txtAmount" runat="server" TextMode="Number" min="0.01" step="0.01" /></label>
        <label>销售方 <asp:TextBox ID="txtSeller" runat="server" MaxLength="100" /></label>
        <label>票夹 <asp:DropDownList ID="ddlFolder" runat="server" /></label>
        <asp:Button ID="btnSave" runat="server" Text="保存"
            OnClick="btnSave_Click" />
    </fieldset>
    <fieldset>
        <legend>标记为已使用</legend>
        <asp:GridView ID="gvInvoices" runat="server" AutoGenerateColumns="false"
            DataKeyNames="invoice_id" EmptyDataText="没有未使用发票">
            <Columns>
                <asp:TemplateField HeaderText="选择">
                    <ItemTemplate><asp:CheckBox ID="chkUse" runat="server" /></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="invoice_no" HeaderText="发票号" />
                <asp:BoundField DataField="invoice_date" HeaderText="日期"
                    DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="false" />
                <asp:BoundField DataField="seller_name" HeaderText="销售方" />
                <asp:BoundField DataField="amount" HeaderText="金额"
                    DataFormatString="{0:N2}" HtmlEncode="false" />
            </Columns>
        </asp:GridView>
        <p><label>用途 <asp:TextBox ID="txtPurpose" runat="server" MaxLength="100" /></label>
        <asp:Button ID="btnMarkUsed" runat="server" Text="标记已使用"
            OnClick="btnMarkUsed_Click" /></p>
    </fieldset>
</form>
</body>
</html>
