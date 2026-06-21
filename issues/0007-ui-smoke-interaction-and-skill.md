# #0007 UI スモークに操作シナリオを追加 + プロジェクト専用 skill 化

- status: done
- created: 2026-06-21

## 目的 / 背景
#0006 の UI スモークは「起動して描画されるか」までだった。対話(入力→クリック→結果表示)まで
自走で確認できると、バインドの全方向(コントロール→VM→コントロール)と Command 結線を裏取りできる。
また、この検証手順を毎回ゼロから考えるのは非効率なので、**このプロジェクト専用の skill** に固める。

## スコープ
やること:
- スモークに操作シナリオを追加: 説明/数量/単価を実コントロールに入力 → 『追加』を automation 経由で
  実クリック → 金額が VM と画面表示の両方で期待値になることを assert。操作前(before)と
  操作後(after)の PNG を出してエージェントが状態遷移を目視できるようにする。
- 検証内容(端から端まで):
  - 初期状態は『追加』が無効(CanAdd の UI 反映)。
  - 入力が VM に伝わる(コントロール→VM)。
  - 入力後は『追加』が有効(CanExecuteChanged の UI 反映)。
  - クリックで Amount が計算される(Command 結線)。
  - 画面表示が更新される(VM→コントロール、PropertyChanged)。
- 付随修正(シナリオで発覚する想定): `NewLineItemViewModel.Amount` が PropertyChanged を発火せず
  画面が更新されない → 通知するよう修正(外部からは読み取り専用のまま)。
- `.claude/skills/ui-smoke/SKILL.md`(プロジェクト専用 skill): スモークの実行・PNG 確認・
  シナリオ拡張の手順を記述。
- docs(autonomy-harness.md / architecture.md)を操作シナリオ対応に更新。

やらないこと:
- `check.ps1` への取り込み(デスクトップ依存のため別レーン維持)。
- 複数画面ナビゲーションのシナリオ(画面が増えてから別 issue)。

## テスト内容(完了条件)
- `pwsh -File scripts/ui-smoke.ps1` が exit 0。`artifacts/shell-before.png` と
  `artifacts/shell-after.png` を生成する。
- スモーク内 assert(初期無効 / 入力反映 / 追加有効化 / Amount=数量×単価 / 表示更新)が全て通る。
- after の PNG に入力値と計算済み金額(例: 数量3×単価100=300)が描画されている
  (エージェントが PNG を読んで目視確認)。
- `BillingClient.Tests` の既存 VM テストが緑のまま(`pwsh -File scripts/check.ps1` 緑)。

## 結果(完了時に追記)
- done: 2026-06-21
- 要点:
  - `UiSmoke` に操作シナリオを追加。実コントロールを `x:Name`+`FindName` で取得し、TextBox.Text 設定で
    入力 → `ButtonAutomationPeer` の Invoke で『追加』を実クリック → before/after を PNG 化。
    結線を端から端まで assert(初期無効 / 入力反映 / 追加有効化 / Amount=数量×単価 / 表示更新)。
    `DispatcherFrame` で保留処理を同期的に流し切ってから検証。
  - **付随バグ捕捉・修正**: `NewLineItemViewModel.Amount` が PropertyChanged を出さず、操作後も画面が
    '0' のまま → `SetProperty` で通知するよう修正(外部からは読み取り専用のまま)。VM 単体テストでは
    拾えず、操作スモークで検出。
  - プロジェクト専用 skill `.claude/skills/ui-smoke/SKILL.md` を作成(実行・PNG 確認・シナリオ拡張の手順)。
  - docs(autonomy-harness §4 / architecture)と CLAUDE.md コマンド一覧を更新。
  - 検証: `pwsh -File scripts/ui-smoke.ps1` exit 0、`artifacts/shell-before.png`(空・追加無効・金額0)と
    `shell-after.png`(テスト商品A/3/100・追加有効・金額300)を生成。エージェントが両 PNG を Read し
    遷移を目視確認。`pwsh -File scripts/check.ps1` 緑。
- commits: (マージコミット参照)
