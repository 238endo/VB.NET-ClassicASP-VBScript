<%@ Language="VBScript" %>
<%
' 変数を使うときは、先に Dim などで宣言する。
Option Explicit

' 応答の形式を JSON として呼び出し元に伝える。
Response.ContentType = "application/json"
' IIS 上で ASP が動いたことを確認するため、固定の JSON を返す。
Response.Write "{""ok"":true}"
%>
