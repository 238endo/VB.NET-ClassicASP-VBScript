Imports System.Globalization
Imports System.Net
Imports System.Net.Http
Imports System.Net.Http.Json
Imports System.Text.Json

Friend NotInheritable Class OrderApi
    Private ReadOnly endpoint As Uri
    Private ReadOnly client As HttpClient

    Friend Sub New(
        endpoint As Uri,
        client As HttpClient
    )
        Me.endpoint = endpoint
        Me.client = client
    End Sub

    ''' <summary>入力と表示中の明細を送り、更新後の注文または入力エラーを返す。</summary>
    Friend Async Function AddLineAsync(
        productName As String,
        quantity As String,
        unitPrice As String,
        existingLines As IReadOnlyList(Of OrderLine)
    ) As Task(Of OrderResult)
        Dim fields As New List(Of KeyValuePair(Of String, String)) From {
            New KeyValuePair(Of String, String)("productName", productName),
            New KeyValuePair(Of String, String)("quantity", quantity),
            New KeyValuePair(Of String, String)("unitPrice", unitPrice),
            New KeyValuePair(Of String, String)("count", existingLines.Count.ToString(CultureInfo.InvariantCulture))
        }

        For index = 0 To existingLines.Count - 1
            Dim line = existingLines(index)
            Dim prefix = "item" & index.ToString(CultureInfo.InvariantCulture) & "."
            fields.Add(New KeyValuePair(Of String, String)(prefix & "productName", line.ProductName))
            fields.Add(New KeyValuePair(Of String, String)(prefix & "quantity", line.Quantity.ToString(CultureInfo.InvariantCulture)))
            fields.Add(New KeyValuePair(Of String, String)(prefix & "unitPrice", line.UnitPrice.ToString(CultureInfo.InvariantCulture)))
        Next

        Using body As New FormUrlEncodedContent(fields)
            Using response = Await client.PostAsync(endpoint, body)
                If response.StatusCode = HttpStatusCode.BadRequest Then
                    Dim problem = Await response.Content.ReadFromJsonAsync(Of OrderError)()
                    If problem Is Nothing OrElse String.IsNullOrWhiteSpace(problem.Message) Then
                        Throw New JsonException("入力エラーの応答が不正です。")
                    End If
                    Return New OrderResult With {.InputError = problem}
                End If

                response.EnsureSuccessStatusCode()
                Dim result = Await response.Content.ReadFromJsonAsync(Of OrderResult)()
                If result Is Nothing OrElse result.Lines Is Nothing OrElse
                    result.Lines.Length <> existingLines.Count + 1 Then
                    Throw New JsonException("明細一覧の応答が不正です。")
                End If
                Return result
            End Using
        End Using
    End Function
End Class

Friend NotInheritable Class OrderResult
    ''' <summary>追加後の明細一覧。</summary>
    Public Property Lines As OrderLine()
    ''' <summary>すべての明細の合計金額（円）。</summary>
    Public Property TotalAmount As Decimal
    ''' <summary>入力エラーがあった場合の項目と理由。</summary>
    Public Property InputError As OrderError
End Class

Friend NotInheritable Class OrderLine
    ''' <summary>明細に表示する商品名。</summary>
    Public Property ProductName As String
    ''' <summary>注文数量（個）。</summary>
    Public Property Quantity As Decimal
    ''' <summary>商品1個あたりの単価（円）。</summary>
    Public Property UnitPrice As Decimal
    ''' <summary>数量と単価を掛けた明細金額（円）。</summary>
    Public Property LineAmount As Decimal
End Class

Friend NotInheritable Class OrderError
    ''' <summary>エラーのある入力欄の名前。金額全体のエラーなら空文字列。</summary>
    Public Property Field As String
    ''' <summary>画面に表示するエラーの理由。</summary>
    Public Property Message As String
End Class
