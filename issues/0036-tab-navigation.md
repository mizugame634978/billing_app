# #0036 ナビをタブ UI 化(選択状態のわかるタブ)

- status: done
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
- done: 2026-06-24(/loop 外側ループ 試行4)
- 要点:
  - `INavigator`(Core 抽象)+ `RegionNavigator`(WPF, IRegionManager ラップ)。`ShellViewModel`
    (Tabs / ActiveViewName / NavigateCommand)を Core に。Shell は ShellViewModel を DataContext に。
  - Shell のナビを RadioButton をタブ風 ControlTemplate でスタイル(角丸・選択中は白地+青上線+太字)。
    選択状態は ActiveViewName と各 ViewName の一致(`StringEqualsConverter`)で表示。
  - 既定タブ=請求書作成。起動時 `NavigateToDefault` で内容と選択を一致。new-line-item スモークは
    明示ナビに変更(既定が請求書作成になったため)。
  - inner ループで自己修正1件: Shell.xaml の Style 内 `<Setter>` 閉じタグ抜け(MC3000)を check-all の
    ui-smoke レーンが検出 → 修正して緑。
- 検証: ShellViewModel テスト4件(既定/遷移で active+navigator/既定遷移/タブ網羅)。
  `scripts/check-all.ps1` 緑(client 46 / ui-smoke 9 / integration 6)。PNG でタブ表示・選択状態を確認。
- 補足: スモークは region を直接操作するため PNG 上はタブ選択と内容が一致しない場合があるが、実機は
  タブクリックで NavigateCommand 経由のため常に一致する。
- commits: (マージコミット参照)
