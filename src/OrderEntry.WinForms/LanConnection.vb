Imports System.IO
Imports System.Net
Imports System.Net.Http
Imports System.Net.Security
Imports System.Net.Sockets
Imports System.Reflection
Imports System.Security.Cryptography
Imports System.Security.Cryptography.X509Certificates
Imports System.Threading

Friend NotInheritable Class LanConnection
    Friend Shared ReadOnly Endpoint As New Uri("https://orderentry.test:8443/api/order-details")
    Private Const CertificateResource As String = "OrderEntry.LanCertificate"

    ''' <summary>
    ''' 配布版に組み込まれた証明書と接続先を使うクライアントを返す。
    ''' 通常のビルドでは Nothing を返す。
    ''' </summary>
    Friend Shared Function CreateClient() As HttpClient
        Dim appAssembly = GetType(LanConnection).Assembly
        Using resource = appAssembly.GetManifestResourceStream(CertificateResource)
            If resource Is Nothing Then Return Nothing

            Dim addressText As String = appAssembly.GetCustomAttributes(Of AssemblyMetadataAttribute)().
                Single(Function(item) item.Key = "OrderEntryLanAddress").Value
            Dim address As IPAddress = Nothing
            If Not IPAddress.TryParse(addressText, address) OrElse address.AddressFamily <> AddressFamily.InterNetwork Then
                Throw New InvalidOperationException("配布版に設定されたサーバーの IPv4 アドレスが無効です。")
            End If

            Using bytes As New MemoryStream()
                resource.CopyTo(bytes)
                Using serverCertificate = X509CertificateLoader.LoadCertificate(bytes.ToArray())
                    Return CreateClient(address, serverCertificate)
                End Using
            End Using
        End Using
    End Function

    ''' <summary>IIS の名前と配布時に指定した証明書を検証する専用クライアントを返す。</summary>
    Friend Shared Function CreateClient(
        address As IPAddress,
        serverCertificate As X509Certificate2
    ) As HttpClient
        Dim expectedHash = serverCertificate.GetCertHashString(HashAlgorithmName.SHA256)
        Dim chainPolicy As New X509ChainPolicy With {.TrustMode = X509ChainTrustMode.CustomRootTrust}
        chainPolicy.CustomTrustStore.Add(New X509Certificate2(serverCertificate))
        chainPolicy.ApplicationPolicy.Add(New Oid("1.3.6.1.5.5.7.3.1"))

        Dim handler As New SocketsHttpHandler With {
            .AllowAutoRedirect = False,
            .UseProxy = False,
            .ConnectCallback = Function(context, cancellationToken) New ValueTask(Of Stream)(
                ConnectAsync(context, address, cancellationToken)),
            .SslOptions = New SslClientAuthenticationOptions With {
                .CertificateChainPolicy = chainPolicy,
                .RemoteCertificateValidationCallback =
                    Function(sender, certificate, chain, errors)
                        Return errors = SslPolicyErrors.None AndAlso certificate IsNot Nothing AndAlso
                            String.Equals(certificate.GetCertHashString(HashAlgorithmName.SHA256),
                                          expectedHash,
                                          StringComparison.Ordinal)
                    End Function
            }
        }
        Return New HttpClient(handler) With {.Timeout = TimeSpan.FromSeconds(10)}
    End Function

    ''' <summary>名前解決はせず設定済みの IPv4 に接続し、TLS で使う URL の名前は維持する。</summary>
    Private Shared Async Function ConnectAsync(
        context As SocketsHttpConnectionContext,
        address As IPAddress,
        cancellationToken As CancellationToken
    ) As Task(Of Stream)
        If Not context.DnsEndPoint.Host.Equals(Endpoint.Host, StringComparison.OrdinalIgnoreCase) OrElse
            context.DnsEndPoint.Port <> Endpoint.Port Then
            Throw New HttpRequestException("配布版の接続先と一致しません。")
        End If

        Dim socket As New Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) With {.NoDelay = True}
        Try
            Await socket.ConnectAsync(address, context.DnsEndPoint.Port, cancellationToken).ConfigureAwait(False)
            Return New NetworkStream(socket, ownsSocket:=True)
        Catch
            socket.Dispose()
            Throw
        End Try
    End Function
End Class
