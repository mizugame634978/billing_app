# #0042 ヘッドレス WPF View テスト基盤(WPF版 React Testing Library)

- status: done
- created: 2026-06-25

## 目的 / 背景
クライアントのテストは「ViewModel単体(高速・バインド非検証)」と「UI スモーク(アプリ全起動・PNG・数十秒)」の
2層しかなく、その中間 —— **アプリを起動せず・画面に出さず、xUnit ランナー内で View をマウントして
実コントロールを操作し XAMLバインドを検証する高速層** —— が無い。React の React Testing Library + jsdom に
相当する層が欠けているため、バインドのバグ(#0006 TwoWay を読取専用に誤バインド / #0007 PropertyChanged
未発火 / #0009 IsEnabled 誤バインド)を捕まえるのに遅い全起動スモークへ依存している。

鍵: `UiSmoke.cs` の操作(View生成→DataContext→FindName→AutomationPeer.Invoke→Dispatcher Pump→バインド評価)は
アプリ起動も画面表示も不要で、STAスレッド + Dispatcher があれば `dotnet test` 内で動く。これを基盤化する。

## スコープ
やること:
- 新テストプロジェクト `client/BillingClient.ViewTests`(net10.0-windows / UseWPF / `Xunit.StaFact` の `[WpfFact]`)。
- `UiSmoke.cs` の再利用プリミティブを `BillingClient/Testing/WpfInteraction.cs`(public static)へ抽出し共有。
- View マウントハーネス `ViewHarness`(STA上で View 生成・DataContext 明示設定・Measure/Arrange でテンプレート実体化・
  `Find<T>`/`Click`/`Pump`/`PumpUntil`)。
- `UiSmoke.AllScenarios` 全10シナリオ相当を View 単位のテストへ移植(フェイク `IBillingApi` と既存 VM シームを流用)。
- 別レーン `scripts/view-tests.ps1` を新設し `scripts/check-all.ps1` に追加(ui-smoke の前段)。
- ドキュメント(README / CLAUDE / docs/autonomy-harness §4.5 / ui-smoke SKILL)にテストピラミッドを明文化。

やらないこと:
- `check.ps1`(内側ループ)への組み込みは今回しない(WPF+Windows 依存。安定運用後に別途検討)。
- ui-smoke の廃止(全起動+PNG目視の役割は残す)。

## テスト内容(完了条件)
- `BillingClient.ViewTests` に各 View の `[WpfFact]` テストが存在し `dotnet test BillingClient.ViewTests` が緑。
  全10シナリオ相当を網羅(代表テスト名):
  - `NewLineItemViewTests`: 初期 AddButton 無効 / 入力が VM へ伝播 / 入力後 AddButton 有効 /
    Invoke で Amount=300 かつ `AmountRun.Text` が "300"(#0006/#0007 を捕捉)。
  - `InvoiceCreateViewTests`: 顧客未選択で CreateButton 無効・CustomerCombo 有効・ResultBorder 非表示 /
    顧客選択で AddLine 有効 / プレビュー小計の表示更新。`LoadButton` 失敗で ErrorBorder 表示(#0012)。
  - `InvoiceListViewTests`: 一覧行数 / 選択で InvoiceDetailView 描画 / `invoice-list-filter` 相当で
    「実 ComboBox 選択 × 実 LoadAsync」後に選択取引先 id が `ListInvoicesAsync` に渡る(#0040 の型) /
    payment 相当で AmountBox 入力により RegisterPaymentButton 有効化。
  - `MonthlyReportViewTests` / `CsvImportViewTests` / `IssuerViewTests` / `CustomerManagementViewTests`:
    既存スモークの assert を `Assert.*` に分解。
- 歯の確認: `AmountRun` を既定TwoWay に戻す等で対応テストが**赤**になることを確認してから戻す。
- `pwsh -File scripts/view-tests.ps1` 緑。`pwsh -File scripts/check-all.ps1` が新レーン込みで全緑。
- 既存 `scripts/ui-smoke.ps1` が引き続き緑(共有抽出で挙動不変)。`scripts/check.ps1` は従来どおり高速・緑。

## 結果(完了時に追記)
- done: 2026-06-26
- 要点:
  - `BillingClient.ViewTests`(net10.0-windows / UseWPF / `Xunit.StaFact` 1.2.69)を新設。
    `ViewHarness.Mount<TView>(vm)` で View を生成・DataContext 明示設定・UserControl を直接
    Measure/Arrange + `RenderTargetBitmap` でオフスクリーン実体化。全10シナリオ相当 = **17 [WpfFact]**
    が **~1s** で緑(アプリ起動なし・PNGなし)。
  - 操作プリミティブを `BillingClient/Testing/WpfInteraction.cs`(public)へ抽出し UiSmoke と共有。
  - 学び: 未表示の `Window` は hwnd 紐付けまでコンテンツをレイアウトせず DataTemplate が実体化しない。
    → Window に載せず UserControl を直接 Measure/Arrange する(master-detail の InvoiceDetailView 描画)。
  - 歯の確認: `AmountRun` のバインドを壊すと表示更新テストが赤(Expected "300" / Actual "")になることを確認。
  - `scripts/view-tests.ps1` 新設、`check-all.ps1` に view-tests レーンを追加。
    検証時 check(53)/view-tests(17)/integration(7) は緑。ui-smoke は **開発サーバが :8000 で稼働中**だと
    `invoice-create-error`(サーバ停止を前提に失敗を期待)が赤になる環境依存に注意(本変更とは無関係)。
- commits: 416b0a9, 0a5bbcc, 5eae5e9 → f58340f(--no-ff で main にマージ)。
  マージ前に開発サーバ(:8000)を停止して check-all 全緑を確認(check + view-tests + ui-smoke + integration)。
</content>
</invoke>
