# データモデル / 不変条件 / API エンドポイント

> エンティティと業務ルール(不変条件)、API の人間向け要約。実装が進むたびに更新する。
> API の機械可読な最新仕様は FastAPI 内蔵の `/docs`(Swagger)/`/redoc` を見る。

## 現状
請求業務のコア(取引先・請求書・明細・発行者・入金・集計・CSV取込)を実装。永続化は
**SQLAlchemy**(`app/models.py` がスキーマの単一ソース、`app/repository.py` が ORM↔ドメイン変換、
#0032)。HTTP はドメイン別 router(`app/routers/*`、#0031)。スキーマ変更は **Alembic**(#0033)。

### ER 図(ORM `app/models.py` と一致)
```mermaid
erDiagram
    customers ||--o{ invoices : "請求先"
    invoices ||--o{ invoice_lines : "明細"
    invoices ||--o{ payments : "入金"

    customers {
        int id PK
        string name
    }
    invoices {
        int id PK
        int customer_id FK
        string issue_date
    }
    invoice_lines {
        int id PK
        int invoice_id FK
        string description
        int quantity
        int unit_price
        string tax_rate
    }
    payments {
        int id PK
        int invoice_id FK
        int amount
        string paid_at
    }
    issuer {
        int id PK
        string name
        string address
        string registration_number
    }
```
`issuer` は単一レコード(id=1 固定)で他テーブルと関連を持たない(自社情報)。

### マイグレーション運用(Alembic、#0033)
- 接続先は `BILLING_DB`(`alembic/env.py` が `app.db.default_db_path()` に揃える)。
- 適用: `cd server; uv run alembic upgrade head`(クリーン DB に全テーブル構築)。
- モデル変更時: `app/models.py` を編集 → `uv run alembic revision --autogenerate -m "説明"` →
  生成リビジョンを確認 → `uv run alembic upgrade head`。
- 起動時の `init_db`(`create_all`)は開発・テスト用の簡便経路として併存(本番運用は migration を正とする)。

## エンティティ(計画含む)
| エンティティ | 主な属性 | 状態 |
|---|---|---|
| LineItem(明細) | description, quantity, unit_price, tax_rate | ✅ 実装済(domain.py) |
| Invoice(請求書) | id, customer_id, issue_date, lines[], totals(計算) | ✅ #0003(domain + sqlite) |
| Customer(取引先) | id, name | ✅ #0003(domain + sqlite) |
| Issuer(発行者/自社) | name, address, registration_number(T+13桁) | ✅ #0011(単一レコード id=1) |
| Payment(入金) | id, invoice_id, amount, paid_at | ✅ #0014(domain + sqlite) |

## 不変条件(テストで固定する)
実装済(`server/tests/test_domain.py`):
- 明細の数量・単価は負にできない。
- 税率は設定(`app/config.py`)由来の集合のみ許容(既定 標準10% / 軽減8%、未対応税率は拒否)。
  税制改定時は config を直す。過去請求書は明細に税率を保存済みで影響なし(#0013)。
- **消費税は税率ごとに課税対象額を合算してから1回だけ端数処理(円未満切り捨て)**。
  明細ごとに端数処理しないこと(合計がずれる)。日本のインボイス制度に沿わせる。
- 空の請求書の合計は 0/0/0。

実装済(#0003, `tests/test_invoice_domain.py`):
- 取引先名は必須(空・空白のみは拒否)。
- 請求書は明細を最低1行持つ(空請求書は作成不可)。
- 請求書の合計(`Invoice.totals`)は `calculate_totals` と一致(冗長保存しない)。

実装済(#0011, `tests/test_domain.py`):
- 発行者の登録番号は **半角 'T' + ASCII 数字13桁** のみ(全角数字・桁数違い・接頭辞無しは拒否)。
- 発行者名・住所は必須。
- 税率別内訳(`tax_breakdown`)の消費税合計は `calculate_totals` の tax と一致する。

実装済(#0014, `tests/test_payment_domain.py`):
- 入金額は正(0・負は拒否)。
- 入金合計は請求額(税込)を超えない(過入金は拒否)。
- 入金状況は 入金0=unpaid / 残高>0=partial / 残高0=paid。

## API エンドポイント
| メソッド | パス | 用途 | 状態 |
|---|---|---|---|
| GET | `/health` | 死活確認 | ✅ |
| POST/GET/PUT/DELETE | `/customers`, `/customers/{id}` | 取引先 CRUD | ✅ #0003 |
| POST | `/customers/import` | 取引先 CSV 取込(部分成功。妥当行登録+行番号付きエラー) | ✅ #0027 |
| GET | `/customers/{id}/summary` | 取引先サマリ(請求件数・税込合計・未収残高) | ✅ #0029 |
| POST/GET | `/invoices`, `/invoices/{id}` | 請求書 作成/一覧/取得(合計＋税率別内訳＋入金状況)。一覧は `customer_id`/`from`/`to` で絞り込み可(無指定=全件) | ✅ #0003 / #0011 / #0014 / #0017 |
| POST | `/invoices/{id}/payments` | 入金登録(過入金は拒否。応答は更新後の請求書=残高/状態込み) | ✅ #0014 |
| DELETE | `/invoices/{id}/payments/{paymentId}` | 入金の取消(削除後に残高/状態を再計算して返す) | ✅ #0028 |
| GET | `/invoices/{id}/print` | 請求書の印刷用 HTML(発行者・登録番号・税率別内訳含む。発行者未設定は400) | ✅ #0015 |
| GET | `/reports/monthly?from=&to=` | 月次集計(発行日基準・両端含む・税率別内訳。月次税額は請求税額の合計) | ✅ #0016 |
| POST | `/invoices/import` | 明細 CSV(multipart)から請求書作成。全行妥当でなければ作らず行番号付きエラー | ✅ #0004 |
| GET/PUT | `/issuer` | 発行者(自社)情報の取得/設定(単一レコード) | ✅ #0011 |
| GET | `/tax-rates` | 利用可能な税率と既定値(設定 `app/config.py` 由来) | ✅ #0013 |
| (予定) | CSV 取込 | #0004 | ⏳ |

## 端数処理の補足(なぜ重要か)
会計/請求は端数の扱いがそのまま金額の正誤になる。丸め方(切り捨て/四捨五入)と
丸める単位(明細ごと/税率ごと/請求書ごと)を**仕様として固定し、必ずテストで表現する**。
本アプリは「税率ごとに1回・円未満切り捨て」を採用(変更時はテストを先に直す)。
