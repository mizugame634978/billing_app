# #0045 過入金拒否の UI 反映テスト(残高超過の入金がサーバに拒否される動線)

- status: open
- created: 2026-06-28
- 出所: 姉妹リポジトリ `billing_app_web`(React 移植)で過入金拒否を明示ケース化した際に発見。

## 目的 / 背景
入金は「残高を超えてはならない」業務ルールがある(過入金はサーバが拒否する)。
現状の `InvoiceDetailViewModelTests` は:
- `Register_disabled_when_amount_not_positive`(0以下は無効)
- `Register_calls_api_and_updates_balance_status`(正常系)
- `Register_failure_sets_error`(**汎用**の失敗→エラー表示)
はあるが、「**残高超過の入金 → サーバ 400 → その理由を UI が表示する**」という業務境界の専用ケースが無い。

## 思想 / 意図
- **業務ルールの境界値は、汎用の失敗テストに溶かさず専用ケースで固定する。** 「過入金拒否」は
  会計アプリの不変条件の一つであり、`Register_failure_sets_error` で配線(失敗→ErrorBanner)は見えても、
  「過入金という固有の理由をユーザに伝える」ことは仕様として独立に担保すべき。汎用テストだけだと、
  将来クライアント側で過入金を握り潰す/別メッセージに化ける変更が入っても気付けない。
- **正の検証はサーバ、UI はサーバの判断を正しく見せるか。** 過入金が本当に弾かれるかの正は
  server(pytest)と IntegrationTests の責務。本 issue が client に足すのは
  「サーバが 400 を返したとき、その detail(理由)をユーザに見せる」という**表示の結線**に限定する。
- React 移植時に「過入金は拒否される」を明示テストにしたことで、WPF 側は汎用 failure に
  埋もれていると逆照射された。**境界ケースは別スタックに移すと可視化されやすい。**

## スコープ
- やること: `InvoiceDetailViewModelTests` に「残高 < 入金額のとき `AddPaymentAsync` が
  ApiError(サーバ detail 付き)を投げる→ `_api` をそう仕込む→ VM がその理由を Error に載せ、
  残高/状態は変化しない」テストを追加。
- 任意(より厚く): `IntegrationTests` に実サーバ相手の過入金拒否ラウンドトリップを1本
  (`Payment_over_balance_is_rejected`)追加してもよい。ただし client テストの完了条件には含めない。
- やらないこと: 入金額の事前 disable 条件の変更(UX 仕様変更は別 issue)。サーバ側ルールの実装(既存)。

## テスト内容(完了条件)
- `BillingClient.Tests/InvoiceDetailViewModelTests.cs` に追加した過入金拒否テストが緑
  (エラーに理由が載る / Balance・Status が据え置き)。
- エラー伝播(catch→Error 設定)を一時的に外すと当該テストが赤(歯の確認)。
- `pwsh -File scripts/check.ps1` が exit 0。

## 結果(完了時に追記)
- done: YYYY-MM-DD
- 要点:
- commits:
