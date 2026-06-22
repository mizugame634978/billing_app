# #0017 取引先別の請求履歴・絞り込み

- status: done
- created: 2026-06-21
- 由来: requests/customer-history-search.md(ペルソナ要望・優先度 中)

## 目的 / 背景
田中さんが「あの会社に先月いくら請求したか」をすぐ調べられるようにする。請求書一覧を取引先・期間で
絞り込めるようにする。#0010(一覧・詳細)の発展。

## スコープ
やること:
- API: `GET /invoices` に絞り込みパラメータを追加(`customer_id`, `from`, `to`)。後方互換(無指定=全件)。
- クライアント: 一覧画面(#0010)に取引先・期間の絞り込み UI を追加し、選択で再取得。
やらないこと: 全文検索、金額レンジ、ページング(データ増大時に別 issue)。

## テスト内容(完了条件)
- `server/tests`:
  - `customer_id` 指定でその取引先のみ返る。`from`/`to` で期間絞り込み(境界含む)。
  - 無指定は従来どおり全件(後方互換)。
- `BillingClient.Tests`: 絞り込み条件が API クライアント呼び出しに正しく渡る。
- ui-smoke: `invoice-list` シナリオに絞り込み操作を追加(任意)。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done: 2026-06-22
- 要点:
  - サーバ: `repository.list_invoices(db, customer_id?, date_from?, date_to?)` で WHERE 動的生成。
    `GET /invoices` に `customer_id`/`from`/`to` クエリ追加(無指定=全件で後方互換)。期間は両端含む。
  - クライアント: `IBillingApi.ListInvoicesAsync(customerId?, from?, to?)`(任意引数で後方互換)。
    `InvoiceListViewModel` に取引先コンボ・期間入力・「解除(全件)」を追加し、読込時にフィルタを渡す。
    一覧画面に絞り込み UI。
- 検証: server `test_invoice_filter.py`(全件/取引先/期間境界/複合 4件)、client VM 2件(フィルタ引数
  伝達 / 空は null)。`uv run pytest` 73、`check` 緑(client 31)、`integration` 6、`-Scenario invoice-list`
  の PNG を目視(絞り込み UI 表示)。
- commits: (マージコミット参照)
