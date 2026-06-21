# #0006 UI スモークレーン(WPF 起動をエージェントが自走確認)

- status: done
- created: 2026-06-21

## 目的 / 背景
WPF シェル(#0002)の起動確認は今まで「人がウィンドウを見る」手動確認だった。これは自走ハーネスの
穴になる(エージェントが GUI の健全性を裏取りできない)。

WPF はオフスクリーンでも視覚ツリーを `RenderTargetBitmap` で PNG に焼ける。これを使い、
**実際の Prism 起動パス(App → CreateShell → region 流し込み → Shell 表示)を通したうえで、
描画結果を PNG に保存し、region/VM の結線を assert して自動終了する**スモークを用意する。
これでエージェント(私)は PNG を読んで目視確認でき、exit code で機械判定もできる。

デスクトップ依存なので `check.ps1`(高速・ヘッドレス・決定的)には入れず**別レーン**にする
(autonomy-harness.md §4 の方針どおり)。

## スコープ
やること:
- WPF に環境変数 `BILLING_UI_SMOKE`(出力 PNG パス)で起動する UI スモークモードを追加。
  - 描画完了(`ContentRendered`)で Shell を PNG に焼き、`exit 0` で自動終了。
  - ハング防止のフォールバックタイマー(必ず終わる)。
  - region "ContentRegion" に `NewLineItemView` が載り、その DataContext が
    `NewLineItemViewModel` であることを assert(崩れたら非0 終了)。
- `scripts/ui-smoke.ps1`: ビルド→スモーク起動→PNG と exit code を報告(別レーン)。
- `artifacts/` を .gitignore に追加(成果物 PNG はコミットしない)。
- docs(autonomy-harness.md §4 / architecture.md の UiTests 行)にレーンを明記。

やらないこと:
- `check.ps1` への UI レーン取り込み(デスクトップ依存のため意図的に分離)。
- バインディング個別の網羅 UI テスト(必要になったら別 issue)。

## テスト内容(完了条件)
- `pwsh -File scripts/ui-smoke.ps1` が exit 0 で、`artifacts/shell-smoke.png` を生成する。
  - スモーク内の assert(ContentRegion=NewLineItemView / DataContext=NewLineItemViewModel)が通ること。
- 生成 PNG に「請求明細の入力」フォーム(説明/数量/単価/追加/金額)が描画されている
  (エージェントが PNG を読んで目視確認)。
- 既存 `pwsh -File scripts/check.ps1` が引き続き緑(UI レーンは check に混ぜない)。

## 結果(完了時に追記)
- done: 2026-06-21
- 要点:
  - WPF に `UiSmoke`(env `BILLING_UI_SMOKE`)を追加。`App.OnInitialized` で base 前に arm し、
    `ContentRendered` で Shell を `RenderTargetBitmap` → PNG、region/VM を assert、`exit 0` で自動終了。
    フォールバックタイマー(8s)でハング防止。
  - `scripts/ui-smoke.ps1`(別レーン)と `.gitignore` に `artifacts/` 追加。
  - **実証**: 初回実行で `dotnet build` を通過していた実行時バグを捕捉 —
    `NewLineItemView.xaml` の `<Run Text="{Binding Amount}">` が既定 TwoWay で読み取り専用
    `Amount` に書き戻せず例外。`Mode=OneWay` で修正。
  - 検証: `pwsh -File scripts/ui-smoke.ps1` exit 0 / `artifacts/shell-smoke.png` 生成。
    エージェントが PNG を Read し「請求明細の入力」フォーム(説明/数量/単価/追加(無効)/金額0)を目視確認。
    `pwsh -File scripts/check.ps1` 緑のまま。
- commits: (マージコミット参照)
