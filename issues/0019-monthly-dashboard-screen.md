# #0019 月次ダッシュボード画面(WPF)

- status: done
- created: 2026-06-21
- 関連: #0016(月次集計 API は実装済み `GET /reports/monthly`)

## 目的 / 背景
#0016 でサーバの月次集計 API は揃ったが、クライアントから見る導線が無い。田中さん(ペルソナ)が
**期間を指定して月別の売上・消費税を画面で**確認できるようにする(申告準備・経営見通し)。

## スコープ
やること:
- `BillingClient.Core`:
  - `IBillingApi.GetMonthlyReportAsync(from, to)` を追加。DTO `MonthlyRowDto`(month/subtotal/tax/total/
    tax_breakdown)。`TaxBreakdownDto` は #0010 のものを再利用。
  - `MonthlyReportViewModel`(期間 from/to の入力、読込コマンド、月別行のコレクション)。
- WPF: `MonthlyReportView`(期間入力 + 月別の表)。Shell に「月次集計」ナビボタン。
やらないこと: グラフ描画、入金ベースの集計、CSV 出力。

## テスト内容(完了条件)
- `BillingClient.Tests`:
  - 読込コマンドが `GetMonthlyReportAsync(from, to)` を指定どおり1回呼び、行に反映される。
  - 期間未入力など不正時は読込不可(あるいは既定期間で動く)を固定。
- ui-smoke: `monthly-report` シナリオを追加(期間入力→読込→月別表の描画を before/after PNG で確認。
  サーバ非依存のシームで行データを注入)。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done: 2026-06-22
- 要点:
  - `IBillingApi.GetMonthlyReportAsync(from, to)` + `MonthlyRowDto`(month/subtotal/tax/total/
    tax_breakdown)。HttpBillingApi はクエリを URL エンコードして取得。
  - `MonthlyReportViewModel`(既定期間=当年1/1〜12/31、`LoadCommand` は期間が空だと不可)。
  - `MonthlyReportView`(期間入力 + 月別表 + #0012 のエラー表示)。Shell に「月次集計」ナビ。
  - ui-smoke に `monthly-report` シナリオ追加(既定期間で集計ボタン有効・行注入で表描画を assert)。
- 検証: VM テスト3件(既定期間/空で不可/読込で API 呼び+行反映)。`pwsh -File scripts/check.ps1`
  緑(client 24 / server 59)。`-Scenario monthly-report` の PNG を目視確認。
- commits: (マージコミット参照)
