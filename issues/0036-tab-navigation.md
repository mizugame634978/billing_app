# #0036 ナビをタブ UI 化(選択状態のわかるタブ)

- status: open
- created: 2026-06-24
- v0.4 テーマ: クライアント UX / 機能パリティ
- 由来: 実機フィードバック(タブがボタンと同じ見た目で謎のボタンに見える)

## 目的 / 背景
Shell のナビが `StackPanel` にボタンを並べただけで、現在どの画面かが分からない。タブだと分かる
見た目(選択中タブの強調)に変える。Prism の region navigation は維持する。

## スコープ
やること:
- `ShellViewModel`(UI 非依存 or Shell の薄い VM)に、ナビ項目(表示名・遷移先 View 名)と
  `ActiveView`(現在の選択)を持たせる。タブ選択で `RequestNavigate` + `ActiveView` 更新。
- Shell のナビを、選択中が視覚的に分かるタブ風 UI(RadioButton を ToggleButton/タブ風スタイルで、
  または TabControl ヘッダ)に。`ActiveView` にバインドして選択状態を表示。
やらないこと: 画面の中身変更、アニメーション。

## テスト内容(完了条件)
- `BillingClient.Tests`(ShellViewModel をテスト可能にする):
  - タブ選択で `ActiveView` が選択先に変わり、ナビゲーション要求が発行される(`IRegionManager`
    相当をモック or シームで確認)。
  - 初期表示時に既定タブが `ActiveView` になっている。
- ui-smoke: 既存シナリオ(ナビ操作)が引き続き緑。タブの選択状態が PNG で確認できる。
- `pwsh -File scripts/check.ps1` 緑。

## 結果(完了時に追記)
- done:
- 要点:
- commits:
