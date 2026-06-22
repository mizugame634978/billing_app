# #0004 CSV 取込(明細 / 取引先の一括インポート)

- status: done
- created: 2026-06-21

## 目的 / 背景
会計/請求では既存データの CSV 取込が現実的に必要。パース・検証・エラー行の報告を
ドメイン側の純粋関数に寄せ、テストで固める(自走に効く形にする)。

## スコープ
やること:
- ドメイン: CSV1行→エンティティへの変換と検証(必須項目・型・税率・負値拒否)を純粋関数で。
- 取込結果: 成功件数と、行番号付きのエラー一覧を返す(部分成功の方針を明記)。
- API: multipart で CSV を受け、取込結果(成功/失敗行)を JSON で返すエンドポイント。
やらないこと: クライアント側のファイル選択 UI(別 issue)、文字コード自動判別の作り込み(まず UTF-8/BOM対応)。

## テスト内容(完了条件)
- `server/tests/test_csv_import.py`:
  - 正常な複数行 → 全件成功・件数一致。
  - 不正行(必須欠落・負の数量・未対応税率)→ その行だけエラーに、行番号が正しい。
  - ヘッダのみ/空ファイル → 成功0・エラー0(またはエラー方針どおり)。
  - 余分な空白・BOM 付き UTF-8 を許容。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done: 2026-06-22
- 要点:
  - ドメイン `parse_invoice_lines_csv(text)`(純粋関数): description/quantity/unit_price/tax_rate(任意)を
    LineItem に変換。BOM・前後空白許容、余分な列は無視、行ごとに検証して妥当行(items)と
    行番号付きエラー(errors)を返す(部分解析)。負値・未対応税率の検証は `LineItem` に委譲。
  - API `POST /invoices/import`(multipart): UTF-8/BOM デコード → パース → **全行妥当でなければ
    作成せず 422 でエラー行を返す(原子性)**。0行は 422、不明な取引先は 400。
  - 「テストが大変」対策: 難所(パース/検証)を純粋関数に寄せ、ドメインテストで網羅。API は薄く確認。
- 検証: `test_csv_import.py`(ドメイン6 + API4)。`uv run pytest -q` = 69 passed。
  `pwsh -File scripts/check.ps1` 緑。docs(data-model API表・architecture ロードマップ)更新。
- 補足: クライアントのファイル選択 UI は対象外(必要なら別 issue)。
- commits: (マージコミット参照)
