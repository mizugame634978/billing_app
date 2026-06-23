# #0030 ドメインをパッケージ分割(境界づけ)

- status: done
- created: 2026-06-23
- v0.3 テーマ: スケール設計の地固め

## 目的 / 背景
`app/domain.py` が肥大化(税計算・請求書・取引先・発行者・入金・月次・CSV)。中規模化に向けて
**境界づけられた単位**に分割し、結合度を上げないようにする。**振る舞いは変えない純粋リファクタ**で、
既存テストが安全網になる。

## スコープ
やること:
- `app/domain/` パッケージ化:
  - `tax.py`(税率定数・`calculate_totals`・`tax_breakdown`・`_truncate_yen`)
  - `invoice.py`(`LineItem`・`Invoice`・`InvoiceTotals`・`Customer`・`Issuer`・登録番号検証)
  - `payment.py`(`Payment`・`PaymentSummary`・`validate_new_payment`・`summarize_payments`・状態定数)
  - `report.py`(`MonthlyReportRow`・`monthly_report`・`CustomerSummary`・`customer_summary`)
  - `csv_import.py`(`CsvRowError`・`InvoiceLinesCsv`・`CustomersCsv`・parse 関数)
  - `__init__.py` で**全公開名を再エクスポート**(後方互換: `from app.domain import X` を維持)。
- import 順の循環を避ける(tax ← invoice ← payment/report、csv は invoice 参照)。
やらないこと: API/repository の変更、ロジックの変更、新機能。

## テスト内容(完了条件)
- 既存テスト(`server/tests/test_*.py`)が**1件も変更なしで全緑**(`from app.domain import ...` が従来どおり動く)。
- `app/domain.py` 単一ファイルが無くなり `app/domain/` パッケージになっている。
- `pwsh -File scripts/check.ps1` が緑(server pytest + client VM)。

## 結果(完了時に追記)
- done: 2026-06-23
- 要点:
  - `app/domain.py` → `app/domain/` パッケージ(tax / invoice / payment / report / csv_import)。
    `__init__.py` で全公開名を再エクスポート → `from app.domain import X` は無改修で維持。
  - 依存方向: tax(LineItem・計算の基盤)← invoice ← report/csv_import、payment は独立。循環なし。
  - **issue メモから微調整**: 循環回避のため `LineItem`/`InvoiceTotals`/`TaxBreakdownItem` を tax.py に配置
    (`Invoice.totals` が `calculate_totals` を呼ぶため)。
- 検証: 既存テスト・api/repository を**1行も変えず** server 87 passed。`scripts/check-all.ps1` 緑
  (check / ui-smoke 7 / integration)。振る舞い不変。
- commits: (マージコミット参照)
