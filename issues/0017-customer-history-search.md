# #0017 取引先別の請求履歴・絞り込み

- status: open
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
- done:
- 要点:
- commits:
