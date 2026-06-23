"""入金(登録 / 取消)。請求書配下のサブリソース。"""

from fastapi import APIRouter, Depends, HTTPException

from app import repository
from app.deps import get_db_path
from app.domain import Payment, validate_new_payment
from app.schemas import InvoiceOut, PaymentIn
from app.serializers import invoice_out

router = APIRouter()


@router.post("/invoices/{invoice_id}/payments", response_model=InvoiceOut, status_code=201)
def add_payment(
    invoice_id: int, body: PaymentIn, db: str = Depends(get_db_path)
) -> InvoiceOut:
    invoice = repository.get_invoice(db, invoice_id)
    if invoice is None:
        raise HTTPException(status_code=404, detail="請求書が見つからない")

    existing = repository.list_payments_for_invoice(db, invoice_id)
    already_paid = sum(p.amount for p in existing)
    try:
        # 不変条件: 入金額は正、入金合計は請求税込額を超えない(過入金は拒否)。
        validate_new_payment(invoice.totals.total, already_paid, body.amount)
        payment = Payment(invoice_id=invoice_id, amount=body.amount, paid_at=body.paid_at)
    except ValueError as e:
        raise HTTPException(status_code=422, detail=str(e))

    repository.create_payment(db, payment)
    # 保存後の入金一覧(id 付き)で返す。応答の payments[] を取消 UI が使うため(#0039)。
    return invoice_out(invoice, repository.list_payments_for_invoice(db, invoice_id))


@router.delete("/invoices/{invoice_id}/payments/{payment_id}", response_model=InvoiceOut)
def delete_payment(
    invoice_id: int, payment_id: int, db: str = Depends(get_db_path)
) -> InvoiceOut:
    """入金を取り消す。削除後の請求書(残高・状態 再計算済み)を返す。"""
    invoice = repository.get_invoice(db, invoice_id)
    if invoice is None:
        raise HTTPException(status_code=404, detail="請求書が見つからない")
    payment = repository.get_payment(db, payment_id)
    if payment is None or payment.invoice_id != invoice_id:
        raise HTTPException(status_code=404, detail="入金が見つからない")

    repository.delete_payment(db, payment_id)
    return invoice_out(invoice, repository.list_payments_for_invoice(db, invoice_id))
