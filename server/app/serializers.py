"""ドメイン型 → API スキーマ への変換(複数ルータで共有)。"""

from app.domain import Customer, Invoice, Payment, summarize_payments, tax_breakdown
from app.schemas import (
    CustomerOut,
    InvoiceOut,
    LineItemOut,
    PaymentOut,
    TaxBreakdownItemOut,
    TotalsOut,
)


def customer_out(c: Customer) -> CustomerOut:
    assert c.id is not None
    return CustomerOut(id=c.id, name=c.name)


def invoice_out(inv: Invoice, payments: list[Payment] | None = None) -> InvoiceOut:
    assert inv.id is not None
    totals = inv.totals
    breakdown = tax_breakdown(list(inv.lines))
    payment_list = payments or []
    pay = summarize_payments(totals.total, payment_list)
    return InvoiceOut(
        id=inv.id,
        customer_id=inv.customer_id,
        issue_date=inv.issue_date,
        lines=[
            LineItemOut(
                description=ln.description,
                quantity=ln.quantity,
                unit_price=ln.unit_price,
                tax_rate=float(ln.tax_rate),
                amount=ln.amount,
            )
            for ln in inv.lines
        ],
        totals=TotalsOut(subtotal=totals.subtotal, tax=totals.tax, total=totals.total),
        tax_breakdown=[
            TaxBreakdownItemOut(tax_rate=float(b.tax_rate), taxable=b.taxable, tax=b.tax)
            for b in breakdown
        ],
        paid=pay.paid,
        balance=pay.balance,
        status=pay.status,
        payments=[
            PaymentOut(id=p.id, amount=p.amount, paid_at=p.paid_at)
            for p in payment_list
            if p.id is not None
        ],
    )
