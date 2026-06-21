# #0003 請求書ドメイン + API + 永続化

- status: done
- created: 2026-06-21

## 目的 / 背景
請求業務の中核(取引先・請求書・明細)をドメイン+APIで実装し、SQLite に永続化する。
合計計算は既存の `calculate_totals` を再利用する。

## スコープ
やること:
- ドメイン: Customer / Invoice(明細を保持)エンティティと不変条件(明細1行以上、等)。
- 永続化: 生 sqlite3 のリポジトリ層(オペレーション毎に接続開閉)。
- API: 取引先 CRUD、請求書の作成/取得/一覧。合計はサーバで計算して返す。
やらないこと: 入金消込、帳票/PDF、CSV 取込(#0004)、認証。

## テスト内容(完了条件)
- `server/tests/test_invoice_domain.py`: 明細0件の請求書は作成不可、合計が `calculate_totals` と一致、等。
- `server/tests/test_invoice_api.py`: 取引先作成→請求書作成→取得で合計(税抜/税/税込)が正しい。
  在庫POC同様、route 定義順の罠(`/invoices/{id}` と固定パスの衝突)に注意してテストで担保。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done: 2026-06-21
- 要点:
  - ドメイン拡張(`app/domain.py`): `Customer`(名前必須)、`Invoice`(明細1行以上、`totals` は
    `calculate_totals` で都度計算)。
  - 永続化: `app/db.py`(生 sqlite3・スキーマ・接続ごとに `PRAGMA foreign_keys=ON`)、
    `app/repository.py`(取引先 CRUD / 請求書 作成・取得・一覧。明細は1トランザクションで保存)。
  - API: `app/api.py`(取引先 CRUD、請求書 作成/一覧/取得。合計はサーバ計算)。
    固定パスを `/invoices/{id}` より前に定義し、route 順衝突をテストで担保。
    ドメイン不変条件違反は 422、存在しない取引先は 400。
  - DB パスは `BILLING_DB` で差し替え可。テストは `dependency_overrides` で一時 SQLite を使用。
  - 起動時に `lifespan` でスキーマ初期化。
- 検証: `server/tests/test_invoice_domain.py`(4) + `test_invoice_api.py`(6) を追加。
  `cd server; uv run pytest -q` = 15 passed。`pwsh -File scripts/check.ps1` 緑。
- commits: (マージコミット参照)
