# #0015 請求書の帳票出力(印刷用 HTML → PDF)

- status: done
- created: 2026-06-21
- 由来: requests/invoice-pdf-print.md(ペルソナ要望・優先度 高)

## 目的 / 背景
田中さんが作成した請求書を取引先に渡せる「現物」にする。まず依存最小で、サーバが**印刷用 HTML**を
返し、ブラウザ印刷で PDF 化する形にする(PDF 直出力ライブラリは将来検討)。インボイス要件
(発行者・登録番号・税率別内訳)を満たす体裁にする。#0011(自社情報)が前提。

## スコープ
やること:
- API: `GET /invoices/{id}/print`(text/html)で請求書1枚の HTML を返す。
- 必須記載項目: 発行者名・住所・**登録番号(T+13桁)**、取引先名、発行日、明細、
  **税率別の課税対象額・消費税額**、税抜/税/税込合計。
- HTML 生成はテンプレート(依存最小。f-string か軽量テンプレート)。
やらないこと: PDF 直出力、レイアウトの作り込み・ロゴ、メール送付、複数通貨。

## テスト内容(完了条件)
- `server/tests/test_invoice_print.py`:
  - `GET /invoices/{id}/print` が 200 / `text/html`。
  - 出力に必須項目が含まれる(発行者名・登録番号・取引先名・各明細・税率別内訳・税込合計の各文字列)。
  - 発行者未設定時の扱い(400 もしくは発行者欄なしで生成)をテストで固定。
  - 存在しない請求書は 404。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done: 2026-06-21
- 要点:
  - `app/render.py`(標準ライブラリのみの純粋関数 `render_invoice_html`)で印刷用 HTML を生成。
    ユーザ入力は `html.escape`。税率は `10%`/`8%` 表記、税率別内訳・税抜/税/税込を表に出力。
  - API: `GET /invoices/{id}/print`(text/html)。発行者未設定は **400**、不明請求書は **404**。
  - 当面は「ブラウザ印刷で PDF 化」想定(PDF 直出力ライブラリは未導入)。
- 検証: `test_invoice_print.py`(3: 必須項目含有 / 発行者未設定400 / 不明404)。
  `uv run pytest -q` = 46 passed。`pwsh -File scripts/check.ps1` 緑。
- commits: (マージコミット参照)
