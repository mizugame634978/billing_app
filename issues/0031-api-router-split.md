# #0031 API を router 分割(ドメイン別 APIRouter)

- status: done
- created: 2026-06-23
- v0.3 テーマ: スケール設計の地固め
- 依存: #0030(ドメイン分割後が望ましいが独立でも可)

## 目的 / 背景
`app/api.py` に全エンドポイントが集中。画面/機能が増えても見通しを保つため、**ドメイン別の
APIRouter** に分割する。**振る舞い不変**(パス・ステータス・レスポンス不変)の純粋リファクタ。

## スコープ
やること:
- `app/routers/` に分割: `customers.py`(CRUD + import + summary)、`invoices.py`(作成/一覧/取得/
  print/import)、`payments.py`(登録/取消)、`reports.py`(monthly)、`misc.py`(issuer / tax-rates)。
- スキーマ(pydantic)は共有のものを `app/schemas.py` 等に集約 or 各 router に配置(重複回避を優先)。
- `app/main.py` で各 router を `include_router`。`get_db_path` 依存は共通モジュールに。
- **route 定義順の罠**(固定パスを `/{id}` より前)は分割後も保たれること(テストで担保継続)。
やらないこと: ロジック変更、パス/レスポンス変更、新機能。

## テスト内容(完了条件)
- 既存の API テスト(test_invoice_api / test_payment_* / test_*_csv / test_report / test_customer_summary /
  test_invoice_filter / test_invoice_print / test_tax_rates 等)が**変更なしで全緑**。
- `/invoices` 一覧と `/invoices/{id}` の衝突が起きない(既存テストで担保)。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done: 2026-06-23(/loop 外側ループ 試行2)
- 要点:
  - `app/api.py`(453行)を分割: `app/routers/{misc,customers,invoices,payments,reports}.py`、
    スキーマを `app/schemas.py`、変換ヘルパを `app/serializers.py`、共通依存を `app/deps.py` に。
  - `app/main.py` で各 router を include。route 順の罠(固定パスを `/{id}` より前)は invoices router 内の
    定義順で維持。
  - **後方互換**: `app/api.py` は `get_db_path` を再エクスポートするシムに(テストの
    `from app.api import get_db_path` + dependency_overrides がそのまま動く=関数オブジェクト同一)。
- 検証: 既存テスト**無改修**で server 87 passed。`scripts/check-all.ps1` 緑(check / ui-smoke 7 /
  integration)。パス・ステータス・レスポンス不変。
- commits: (マージコミット参照)
