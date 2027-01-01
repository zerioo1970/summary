<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="SafeQuery.aspx.cs" Inherits="InvoiceWeb.SafeQuery" %>
<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server"><meta charset="utf-8" /><title>安全错误处理示例</title></head>
<body>
<form id="form1" runat="server">
    <h1>未使用发票数量</h1>
    <asp:Button ID="btnQuery" runat="server" Text="查询" OnClick="btnQuery_Click" />
    <asp:Label ID="lblResult" runat="server" />
</form>
</body>
</html>
