# #0016 月次集計(売上・消費税)レポート API

- status: open
- created: 2026-06-21
- 由来: requests/monthly-report.md(ペルソナ要望・優先度 中)

## 目的 / 背景
田中さんが月ごとの売上・消費税額を把握できるようにする(申告準備・経営見通し)。税率別の内訳も
出す。集計ロジックは domain に置き pytest で固める。

## スコープ
やること:
- ドメイン/集計: 期間内の請求書から月別の税抜売上・消費税・税込を集計(税率別内訳も)。
  集計の基準日は請求書の発行日(`issue_date`)。
- API: `GET /reports/monthly?from=YYYY-MM-DD&to=YYYY-MM-DD`。
やらないこと: グラフ描画、入金ベースの集計(本 issue は請求ベース)、UI(別途)。

## テスト内容(完了条件)
- `server/tests/test_report.py`:
  - 複数月・税率混在で月別の税抜/税/税込・税率別内訳が正しい(端数は既存ルール)。
  - 期間境界(月初・月末、from/to 含む/含まない)をテストで固定。
  - 該当無しの月の扱いを固定。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done:
- 要点:
- commits:
