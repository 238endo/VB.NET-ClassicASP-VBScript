# FAQ

## ローカルで Classic ASP を動かすために、何かインストールした？

今回のローカル起動のために、新たにインストールしたものはありません。このPCにすでに入っていた **IIS Express** に Classic ASP を実行する機能があり、それを使って `.asp` ファイルを動かしました。IIS Express が HTTP リクエストを受け取り、`.asp` 内の VBScript を実行します。

Windows Forms 側は、このPCにすでに入っていた .NET SDK を使って起動しました。別のPCで同じ手順を使う場合は、Classic ASP が動く IIS Express と、Windows Forms をビルドするための .NET 10 SDK を用意します。

[ローカル起動の手順](../README.md#ローカルで起動する)

## IIS Express は Windows に最初から入っている？

IIS Express は Windows の標準インストールに含まれるものではありません。Visual Studio の「ASP.NET と Web 開発」などを入れると、開発用のコンポーネントとして一緒に入ることがあります。IIS Express を単体でインストールする方法もあります。

このPCでは、Visual Studio Community のインストールに IIS Express コンポーネントが含まれていることを確認しました。Visual Studio のセットアップで一緒に入ったと考えられます。最初に入った時期や、そのとき単体でインストールしたかどうかまでは確認していません。

[Microsoft Learn の Visual Studio コンポーネント一覧](https://learn.microsoft.com/en-us/visualstudio/install/workload-component-id-vs-community?view=vs-2026)

## IIS Express は HTTP で起動する？ HTTPS にするには？

README のコマンドは `http://localhost:8080` で待ち受けます。HTTPS にするときは、ASP のコードではなく、IIS Express のサイト設定に HTTPS のバインドを用意します。ASP.NET Core の起動プロファイルで待ち受け URL を決める部分に相当します。

1. IIS Express 用の `applicationhost.config` を用意します。このPCでは、IIS Express のインストールフォルダにある `config/templates/PersonalWebServer/applicationhost.config` を作業用にコピーして使えます。
2. コピーしたファイルでサイト名を `OrderEntry`、ルートの `virtualDirectory` の `physicalPath` を `src/OrderEntry.Asp` の絶対パスにします。そのサイトの `<bindings>` に開発用の HTTPS バインドを設定します。

   ```xml
   <binding protocol="https" bindingInformation="*:44300:localhost" />
   ```

3. IIS Express を `/config:` と `/site:OrderEntry` で起動し、別の PowerShell から `https://localhost:44300/api/health.asp` を呼び出します。このPCでは、既存の IIS Express 開発用証明書で `ok: True` が返ることを確認しました。
4. Windows Forms も HTTPS に切り替える場合は、起動前に接続先を変えます。

   ```powershell
   $env:ORDER_ENTRY_API_URL = 'https://localhost:44300/api/order-details'
   dotnet run --project ./src/OrderEntry.WinForms/OrderEntry.WinForms.vbproj
   ```

IIS Express の開発用証明書はローカルの検証用です。通常の IIS で公開する場合は、IIS マネージャーのサイトの「バインド」で `https` を追加し、そのホスト名に有効な証明書を指定します。

[Microsoft Learn の IIS Express の SSL 設定](https://learn.microsoft.com/en-us/iis/extensions/using-iis-express/running-iis-express-without-administrative-privileges) · [IIS Express のコマンドライン起動](https://learn.microsoft.com/en-us/iis/extensions/using-iis-express/running-iis-express-from-the-command-line)

## HTTPS は無料？

はい、無料で HTTPS を使う方法があります。今回のローカル確認では、IIS Express の開発用証明書を使ったので追加料金はかかりませんでした。インターネットで使う HTTPS でも、無料で発行できる証明書があります。

## インターネットに公開するとお金がかかる？

公開自体に必ず料金がかかるわけではありません。無料のホスティングを使い、サービスが用意するURLで公開できる場合は、追加料金なしで始められます。外部のサーバーを有料で借りたり、自分のドメイン名を取得・更新したりすると、その分の費用がかかります。

このアプリを公開するには、Classic ASP が動くサーバーに API を配置し、Windows Forms の接続先を公開先の HTTPS の URL に変えます。今回確認したのはローカルでの動作です。

## 自宅のPCでサーバーを動かせば、スマホのモバイル回線からアクセスできる？

**条件がそろえばできます。** スマホの Wi-Fi を切ると自宅のネットワークの外に出るため、スマホから自宅のPCまで通信が届く経路が必要です。今の `localhost` は、そのアドレスを開いた機器自身を指します。スマホで `localhost` を開くと、スマホ自身に接続しようとします。

- **インターネットに直接公開する場合**、たとえば自宅に外から接続できるグローバル IPv4 アドレスがあれば、ルーターで該当ポートの通信をPCへ転送し、PCのファイアウォールでも許可します。回線事業者が IPv4 アドレスを複数の契約者で共有する方式（CGNAT）では、自宅ルーターの設定だけで直接公開できないことがあります。回線の契約によっては、外から接続できるアドレスに追加料金がかかります。[Microsoft Learn のポート転送の説明](https://learn.microsoft.com/en-us/windows-server/remote/remote-desktop-services/clients/remote-desktop-allow-outside-access) · [IETF の IP アドレス共有の解説](https://www.rfc-editor.org/rfc/rfc6269)
- **自分のスマホからだけ試す場合**は、PCとスマホを同じプライベート VPN に参加させる方法もあります。一般公開せずに、モバイル回線から自宅のPCに接続できます。[VPN の接続方式の例](https://tailscale.com/docs/reference/connection-types)

このアプリでスマホから確認できるのは、外から到達できるようにした **API の応答**です。たとえばブラウザーで起動確認用の `health.asp` にアクセスできます。商品入力の Windows Forms 画面は Windows PC 上で動くため、スマホ向け画面が必要なら別途用意します。現在のローカル起動設定ではPCの外からの接続は確認していません。

## IIS は社内向け？ インターネット向けにも使える？

**IIS は社内向けにもインターネット向けにも使える Web サーバーです。** 誰がアクセスできるかは、サーバーを置くネットワーク、ファイアウォール、接続を許可する相手で決まります。

| 使い方 | 通信が届く範囲 |
|---|---|
| ローカル開発 | 今回の IIS Express は、このPCからアプリを試すために使う。 |
| 社内向け | 社内ネットワークや社内 VPN に接続できる人に向けて、IIS 上のサイトや API を提供する。 |
| インターネット向け | インターネットから到達できる入口を設け、そこで受けたリクエストを IIS に届ける。 |

[Microsoft Learn の IIS サイト作成](https://learn.microsoft.com/en-us/iis/get-started/getting-started-with-iis/create-a-web-site) · [IIS Express の用途](https://learn.microsoft.com/en-us/iis/extensions/using-iis-express/handling-url-binding-failures-in-iis-express)

## IIS で動くアプリをインターネットに公開する一般的な流れは？

1. **公開用のサーバーにアプリを置く。** たとえば Windows Server の IIS に配置するか、Classic ASP に対応するホスティングを使う。今回のアプリでは ASP の実行機能に加え、拡張子なしの API パスを使うための URL Rewrite が必要。
2. **インターネット側の入口を用意する。** IIS 自体でアクセスを受ける構成と、手前のリバースプロキシで受けて IIS に転送する構成がある。ドメイン名を使う場合は DNS をその入口に向ける。
3. **入口で HTTPS を設定して外から確認する。** 公開する名前に合った証明書を設定し、外部の回線から API の応答を確認する。利用者を限定する API なら、HTTPS に加えて認証やアクセス制限も設定する。

流れは「スマホやPC → インターネット上の入口 → IIS 上の API」です。Classic ASP の実行と金額計算は IIS 側で行います。[IIS の HTTPS バインド](https://learn.microsoft.com/en-us/iis/configuration/system.applicationHost/sites/site/bindings/binding) · [リバースプロキシの構成例](https://learn.microsoft.com/en-us/iis/extensions/url-rewrite-module/reverse-proxy-with-url-rewrite-v2-and-application-request-routing)

## このPCをそのまま公開サーバーにする場合は何が変わる？

公開用の待ち受けを設定し、自宅の回線とルーター、Windows のファイアウォールを通って外から通信が届くようにします。たとえば自宅に外から到達できる IPv4 アドレスがあれば、ルーターで対象のポートをPCへ転送できます。外から使う間は、PCとサーバーを起動した状態にします。

利用者が自分だけなら、PCとスマホをプライベート VPN でつなぐ方法もあります。これは外出先から自分のPCに接続する方法で、不特定の利用者向けの公開とは対象が異なります。自宅の回線で外部公開できるかは今回確認していません。

## 今のPCと回線で、LAN 内やインターネットに無料で公開できる？

**LAN 内**では、すでにあるPCとネットワークを使い、別の端末からアクセスできるように設定するだけなら、通常は追加のホスティング料はかかりません。現在の起動方法は `localhost` で待ち受けるため、別の端末から使うにはサーバーの待ち受けとファイアウォールの設定が必要です。会社のネットワークでは、その組織のルールに従います。[IIS Express の外部接続について](https://learn.microsoft.com/en-us/iis/extensions/introduction-to-iis-express/iis-express-faq)

**インターネットから直接つながるかは、まだ確認できていません。** このPCには、LAN 用の IPv4 アドレスと、グローバル向けの範囲に属する IPv6 アドレスが割り当てられていました。

- **IPv4 で公開する場合**は、ルーターのインターネット側の IPv4 が外から接続可能かを確認します。PCに LAN 用の IPv4 があるだけでは、回線事業者が IPv4 を共有する方式かどうかは分かりません。回線や契約によっては、外から接続できる IPv4 に追加料金がかかります。
- **IPv6 で公開する場合**は、接続元にも IPv6 があり、ルーターとPCが外からの接続を許可する必要があります。今の契約と機器でこの条件を満たせば、サーバーを追加で借りずに公開できる可能性があります。[IPv6 での外部接続の制御](https://www.rfc-editor.org/rfc/rfc9099.html)

まずルーターのインターネット側の状態と、契約回線が外からの接続を許可しているかを確認します。今回の確認はPCの状態の読み取りまでで、ルーターや公開設定は変更していません。

## インターネットに公開するには、必ず自宅のルーターを設定する？

必要かどうかは、**アプリをどこで動かし、誰が外部からの接続を受けるか**で決まります。

| 方法 | 自宅のルーターで必要なこと |
|---|---|
| 自宅のPCへ直接つなぐ | 通常はルーターの設定が必要。IPv4 ならポート転送、IPv6 なら外からの通信を許可する設定が関係する。PC側のファイアウォールも確認する。 |
| 外部のサーバーやホスティングに置く | 接続を受けるのは外部のサーバーなので、自宅ルーターの設定は不要。公開するポートやドメインは、借りたサーバーやサービス側で設定する。 |
| 自宅のPCをトンネルサービスにつなぐ | PCから中継サービスへ外向きの接続を張り、その接続を使って外部からのリクエストを届ける。通常は自宅ルーターでポート転送を設定しなくてよい。 |

自宅で直接受ける場合も、対応しているルーターなら設定画面で変更する話です。機器の買い替えが前提になるわけではありません。

[外部からの接続とポート転送の考え方](https://learn.microsoft.com/en-us/windows-server/remote/remote-desktop-services/clients/remote-desktop-allow-outside-access) · [外向き接続を使うトンネルの仕組み](https://developers.cloudflare.com/tunnel/concepts/)

## 公開するなら、外部のサーバーを使う方法が一番多い？

**一般向けに継続して公開するサイトや API では、外部ホスティングはよく使われる方法です。** サーバーと公開用の回線を提供事業者側で用意できるので、自宅PCの起動や自宅回線に依存せず運用できます。自宅PCで直接受ける方法や中継を使う方法は、自宅で動くサービスを外から使いたい場合の選択肢です。

公開サイトの調査では、接続先がどの事業者のネットワークにあるかは分かりますが、その事業者がアプリを動かしているのか、別のサーバーへ通信を中継しているのかまでは区別できない場合があります。この3方式を直接比較した正確な順位や割合は確認できていません。[公開サイトの接続先を集計した調査](https://www.dataprovider.com/research/pdf/dataprovider-top-hosting-providers.pdf#page=4)

## 外部のサーバーやホスティングを使うとき、IIS はどう使う？

**外部の Windows サーバーで IIS を動かし、そこに Classic ASP の API を置きます。** IIS の役割はローカルで試したときと同じで、HTTP リクエストを受けて `.asp` 内の VBScript を実行し、Windows Forms に JSON を返します。

| 外部サーバーの借り方 | IIS の扱い |
|---|---|
| Windows の仮想サーバー（VPS・VM）を借りる | 借りた Windows 上で自分で IIS を設定する。Classic ASP を有効にし、今回のパスで使う URL Rewrite を用意する。API のファイルを置くフォルダを IIS のサイトに指定し、公開する名前と HTTPS を設定する。 |
| Classic ASP 対応の Windows ホスティングを使う | 事業者が用意した IIS を使う。指定された公開フォルダに ASP ファイルと設定を配置する。Classic ASP と URL Rewrite が使えるかはサービスごとに確認する。 |

仮想サーバーを借りる場合は、借りた Windows にリモートで接続して IIS を設定し、そのサイトの公開フォルダに `.asp` や `web.config` をコピーするイメージです。

今回、外部に配置するのは `src/OrderEntry.Asp/` の中身です。Windows Forms は手元のPCで起動し、接続先を公開サーバーの HTTPS の URL に変えます。外部の IIS への配置はまだ行っていません。

[Classic ASP を IIS で動かす設定](https://learn.microsoft.com/en-us/iis/application-frameworks/running-classic-asp-applications-on-iis-7-and-iis-8/scenario-build-a-classic-asp-website-on-iis) · [IIS の URL Rewrite](https://learn.microsoft.com/en-us/iis/extensions/url-rewrite-module/url-rewrite-module-configuration-reference)

## 自前の物理サーバーで IIS を使うのは、社内向けだけ？

自前の物理サーバーで動く IIS も、インターネット向けに使えます。たとえば、会社が専用の物理サーバーを自社の設備やデータセンターで運用し、外から届く入口を通じて公開サイトを提供する構成があります。

自宅の普段使いのPCなら、ローカル開発や同じネットワーク内での検証に使うのが自然です。そのPCを公開用にする場合は、外から届く経路を作り、PCと回線を動かし続ける必要があります。**物理か仮想かはサーバーの置き方で、社内向けかインターネット向けかはネットワークの設定で決まります。**

## Windows Server の仮想サーバーはどこで借りられる？

**Windows Server を選べる VPS やクラウド事業者のサイト**で申し込みます。例として、国内の VPS では ConoHa for Windows Server、クラウドでは Amazon Lightsail が Windows Server を提供しています。

申し込み後は、事業者の管理画面で Windows Server を選んで仮想サーバーを作成し、手元のPCからリモートデスクトップで接続します。接続した先の Windows で IIS と Classic ASP を設定し、API のファイルを配置します。今回の構成では URL Rewrite も用意します。

[ConoHa for Windows Server](https://vps.conoha.jp/windows/) · [Amazon Lightsail の Windows Server 作成手順](https://docs.aws.amazon.com/lightsail/latest/userguide/get-started-with-windows-based-instances-in-lightsail.html)

## Windows Server の仮想サーバーは無料で借りられる？

**継続して借りるなら、基本は有料です。** 事業者の仮想サーバーを確保する費用がかかり、Windows Server のライセンス料を含むプランもあります。HTTPS 証明書を無料で用意しても、サーバーの利用料は別にかかります。

対象者向けの無料枠やクレジットで試せるサービスもあります。「初期費用無料」は契約時の手数料が無料という意味で、月額や時間単位の利用料は別です。短期間だけ試す場合も、停止中の課金や、課金が止まる条件を確認します。たとえば Lightsail の仮想サーバーは、停止しても削除するまでは課金対象です。

[ConoHa for Windows Server の料金](https://vps.conoha.jp/windows/) · [Amazon Lightsail の課金と無料枠](https://docs.aws.amazon.com/lightsail/latest/userguide/amazon-lightsail-frequently-asked-questions-faq-billing-and-account-management.html)

## デスクトップアプリからバックエンドに HTTPS で接続するとき、証明書はアプリに組み込むもの？

通常は、**OS が持っている信頼設定でサーバー証明書を検証します。** たとえば Windows Forms の標準的な `HttpClient` は Windows の信頼設定を使います。Windows が信頼する認証局から発行された証明書なら、アプリに証明書を組み込む必要はありません。社内の認証局を使う場合も、その認証局のルート証明書を Windows がすでに信頼していれば、同じ仕組みで検証できます。 [Microsoft Learn の .NET 証明書の信頼設定](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.x509certificates.x509chaintrustmode?view=net-10.0)

**今回の OrderEntry では、IIS に自己署名証明書を設定しています。** 別のPCで Windows の証明書ストアを設定せずに接続できるよう、IIS の公開証明書を EXE に組み込み、アプリ専用の信頼設定で検証する方法を選びました。利用者に渡すのは EXE だけで、秘密鍵は IIS のサーバーPCに置きます。 [証明書の組み込み手順](./証明書の組み込み手順.md)

## 証明書を組み込まない場合、アプリを使う人にはどうやって証明書を渡す？

Windows が信頼する認証局で発行した証明書を使う場合、利用者に配るのは **アプリだけ** です。アプリが HTTPS で接続すると、サーバーが TLS の通信の中で公開証明書を提示します。アプリは、Windows がすでに信頼している認証局の証明書を使い、そのサーバー証明書の発行元と URL の名前を確認します。 [TLS で証明書が送られる仕組み](https://www.rfc-editor.org/rfc/rfc8446.html#section-4.4.2) · [証明書と接続先の名前の検証](https://curl.se/docs/sslcerts.html#Verification)

社内独自の認証局を使う場合は、たとえば管理者がグループポリシーでその認証局のルート証明書を社内PCに配布します。サーバーの公開証明書は、この場合も HTTPS 接続時にサーバーから届きます。今回の OrderEntry は、IIS の自己署名証明書を信頼するためのコピーを EXE に入れています。 [Windows での証明書の一括配布](https://learn.microsoft.com/en-us/windows-server/identity/ad-cs/distribute-certificates-group-policy) · [OrderEntry の証明書の組み込み手順](./証明書の組み込み手順.md)

## curl の `--insecure` で証明書の検証を省略しても大丈夫？

**通常の利用では、証明書の検証を有効にします。** 今回の IIS は `--insecure` を指定しても証明書を提示します。省略されるのは、curl がその証明書を信頼できるか、URL の名前に合うかを確認する処理です。通信は暗号化されますが、途中で別のサーバーが IIS になりすました場合、curl は証明書で見分けられません。 [curl 公式の証明書検証の説明](https://curl.se/docs/sslcerts.html#Skip_verification)

今回は、同じ LAN の別PCから `/api/health.asp` を呼び、サーバーに通信が届いて応答が返るかを調べるために使いました。`{"ok":true}` はその疎通確認の結果です。注文データを送る配布版では、組み込んだ公開証明書を使って IIS の証明書を検証します。実際の利用と同じ条件で確認するには、別PCで配布版を起動して明細を追加します。 [証明書の組み込み手順](./証明書の組み込み手順.md)

### 証明書の検証を有効にして確認するには？

別PCの PowerShell で、前のコマンドから `--insecure` を外して実行します。`--resolve` は接続先の IP を指定するオプションで、証明書の検証は有効のままです。

~~~powershell
curl.exe --resolve "orderentry.test:8443:192.168.1.7" "https://orderentry.test:8443/api/health.asp"
~~~

Windows の標準の curl では、このPCが IIS の自己署名証明書を信頼していなければ証明書エラーになります。curl で成功を確認する場合は、信頼できる経路で受け取った IIS の公開証明書を、接続するPCの Windows の信頼済みストアに取り込みます。配布版のアプリでは、EXE に組み込んだ証明書で検証します。 [IIS 公開手順](./IIS公開手順.md#接続するpcで名前と証明書を設定する)

サーバー証明書を検証するかは、curl や配布版アプリなどの接続する側が決めます。IIS の HTTPS 設定で、接続相手がサーバー証明書を検証したことまで強制することはできません。

### IIS 側で、証明書を提示しない端末からのアクセスを拒否できる？

できます。IIS マネージャーで対象サイトの **SSL 設定** を開き、**SSL が必要** にチェックを入れ、**クライアント証明書** を **必須（Require）** にして適用します。IIS が接続元にも証明書を求める仕組みで、相互 TLS（mTLS）と呼びます。IIS が信頼するクライアント証明書と、その証明書に対応する秘密鍵を接続する側に用意します。 [IIS のクライアント証明書の設定](https://learn.microsoft.com/en-us/iis/configuration/system.webserver/security/access)

`curl --insecure` が省略するのは、curl が IIS のサーバー証明書を確認する処理です。IIS にクライアント証明書を提示する要件は引き続き適用されるため、クライアント証明書を提示しない接続は拒否されます。OrderEntry の EXE に組み込んでいる公開証明書は IIS の本人確認に使うもので、現在の配布版はクライアント証明書を提示する構成になっていません。
