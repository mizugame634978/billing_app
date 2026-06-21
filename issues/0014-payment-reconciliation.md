# #0014 入金消込(Payment)ドメイン + API

- status: done
- created: 2026-06-21
- 由来: requests/payment-reconciliation.md(ペルソナ要望・優先度 高)

## 目的 / 背景
田中さん(ペルソナ)が「どの請求がまだ払われていないか」を把握できるようにする。入金を記録し、
請求書ごとの**未収残高**と状態(未収 / 一部 / 完済)を算出する。分割入金(一部入金)に対応するため
2値ではなく残高で扱う。

ロジックはサーバ(domain)に寄せ、pytest で固める(自走の中心)。画面は本 issue では最小 or 別 issue。

## スコープ
やること:
- ドメイン: `Payment(invoice_id, amount, paid_at)`。請求書の入金集計関数
  (入金済み合計 / 未収残高 / 状態)を純粋関数で実装。
- 不変条件: 入金額は正、**入金合計 ≤ 請求税込額**(過入金は拒否。扱いはこの issue で「拒否」と定義)。
- 永続化: payments テーブル(FK: invoice_id)。リポジトリで登録・請求書別取得。
- API: 入金登録(`POST /invoices/{id}/payments`)、請求書の入金状況取得
  (請求書取得レスポンスに `paid` / `balance` / `status` を含めるか、専用エンドポイント)。
やらないこと: 返金・調整、消込の自動マッチング、入金 CSV(将来)、UI(必要なら別 issue)。

## テスト内容(完了条件)
- `server/tests/test_payment_domain.py`:
  - 入金集計(複数入金の合計・残高・状態)が正しい。
  - 過入金(合計が税込を超える)は拒否。入金額0/負は拒否。
- `server/tests/test_payment_api.py`:
  - 取引先→請求書→入金登録→請求書取得で `balance` / `status` が正しく遷移(未収→一部→完済)。
  - 存在しない請求書への入金は 404 / 不正額は 422。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done: 2026-06-21
- 要点:
  - ドメイン: `Payment`(amount>0)、`validate_new_payment`(過入金拒否)、`summarize_payments`
    (paid/balance/status を算出。unpaid/partial/paid)。
  - 永続化: payments テーブル + repository(create_payment / list_payments_for_invoice)。
  - API: `POST /invoices/{id}/payments`(404/422 を適切に)。請求書取得・一覧・入金登録の応答
    (InvoiceOut)に `paid` / `balance` / `status` を追加。
  - クライアントは未知フィールドを無視するため影響なし(入金 UI は別 issue で追加可能)。
- 検証: `test_payment_domain.py`(7)+ `test_payment_api.py`(5)。`uv run pytest -q` = 43 passed。
  `pwsh -File scripts/check.ps1` 緑(client 14 も維持)。
- commits: (マージコミット参照)
