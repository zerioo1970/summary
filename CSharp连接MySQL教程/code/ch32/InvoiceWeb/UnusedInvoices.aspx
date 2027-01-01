<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="UnusedInvoices.aspx.cs" Inherits="InvoiceWeb.UnusedInvoices" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta charset="utf-8" />
    <title>未使用发票查询</title>
    <style>
        body { font-family: "Microsoft YaHei", sans-serif; margin: 24px; }
        .filters label { display: inline-block; margin: 0 12px 12px 0; }
        .message { color: #b42318; }
        table { margin-top: 16px; border-collapse: collapse; }
        th, td { padding: 7px 10px; border: 1px solid #ccc; }
        .pager { margin-top: 12px; }
        .pager span, .pager a { margin-right: 10px; }
    </style>
</head>
<body>
<form id="form1" runat="server">
    <h1>未使用发票</h1>
    <p>当前账号：<asp:Label ID="lblUser" runat="server" /></p>
    <div class="filters">
        <label>票夹
            <asp:DropDownList ID="ddlFolder" runat="server" />
        </label>
        <label>销售方
            <asp:TextBox ID="txtSeller" runat="server" MaxLength="100" />
        </label>
        <label>开票日期从
            <asp:TextBox ID="txtFrom" runat="server" TextMode="Date" />
        </label>
        <label>到
            <asp:TextBox ID="txtTo" runat="server" TextMode="Date" />
        </label>
        <asp:Button ID="btnSearch" runat="server" Text="查询"
            OnClick="btnSearch_Click" />
    </div>
    <asp:Label ID="lblMessage" runat="server" CssClass="message" />
    <asp:GridView ID="gvInvoices" runat="server" AutoGenerateColumns="false"
        EmptyDataText="没有符合条件的未使用发票">
        <Columns>
            <asp:BoundField DataField="invoice_no" HeaderText="发票号码" />
            <asp:BoundField DataField="invoice_date" HeaderText="开票日期"
                DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="false" />
            <asp:BoundField DataField="seller_name" HeaderText="销售方" />
            <asp:BoundField DataField="amount" HeaderText="金额"
                DataFormatString="{0:N2}" HtmlEncode="false"
                ItemStyle-HorizontalAlign="Right" />
            <asp:BoundField DataField="folder_name" HeaderText="票夹"
                NullDisplayText="未分类" />
        </Columns>
    </asp:GridView>
    <div class="pager">
        <asp:LinkButton ID="btnPrev" runat="server" Text="上一页"
            OnClick="btnPrev_Click" />
        <asp:Label ID="lblPage" runat="server" />
        <asp:LinkButton ID="btnNext" runat="server" Text="下一页"
            OnClick="btnNext_Click" />
        <asp:Label ID="lblTotal" runat="server" />
    </div>
</form>
</body>
</html>
