# 自走ハーネスとループ

> このプロジェクトの主目的(ハーネスの可搬性検証＋スケール設計)を支える「足場」と「反復の駆動」。
> inventory_poc のハーネスを引き継ぎ、スタックに依存する部分(check の中身)だけ差し替えた。

## 1. 用語
- **ハーネス**: エージェントが人手なしで「行動→結果観測→自己修正」できる足場。
  ツール・**オラクル(テスト)**・知識の永続化・権限・ガードレール。
- **ループ**:
  - 内側: 編集→テスト→直す(1ターン内)
  - 外側: issue を1つ片付け→検証→マージ→次(ターン/セッション跨ぎ)
  - トリガ: Stop hook / `/loop` / cron で自動起動

## 2. このリポジトリのハーネス構成
| 要素 | 実体 |
|---|---|
| ツール | Claude Code(編集/シェル/git) |
| オラクル | `scripts/check.ps1`(server pytest + client `BillingClient.Tests` を1発) |
| 自動トリガ | Stop hook(`scripts/stop-check.ps1`)= ターン終了時に check |
| 知識の永続化 | `CLAUDE.md` / `docs/` / `issues/` / memory |
| 権限 | `.claude/settings.json` の allow リスト(承認待ちを削減) |
| ガードレール | issue ブランチ・テストゲート・git revert・不可逆操作は手動 |

## 3. 閉じた品質ループ(Stop hook)
1. 私(Claude)が作業を終え、停止しようとする。
2. Stop hook が `scripts/stop-check.ps1` を実行 → `check.ps1`(高速テスト)を回す。
3. 赤なら exit 2 で停止をブロックし、失敗内容を私に返す → 私が直す。
4. 緑なら exit 0 → 停止が許可される。
- 無限ループ防止: 入力 JSON の `stop_hook_active` が true のときは即 exit 0。

## 4. 統一チェックの方針
- **含む**: server `uv run pytest`、client `dotnet test BillingClient.Tests`(ViewModel)、
  client `dotnet test BillingClient.ViewTests`(ヘッドレス View テスト=バインド検証。#0043 で内側ループへ昇格)。
  いずれもヘッドレス・決定的・高速。View テストは**ウィンドウを表示せずオフスクリーンで完結**するので
  内側ループに入れてよい(`Window.Show()` する ui-smoke とは性質が違う)。
- **含めない**: UI スモーク(Window の `Show()` がデスクトップ依存。無人ループだと不安定)。
  重い統合テスト・実サーバ起動を伴う契約テストも check の外。人がいるときに明示実行する。
- スケール時の注意: check が遅くなると内側ループが死ぬ。fast/unit(View テスト含む)を check に、
  重いもの(ui-smoke/integration)は別レーンに。

### カバレッジ(#0025)
- `scripts/coverage.ps1`(別レーン): server `pytest-cov` と client `coverlet` の行カバレッジ率を表示。
- **警告シグナルであってゲートではない**(閾値で fail させない)。低い箇所への気づき用。`check` には混ぜない
  (inner は速いまま)。テストが落ちたときだけ非0。

### ゲートの使い分け(#0024)
- **内側ループ(常時・高速)= `scripts/check.ps1`**。1ターン内の編集→テスト→直すはこれ。
- **マージ前(包括ゲート)= `scripts/check-all.ps1`**。`check`(server pytest + client VM + View テストを内包)
  + `ui-smoke`(全シナリオ)+ `integration` を順に回し、全緑で `CHECK-ALL: OK`。どれか失敗で非0 + 失敗
  レーン名を出す。外側ループはマージ前にこれを緑にする(UI/結合のリグレッションを取りこぼさない)。
  前提: WPF/Windows(check の View テスト・ui-smoke)・uv(integration)・デスクトップ(ui-smoke)。

### 結合スモークレーン(別レーン: `scripts/integration.ps1`)— #0021
クライアントの `HttpBillingApi` ↔ 実 FastAPI の end-to-end を裏取りするレーン。check には入れない
(uv/プロセス起動/ポート依存で決定性が落ちるため)。
- 仕組み: `BillingClient.IntegrationTests` が FastAPI を一時ポート・一時 DB(`BILLING_DB`)で起動 →
  `/health` 待ち → `HttpBillingApi` をその URL に向けて主要フロー(税率・請求書作成/取得・入金・一覧・
  印刷 HTML)を実 HTTP で検証 → 停止。
- 確認方法: `pwsh -File scripts/integration.ps1`(exit 0)。前提: `uv` が PATH にあること。
- 効果: TestClient(プロセス内)では通らない C#↔Python の HTTP 契約(snake_case・ステータス等)を
  実機で固定。#0010 の snake_case 未検証のような穴を塞ぐ。

### ヘッドレス View テスト(check 内包: `scripts/check.ps1` / 単体は `scripts/view-tests.ps1`)— #0042 / #0043
WPF版 React Testing Library。**アプリ(Prism)を起動せず・画面に出さず**、xUnit ランナー内で個々の View を
マウントして XAML バインドを検証する高速層。VM 単体テストでは見えないバインドの結線を、ui-smoke の
全起動(数十秒)を待たずに秒オーダーで裏取りする。画面を表示せずオフスクリーンで完結し高速・決定的なので
**#0043 で内側ループ(`check.ps1`)へ昇格**(ui-smoke の `Window.Show()` 依存とは性質が違う)。
`scripts/view-tests.ps1` は「View だけ素早く回す」フォーカス用に残す(中身は check と同じ)。
- 仕組み: `BillingClient.ViewTests`(`Xunit.StaFact` の `[WpfFact]` で STA スレッド + Dispatcher を構成)。
  `ViewHarness.Mount<TView>(vm)` が View を生成 → DataContext を明示設定 → UserControl を直接
  Measure/Arrange + `RenderTargetBitmap` で**オフスクリーン実体化**(ContentControl/ItemsControl の
  DataTemplate 展開・ItemContainer 生成・双方向書き戻しまで動く)。操作プリミティブ(`Find`/`Click`/
  `Pump`/`PumpUntil`)は `BillingClient.Testing.WpfInteraction`(UiSmoke と共有)に委譲。
  注意: 未表示の `Window` は hwnd に紐づくまでコンテンツをレイアウトしないので、Window には載せず
  **UserControl を直接** Measure/Arrange する。
- カバレッジ: `UiSmoke.AllScenarios` の全シナリオ相当(new-line-item / invoice-create(+error) /
  invoice-list / invoice-list-filter(#0040 の「実 ComboBox × 実 LoadAsync」)/ payment / monthly-report /
  csv-import / issuer / customers)を、画面ごとの `*ViewTests` に `[WpfFact]` で分解。
- 確認方法: 内側ループの `pwsh -File scripts/check.ps1` に内包(View だけなら `scripts/view-tests.ps1`)。
  画面をいじったら **まず check**(秒)で裏取りできる。
- 歯の確認(#0040 の鉄則): 退行テストは赤を見て初めて効いていると言える。バインドを一時的に壊して
  対応テストが赤になることを確認する(例: `AmountRun` の OneWay を外す → 表示更新テストが赤)。

### UI スモークレーン(別レーン: `scripts/ui-smoke.ps1`)— #0006 / #0007 / #0008
WPF の起動＋操作の健全性を**エージェント自身で**裏取りするレーン。check には入れない(デスクトップ依存)。
view-tests(#0042)導入後の役割分担: 画面ごとのバインド/操作の細かい結線は view-tests(高速)へ寄せ、
ui-smoke は **実 Prism 起動・region/navigation・PNG 目視**(view-tests では見ない領域)に集中する。
- 仕組み: 環境変数 `BILLING_UI_SMOKE`(成果物ディレクトリ)を付けて WPF を実起動 → 実際の Prism
  起動パス(App → CreateShell → region 流し込み → Shell 表示)を通す → 画面の操作シナリオ(入力→
  ボタンを UI Automation で実クリック)を流し込み、操作前後を `RenderTargetBitmap` で PNG に焼き、
  結線(region/VM・コントロール↔VM・Command・CanExecute)を assert して `exit 0` で自動終了する。
  ハング防止のフォールバックタイマーで**必ず終わる**。
- シナリオ選択(#0008): シナリオは `UiSmoke.AllScenarios` で一元管理。`-Scenario <name>` で1つだけ
  実行できる。**運用方針**: 画面を足したらシナリオを1件足し、いじった画面は `-Scenario` で
  その画面だけ回してデグレ確認する(全実行は重い)。マージ前は引数なしで全実行。
- エージェントの確認方法: `pwsh -File scripts/ui-smoke.ps1 [-Scenario <name>]` の exit code(機械判定)
  ＋ 生成された `artifacts/<scenario>-before.png` / `artifacts/<scenario>-after.png` を Read して
  目視確認(視覚判定)。手順は **プロジェクト専用 skill `ui-smoke`**(`.claude/skills/ui-smoke/`)に
  固めてある(毎回ゼロから考えない)。
- 効果の実証: ビルドが通る実行時バグを2件捕捉 —(#0006)`Run.Text` の既定 TwoWay が読み取り専用
  `Amount` に書けず例外、(#0007)`Amount` が PropertyChanged を出さず操作後も表示が更新されない。
  どちらも `dotnet build` / VM 単体テストでは拾えず、UI スモークで検出・修正した。

## 4.5 受け入れテスト必須ルール
外側ループで issue に着手する前に、**その issue に「## テスト内容(完了条件)」見出しと具体的な
テスト名があるか**を確認する。無ければ**実装に着手せず**、その issue に
`blocked: 受け入れテスト未定義` を追記して次の候補へ進む。

狙い: 「曖昧な issue で止まる」を agent の判断依存(=保証が弱い)から、**チェック可能な構造的ルール**へ
格上げする(inventory_poc のループ実験 #0023→#0026 の知見)。仕様が固まっていない作業を無断で
実装する「暴走」を機械的に防ぐ。チェックは見出し行ベース(`^##+ .*テスト内容`)で頑健にする。

## 5. 効かせる前提(重要)
- 設定は `billing_app/.claude/settings.json` にある。**`billing_app` から claude を起動したときだけ有効**
  (設定は launch root から読まれる)。親 `repos` から起動すると無効。詳細は
  `docs/claude-code-settings-scope.md`。
- 初回は `.claude/settings.example.json` を `.claude/settings.json` にコピーして有効化する(README 参照)。
  Stop hook は「自分でターン終了時に check を走らせる」装置なので、有効化は人間の明示操作にしている。

## 5.5 外側ループの運用(#0026)
issue を「1つ片付け→検証→マージ→次」と連続処理するときの手順。`/loop` の起動は人間が行う
(自動化トリガは外向き操作として人間ゲートに残す)。

手順(1 issue):
1. `pwsh -File scripts/next-issue.ps1` で次の issue を選ぶ(open かつ受け入れテスト付きの最小番号)。
   「なし」なら停止。
2. `issue-NNNN-slug` ブランチを切る。
3. 実装。内側ループは `scripts/check.ps1`(高速)で回す。
4. **マージ前に `scripts/check-all.ps1` を緑にする**(check + view-tests + ui-smoke + integration)。
5. `#NNNN` でコミット → `--no-ff` で main にマージ → issue に結果を追記して `status: done`。
6. 1 に戻る。

ガードレール(暴走防止):
- **受け入れテスト必須**: picker がテスト見出しの無い issue を返さない(§4.5)。
- **マージ前 check-all 緑**: 高速 check だけで自動マージしない(UI/結合のリグレッション防止)。
- **不可逆・外向き操作は人間ゲート**: リモート push、データ削除、外部公開、`/loop`・cron の起動。
- 行き詰まったら issue に `blocked: 理由` を追記して次へ(無断で仕様を作らない)。

## 6. まだ入れていない / 今後
- **夜間自走実行**: 「夜間に1 issue 進める」。設計メモは `docs/nightly-autonomy.md`(未実装)。
  注意: この repo の `check-all` は Windows デスクトップ/uv 依存なので**クラウド cron では緑にできない**
  → ローカル OS スケジューラ駆動で組む。権限・ガードレール・未決事項はメモ参照。
- FlaUI 実ウィンドウ e2e / ミューテーションテスト。
- 自走実験の知見は `docs/autonomy-experiments.md` に蓄積する。
