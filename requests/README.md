# requests/ — ビジネスサイドからの要望(未 issue のバックログ)

> ペルソナ(田中みなと: フリーランス事業主)起点の「こうしたい」を、エンジニア向けの issue に
> する前の **生の要望** として置く場所。`issues/` とは役割を分ける。

## issues/ との違い
| | requests/ | issues/ |
|---|---|---|
| 視点 | 利用者(ビジネス)の言葉・困りごと | 実装者の作業単位 |
| 粒度 | 大きめ・曖昧でよい | 1機能=1issue・スコープ確定 |
| テスト内容 | **持たない**(まだ仕様未確定) | **必須**(完了条件=テスト) |
| 自走ループ | 着手対象にしない | 受け入れテストがあれば着手対象 |

## 使い方(昇格フロー)
1. 要望が来たら `requests/<slug>.md` を起票(ペルソナの声で書く)。
2. 着手すると決めたら、内容を `issues/NNNN-<slug>.md` に **昇格**(スコープ確定 +
   「## テスト内容(完了条件)」を付ける)。要望ファイルには「→ #NNNN に昇格」を追記。
3. これにより「受け入れテスト未定義の曖昧な作業」を自走ループが誤って拾うのを防ぐ
   (`docs/autonomy-harness.md` §4.5)。

## 現在の要望(優先度はペルソナ視点の目安)
| ファイル | 要望 | 優先度 | 関連 |
|---|---|---|---|
| [payment-reconciliation.md](payment-reconciliation.md) | 入金を記録して未回収を把握したい | 高 | 将来 issue |
| [invoice-pdf-print.md](invoice-pdf-print.md) | 請求書を取引先に渡せる形(PDF/印刷)にしたい | 高 | #0011 と連携 |
| [monthly-report.md](monthly-report.md) | 月次の売上・消費税額を把握したい | 中 | 将来 issue |
| [customer-history-search.md](customer-history-search.md) | 取引先ごとの請求履歴を探したい | 中 | #0010 の発展 |
