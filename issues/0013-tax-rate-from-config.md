# #0013 税率を直書きから設定値に切り出す(税制改定に備える)

- status: done
- created: 2026-06-21

## 目的 / 背景
税率(標準10% / 軽減8%)が複数箇所に**直書き**されている(`domain.py` の `TAX_STANDARD`/
`TAX_REDUCED`、クライアントの `InvoiceLineEntry._taxRate = 0.10`、`LineItemIn.tax_rate` 既定など)。
将来の税率変更・税制改定で複数箇所を直すのは事故のもと。**税率の定義を1か所(設定)に集約**し、
そこから読む形にする。

注意(重要): 過去の請求書は**発行時の税率を保持**する(明細に `tax_rate` を保存済みなので歴史は
壊れない)。本 issue が変えるのは「新規作成時に使える税率の集合と既定値」をどこから取るか。

## スコープ
やること:
- サーバ: 税率設定の単一ソース(例 `app/config.py` の `tax_rates()` / 既定税率)を作り、
  ドメインの検証(`LineItem` の許容税率)と既定値がそこを参照するようにする。直書き定数を排除。
- API: 利用可能な税率と既定値を返す `GET /tax-rates`(クライアントが直書きしないため)。
- クライアント: 明細の既定税率・選択肢を `GET /tax-rates` から取得(直書き 0.10 をやめる)。
やらないこと: 税率の管理 UI(編集画面)、税率の有効期間(発行日で自動切替)などの高度化(将来)。

## テスト内容(完了条件)
- `server/tests`:
  - ドメインの許容税率が設定ソース由来になっている(設定を差し替えると許容集合・既定が変わる)。
  - `GET /tax-rates` が現行の税率(標準/軽減)と既定を返す。
  - 既存の合計・内訳テストが引き続き緑(挙動を変えないリファクタであること)。
- `BillingClient.Tests`: 既定税率を設定ソース(API 経由のモック)から受け取り、直書きに依存しない。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done: 2026-06-21
- 要点:
  - `app/config.py`(税率の単一ソース: `STANDARD_RATE`/`REDUCED_RATE`/`available_tax_rates()`/
    `default_tax_rate()`)。ドメインは検証・合計・内訳・既定を **呼び出し時に config 参照**(直書き排除。
    `TAX_STANDARD`/`TAX_REDUCED` は後方互換の別名で実体は config)。
  - API: `GET /tax-rates`(rates + default)。`LineItemIn.tax_rate` 既定を `default_factory` で config から。
  - クライアント: `IBillingApi.GetTaxRatesAsync` + `TaxRatesDto`。`InvoiceCreateViewModel` が税率を
    取得し、新規明細の既定・選択肢に反映(`InvoiceLineEntry` の直書き 0.10 を撤去)。明細行に税率
    ComboBox を追加。
- 検証:
  - server `test_tax_rates.py`(4: config 差し替えで既定/許容集合が変わる・新税率受理・endpoint)。
    既存の合計/内訳テストは緑のまま(挙動不変)。`uv run pytest -q` = 59 passed。
  - client: 税率既定が API 由来(直書きでない)ことをテスト。`scripts/check.ps1` 緑(client 18)。
  - `-Scenario invoice-create` の PNG をエージェントが目視(明細行に税率選択 ComboBox 表示)。
- commits: (マージコミット参照)
