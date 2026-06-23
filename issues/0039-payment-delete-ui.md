# #0039 入金取消の UI(#0028 の画面化)

- status: done
- created: 2026-06-24
- v0.4 テーマ: クライアント UX / 機能パリティ
- 関連: #0028(`DELETE /invoices/{id}/payments/{paymentId}` 実装済み)、#0018(入金画面)

## 目的 / 背景
入金取消 API はあるが画面が無く、誤登録した入金をクライアントから取り消せない。請求書詳細で入金を
一覧し、取消できるようにする。詳細レスポンスに入金一覧が無いので、まず取得経路を用意する。

## スコープ
やること(サーバ少し + クライアント):
- サーバ: 請求書レスポンス(InvoiceOut)に `payments`(id/amount/paid_at のリスト)を含める
  (または `GET /invoices/{id}/payments`)。**振る舞いの追加のみ・既存テストは緑のまま**。
- `IBillingApi.DeletePaymentAsync(invoiceId, paymentId)`(応答=更新後の請求書)。
- 請求書詳細(InvoiceDetailView)に入金明細リスト + 各行に「取消」ボタン。取消後は残高・状態・一覧を更新。
やらないこと: 入金の編集、論理削除。

## テスト内容(完了条件)
- `server/tests`: InvoiceOut に payments が含まれる(既存テストは緑のまま=後方互換)。
- `BillingClient.Tests`:
  - 取消コマンドが選択入金で `DeletePaymentAsync(invoiceId, paymentId)` を1回呼ぶ。
  - 取消応答で残高・状態が更新される(partial→unpaid 等)。
- ui-smoke: 詳細に入金行 + 取消ボタンが表示される(PNG 確認)。
- `pwsh -File scripts/check.ps1` 緑（＋ integration が緑のまま）。

## 結果(完了時に追記)
- done: 2026-06-24(/loop 外側ループ 試行7)
- 要点:
  - サーバ: `InvoiceOut` に `payments`(id/amount/paid_at)を追加(serializer)。`add_payment` を
    保存後の入金一覧(id 付き)で返すよう修正(取消 UI が payments[] を使うため)。後方互換。
  - クライアント: `InvoiceDto.Payments`(`PaymentDto`)、`IBillingApi.DeletePaymentAsync`。
    `InvoiceDetailViewModel.DeletePaymentCommand`(取消後に残高・状態・入金明細を更新し一覧へ通知)。
    詳細 View に「入金履歴」+各行「取消」ボタン。
  - inner ループで自己修正1件: `add_payment` が保存前(id=None)の payment を返し、serializer の
    `id is not None` 除外で payments が空 → 結合テストが検出 → 保存後一覧を返すよう修正。
- 検証: server `test_invoice_includes_payments_list`、client `Delete_payment_updates_invoice_and_notifies`、
  integration `Delete_payment_restores_balance`。`scripts/check-all.ps1` 緑(client 52 / ui-smoke 9 /
  integration 7)。
- commits: (マージコミット参照)
