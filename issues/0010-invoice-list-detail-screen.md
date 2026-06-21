# #0010 請求書の一覧・詳細閲覧 画面

- status: open
- created: 2026-06-21

## 目的 / 背景
ペルソナ(田中みなと)が「先月分どうだったか」を後から見返せるようにする。発行しっぱなしでは
実務にならないので、一覧から詳細(税率別内訳・合計)を確認できる導線を作る。#0009(作成画面)の
あとに置く前提。

## スコープ
やること:
- `BillingClient.Core` に `InvoiceListViewModel` / `InvoiceDetailViewModel`(UI非依存):
  - 一覧: `GET /invoices`(取引先名・発行日・税込合計などの要約)。
  - 選択 → 詳細: `GET /invoices/{id}`(明細・税率別内訳・税抜/税/税込)。
- WPF 側: `InvoiceListView` と `InvoiceDetailView`。一覧→詳細はナビゲーション(または master-detail)。
やらないこと: 編集/削除、検索/絞り込み(将来 #0014)、PDF(#0013)。

## テスト内容(完了条件)
- `BillingClient.Tests`:
  - 一覧ロードで API クライアントの `ListInvoices` が呼ばれ、要約行に変換される。
  - 行選択で `GetInvoice(id)` が呼ばれ、詳細(合計・税率別内訳)が VM に反映される。
- **ui-smoke に `invoice-list` シナリオを追加**: 一覧表示 → 1件選択 → 詳細表示を before/after で確認。
  `pwsh -File scripts/ui-smoke.ps1 -Scenario invoice-list` が exit 0。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done:
- 要点:
- commits:
