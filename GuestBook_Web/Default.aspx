<!-- Default.aspx (simplified version) -->
<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="GuestBook_Web.Default" %>

<!DOCTYPE html>
<html>
<head>
    <title>Guest Book</title>
</head>
<body>
    <form id="form1" runat="server">
        <h1>Guest Book</h1>
        
        <div>
            <asp:Label runat="server" Text="Name:" />
            <asp:TextBox ID="txtName" runat="server" />
        </div>
        
        <div>
            <asp:Label runat="server" Text="Message:" />
            <asp:TextBox ID="txtMessage" runat="server" TextMode="MultiLine" />
        </div>
        
        <div>
            <asp:Label runat="server" Text="Photo:" />
            <asp:FileUpload ID="fileUpload" runat="server" />
        </div>
        
        <div>
            <asp:Button ID="btnSubmit" runat="server" Text="Sign Guest Book" OnClick="btnSubmit_Click" />
        </div>
        
        <hr />
        
        <asp:DataList ID="dataList" runat="server" RepeatColumns="3">
            <ItemTemplate>
                <div>
                    <h3><%# Eval("GuestName") %></h3>
                    <p><%# Eval("Message") %></p>
                    <img src='<%# Eval("ThumbnailUrl") %>' alt="Guest photo" />
                </div>
            </ItemTemplate>
        </asp:DataList>
    </form>
</body>
</html>