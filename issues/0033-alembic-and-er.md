# #0033 Alembic マイグレーション + ER 図

- status: open
- created: 2026-06-23
- v0.3 テーマ: スケール設計の地固め
- 依存: #0032(SQLAlchemy モデルが前提)

## 目的 / 背景
スキーマ変更を `create_all` の暗黙更新でなく**バージョン管理されたマイグレーション**で扱えるようにする
(中規模で必須)。あわせて ORM モデルから ER 図を生成し、コードとドキュメントの乖離を無くす。

## スコープ
やること:
- `alembic` を依存追加。`alembic init`、`env.py` を `app.models.Base` と `BILLING_DB` に接続。
- 現スキーマの初期リビジョンを作成(customers/invoices/invoice_lines/issuer/payments、FK 込み)。
- ER 図: モデルから Mermaid `erDiagram` を生成 or 手書き保守し `docs/data-model.md` に埋め込む
  (依存ゼロで GitHub 描画)。
- docs(data-model / architecture)にマイグレーション運用(リビジョン作成・適用手順)を明記。
やらないこと: 実データ移行ツール、複数 DB バックエンド対応、新機能。

## テスト内容(完了条件)
- クリーン DB に対し `alembic upgrade head` でスキーマが構築でき、その DB で既存テストが緑
  (もしくは初期化経路をマイグレーションに切替えても `scripts/check.ps1` 緑)。
- `docs/data-model.md` に現スキーマと一致する ER 図(Mermaid)が載る。
- `pwsh -File scripts/check.ps1` 緑。

## 結果(完了時に追記)
- done:
- 要点:
- commits:
