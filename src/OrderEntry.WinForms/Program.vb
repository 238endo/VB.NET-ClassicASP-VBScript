Imports System.Drawing
Imports System.Net.Http
Imports System.Text.Json
Imports System.Windows.Forms

Friend Module Program
    <STAThread>
    Friend Sub Main()
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)

        Dim client = LanConnection.CreateClient()

        Try
            Dim address = If(client IsNot Nothing,
                             LanConnection.Endpoint.AbsoluteUri,
                             Environment.GetEnvironmentVariable("ORDER_ENTRY_API_URL"))
            If String.IsNullOrWhiteSpace(address) Then
                address = "http://localhost:8080/api/order-details"
            End If

            Dim endpoint As Uri = Nothing
            If Not Uri.TryCreate(address, UriKind.Absolute, endpoint) OrElse
                (endpoint.Scheme <> Uri.UriSchemeHttp AndAlso endpoint.Scheme <> Uri.UriSchemeHttps) Then
                MessageBox.Show("ORDER_ENTRY_API_URL に HTTP または HTTPS の URL を指定してください。")
                Return
            End If

            If client Is Nothing Then client = New HttpClient With {.Timeout = TimeSpan.FromSeconds(10)}
            Application.Run(New OrderEntryForm(New OrderApi(endpoint, client)))
        Finally
            If client IsNot Nothing Then client.Dispose()
        End Try
    End Sub
End Module

Friend NotInheritable Class OrderEntryForm
    Inherits Form

    Private ReadOnly api As OrderApi
    Private ReadOnly productNameInput As New TextBox With {.Dock = DockStyle.Fill}
    Private ReadOnly quantity As New TextBox With {.Dock = DockStyle.Fill}
    Private ReadOnly unitPrice As New TextBox With {.Dock = DockStyle.Fill}
    Private ReadOnly addLine As New Button With {.Text = "明細に追加", .Dock = DockStyle.Fill}
    Private ReadOnly details As New DataGridView
    Private ReadOnly total As New Label With {.Text = "合計金額  0 円", .AutoSize = True, .Anchor = AnchorStyles.Right}
    Private ReadOnly notice As New Label With {.AutoSize = True, .ForeColor = Color.Firebrick}
    Private ReadOnly errors As New ErrorProvider With {.BlinkStyle = ErrorBlinkStyle.NeverBlink}
    Private lines As OrderLine() = Array.Empty(Of OrderLine)()

    Friend Sub New(api As OrderApi)
        Me.api = api
        Text = "受注明細入力"
        ClientSize = New Size(820, 480)
        MinimumSize = New Size(600, 380)
        StartPosition = FormStartPosition.CenterScreen
        Font = New Font("Yu Gothic UI", 11)
        errors.ContainerControl = Me

        Dim root As New TableLayoutPanel With {
            .ColumnCount = 1,
            .RowCount = 6,
            .Dock = DockStyle.Fill,
            .Padding = New Padding(20)
        }
        root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        For Each rowSize In {SizeType.AutoSize, SizeType.AutoSize, SizeType.AutoSize,
                           SizeType.AutoSize, SizeType.Percent, SizeType.AutoSize}
            root.RowStyles.Add(New RowStyle(rowSize, If(rowSize = SizeType.Percent, 100, 0)))
        Next

        Dim heading As New Label With {
            .Text = "受注明細入力",
            .AutoSize = True,
            .Font = New Font(Font.FontFamily, 20, FontStyle.Bold)
        }
        root.Controls.Add(heading, 0, 0)

        Dim fields As New TableLayoutPanel With {.Dock = DockStyle.Top, .AutoSize = True, .ColumnCount = 4, .RowCount = 2}
        For Each columnWidth In {44, 16, 18, 22}
            fields.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, columnWidth))
        Next
        AddInput(fields, 0, "商品名", productNameInput)
        AddInput(fields, 1, "数量（個）", quantity)
        AddInput(fields, 2, "単価（円）", unitPrice)
        fields.Controls.Add(addLine, 3, 1)
        root.Controls.Add(fields, 0, 1)
        root.Controls.Add(notice, 0, 2)
        root.Controls.Add(New Label With {.Text = "入力済みの明細", .AutoSize = True}, 0, 3)

        details.Dock = DockStyle.Fill
        details.ReadOnly = True
        details.AllowUserToAddRows = False
        details.AllowUserToDeleteRows = False
        details.RowHeadersVisible = False
        details.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        details.Columns.Add("productName", "商品名")
        details.Columns.Add("quantity", "数量")
        details.Columns.Add("unitPrice", "単価")
        details.Columns.Add("lineAmount", "明細金額")
        For Each column As DataGridViewColumn In details.Columns
            column.SortMode = DataGridViewColumnSortMode.NotSortable
        Next
        root.Controls.Add(details, 0, 4)
        root.Controls.Add(total, 0, 5)
        Controls.Add(root)

        AcceptButton = addLine
        AddHandler addLine.Click, AddressOf AddLineClicked
    End Sub

    Private Shared Sub AddInput(
        panel As TableLayoutPanel,
        column As Integer,
        caption As String,
        input As TextBox
    )
        input.AccessibleName = caption
        input.Margin = New Padding(3, 3, 23, 3)
        panel.Controls.Add(New Label With {.Text = caption, .AutoSize = True}, column, 0)
        panel.Controls.Add(input, column, 1)
    End Sub

    ''' <summary>サーバーの応答に応じて明細を更新し、失敗した場合は入力と一覧を保持する。</summary>
    Private Async Sub AddLineClicked(sender As Object, e As EventArgs)
        errors.Clear()
        notice.Text = ""
        SetInputEnabled(False)

        Try
            Dim result = Await api.AddLineAsync(productNameInput.Text, quantity.Text, unitPrice.Text, lines)
            If IsDisposed Then Return

            If result.InputError IsNot Nothing Then
                ShowInputError(result.InputError)
                Return
            End If

            lines = result.Lines
            details.Rows.Clear()
            For Each line In lines
                details.Rows.Add(line.ProductName, line.Quantity.ToString("N0") & " 個",
                                 line.UnitPrice.ToString("N0") & " 円", line.LineAmount.ToString("N0") & " 円")
            Next
            total.Text = "合計金額  " & result.TotalAmount.ToString("N0") & " 円"
            productNameInput.Clear()
            quantity.Clear()
            unitPrice.Clear()
        Catch ex As Exception When TypeOf ex Is HttpRequestException OrElse
                                   TypeOf ex Is OperationCanceledException OrElse
                                   TypeOf ex Is JsonException OrElse
                                   TypeOf ex Is NotSupportedException
            If Not IsDisposed Then notice.Text = "サーバーから結果を取得できませんでした。接続を確認してください。"
        Finally
            If Not IsDisposed Then SetInputEnabled(True)
        End Try
    End Sub

    Private Sub ShowInputError(problem As OrderError)
        Select Case problem.Field
            Case "productName"
                errors.SetError(productNameInput, problem.Message)
            Case "quantity"
                errors.SetError(quantity, problem.Message)
            Case "unitPrice"
                errors.SetError(unitPrice, problem.Message)
        End Select
        notice.Text = problem.Message
    End Sub

    Private Sub SetInputEnabled(enabled As Boolean)
        productNameInput.ReadOnly = Not enabled
        quantity.ReadOnly = Not enabled
        unitPrice.ReadOnly = Not enabled
        addLine.Enabled = enabled
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then errors.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
