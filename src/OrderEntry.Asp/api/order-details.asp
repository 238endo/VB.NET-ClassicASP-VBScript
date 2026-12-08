<%@ Language="VBScript" CodePage="65001" %>
<%
Option Explicit

Dim existingCount, index, prefix, productName, quantity, unitPrice, lineAmount
Dim totalAmount, lines, integerPattern, positivePattern, blankPattern, calculationFailed

Response.ContentType = "application/json"
Response.Charset = "utf-8"

If Request.ServerVariables("REQUEST_METHOD") <> "POST" Then
    Response.Status = "405 Method Not Allowed"
    Response.AddHeader "Allow", "POST"
    Response.Write "{""field"":"""",""message"":""POST で送信してください。""}"
    Response.End
End If

Set integerPattern = New RegExp
integerPattern.Pattern = "^[0-9]+$"
Set positivePattern = New RegExp
positivePattern.Pattern = "[1-9]"
Set blankPattern = New RegExp
blankPattern.Pattern = "^[\s\u0085\u00A0\u1680\u2000-\u200A\u2028\u2029\u202F\u205F\u3000]*$"

' 初めて呼び出すときは count を省略できる。既存明細は item0. から順に受け取る。
existingCount = Request.Form("count")
If existingCount = "" Then existingCount = "0"
If Not integerPattern.Test(existingCount) Or Len(existingCount) > 6 Then
    WriteError "", "送信された明細件数が不正です。"
End If
existingCount = CLng(existingCount)
If existingCount > Request.Form.Count \ 3 Then
    WriteError "", "送信された明細件数が不正です。"
End If

totalAmount = CCur(0)
lines = ""
For index = 0 To existingCount
    prefix = ""
    If index < existingCount Then prefix = "item" & index & "."

    productName = Trim(Request.Form(prefix & "productName"))
    quantity = Trim(Request.Form(prefix & "quantity"))
    unitPrice = Trim(Request.Form(prefix & "unitPrice"))

    If blankPattern.Test(productName) Then WriteError "productName", "商品名を入力してください。"
    If Not integerPattern.Test(quantity) Or Not positivePattern.Test(quantity) Then
        WriteError "quantity", "数量は1以上の整数で入力してください。"
    End If
    If Not integerPattern.Test(unitPrice) Then
        WriteError "unitPrice", "単価は0以上の整数で入力してください。"
    End If

    ' 円単位の金額を Currency 型で計算し、型の範囲を超えた場合はエラーにする。
    On Error Resume Next
    quantity = CCur(quantity)
    unitPrice = CCur(unitPrice)
    lineAmount = quantity * unitPrice
    totalAmount = totalAmount + lineAmount
    calculationFailed = (Err.Number <> 0)
    On Error GoTo 0
    If calculationFailed Then WriteError "", "数量、単価、または金額が計算できる範囲を超えています。"

    If index > 0 Then lines = lines & ","
    lines = lines & "{""productName"":" & JsonString(productName) & _
        ",""quantity"":" & CStr(quantity) & ",""unitPrice"":" & CStr(unitPrice) & _
        ",""lineAmount"":" & CStr(lineAmount) & "}"
Next

Response.Write "{""lines"":[" & lines & "],""totalAmount"":" & CStr(totalAmount) & "}"

Sub WriteError(ByVal fieldName, ByVal message)
    Response.Status = "400 Bad Request"
    Response.Write "{""field"":" & JsonString(fieldName) & ",""message"":" & JsonString(message) & "}"
    Response.End
End Sub

' 商品名の引用符、バックスラッシュ、制御文字を JSON 向けに処理する。
Function JsonString(ByVal value)
    Dim result, position, character, code
    result = """"
    For position = 1 To Len(value)
        character = Mid(value, position, 1)
        code = AscW(character)
        If code = 34 Or code = 92 Then
            result = result & "\" & character
        ElseIf code >= 0 And code < 32 Then
            result = result & "\u" & Right("0000" & Hex(code), 4)
        Else
            result = result & character
        End If
    Next
    JsonString = result & """"
End Function
%>
