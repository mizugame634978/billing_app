# #0038 エラーをモーダルダイアログで表示

- status: done
- created: 2026-06-24
- v0.4 テーマ: クライアント UX / 機能パリティ
- 由来: 実機フィードバック(印刷で生 JSON が出る・エラーはダイアログで出すべき)

## 目的 / 背景
印刷ボタンで発行者未設定だと、ブラウザに `{"detail":"発行者情報が未設定..."}` の生 JSON が出る。
エラーは分かりやすいモーダルで伝えるべき。Prism の DialogService を導入し、重要なエラーを
ダイアログ表示する。

## スコープ
やること:
- Prism の `IDialogService` を導入(`MessageDialogViewModel` / `MessageDialogView` の最小実装)。
  Core からは UI 非依存の抽象(`INotificationService.ShowError(title, message)` 等)に逃がし、
  WPF 側で DialogService 実装を注入(#0020 の `IUrlLauncher` と同じ流儀)。
- 印刷導線を改善: 印刷前に発行者の有無を確認し、未設定なら**ダイアログで案内**(発行者設定#0034 へ誘導)。
  設定済みのときだけブラウザを開く(生 JSON を出さない)。
- 既存の致命的エラー(作成/取込失敗 等)もダイアログ表示の対象にできるようにする(インライン表示と併用可)。
やらないこと: トースト通知、全エラーのダイアログ統一(まずは印刷＋重大系)。

## テスト内容(完了条件)
- `BillingClient.Tests`:
  - 印刷コマンドで発行者が無いとき、ブラウザ起動でなく `INotificationService.ShowError` が呼ばれる
    (モックで確認)。発行者があるときはブラウザを開く。
  - `INotificationService` をモックして、エラー時に呼ばれることを確認。
- ui-smoke: ダイアログ表示シナリオ(シームで表示 → PNG 確認)。任意。
- `pwsh -File scripts/check.ps1` 緑。

## 結果(完了時に追記)
- done: 2026-06-24(/loop 外側ループ 試行6)
- 要点:
  - `INotificationService`(Core 抽象)+ `MessageBoxNotificationService`(WPF、モーダル MessageBox)。
    DI 登録。Prism DialogService の代わりに MessageBox を採用(最小・確実にモーダル)。
  - 印刷導線を改善: `OnPrint` を非同期化し、**発行者の有無を事前確認**。未設定ならダイアログで
    「発行者設定タブで登録を」案内し、生 JSON をブラウザに出さない。設定済みのみブラウザを開く。
    例外時もダイアログ表示。
  - `InvoiceListViewModel` が `INotificationService` を受け取り detail VM に渡す。
- 検証: 印刷テスト2件(発行者ありで Open・ShowError 無し / 発行者なしで ShowError・Open 無し)。
  既存の detail/list テストはコンストラクタ更新で緑。`scripts/check-all.ps1` 緑(client 51 / ui-smoke 9 /
  integration 6)。
- 補足: 致命的エラー全般のダイアログ統一は将来。まず実機指摘の印刷を解消。
- commits: (マージコミット参照)
