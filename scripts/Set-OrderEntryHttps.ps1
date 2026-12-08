[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ipaddress]$ListenAddress,
    [ValidateRange(1, 65535)]
    [int]$Port = 8443
)

$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Windows PowerShell を「管理者として実行」してから、もう一度実行してください。'
}

$siteName = 'OrderEntry'
$siteFolder = 'C:\Sites\OrderEntry'
$hostName = 'orderentry.test'

foreach ($file in @('web.config', 'api\health.asp', 'api\order-details.asp')) {
    if (-not (Test-Path -LiteralPath (Join-Path $siteFolder $file) -PathType Leaf)) {
        throw "IIS の公開フォルダにファイルが見つかりません: $file"
    }
}

$localAddresses = Get-NetIPAddress -AddressFamily IPv4 -IPAddress $ListenAddress.IPAddressToString -ErrorAction SilentlyContinue
if (-not $localAddresses) {
    throw "このPCのネットワークに指定された IPv4 アドレスが見つかりません: $ListenAddress"
}

$now = Get-Date
$certificates = @(Get-ChildItem -LiteralPath 'Cert:\LocalMachine\My' | Where-Object {
    $_.FriendlyName -eq 'OrderEntry LAN HTTPS' -and
    $_.HasPrivateKey -and
    $_.DnsNameList.Unicode -contains $hostName -and
    $_.EnhancedKeyUsageList.ObjectId -contains '1.3.6.1.5.5.7.3.1' -and
    $_.NotBefore -le $now -and $_.NotAfter -gt $now
})
if ($certificates.Count -ne 1) {
    throw "有効な OrderEntry LAN HTTPS 証明書を1件に特定できません。見つかった件数: $($certificates.Count)"
}
$certificate = $certificates[0]

Import-Module IISAdministration
$bindingInformation = '{0}:{1}:{2}' -f $ListenAddress.IPAddressToString, $Port, $hostName
$wildcardBinding = '*:{0}:{1}' -f $Port, $hostName
$allIpv4Binding = '0.0.0.0:{0}:{1}' -f $Port, $hostName
$sites = @(Get-IISSite)
$owners = @($sites | Where-Object {
    $_.Bindings | Where-Object {
        $_.Protocol -eq 'https' -and
        $_.BindingInformation -in @($bindingInformation, $wildcardBinding, $allIpv4Binding)
    }
})
if ($owners.Count -gt 1) {
    throw "同じ接続先を使う IIS サイトが複数あります: $($owners.Name -join ', ')"
}

$site = $sites | Where-Object Name -eq $siteName
if ($owners.Count -eq 1) {
    $owner = $owners[0]
    if ($site -and $site.Name -ne $owner.Name) {
        throw "HTTPS はサイト「$($owner.Name)」にあり、サイト「$siteName」も存在します。どちらを使うか IIS マネージャーで確認してください。"
    }
    $site = $owner
}

if ($site) {
    $root = [Environment]::ExpandEnvironmentVariables($site.Applications['/'].VirtualDirectories['/'].PhysicalPath)
    if ($root.TrimEnd('\') -ne $siteFolder) {
        throw "候補のサイト「$($site.Name)」の公開フォルダは「$root」です。対象の「$siteFolder」と異なるため変更しません。"
    }
    $siteName = $site.Name
    Write-Output "既存の IIS サイトを使用します: $siteName"
}

$binding = @{
    Name = $siteName
    BindingInformation = $bindingInformation
    Protocol = 'https'
    CertificateThumbPrint = $certificate.Thumbprint
    CertStoreLocation = 'Cert:\LocalMachine\My'
    SslFlag = 'Sni'
}

if (-not $site) {
    New-IISSite @binding -PhysicalPath $siteFolder
}
else {
    $existing = @($site.Bindings | Where-Object {
        $_.Protocol -eq 'https' -and
        $_.BindingInformation -in @($bindingInformation, $wildcardBinding, $allIpv4Binding)
    })
    if ($existing.Count -eq 0) {
        New-IISSiteBinding @binding
    }
    elseif ($existing.Count -gt 1) {
        throw "サイト「$siteName」に同じ接続先の HTTPS バインドが複数あります。"
    }
    else {
        $registered = $existing[0]
        if (-not ($registered.SslFlags.ToString() -match '\bSni\b')) {
            throw "サイト「$siteName」の HTTPS バインドに SNI が設定されていません。IIS マネージャーで確認してください。"
        }
        if ($registered.CertificateHash) {
            $boundThumbprint = [BitConverter]::ToString($registered.CertificateHash).Replace('-', '')
            if ($boundThumbprint -ne $certificate.Thumbprint) {
                throw "サイト「$siteName」の HTTPS バインドに別の証明書が設定されています。IIS マネージャーで確認してください。"
            }
        }
        Write-Output '指定の HTTPS バインドは登録済みです。'
    }
}

$site = Get-IISSite -Name $siteName
if ($site.State -eq 'Stopped') {
    Start-IISSite -Name $siteName
}
$site = Get-IISSite -Name $siteName
if ($site.State -ne 'Started') {
    throw "サイトを起動できませんでした。現在の状態: $($site.State)"
}

# IIS のサイトにバインドがあっても、HTTPS を受ける Windows 側から
# 証明書の割り当てが外れていることがある。対象の名前とポートだけ確認する。
$endpoint = 'hostnameport={0}:{1}' -f $hostName, $Port
$tlsBinding = @(netsh.exe http show sslcert $endpoint)
if ($LASTEXITCODE -ne 0) {
    # add は新規登録だけを行う。すでに別の登録がある場合は上書きしない。
    $appId = 'appid={4dc3e181-e14b-4a21-b022-59fc669b0914}'
    netsh.exe http add sslcert $endpoint "certhash=$($certificate.Thumbprint)" $appId 'certstorename=MY'
    if ($LASTEXITCODE -ne 0) { throw 'Windows に HTTPS の証明書を登録できませんでした。' }
    $tlsBinding = @(netsh.exe http show sslcert $endpoint)
}
if ($LASTEXITCODE -ne 0 -or -not ($tlsBinding -match [regex]::Escape($certificate.Thumbprint))) {
    throw 'HTTPS に設定された証明書が今回の証明書と一致しません。'
}

Write-Output ("IIS で起動済み: https://{0}:{1}/api/health.asp" -f $hostName, $Port)
