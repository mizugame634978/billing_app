# #0035 取引先 管理画面(登録/編集/削除/CSV取込/サマリ)

- status: done
- created: 2026-06-24
- v0.4 テーマ: クライアント UX / 機能パリティ
- 由来: 実機フィードバック(Customer を GUI で登録できない)

## 目的 / 背景
取引先 API(作成/一覧/取得/更新/削除/CSV取込/サマリ)に対し画面が無い。取引先を画面で管理できる
ようにする(請求書作成の前提でもある)。

## スコープ
やること:
- `IBillingApi`: `CreateCustomerAsync(name)` / `UpdateCustomerAsync(id, name)` /
  `DeleteCustomerAsync(id)` / `GetCustomerSummaryAsync(id)` / `ImportCustomersAsync(csv)` を追加
  (`GetCustomersAsync` は既存)。`CustomerSummaryDto`(invoice_count/billed_total/outstanding)。
- `CustomerManagementViewModel`: 一覧、新規登録、選択行の改名・削除、選択取引先のサマリ表示、CSV 取込
  (#0023 の `IFilePicker` を流用、`/customers/import` の部分成功エラーを行単位表示)。
- `CustomerManagementView` + Shell に「取引先」ナビ。
やらないこと: 取引先の詳細属性(住所等)拡張、重複名チェック。

## テスト内容(完了条件)
- `BillingClient.Tests`:
  - 一覧読込で `GetCustomersAsync` が反映。
  - 名前空で登録不可、入力で `CreateCustomerAsync` を1回呼び一覧に反映。
  - 選択行の改名で `UpdateCustomerAsync`、削除で `DeleteCustomerAsync` を呼ぶ。
  - サマリ取得で件数/税込/未収が VM に反映。
  - CSV 取込のエラー行(部分成功)を行単位で保持。
- ui-smoke: `customers` シナリオ(一覧+新規入力で登録ボタン有効化を確認)。
- `pwsh -File scripts/check.ps1` 緑。

## 結果(完了時に追記)
- done: 2026-06-24(/loop 外側ループ 試行3)
- 要点:
  - `IBillingApi` に Create/Update/Delete/GetCustomerSummary/ImportCustomers を追加。
    `CustomerSummaryDto` / `CustomerImportResult`。422等は detail メッセージを表示。
  - `CustomerManagementViewModel`(一覧・新規・改名・削除・選択でサマリ自動取得・CSV部分取込)+
    `CustomerManagementView`(master + 操作パネル + 取込エラー行)+ Shell に「取引先」ナビ。
  - これで「Customer を GUI で登録できない」フィードバックを解消。
- 検証: VM テスト6件(読込/新規可否+追加/改名/削除/サマリ/CSV部分成功)。ui-smoke `customers`。
  `scripts/check-all.ps1` 緑(client 42 / ui-smoke 9 / integration 6)。
- commits: (マージコミット参照)
