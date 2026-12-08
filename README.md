# 受注明細入力アプリ

受注担当者が商品名・数量・単価を入力し、明細ごとの金額と注文全体の合計を確認する学習用アプリです。

画面は VB.NET の Windows Forms で作ります。「明細に追加」を押すと、アプリが IIS 上の Classic ASP の API を直接呼び出します。サーバー側の VBScript が入力チェックと計算を行い、JSON で結果を返します。開発を通じて、画面からサーバーに渡す値、処理が分かれる条件、画面に反映する結果を説明できるようにします。

## 初めての方はここから

1. 誰が使い、どんな機能が必要かを確認する。 [要件定義](docs/要件定義.md)
2. 画面イメージ、Web API、フォルダ構成を確認する。 [詳細設計](docs/詳細設計.md)
3. 実装の順番と、次の段階へ進む目安を確認する。 [実装ロードマップ](docs/実装ロードマップ.md)
4. AI に開発を頼むときは、作業範囲と開発時のルールを確認する。 [AGENTS.md](AGENTS.md)
5. 開発中に出た質問と回答を確認する。 [FAQ](docs/FAQ.md)
6. 通常の IIS に API を配置し、別のPCで起動するための HTTPS 配布版を作る。 [IIS 公開手順](docs/IIS公開手順.md)

## ローカルで起動する

ASP.NET Core の開発でいう「API を起動する → API を単体で呼んで確認する → クライアントをつなぐ」という流れです。今回は、IIS Express が Classic ASP の API を動かし、VB.NET の Windows Forms がクライアントになります。Windows で .NET 10 SDK と IIS Express を使います。

1. 1つ目の PowerShell で `OrderEntry` に移動し、IIS Express を起動します。`IIS Express is running` が表示されたら、そのウィンドウは開いたままにします。

   ASP.NET Core の API を `dotnet run` で立ち上げるのに相当します。今回は IIS Express に `/path:` で ASP ファイルの場所を渡し、`/port:8080` で `http://localhost:8080` にサーバーを起動します。

   ```powershell
   Set-Location 'C:\Projects\VB.NET-ClassicASP-VBScript\OrderEntry'
   $asp = (Resolve-Path './src/OrderEntry.Asp' -ErrorAction Stop).Path
   & 'C:\Program Files\IIS Express\iisexpress.exe' "/path:$asp" /port:8080 /systray:false
   ```

2. 2つ目の PowerShell でも `OrderEntry` に移動し、IIS の応答を確認します。`ok` が `True` と表示されれば、Classic ASP が動いています。

   ASP.NET Core で `MapGet("/health", ...)` を作り、API だけ先に呼び出すのと同じ考え方です。PowerShell が `GET /api/health.asp` を送り、IIS Express が `health.asp` の VBScript を実行します。`{"ok":true}` が返れば、サーバー起動から ASP の実行まで確認できています。

   ```powershell
   Set-Location 'C:\Projects\VB.NET-ClassicASP-VBScript\OrderEntry'
   Invoke-RestMethod 'http://localhost:8080/api/health.asp'
   ```

3. `True` を確認したら、2つ目の PowerShell で Windows Forms を起動します。

   ここでの `dotnet run` はクライアントの Windows Forms を起動します。「明細に追加」を押すと、VB.NET の `HttpClient` が `POST /api/order-details` を送ります。ASP.NET Core なら `MapPost` やコントローラーで受ける部分を、今回は IIS の `web.config` が `order-details.asp` に振り分け、ファイル内の VBScript が処理します。Windows Forms が返ってきた JSON を読み取って、一覧と合計を更新します。

   ```powershell
   dotnet run --project ./src/OrderEntry.WinForms/OrderEntry.WinForms.vbproj
   ```

別の場所にクローンした場合は、両方の `Set-Location` を `README.md` と `src/` があるフォルダに合わせます。`localhost:8080` に接続できない場合は、1つ目の PowerShell に出ている IIS Express のエラーを確認します。8080番ポートが使用中なら、IIS Express の `/port:` と `health.asp` の URL を同じ空きポートに変え、Windows Forms の起動前に `$env:ORDER_ENTRY_API_URL` にそのポートの `/api/order-details` の URL を設定します。

通常の IIS に配置して HTTPS で確認する場合は、API のファイルを公開用フォルダにコピーし、そのフォルダを IIS のサイトに指定します。 [IIS 公開手順](docs/IIS公開手順.md)

「ノート・2個・150円」を追加すると300円、「ペン・3個・80円」を続けて追加すると合計540円になります。数量に文字を入れた場合や IIS Express を止めた場合は、入力値と登録済みの明細が画面に残ります。

## Git で作業する

### ブランチの切り方

Git で管理を始めたら、最新の既定ブランチから作業ごとにブランチを作ります。名前は `種類/作業内容` とし、作業内容には英小文字とハイフンを使います。

| 種類 | 用途 | 例 |
|---|---|---|
| `feature/` | 機能の追加 | `feature/add-order-detail` |
| `fix/` | 不具合の修正 | `fix/show-connection-error` |
| `docs/` | 資料の追加や修正 | `docs/update-readme` |

### コミットメッセージの書き方

Visual Studio の「Git 変更」画面では、メッセージの1行目を `種類: 何をどう変えたか` の形で書きます。変更の理由や確認結果も残す場合は、1行空けて補足します。

| 種類 | 使う場面 | 入力例 |
|---|---|---|
| `docs` | README や設計資料の変更 | `docs: 実装ロードマップを追加` |
| `feat` | 機能の追加 | `feat: 明細金額を返す ASP を追加` |
| `fix` | 不具合の修正 | `fix: 通信エラー時に入力値を保持` |

### プルリクエストの書き方

GitHub でプルリクエストを作るときは、タイトルに変更全体の要約を書きます。1件のコミットで変更全体を説明できる場合は、コミットメッセージと同じ文言を使えます。説明欄には変更内容と確認結果を書きます。

```markdown
## 変更内容

- README と AGENTS.md を追加しました。
- 詳細設計のフォルダ構成に両ファイルを記載しました。

## 確認したこと

- README から要件定義、詳細設計、実装ロードマップを開けることを確認しました。
```
