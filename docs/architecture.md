# アーキテクチャ / 設計思想 / 機能ロードマップ

> billing_app(小規模 会計/請求)の全体像。浅く広い地図。詳細は data-model.md / 各 issue へ。

## 全体構成
```
[WPF + Prism クライアント]  --HTTP/JSON-->  [FastAPI サーバ]  -->  [永続化(SQLite)]
   View(WPF)                                  api 層(薄い)
   ViewModel(BillingClient.Core/Prism.Core)   domain 層(純粋・テストの中心)
   Services(IBillingApi/Http)                 repository 層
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
| `app/domain.py` | 業務ルール・計算・不変条件(請求/入金/集計) | 標準ライブラリ + `app/config` |
| `app/config.py` | 税率など設定の単一ソース(#0013) | 標準ライブラリのみ |
| `app/api.py` | HTTP 入出力・検証・DI(薄い) | domain / repository / render |
| `app/repository.py` | 永続化(SQLAlchemy、セッション毎開閉、ORM↔ドメイン変換) | domain / db / models |
| `app/models.py` | ORM モデル(スキーマの単一ソース、FK・リレーション宣言) | SQLAlchemy |
| `app/db.py` | エンジン/セッション・スキーマ作成・FK 有効化 | SQLAlchemy / models |
| `app/render.py` | 請求書の印刷用 HTML 生成(#0015) | domain |

## クライアント構成(WPF + Prism)
| プロジェクト | 役割 | 参照 |
|---|---|---|
| `BillingClient.Core` | ViewModel / Models(DTO) / Services(`IBillingApi`・`HttpBillingApi`・`IUrlLauncher`・`BillingJson`)/ ロジック | Prism.Core 8.1.97(UI非依存) |
| `BillingClient` | WPF View / Shell / region / navigation / DI(DryIoc) | Prism.DryIoc 8.1.97, Core |
| `BillingClient.Tests` | ViewModel・JSON契約 ユニットテスト(check 対象) | xUnit, NSubstitute, Core |
| `BillingClient.IntegrationTests` | クライアント↔実サーバ e2e(#0021、別レーン・要 uv) | xUnit, Core |
| UI スモーク(`scripts/ui-smoke.ps1`, skill `ui-smoke`) | 実起動→操作→before/after を PNG 化し結線を assert(別レーン・デスクトップ依存) | #0006/#0007/#0008 |

Prism を使う理由・region/navigation の利点は `docs/library-choices.md`。
テスト3レーン(check / ui-smoke / integration)の整理は `docs/autonomy-harness.md` §4。

## 機能ロードマップ(issue 化して順次。1機能=1issue。詳細は各 `issues/NNNN`)
基盤・ハーネス:
- [x] #0001 bootstrap / #0002 Prism シェル / #0005 Prism 8系(MIT)固定
- [x] #0006–#0008 UI スモーク(オフスクリーン描画→操作→PNG、シナリオ選択)
- [x] #0021 クライアント↔実サーバ 結合スモーク(別レーン)

サーバ(domain/API/SQLite):
- [x] #0003 取引先・請求書・明細・合計 / #0011 自社情報+適格請求書(登録番号・税率別内訳)
- [x] #0013 税率を設定値へ集約 / #0014 入金消込 / #0015 請求書 印刷HTML / #0016 月次集計

クライアント画面(WPF):
- [x] #0009 請求書作成 / #0010 一覧・詳細 / #0012 API エラー表示
- [x] #0018 入金画面 / #0019 月次ダッシュボード / #0020 印刷ボタン導線
- [x] #0023 CSV 取込画面(ファイル選択→取込、行番号付きエラー表示)

- [x] #0004 CSV 取込(明細CSV→請求書。全行妥当でなければ作らずエラー行報告)

- [x] #0017 取引先別 請求履歴・絞り込み(一覧を取引先/期間でフィルタ)

残り(将来候補):
- 認証・複数ユーザ、PDF 直出力、入金 CSV、取引先 CSV 取込 など(`requests/` 起点)

### v0.2 テーマ: 自走ハーネスの深化
v0.1 で問い①(ハーネス可搬性)は実証。v0.2 は **外側ループ(issue を連続自動処理)** を安全に回す
足場を作る(研究の問い①の深掘り)。
- [ ] #0024 フルチェック・ゲート(`check-all`: check + ui-smoke + integration)
- [ ] #0025 カバレッジ計測(server pytest-cov / client coverlet、閾値は警告)
- [ ] #0026 外側ループ自動駆動(issue-picker + `/loop` 運用 docs + ガードレール明文化)
- (ストレッチ)夜間 cron / FlaUI e2e / ミューテーションテスト / 自走実験ログ

### v0.3 テーマ: スケール設計の地固め
研究の問い②(中規模/大規模を支える構造)を実証。**振る舞いを変えず**、結合度を上げない形で土台を固める
(各 issue は既存 pytest 全緑が安全網)。
- [ ] #0030 ドメインをパッケージ分割(請求/入金/マスタ/税/CSV/レポート、再エクスポートで後方互換)
- [ ] #0031 API を router 分割(ドメイン別 APIRouter)
- [ ] #0032 永続化を SQLAlchemy へ移行(repository を ORM 再実装、振る舞い不変)
- [ ] #0033 Alembic マイグレーション + ER 図(models から)
- (ストレッチ)repository の per-domain 分割 / DI 整理

### v0.4 テーマ: クライアント UX とフロント/バック機能パリティ
実機操作のフィードバックを受けて、**「API はあるが画面が無い」状態を解消**し、UX を作り込む。
ユーザは画面から操作するので、サーバ機能はクライアントからも触れるようにする。
- [ ] #0034 発行者(Issuer)設定画面(印刷の前提)
- [ ] #0035 取引先 管理画面(登録/編集/削除/CSV取込/サマリ)
- [ ] #0036 ナビをタブ UI 化(ボタン羅列 → 選択状態のわかるタブ)
- [ ] #0037 入力 UX 改善(明細の列ヘッダ・コンボのプレースホルダ・検証メッセージ)
- [ ] #0038 エラーをモーダルダイアログ表示(印刷の生JSON など。Prism DialogService)
- [ ] #0039 入金取消の UI(#0028 の画面化)

## スケールに向けた留意(最初から効かせる)
- check は fast/決定的のみ。重い統合・UI は別レーン(autonomy-harness.md §4)。
- 規模拡大時: 生 SQL → SQLAlchemy(+FK宣言で ER 自動生成)、手組み → DI 強化を検討。
- ドメインを境界づけられた単位(請求 / 入金 / マスタ)で分け、結合度を上げない。
