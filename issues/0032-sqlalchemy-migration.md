# #0032 永続化を SQLAlchemy へ移行(振る舞い不変)

- status: done
- created: 2026-06-23
- v0.3 テーマ: スケール設計の地固め
- 依存: #0030/#0031 後が望ましい

## 目的 / 背景
生 sqlite3 の手書き SQL は規模拡大で破綻しやすい(FK 宣言・リレーション・型の一貫性)。SQLAlchemy に
移行し、モデル定義から構造を一元化する。**外から見た振る舞い(API レスポンス・不変条件)は変えない**。

## スコープ
やること:
- `sqlalchemy` を依存追加。`app/models.py`(customers/invoices/invoice_lines/issuer/payments の ORM、FK・
  リレーション宣言)。
- `app/repository.py` を ORM 実装に置き換え(関数シグネチャは維持 = api 層は無改修)。Session 管理は
  オペレーション毎(現状方針踏襲)。`BILLING_DB` で差し替え可能を維持。
- `app/db.py` は engine/Session 構成へ。スキーマ作成は `Base.metadata.create_all`(初期)。
- ドメイン型(`Customer`/`Invoice`/`LineItem`/`Payment`/`Issuer`)と ORM の変換は repository に閉じる
  (ドメインは ORM 非依存のまま)。
やらないこと: API/ドメインの変更、マイグレーションツール(#0033)、新機能。

## テスト内容(完了条件)
- 既存テスト(domain/API/結合)が**変更なしで全緑**。特に合計・税率別内訳・入金状況・絞り込み・CSV が不変。
- `pwsh -File scripts/check.ps1` 緑、`pwsh -File scripts/integration.ps1` 緑(実サーバ往復)。
- FK 制約が宣言され、不正な参照(存在しない customer_id への invoice 等)は従来どおり弾かれる
  (API 層の 400 検証は維持。DB 側 FK は追加の保険)。

## 結果(完了時に追記)
- done: 2026-06-23(/loop 外側ループ 試行3)
- 要点:
  - `sqlalchemy` 追加。`app/models.py`(ORM: customers/invoices/invoice_lines/issuer/payments、FK・
    リレーション・cascade 宣言)。`tax_rate` は String 保持(Decimal 往復)。
  - `app/db.py` をエンジン/セッション構成に(db_path 単位でエンジンをキャッシュ、接続時 PRAGMA で FK ON、
    `check_same_thread=False`)。`default_db_path`/`init_db`(create_all)は維持。
  - `app/repository.py` を ORM 再実装。**関数シグネチャ不変**(db_path 第1引数)→ api 層は無改修。
    ORM↔ドメイン変換は repository に閉じ、ドメインは ORM 非依存のまま。
- 検証: 既存テスト**無改修**で server 87 passed。`scripts/check-all.ps1` 緑(check / ui-smoke 7 /
  integration 6=実 FastAPI 往復)。合計・内訳・入金状況・絞り込み・CSV すべて振る舞い不変。
- commits: (マージコミット参照)
