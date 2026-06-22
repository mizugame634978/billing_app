# #0027 取引先 CSV 取込(部分成功)

- status: done
- created: 2026-06-22
- 由来: requests(取引先 CSV 取込)。#0004(明細CSV)の姉妹機能

## 目的 / 背景
取引先マスタを CSV で一括登録できるようにする。請求書(原子性)と違い、取引先は **部分成功**
(妥当な行は登録し、不正行は行番号付きで報告)が実務的。パース/検証はドメインの純粋関数に寄せる。

## スコープ
やること:
- ドメイン: `parse_customers_csv(text) -> CustomersCsv`(items: tuple[Customer,...], errors: tuple[CsvRowError,...])。
  列 `name`(必須)。BOM・前後空白許容、余分な列は無視。検証は `Customer` に委譲。
- API: `POST /customers/import`(multipart CSV)。**妥当行を登録**し、`{imported: [...CustomerOut], errors:
  [{row,message}]}` を返す(部分成功)。0件・全件エラーでも 200(結果を返す)。
やらないこと: 重複名チェック、更新(upsert)、クライアント UI。

## テスト内容(完了条件)
- `server/tests/test_customers_csv.py`:
  - ドメイン: 正常複数行→全件 items、エラー無し。空 name の行→その行だけ errors(行番号正しい)。
    ヘッダのみ/空→items=()・errors=()。BOM+空白許容。
  - API: 妥当2行+不正1行の CSV → 妥当2件が登録され(`GET /customers` で確認)、errors に不正行が
    行番号付きで返る(部分成功)。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done: 2026-06-22(/loop 外側ループ 試行1)
- 要点:
  - ドメイン `parse_customers_csv`(BOM/空白許容、行番号付きエラー、検証は Customer に委譲)。
  - API `POST /customers/import`(部分成功: 妥当行を登録し errors を返す、200)。
  - inner ループで自己修正1件: API テストが完全空行を使い csv に読み飛ばされて失敗 → 空白行
    (`"   "`)で「name 欠落」を表現するよう修正(`csv.DictReader` は完全な空行をスキップする)。
- 検証: `test_customers_csv.py`(ドメイン4 + API1)。`scripts/check-all.ps1` 緑
  (server / client 31 / ui-smoke 7 / integration 6)。
- commits: (マージコミット参照)
