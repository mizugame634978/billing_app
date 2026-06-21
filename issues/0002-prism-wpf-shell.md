# #0002 WPF + Prism シェル(最小)

- status: open
- created: 2026-06-21

## 目的 / 背景
Prism のアプリ層(PrismApplication / DI / region)を最小構成で立ち上げ、Prism 採用の前提
(region navigation・DI)が動くことを確認する。実装者は WPF/C# 未経験に近いので1概念ずつ。

## スコープ
やること:
- `BillingClient`(WPF, net10.0-windows)を作成し Prism.DryIoc(8 系の WPF ホスト, 8.1.97)を導入。
  ※ `Prism.DryIoc.Wpf` は 9 系の名前。8 系では `Prism.DryIoc` が WPF 対応を内包する(#0005 参照)。
- `PrismApplication` 派生 App、Shell ウィンドウに region を1つ、`BillingClient.Core` の
  `NewLineItemViewModel` を表示する View を region に登録。
- ViewModelLocator で View↔VM を自動結合。
やらないこと: 実 API 通信、複数画面の本格ナビゲーション(別 issue)。

## テスト内容(完了条件)
- `cd client; dotnet build` が成功する(WPF プロジェクト含む全体)。
- (UI バインディング健全性テストは将来 `BillingClient.UiTests` で。check 対象外=ここでは必須にしない)
- 既存の `pwsh -File scripts/check.ps1` が引き続き緑(WPF を check に入れないこと)。
- 手動確認: `dotnet run --project BillingClient` でシェルが起動し region に View が表示される
  (手動なので完了条件はビルド成功＋check 緑とする)。

## 結果(完了時に追記)
- done:
- 要点:
- commits:
