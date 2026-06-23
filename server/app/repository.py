"""永続化層(SQLAlchemy)。ドメインの型(Customer/Invoice/LineItem/Issuer/Payment)を読み書きする。

API/HTTP には依存しない。セッションはオペレーション毎に開閉する(小規模なら十分・単純)。
ドメインの不変条件はエンティティ側(__post_init__)で守られているので、ここは I/O と
ORM ↔ ドメイン の変換に徹する。関数シグネチャは生 sqlite3 時代と同一(db_path を第1引数に取る)。
"""

from decimal import Decimal

from app.db import session_for
from app.domain import Customer, Invoice, Issuer, LineItem, Payment
from app.models import CustomerRow, InvoiceLineRow, InvoiceRow, IssuerRow, PaymentRow


# --- 取引先 ---------------------------------------------------------------

def create_customer(db_path: str, customer: Customer) -> Customer:
    with session_for(db_path) as s:
        row = CustomerRow(name=customer.name)
        s.add(row)
        s.commit()
        return Customer(name=row.name, id=row.id)


def get_customer(db_path: str, customer_id: int) -> Customer | None:
    with session_for(db_path) as s:
        row = s.get(CustomerRow, customer_id)
        return _to_customer(row) if row else None


def list_customers(db_path: str) -> list[Customer]:
    with session_for(db_path) as s:
        rows = s.query(CustomerRow).order_by(CustomerRow.id).all()
        return [_to_customer(r) for r in rows]


def update_customer(db_path: str, customer_id: int, customer: Customer) -> Customer | None:
    with session_for(db_path) as s:
        row = s.get(CustomerRow, customer_id)
        if row is None:
            return None
        row.name = customer.name
        s.commit()
        return Customer(name=customer.name, id=customer_id)


def delete_customer(db_path: str, customer_id: int) -> bool:
    with session_for(db_path) as s:
        row = s.get(CustomerRow, customer_id)
        if row is None:
            return False
        s.delete(row)
        s.commit()
        return True


# --- 請求書 ---------------------------------------------------------------

def create_invoice(db_path: str, invoice: Invoice) -> Invoice:
    """請求書本体＋明細を1トランザクションで保存する。"""
    with session_for(db_path) as s:
        row = InvoiceRow(
            customer_id=invoice.customer_id,
            issue_date=invoice.issue_date,
            lines=[
                InvoiceLineRow(
                    description=ln.description,
                    quantity=ln.quantity,
                    unit_price=ln.unit_price,
                    tax_rate=str(ln.tax_rate),
                )
                for ln in invoice.lines
            ],
        )
        s.add(row)
        s.commit()
        return Invoice(
            customer_id=invoice.customer_id,
            issue_date=invoice.issue_date,
            lines=invoice.lines,
            id=row.id,
        )


def get_invoice(db_path: str, invoice_id: int) -> Invoice | None:
    with session_for(db_path) as s:
        row = s.get(InvoiceRow, invoice_id)
        return _to_invoice(row) if row else None


def list_invoices(
    db_path: str,
    customer_id: int | None = None,
    date_from: str | None = None,
    date_to: str | None = None,
) -> list[Invoice]:
    """請求書一覧。任意で取引先・期間(発行日、両端含む)で絞り込む。無指定は全件(後方互換)。"""
    with session_for(db_path) as s:
        q = s.query(InvoiceRow)
        if customer_id is not None:
            q = q.filter(InvoiceRow.customer_id == customer_id)
        if date_from is not None:
            q = q.filter(InvoiceRow.issue_date >= date_from)
        if date_to is not None:
            q = q.filter(InvoiceRow.issue_date <= date_to)
        rows = q.order_by(InvoiceRow.id).all()
        return [_to_invoice(r) for r in rows]


# --- 発行者(自社情報) -----------------------------------------------------

def get_issuer(db_path: str) -> Issuer | None:
    with session_for(db_path) as s:
        row = s.get(IssuerRow, 1)
        if row is None:
            return None
        return Issuer(
            name=row.name, address=row.address, registration_number=row.registration_number
        )


def upsert_issuer(db_path: str, issuer: Issuer) -> Issuer:
    """発行者情報を1レコード(id=1固定)で書き込む(無ければ作成、あれば更新)。"""
    with session_for(db_path) as s:
        row = s.get(IssuerRow, 1)
        if row is None:
            row = IssuerRow(id=1)
            s.add(row)
        row.name = issuer.name
        row.address = issuer.address
        row.registration_number = issuer.registration_number
        s.commit()
    return issuer


# --- 入金 -----------------------------------------------------------------

def create_payment(db_path: str, payment: Payment) -> Payment:
    with session_for(db_path) as s:
        row = PaymentRow(
            invoice_id=payment.invoice_id, amount=payment.amount, paid_at=payment.paid_at
        )
        s.add(row)
        s.commit()
        return Payment(
            invoice_id=payment.invoice_id,
            amount=payment.amount,
            paid_at=payment.paid_at,
            id=row.id,
        )


def list_payments_for_invoice(db_path: str, invoice_id: int) -> list[Payment]:
    with session_for(db_path) as s:
        rows = (
            s.query(PaymentRow)
            .filter(PaymentRow.invoice_id == invoice_id)
            .order_by(PaymentRow.id)
            .all()
        )
        return [_to_payment(r) for r in rows]


def get_payment(db_path: str, payment_id: int) -> Payment | None:
    with session_for(db_path) as s:
        row = s.get(PaymentRow, payment_id)
        return _to_payment(row) if row else None


def delete_payment(db_path: str, payment_id: int) -> bool:
    with session_for(db_path) as s:
        row = s.get(PaymentRow, payment_id)
        if row is None:
            return False
        s.delete(row)
        s.commit()
        return True


# --- ORM → ドメイン 変換 ---------------------------------------------------

def _to_customer(row: CustomerRow) -> Customer:
    return Customer(name=row.name, id=row.id)


def _to_payment(row: PaymentRow) -> Payment:
    return Payment(invoice_id=row.invoice_id, amount=row.amount, paid_at=row.paid_at, id=row.id)


def _to_invoice(row: InvoiceRow) -> Invoice:
    lines = tuple(
        LineItem(
            description=ln.description,
            quantity=ln.quantity,
            unit_price=ln.unit_price,
            tax_rate=Decimal(ln.tax_rate),
        )
        for ln in row.lines
    )
    return Invoice(
        customer_id=row.customer_id,
        issue_date=row.issue_date,
        lines=lines,
        id=row.id,
    )
