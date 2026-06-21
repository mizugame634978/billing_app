# #0002 WPF + Prism シェル(最小)

- status: done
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
- done: 2026-06-21
- 要点:
  - `client/BillingClient`(WPF, net10.0-windows, `Prism.DryIoc` 8.1.97)を新規作成。
  - `App`(PrismApplication): `CreateShell` で Shell を解決、`RegisterForNavigation<NewLineItemView>`、
    `OnInitialized` で ContentRegion に View を登録、`ConfigureViewModelLocator` で
    `NewLineItemView`↔`NewLineItemViewModel` を明示マップ(View と VM が別名前空間/アセンブリのため)。
  - `Views/Shell.xaml`: `ContentControl` に region "ContentRegion"。
  - `Views/NewLineItemView.xaml`: `AutoWireViewModel=True`、Core の VM に Description/Quantity/UnitPrice/
    AddCommand/Amount をバインド。
  - 8 系固定(#0005)の実機裏取り: `dotnet build BillingClient` 成功(警告0/エラー0)。
    `Prism.DryIoc` 8.1.97(net5.0-windows7.0)が net10.0-windows で問題なく動作。
  - `BillingClient.slnx` に WPF を追加。check には WPF を入れていない(check 緑のまま:
    server pytest 5 / `BillingClient.Tests` VM 3)。
- 補足: シェルの GUI 起動は手動確認(`cd client; dotnet run --project BillingClient`)。デスクトップ依存のため
  check 対象外。完了条件はビルド成功＋check 緑とする。
- commits: (マージコミット参照)
