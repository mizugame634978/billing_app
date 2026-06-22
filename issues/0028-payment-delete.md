# #0028 入金の取消(削除 → 残高・状態の再計算)

- status: done
- created: 2026-06-22
- 関連: #0014(入金消込)

## 目的 / 背景
入金を誤登録したときに取り消せるようにする。削除後は請求書の残高・状態(unpaid/partial/paid)が
正しく再計算されること。

## スコープ
やること:
- 永続化: `repository.delete_payment(db, payment_id) -> bool`(存在しなければ False)。
  `repository.get_payment(db, payment_id)`(検証用、任意)。
- API: `DELETE /invoices/{invoice_id}/payments/{payment_id}` → 削除後の請求書(InvoiceOut、
  残高・状態込み)を返す。請求書/入金が無い・不一致は 404。
やらないこと: 入金の編集、論理削除(物理削除でよい)、UI。

## テスト内容(完了条件)
- `server/tests/test_payment_delete.py`:
  - 一部入金→削除で `status` が partial→unpaid、`balance` が元に戻る。
  - 完済(複数入金)から1件削除で paid→partial、残高が増える。
  - 存在しない payment_id は 404。invoice_id と payment_id が不一致なら 404。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done: 2026-06-22(/loop 外側ループ 試行2)
- 要点:
  - repository: `get_payment` / `delete_payment` 追加。
  - API: `DELETE /invoices/{invoice_id}/payments/{payment_id}` → 削除後の InvoiceOut(残高/状態 再計算)。
    請求書/入金が無い・invoice と payment の不一致は 404(取り違え防止)。
- 検証: `test_payment_delete.py`(4: partial→unpaid / paid→partial / 不明404 / 取り違え404)。
  `scripts/check-all.ps1` 緑(一発)。
- commits: (マージコミット参照)
