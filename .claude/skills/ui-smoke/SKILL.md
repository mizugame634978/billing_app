---
name: ui-smoke
description: billing_app の WPF クライアント(BillingClient)の起動と操作を自走で確認する。スモークを実行し before/after の PNG を Read して目視＋内蔵 assert で裏取りする。WPF/Prism の View・ViewModel・バインド・region を変更したとき、起動や操作シナリオ(入力→クリック→結果表示)が壊れていないかを人手の GUI 確認なしで検証したいときに使う。
---

# UI スモーク(WPF 起動＋操作の自走確認)

WPF はオフスクリーンでも視覚ツリーを `RenderTargetBitmap` で PNG に焼ける。これを使い、実際の
Prism 起動パス(App → CreateShell → region 流し込み → Shell 表示)を通したうえで操作シナリオを
流し込み、操作前後を PNG 化して結線を assert し自動終了する。`dotnet build` では拾えない実行時の
バインド/Command バグを、人が GUI を触らずに検出できる。デスクトップ依存なので `check.ps1` には
入れない別レーン(`docs/autonomy-harness.md` §4)。

> **まず view-tests を試す(#0042)**: 画面ごとのバインド/操作の細かい結線は、アプリ起動なしで秒で回る
> ヘッドレス View テスト(`scripts/view-tests.ps1` / `client/BillingClient.ViewTests`)に寄せている。
> ui-smoke は **実 Prism 起動・region/navigation・PNG 目視**(view-tests では見ない領域)の確認に使う。
> 操作プリミティブ(`Find`/`Click`/`Pump`/`PumpUntil`)は `BillingClient.Testing.WpfInteraction` に
> 抽出され、ui-smoke と view-tests で共有している。

## 実行手順

1. スモークを走らせる(ビルド→実起動→操作→自動終了):

   ```
   pwsh -File scripts/ui-smoke.ps1                          # 登録済み全シナリオ
   pwsh -File scripts/ui-smoke.ps1 -Scenario new-line-item  # 1シナリオだけ(触った画面のデグレ確認)
   ```

   **運用の原則(ユーザ指定)**: 画面をいじったら、その画面のシナリオだけを `-Scenario` で回して
   「意図した変更があるか / デグレが無いか」を確認する(全実行は重いので避ける)。広い変更や
   マージ前の最終確認では引数なしで全シナリオを回す。

2. 機械判定: **exit 0** なら起動＋シナリオ assert が全て通っている。非0 は失敗。
   - 標準出力の `UI-SMOKE: scenario '<name>' OK` と `UI-SMOKE: OK ... N scenario(s)` を確認する。
     `UI-SMOKE: FAILED ...` があれば原因(どの assert で落ちたか)が書いてある。
   - 不明なシナリオ名を渡すと失敗し、既知の名前一覧が出る。

3. 目視判定(必ずやる): シナリオごとに 2 枚の PNG が `artifacts/` に出る。Read して見る。
   - `artifacts/<scenario>-before.png` … 操作前(例: 空フォーム、『追加』無効、金額0)
   - `artifacts/<scenario>-after.png` … 操作後(例: 入力済み、『追加』有効、金額が計算値)

   Read ツールで両方を開き、期待どおりの画面遷移になっているか自分の目で確認すること
   (assert は構造を、PNG は見た目を裏取りする。両輪で確認する)。

## 何を検証しているか(端から端まで)

- region "ContentRegion" に `NewLineItemView` が載り、DataContext が `NewLineItemViewModel`。
- 初期状態は『追加』が無効(CanAdd の UI 反映)。
- TextBox 入力が VM に伝わる(コントロール→VM)。
- 入力後に『追加』が有効化(CanExecuteChanged の UI 反映)。
- 『追加』を UI Automation の Invoke で実クリック(Command 結線)。
- Amount が「数量×単価」になり、画面表示も更新される(VM→コントロール、PropertyChanged)。

## コードの場所 / シナリオの増やし方

- スモーク本体: `client/BillingClient/UiSmoke.cs`
  - 起動: `App.OnInitialized`(`docs` どおり base 前に `UiSmoke.MaybeArm` を呼ぶ)。
  - `BILLING_UI_SMOKE`(成果物ディレクトリ)を渡すと起動。`BILLING_UI_SMOKE_SCENARIO` に
    名前を渡すとその1シナリオだけ実行(未指定なら全部)。無ければ通常起動(本番に一切影響なし)。
  - シナリオは `AllScenarios` レジストリ(名前→操作)で一元管理。
- スクリプト: `scripts/ui-smoke.ps1`(別レーン。`check.ps1` には混ぜない)。`-Scenario <name>` 対応。
- 操作対象は XAML の `x:Name` を `FindName` で参照している。

### 新しい画面を足したときの手順(必須運用)

画面を1つ追加したら、**必ず** ui-smoke にシナリオを1件足す:
1. 追加した View の操作対象コントロールに `x:Name` を付ける。
2. `UiSmoke.cs` に `private static void Run<画面名>Scenario(Window, IRegionManager)` を書き、
   `AllScenarios` に `new Scenario("<kebab名>", Run<画面名>Scenario)` を1行足す。
   - 検証は「入力→操作(automation で実クリック等)→VM と表示の両方を assert」。
   - region/VM 結線は `ResolveView<TView, TViewModel>(rm, "<RegionName>")` で確認できる。
   - **ユーザと同じ経路で操作する**。`SelectedIndex` 等をコードで直接セットすると、コントロールが
     無効(IsEnabled=false)でも通ってしまい UX バグを見逃す(#0009 で実際に発生)。操作前に
     対象が `IsEnabled` か、隠すべき要素が `Visibility != Visible` かも assert する。
3. `pwsh -File scripts/ui-smoke.ps1 -Scenario <kebab名>` で exit 0 と before/after PNG を確認(目視も)。
   - これが「いじった画面だけ実行してデグレ確認」のやり方。
- 画面が複数 region/ナビゲーションになったら、シナリオ側で対象画面へ遷移させてから操作する
  (まだ1画面なので未実装。必要になったら別 issue)。

### 実コントロール × 実データ取得経路 を同時に通す(フェイク API 注入、#0040 の教訓)

ほとんどのシナリオは `SetSummariesForTesting` 等のシームでデータを直接流し込み、API を叩く
ロード経路(`LoadAsync` 等)を**迂回**している(スモークはサーバ非依存の desktop レーンだから)。
だがバグが「**実コントロールの双方向バインド** × **実ロード経路の副作用**」が同時に起きたときだけ
発火する場合、この迂回が盲点になる。

実例(#0040): `InvoiceListViewModel.LoadAsync()` が `Customers`(ComboBox の `ItemsSource`)を
新リストへ貼り替え、`CustomerDto` が参照等価のため ComboBox の選択が解除され `FilterCustomer=null`
が書き戻されて取引先絞り込みが黙って外れた。
- ユニットテスト: 実 `LoadAsync` は走るが**実 ComboBox が無い**ので書き戻しが起きず、見逃す。
- 既存スモーク(`invoice-list`): 実 ComboBox はあるが**シームでロードを迂回**し、見逃す。

→ どちらのレーンも「実コントロール選択 × 実 LoadAsync」を**同時に**通さないのが盲点だった。

**対処(書くべきテストの型)**: VM に `SetApiForTesting(IBillingApi)` のような差し替えシームを設け、
**最小フェイク API** を注入してサーバ無しでロード経路を流す。フェイクは実サーバの嫌な挙動を再現する
(例: `GetCustomersAsync` は**呼ぶたびに新インスタンス**を返す=参照等価で前回選択と一致しない)。
そのうえで**実コントロールをユーザ経路で操作**(`combo.SelectedIndex=0` ではなく、選択が
`FilterCustomer` に書き戻ることまで含めて確認)し、**フェイクが受け取ったリクエスト引数**
(`ListInvoicesAsync` に渡った `customerId`)を assert する。`invoice-list-filter` シナリオと
`FilterFakeApi` が雛形。

**歯の確認(必須)**: 新シナリオを足したら、**修正を一時撤回してスモークが赤になる**ことを必ず
確認する(#0040 では `期待 customerId=1 だが null` で赤になることを確認した)。赤を見ていない
退行テストは「効いている保証」が無い。

## 注意

- ハング防止のフォールバックタイマー(8s)で必ず終わる。`UI-SMOKE: OK (timeout)` が出たら
  `ContentRendered` が来ていない兆候なので、起動経路を疑う。
- `artifacts/` は `.gitignore` 済み(PNG はコミットしない)。
- これは「起動＋対話の健全性」スモーク。網羅的な UI テストが要るようになったら
  `BillingClient.UiTests`(将来)を別に立てる。
