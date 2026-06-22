# #0029 取引先サマリ API(件数・税込合計・未収残高)

- status: done
- created: 2026-06-22
- 由来: requests(取引先別の把握)。#0010/#0017 の発展(集計版)

## 目的 / 背景
田中さんが取引先ごとの状況(何件・いくら請求・いくら未収)をひと目で把握できるようにする。
集計はドメインの純粋関数に寄せ、pytest で固める。

## スコープ
やること:
- ドメイン: `customer_summary(invoices, payments_by_invoice) -> CustomerSummary`
  (invoice_count, billed_total=税込合計, outstanding=未収残高合計)を純粋関数で。
- API: `GET /customers/{id}/summary` → 上記を返す。取引先が無ければ 404。
やらないこと: 期間絞り込み(必要なら別 issue)、全取引先一覧の集計、UI。

## テスト内容(完了条件)
- `server/tests/test_customer_summary.py`:
  - ドメイン: 複数請求書 + 一部入金で invoice_count / billed_total / outstanding が正しい
    (税込合計と入金状況から計算。未収残高 = Σ(税込 - 入金))。
  - API: 取引先→請求書複数→一部入金 の後、`GET /customers/{id}/summary` が正しい3値を返す。
  - 不明な取引先は 404。請求書ゼロの取引先は 0/0/0。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done: 2026-06-22(/loop 外側ループ 試行3)
- 要点:
  - ドメイン `customer_summary(invoices, payments_by_invoice)`(件数 / 税込合計 / 未収残高=Σ(税込-入金))。
  - API `GET /customers/{id}/summary`(404 if 取引先なし、請求ゼロは 0/0/0)。
- 検証: `test_customer_summary.py`(ドメイン2 + API3)。`scripts/check-all.ps1` 緑(一発)。
- commits: (マージコミット参照)
