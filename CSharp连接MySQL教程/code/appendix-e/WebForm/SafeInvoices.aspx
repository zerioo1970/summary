<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="SafeInvoices.aspx.cs" Inherits="AppendixEWebForm.SafeInvoices" %>
<!DOCTYPE html>
<html><head runat="server"><meta charset="utf-8" /><title>发票查询</title></head>
<body><form id="form1" runat="server">
  <asp:Label ID="lblMessage" runat="server" />
  <asp:GridView ID="gvInvoices" runat="server" AutoGenerateColumns="true" />
</form></body></html>
