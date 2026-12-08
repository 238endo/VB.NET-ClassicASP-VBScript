# IIS 公開手順

この手順のゴールは、通常の IIS に API を配置し、同じネットワーク内の別の Windows PC から Windows Forms を HTTPS で接続し、明細を追加できることです。ここで「サーバーPC」は IIS を動かすPC、「クライアントPC」は Windows Forms を動かす別のPCを指します。サーバーPCの設定には管理者権限が必要です。クライアントPCは配布版の EXE を起動するだけです。

## 1. サーバーPCで IIS と Classic ASP を有効にする

**Windows 11** の場合

1. スタートで「Windows の機能の有効化または無効化」を検索して開く。
2. **インターネット インフォメーション サービス**を展開し、次の2つにチェックを入れる。
   - **World Wide Web サービス → アプリケーション開発機能 → ASP**。IIS が ASP ファイルを実行できるようになる。
   - **Web 管理ツール → IIS 管理コンソール**。サイトを設定する管理画面が使えるようになる。
3. **OK** を押して完了を待つ。再起動を求められたら再起動する。
4. **Win + R** を押して `inetmgr` と入力する。IIS マネージャーが開けば完了。

**Windows Server** の場合は、「サーバー マネージャー → 管理 → 役割と機能の追加」で **Web サーバー (IIS)** を選びます。役割サービスの **アプリケーション開発 → ASP** と **管理ツール → IIS 管理コンソール** を選び、完了後に IIS マネージャーを開きます。 [Classic ASP の有効化](https://learn.microsoft.com/en-us/iis/application-frameworks/running-classic-asp-applications-on-iis-7-and-iis-8/classic-asp-not-installed-by-default-on-iis)

## 2. サーバーPCに URL Rewrite を入れる

### URL Rewrite とは

URL Rewrite（URL 書き換え）は、IIS が受け取った URL を、サーバー内で別の処理先に振り分ける追加機能です。ASP.NET Core のルーティングを思い浮かべると、今回の役割をつかみやすくなります。

| 今回の例 | 役割 |
|---|---|
| `/api/order-details` | Windows Forms が POST を送る URL |
| `/api/order-details.asp` | IIS が内部で実行する Classic ASP ファイル |
| `web.config` | 上の URL を ASP ファイルに振り分けるルールが入っている設定ファイル |

Windows Forms は拡張子なしの URL に送るだけで、IIS が裏側で ASP ファイルを実行します。ルールはアプリに同梱済みです。通常の IIS に URL Rewrite を入れ、次の手順で `web.config` をコピーすると使えます。

### インストールする

1. [Microsoft 公式ダウンロードページ](https://www.iis.net/downloads/microsoft/url-rewrite)を開く。
2. **Download URL Rewrite Module 2.1 → Japanese** から、Windows の種類に合うインストーラーを選ぶ。64ビット版 Windows では **x64 installer** を選ぶ。
3. インストーラーをサーバーPCで実行し、IIS マネージャーを開き直す。
4. 左側でサーバー名を選ぶ。中央の機能一覧に **「URL Rewrite」または「URL 書き換え」** が表示されれば完了。すでに表示される場合はインストール済み。

## 3. API のファイルをコピーする

サーバーPCで `C:\Sites\OrderEntry` を作ります。プロジェクトの `src/OrderEntry.Asp` を開き、中の **`web.config` と `api` フォルダ**をコピーします。コピー後は次の構成になります。

```text
C:\Sites\OrderEntry\
├── web.config
└── api\
    ├── health.asp
    └── order-details.asp
```

## 4. サーバーPCで HTTPS の証明書を作る

この手順では、同じネットワーク内での検証用に **`orderentry.test`** という名前を使います。HTTPS では、URL の名前が証明書に載っていて、接続するPCがその証明書を信頼している必要があります。会社で証明書と DNS がすでに用意されている場合は、その名前と証明書を使い、自己署名証明書の作成と `hosts` の編集は省略します。

1. サーバーPCの PowerShell で `ipconfig` を実行し、接続中の **イーサネット** または **Wi-Fi** 欄の **IPv4 アドレス**を控える。どれか迷ったら、自宅・社内のルーターが既定のゲートウェイとして表示される欄を確認する。`vEthernet (WSL...)` は仮想ネットワーク用なので、別PCからの接続には通常の LAN のアドレスを使う。
2. サーバーPCで **Windows PowerShell を管理者として実行**し、次を実行する。証明書は IIS が使うコンピューターの証明書ストアに入り、配布版に組み込む公開証明書 `OrderEntry-LAN.cer` がユーザーフォルダにできる。

```powershell
$certificate = New-SelfSignedCertificate `
    -Type SSLServerAuthentication `
    -DnsName 'orderentry.test' `
    -FriendlyName 'OrderEntry LAN HTTPS' `
    -CertStoreLocation 'Cert:\LocalMachine\My' `
    -KeyExportPolicy NonExportable
$certificateFile = Join-Path $env:USERPROFILE 'OrderEntry-LAN.cer'
Export-Certificate `
    -Cert $certificate `
    -FilePath $certificateFile

Get-FileHash `
    -LiteralPath $certificateFile `
    -Algorithm SHA256
```

3. 表示された SHA-256 を控える。クライアントPCには、この `.cer` ファイルだけをコピーする。サーバー側の秘密鍵は証明書ストアに残る。

[Microsoft Learn の自己署名証明書作成例](https://learn.microsoft.com/en-us/powershell/module/pki/new-selfsignedcertificate?view=windowsserver2025-ps)

## 5. サーバーPCの IIS に HTTPS サイトを作る

1. サーバーPCで **Win + R** を押し、`inetmgr` と入力する。IIS マネージャーの左側で、**接続 → サーバー名 → サイト**と展開する。
2. **サイト**を右クリックして **Web サイトの追加**を選ぶ。すでに OrderEntry サイトがある場合は、そのサイトを選んで右側の **バインド → 追加**から HTTPS を追加する。物理パスは **基本設定**で確認できる。
3. 次の値を指定する。証明書の選択欄に **OrderEntry LAN HTTPS** が出ない場合は、手順4で証明書がコンピューターの個人ストアに作成されたか確認し、IIS マネージャーを開き直す。

| 画面の項目 | 入力する値 | 備考 |
|---|---|---|
| サイト名 | `OrderEntry` | IIS マネージャー内でサイトを識別する名前。 |
| アプリケーション プール | サイト名に合わせて作成される初期値のまま | サイトの処理を動かすワーカープロセスを管理する単位。 |
| 物理パス | `C:\Sites\OrderEntry` | 手順3で `web.config` と `api/` を置いたフォルダ。 |
| 種類 | `https` | TLS で通信を暗号化する。 |
| IP アドレス | 手順4で控えたサーバーPCの IPv4 | 同じネットワーク内の別PCから届くアドレスで待ち受ける。 |
| ポート | `8443` | この検証用の HTTPS ポート。URLにも `:8443` を付ける。 |
| ホスト名 | `orderentry.test` | URL と証明書に載せた名前に合わせる。 |
| サーバー名表示を要求する（SNI） | チェックを入れる | HTTPS 接続で受け取った名前を使って、IIS が証明書を選ぶ。 |
| SSL 証明書 | `OrderEntry LAN HTTPS` | 手順4で作った証明書。 |
| Web サイトを直ちに開始する | 新規作成の場合はチェックを入れる | 登録と同時にサイトを起動する。 |

4. **OK** を押し、左側の **サイト → OrderEntry** を選ぶ。右側の **Web サイトの管理** で **開始** が押せる場合は押す。**停止** が押せる状態になれば起動中。
5. 8443番が使用中なら、サイトの **バインド** で別の空きポートを使う場合は、Windows Forms の配布版が使う接続先とファイアウォールのポートも合わせる。

[Microsoft Learn の HTTPS バインド手順](https://learn.microsoft.com/en-us/iis/manage/configuring-security/how-to-set-up-ssl-on-iis)

### 証明書を画面で選べない場合

サイト追加画面の「SSL 証明書」欄で **OrderEntry LAN HTTPS** を選べない、または選んで戻っても「未選択」のままなら、画面をキャンセルしてスクリプトで設定できます。サーバーPCで **Windows PowerShell を管理者として実行**し、プロジェクトのルートに移動してから次のブロックを貼ります。`192.168.1.50` は手順4で控えたサーバーPCの IPv4 に置き換えます。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned `
    -File './scripts/Set-OrderEntryHttps.ps1' `
    -ListenAddress 192.168.1.50
```

サーバーPCにある `OrderEntry LAN HTTPS` 証明書を使い、IIS のサイトと Windows 側の HTTPS 証明書の割り当てを確認します。同じ接続先を使うサイトがすでにある場合は、公開フォルダが `C:\Sites\OrderEntry` と一致する場合だけ再利用します。異なる場合はサイト名と公開フォルダを表示して止まります。`IIS で起動済み:` と表示されたら、手順6に進みます。

今回の検証では、サイト名が `Order Entry`（空白あり）だったため、そのサイトを再利用しました。

## 6. Windows Forms の配布版を作る

サーバーPCまたはビルド用PCで、.NET 10 SDK を使って配布版を作ります。手順4で作成した公開証明書と、手順5で使ったサーバーPCの IPv4 を指定します。別のPCでビルドする場合は、公開証明書をそのPCへコピーしてパスを変更します。秘密鍵は IIS が動くサーバーPCに保持します。

README と `src` があるフォルダで、次のブロックをまとめて貼り付けます。`192.168.1.7` は今回のサーバーPCのアドレスです。環境に合わせて変更します。

```powershell
$certificateFile = "$env:USERPROFILE\OrderEntry-LAN.cer"
$serverAddress = '192.168.1.7'

dotnet publish './src/OrderEntry.WinForms/OrderEntry.WinForms.vbproj' `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    "-p:OrderEntryLanCertificate=$certificateFile" `
    "-p:OrderEntryLanAddress=$serverAddress" `
    -o './artifacts/OrderEntry-Lan-win-x64'
```

組み込みに使うプロジェクト設定と VB.NET の検証コードは、[証明書の組み込み手順](./証明書の組み込み手順.md) を参照してください。

## 7. 別のPCで配布版を起動する

1. 同じネットワーク内の Windows x64 PC に、手順6で生成した `artifacts/OrderEntry-Lan-win-x64/OrderEntry.WinForms.exe` をコピーする。
2. EXE をダブルクリックする。クライアント側での証明書の取り込み、`hosts` の編集、.NET のインストールは不要。
3. 「ノート・2個・単価150円」を入力し、**明細に追加**を押す。明細金額と合計金額の両方が **300円** になれば完了。接続できない場合は、サーバーPCの LAN アドレスとファイアウォールの TCP 8443 を確認する。 [配置・接続要件](./要件定義.md)

アプリは組み込んだ IPv4 アドレスに接続し、HTTPS では `orderentry.test` の名前と組み込んだ公開証明書の両方を検証します。IIS の証明書を更新した場合や、サーバーPCの IPv4 が変わった場合は、手順6で配布版を作り直します。

## PowerShell から HTTPS 応答を確認する

PowerShell で API を直接呼んで調べるときの手順です。配布版の接続確認は手順7で完了します。

### 接続するPCで名前と証明書を設定する

まず **サーバーPC自身**、次に同じネットワークの **クライアントPC** で、次の設定を行います。

1. スタートでメモ帳を検索して **管理者として実行**する。**ファイル → 開く**で `C:\Windows\System32\drivers\etc\hosts` を開く。ファイルが一覧に出ない場合は、ファイルの種類を「すべてのファイル」にする。
2. 最後に次のように1行追加して保存する。`192.168.1.50` は例なので、手順4で控えた実際のサーバーPCの IPv4 に置き換える。`orderentry.test` の行がすでにある場合はその行を更新する。

```text
192.168.1.50 orderentry.test
```

3. クライアントPCで、サーバーからコピーした `OrderEntry-LAN.cer` を自分のユーザーフォルダ（例 `C:\Users\ユーザー名`）に置く。次のブロックを貼り付けて実行し、表示される SHA-256 がサーバーPCで控えた値と一致することを確認する。サーバーPCでは、手順4で同じ場所に出力されている。

```powershell
Get-FileHash `
    -LiteralPath "$env:USERPROFILE\OrderEntry-LAN.cer" `
    -Algorithm SHA256
```

4. 一致したら、**Windows Forms を起動するユーザー**で次のブロックを貼り付けて実行し、証明書を「信頼されたルート証明機関」に取り込む。すでに同じ証明書を信頼済みのPCでは、この取り込みを省略できる。組織のネットワークの場合は、証明書の信頼設定を管理者に確認する。

```powershell
Import-Certificate `
    -FilePath "$env:USERPROFILE\OrderEntry-LAN.cer" `
    -CertStoreLocation 'Cert:\CurrentUser\Root'
```

### HTTPS の応答を確認する

1. **サーバーPC**の PowerShell で、次の1つ目のブロックをまとめて貼り付ける。`ok` が `True` と表示されたら、2つ目のリクエストで **300** が表示されることを確認する。
2. **クライアントPC**でも同じコマンドを実行する。サーバーPCでは成功し、クライアントPCで接続がタイムアウトする場合は、後述のファイアウォールを確認する。

```powershell
Invoke-RestMethod `
    -Uri 'https://orderentry.test:8443/api/health.asp' `
    -Method Get
```

```powershell
$form = @{
    productName = 'ノート'
    quantity = '2'
    unitPrice = '150'
}

$result = Invoke-RestMethod `
    -Uri 'https://orderentry.test:8443/api/order-details' `
    -Method Post `
    -ContentType 'application/x-www-form-urlencoded' `
    -Body $form

$result.totalAmount
```

3. クライアントPCで両方成功したら、同じ PowerShell で README と src があるプロジェクトフォルダに移動し、次を実行する。

```powershell
$env:ORDER_ENTRY_API_URL = 'https://orderentry.test:8443/api/order-details'
dotnet run `
    --project './src/OrderEntry.WinForms/OrderEntry.WinForms.vbproj'
```

4. Windows Forms で「ノート・2個・単価150円」を追加する。**明細金額と合計金額の両方が300円**なら、HTTPS での別端末からの接続確認は完了。 [配置・接続要件](./要件定義.md)

| 起きたこと | 確認する場所 |
|---|---|
| 名前が見つからない | 上記の `hosts` にサーバーPCの IPv4 と `orderentry.test` が正しく入っているか。 |
| 証明書エラー | URL の名前が `orderentry.test` か、IIS が同じ証明書を選んでいるか、接続するユーザーの信頼済みストアに取り込んだか。 |
| HTTPS 接続が途中で切れる | `hosts` の名前解決と、IIS がサイトに割り当てた証明書を確認する。この手順のスクリプトは Windows 側の証明書の割り当ても確認する。 |
| 別PCだけ接続がタイムアウトする | 同じネットワークにいるか、ファイアウォールが TCP 8443 を許可しているか。 |
| `500.19` で `rewrite` を指す | 手順2の URL Rewrite が IIS に入っているか。 |
| `404.3` が返る | 手順1の Classic ASP が有効か。 |

### ファイアウォールで受信が止まっている場合

同じサブネットから検証する例です。サーバーPCの管理者が、管理者として開いた PowerShell で実行します。この例はドメインまたはプライベートのプロファイルが対象です。コードブロック全体をまとめて貼り付けます。

```powershell
New-NetFirewallRule `
    -DisplayName 'OrderEntry LAN HTTPS 8443' `
    -Direction Inbound `
    -Action Allow `
    -Protocol TCP `
    -LocalPort 8443 `
    -RemoteAddress LocalSubnet `
    -Profile Domain,Private
```

[Windows ファイアウォールの設定](https://learn.microsoft.com/en-us/windows/security/operating-system-security/network-security/windows-firewall/configure-with-command-line)

## IIS のアクセスログを見る

1. サーバーPCで **IIS マネージャー → サイト → Order Entry → ログ記録** を開く。新規作成時に `OrderEntry` と名付けた場合は、そのサイトを選ぶ。画面の **ディレクトリ** にログの保存先が表示される。
2. IIS マネージャーの左側の **サイト** を選び、中央一覧で対象の **ID** を確認する。サイトごとのログなら、保存先にある `W3SVC<サイトID>` フォルダをエクスプローラーで開き、最新の `.log` をメモ帳で見る。
3. HTTPS の確認ページを開いたあと、ログで `/api/health.asp` を探す。`cs-method` が `GET`、`sc-status` が `200` の行が成功。ログの列名は先頭の `#Fields:` にある。W3C 形式の時刻は UTC で、日本時間は9時間を足す。

ログ記録が表示されない場合は、Windows の機能で **IIS → World Wide Web サービス → 状態と診断 → HTTP ログ** が有効か確認する。Windows Server では IIS の役割サービスにある同項目を確認する。ログ記録が表示される場合は、サイトで記録が有効か、保存先がどこかを確認してから、確認ページをもう一度開く。

HTTPS 接続が途中で切れ、アクセスログに行が出ないときは、**イベント ビューアー → Windows ログ → システム** で、同じ時刻の **Schannel** のイベントを確認する。

[Microsoft Learn の IIS ログ設定](https://learn.microsoft.com/ja-jp/iis/manage/provisioning-and-managing-iis/configure-logging-in-iis) · [Schannel のログ](https://learn.microsoft.com/en-us/troubleshoot/developer/webapps/iis/health-diagnostic-performance/enable-schannel-event-logging)

## インターネットから公開する場合

上の `orderentry.test` と自己署名証明書は LAN 内の検証用です。インターネットから使う場合は、外から届く入口と公開用の DNS を用意し、その名前に合った、利用者の端末が信頼する証明書を入口に設定します。利用者を限定したい場合はアクセス制限も設定します。

**確認済み**。通常の IIS で HTTPS を構成し、サーバーPCの Windows PowerShell 5.1 から証明書を検証した状態で、`GET /api/health.asp` が `ok: True`、`POST /api/order-details` が「ノート・2個・単価150円」で合計300円を返すことを確認しました。

**別PCで確認済み**。同じ LAN 内からの TCP 8443 を Windows ファイアウォールで許可した後、別の Windows PC から `curl --insecure` で `GET /api/health.asp` が `{"ok":true}` を返すことを確認しました。

**未確認**。別の Windows PC の Windows Forms から HTTPS で明細を追加する確認はこれからです。

## コラム | 利用者が証明書を登録せずに IIS の API を使うには

**Windows がすでに信頼している認証局の証明書を、IIS の HTTPS バインドに設定します。** Windows Forms の標準の `HttpClient` は、接続時に IIS が提示する証明書を Windows の信頼設定で検証します。配布するアプリに用意するのは接続先の HTTPS URL です。 [Windows の既定の信頼設定](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.x509certificates.x509chaintrustmode?view=net-10.0)

同じ LAN の別PCから使う場合は、次の流れで構成できます。以下の `api.example.com` は例なので、自分が管理するドメインの名前に置き換えます。

1. **接続用のドメイン名を決める。** 自分が管理するドメインから `api.example.com` のような名前を選びます。今回の `orderentry.test` は検証用の予約名なので、公的な認証局の証明書を使う場合は名前を変えます。 [IANA の予約ドメイン名一覧](https://www.iana.org/assignments/special-use-domain-names/special-use-domain-names.xhtml) · [公的な TLS 証明書の発行要件](https://cabforum.org/working-groups/server/baseline-requirements/requirements/)
2. **その名前でサーバー証明書を発行する。** たとえば Let's Encrypt の `DNS-01` では、公開 DNS に指定された TXT レコードを作り、認証局にドメインを管理していることを証明します。この方法なら、証明書の発行のために自宅の IIS をインターネットに公開する必要はありません。証明書は有効期限までに更新し、IIS に反映します。 [Let's Encrypt の DNS-01 の仕組み](https://letsencrypt.org/docs/challenge-types/#dns-01-challenge)
3. **LAN 内の DNS で、接続用の名前を IIS の IP に向ける。** B PC が参照する LAN 内の DNS に、`api.example.com → 192.168.1.7` の A レコードを設定します。手順2の公開 DNS の TXT レコードは発行時の確認用で、ここで設定する A レコードは実際の接続先を案内するためのものです。
4. **IIS の HTTPS バインドに証明書を割り当てる。** IIS マネージャーで **サイト → Order Entry → バインド** を開き、HTTPS のホスト名に `api.example.com` を指定し、その名前で発行した証明書を選びます。今回と同じ `8443` を使う場合は、LAN 内から TCP 8443 を許可します。 [IIS の HTTPS バインドの設定](https://learn.microsoft.com/en-us/iis/manage/configuring-security/how-to-set-up-ssl-on-iis#iis-manager)
5. **別PCで応答を確認し、アプリの接続先を切り替える。** B PC から `https://api.example.com:8443/api/health.asp` を開き、証明書の警告が出ず `{"ok":true}` が返ることを確認します。OrderEntry では、証明書を組み込まないビルドに `ORDER_ENTRY_API_URL` で `https://api.example.com:8443/api/order-details` を指定すると、標準の `HttpClient` で接続できます。利用者が EXE を起動するだけで使える配布にする場合は、配布側でその URL をアプリの既定値または配布設定に用意します。 [接続先を選ぶ実装](../src/OrderEntry.WinForms/Program.vb)

このコラムは構成例です。現在の OrderEntry では、`orderentry.test` と公開証明書を組み込んだ LAN 用の配布版を使っています。
