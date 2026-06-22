# #0023 CSV 取込のクライアント UI(ファイル選択)

- status: done
- created: 2026-06-22
- 関連: #0004(`POST /invoices/import` 実装済み)、#0009(取引先選択の流用)

## 目的 / 背景
#0004 でサーバの明細 CSV 取込(`POST /invoices/import`、multipart)は揃ったが、画面からの導線が無い。
田中さん(ペルソナ)が Excel エクスポートした CSV を**ファイル選択して取り込む**導線を作る。

## スコープ
やること:
- ファイル選択の副作用を Core から分離: `IFilePicker`(Core, `string? PickCsv()`)+ WPF 実装
  (`OpenFileDialog`)。DI 登録(#0020 の `IUrlLauncher` と同じ流儀)。
- `CsvImportViewModel`(Core): 取引先選択(#0009 の取得を流用)、選択ファイルパス表示、取込コマンド、
  結果表示(作成された請求書の番号・合計)/ **行番号付きエラー一覧**の表示。
- `IBillingApi.ImportInvoiceAsync(customerId, issueDate, csvBytes)`:
  - 成功 → `InvoiceDto`。
  - 422(エラー行)→ レスポンスの `detail.errors`(row/message)を**行単位で**取り出して VM に渡す
    (汎用メッセージで潰さない)。成功/失敗を表す結果型 or 専用例外で表現する。
- WPF: `CsvImportView`(取引先・ファイル選択ボタン・取込ボタン・結果/エラー表示)。Shell に「CSV取込」ナビ。
やらないこと: 取引先 CSV 取込(本 issue は明細→請求書)、文字コード自動判別、ドラッグ&ドロップ。

## テスト内容(完了条件)
- `BillingClient.Tests`:
  - ファイル未選択 or 取引先未選択で取込コマンドが実行不可。
  - 取込成功時、`ImportInvoiceAsync` が選択内容で1回呼ばれ、結果(請求書番号・合計)が VM に反映。
  - 422(エラー行)応答時、VM が**行番号付きエラー一覧**を保持し、請求書結果は出さない。
  - `IFilePicker` をモックしてファイル選択をシミュレート(実ダイアログを出さない)。
- ui-smoke: `csv-import` シナリオ(ファイル選択をシームで注入 → 取込 → 結果 or エラー表示を
  before/after PNG で確認。実ダイアログ・実サーバは使わない)。
- `pwsh -File scripts/check.ps1` が緑。
- (任意)#0021 結合スモークに CSV 取込フローを1本追加すると実サーバ往復まで担保できる。

## 結果(完了時に追記)
- done: 2026-06-22
- 要点:
  - `IFilePicker`(Core, `PickCsv()→PickedFile?`)+ `CsvFilePicker`(WPF, OpenFileDialog + 読込)。DI 登録。
  - `IBillingApi.ImportInvoiceAsync` + `HttpBillingApi`: multipart 送信。成功=`InvoiceDto`、
    **422 の `detail.errors` を行単位で取り出す**(detail が文字列の場合も全体エラー1件に正規化)。
  - `CsvImportViewModel`(取引先選択・ファイル選択・取込・結果/行エラー表示)+ `CsvImportView`。
    Shell に「CSV取込」ナビ。
  - 検証は難所(422 パース)を結合スモークで実機担保、VM ロジックは NSubstitute で。
- 検証: VM テスト3件(未選択で不可 / 成功反映 / 行エラー保持)。結合スモークに CSV 成功+エラー行を
  追加(実サーバで 422 パースを裏取り)。`scripts/check.ps1` 緑(client 29)、
  `scripts/integration.ps1` 6 passed、`-Scenario csv-import` の PNG を目視(行3/行5 のエラー表示)。
- commits: (マージコミット参照)
