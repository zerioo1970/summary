<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="DualDatabaseCheck.aspx.cs" Inherits="ExistingInvoiceWeb.DualDatabaseCheck" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta charset="utf-8" />
    <title>双数据库连接检查</title>
</head>
<body>
    <form id="form1" runat="server">
        <h1>双数据库连接检查</h1>
        <p>SQL Server 员工：<asp:Label ID="lblEmployee" runat="server" /></p>
        <p>MySQL 未使用发票：<asp:Label ID="lblInvoiceCount" runat="server" /></p>
    </form>
</body>
</html>
