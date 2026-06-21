# #0008 UI スモークのシナリオ選択(触った画面だけ実行)

- status: done
- created: 2026-06-21

## 目的 / 背景
運用方針(ユーザ指定): **新しい画面を追加するたびに ui-smoke にシナリオを足す**。ただし画面が
増えると全シナリオ実行は重いので、**いじった画面のシナリオだけ実行**して「意図した変更があるか/
デグレが無いか」を確認したい。

そのため、スモークを「シナリオ名で1つだけ選んで実行」できるようにする。今は画面が1つだが、
将来の標準運用に乗せるための土台を先に整える(YAGNI に振れすぎないよう、実装は最小)。

## スコープ
やること:
- `UiSmoke` をシナリオレジストリ化(名前→操作シナリオ)。1件目は `new-line-item`。
- 環境変数 `BILLING_UI_SMOKE`(成果物**ディレクトリ**)と `BILLING_UI_SMOKE_SCENARIO`(任意=
  実行する1シナリオ名)で制御。未指定なら登録済み全シナリオを実行。
- PNG はシナリオ名で出す(`<name>-before.png` / `<name>-after.png`)。
- `scripts/ui-smoke.ps1` に `-Scenario <name>` を追加(env へパススルー)。未指定は全実行。
- skill `ui-smoke` に「画面を足したらシナリオを足す」「触った画面だけ `-Scenario` で回す」運用を明記。

やらないこと:
- 複数画面のナビゲーション(画面が実際に増えてから別 issue)。今は1画面なので全=1。
- `check.ps1` への取り込み(デスクトップ依存のため別レーン維持)。

## テスト内容(完了条件)
- `pwsh -File scripts/ui-smoke.ps1 -Scenario new-line-item` が exit 0 で
  `artifacts/new-line-item-before.png` / `-after.png` を生成する。
- `pwsh -File scripts/ui-smoke.ps1`(未指定)も exit 0(全シナリオ=現状1件を実行)。
- 不明なシナリオ名は非0 で失敗する(`-Scenario nope`)。
- after の PNG に計算済み金額(数量3×単価100=300)が描画(エージェントが PNG を Read して目視)。
- `pwsh -File scripts/check.ps1` 緑のまま。

## 結果(完了時に追記)
- done: 2026-06-21
- 要点:
  - `UiSmoke` をシナリオレジストリ化(`AllScenarios`: 名前→操作)。`BILLING_UI_SMOKE` を成果物
    ディレクトリに、`BILLING_UI_SMOKE_SCENARIO` で1シナリオ選択。PNG は `<name>-before/after.png`。
  - `ResolveView<TView,TViewModel>` に汎用化(画面が増えても流用可能)。
  - `scripts/ui-smoke.ps1` に `-Scenario <name>` 追加。実行前に古い PNG を掃除。
  - skill `ui-smoke` / docs(autonomy-harness)に「画面追加時のシナリオ追加」「触った画面だけ
    `-Scenario` で回す」運用を明記。
- 検証:
  - `-Scenario new-line-item` → exit 0、`new-line-item-{before,after}.png` 生成、after に金額300 を目視。
  - 引数なし(全実行)→ exit 0(現状1件)。
  - `-Scenario nope`(不明)→ exit 4 で失敗。
  - `pwsh -File scripts/check.ps1` 緑。
- commits: (マージコミット参照)
