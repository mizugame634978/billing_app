# #0018 入金の WPF 画面(状態表示 + 入金登録)

- status: open
- created: 2026-06-21
- 関連: #0014(入金消込 ドメイン/API は実装済み)、#0010(一覧・詳細)

## 目的 / 背景
#0014 で入金消込のサーバ側(残高・状態・登録 API)は揃ったが、画面が無い。田中さん(ペルソナ)が
**未回収をひと目で把握し、入金を登録できる**ようにする。

## スコープ
やること:
- 一覧(#0010)に入金状態を表示(列追加: 状態 unpaid/partial/paid と 残高)。請求書の取得・一覧
  レスポンスには既に `paid`/`balance`/`status` がある(#0014)。
- 詳細(InvoiceDetailView)に残高・状態を表示し、**入金登録フォーム**(金額・入金日 → 登録)を追加。
  登録後は最新の残高・状態に更新する。
- `IBillingApi` に `AddPaymentAsync(invoiceId, amount, paidAt)` を追加(応答は更新後の請求書)。
- クライアント DTO に `paid`/`balance`/`status` を反映。
やらないこと: 入金の取消/編集、入金 CSV、督促機能。

## テスト内容(完了条件)
- `BillingClient.Tests`:
  - 入金登録コマンドが未入力/不正額で実行不可、正しい入力で `AddPaymentAsync` を1回呼ぶ。
  - 登録応答で残高・状態が VM に反映される。
- ui-smoke: 詳細で入金登録 → 残高/状態が更新される様子を before/after PNG で確認
  (`-Scenario payment` 等)。サーバ非依存のシームで描画を担保。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done:
- 要点:
- commits:
