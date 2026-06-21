# アーキテクチャ / 設計思想 / 機能ロードマップ

> billing_app(小規模 会計/請求)の全体像。浅く広い地図。詳細は data-model.md / 各 issue へ。

## 全体構成
```
[WPF + Prism クライアント]  --HTTP/JSON-->  [FastAPI サーバ]  -->  [永続化(SQLite 予定)]
   View(WPF)                                  api 層(薄い)
   ViewModel(BillingClient.Core/Prism.Core)   domain 層(純粋・テストの中心)
                                              repository 層
```

## 設計思想(inventory_poc から継承)
1. **ロジックはサーバの `domain.py` に寄せる**。純粋関数 → pytest で高速・確実に自己検証 → 自走できる。
2. **クライアントの ViewModel は UI 非依存の Core に隔離**。Prism.Core(BindableBase/DelegateCommand)
   のみ参照し、xUnit でテスト。WPF 固有(region/navigation/View)は WPF プロジェクト側。
3. **不変条件はテストで表現**。テストが実行可能な仕様書になる。
4. **依存は最小から**。規模が増えたら ORM・DI などを足す(library-choices.md に判断軸)。

## レイヤと責務(サーバ)
| 層 | 責務 | 依存してよいもの |
|---|---|---|
| `app/domain.py` | 業務ルール・計算・不変条件 | 標準ライブラリのみ(FastAPI/DB/HTTP 不可) |
| `app/api`(予定) | HTTP 入出力・バリデーション・DI | domain / repository |
| `app/repository`(予定) | 永続化の抽象と実装 | domain |

## クライアント構成(WPF + Prism)
| プロジェクト | 役割 | 参照 |
|---|---|---|
| `BillingClient.Core` | ViewModel・APIクライアント・ロジック | Prism.Core 8.1.97(UI非依存) |
| `BillingClient`(予定) | WPF View / Shell / region / DI | Prism.DryIoc 8.1.97(8系の WPF ホスト), Core |
| `BillingClient.Tests` | ViewModel ユニットテスト | xUnit, NSubstitute, Core |
| UI スモーク(`scripts/ui-smoke.ps1`, skill `ui-smoke`) | 起動＋操作: 実起動→入力→『追加』クリック→before/after を PNG 化し結線を assert | check 対象外(デスクトップ依存)。#0006/#0007 |
| `BillingClient.UiTests`(将来) | バインディング健全性の網羅テスト | check 対象外(デスクトップ依存) |

Prism を使う理由・region/navigation の利点は `docs/library-choices.md`。

## 機能ロードマップ(issue 化して順次。1機能=1issue)
- [x] #0001 ハーネス bootstrap(サーバ smoke + Core/Tests smoke + 統一チェック緑)
- [x] #0002 WPF + Prism シェル(PrismApplication / DI / region 1つ / 起動確認)
- [ ] #0003 請求書ドメイン+API(取引先・請求書・明細・合計、SQLite 永続化)
- [ ] #0004 CSV 取込(明細または取引先の一括インポート、検証・エラー行報告)
- [ ] (以降) 入金消込 / 請求書PDF or 帳票 / 期間集計 / 認証 など

## スケールに向けた留意(最初から効かせる)
- check は fast/決定的のみ。重い統合・UI は別レーン(autonomy-harness.md §4)。
- 規模拡大時: 生 SQL → SQLAlchemy(+FK宣言で ER 自動生成)、手組み → DI 強化を検討。
- ドメインを境界づけられた単位(請求 / 入金 / マスタ)で分け、結合度を上げない。
