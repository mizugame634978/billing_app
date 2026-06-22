"""永続化層(生 sqlite3)。ドメインの型(Customer/Invoice/LineItem)を読み書きする。

API/HTTP には依存しない。接続はオペレーション毎に開閉する(小規模なら十分・単純)。
ドメインの不変条件はエンティティ側(__post_init__)で守られているので、ここは I/O に徹する。
"""

from decimal import Decimal

from app.db import connect
from app.domain import Customer, Invoice, Issuer, LineItem, Payment


# --- 取引先 ---------------------------------------------------------------

def create_customer(db_path: str, customer: Customer) -> Customer:
    with connect(db_path) as conn:
        cur = conn.execute("INSERT INTO customers (name) VALUES (?)", (customer.name,))
        return Customer(name=customer.name, id=cur.lastrowid)


def get_customer(db_path: str, customer_id: int) -> Customer | None:
    with connect(db_path) as conn:
        row = conn.execute(
            "SELECT id, name FROM customers WHERE id = ?", (customer_id,)
        ).fetchone()
    return _row_to_customer(row) if row else None


def list_customers(db_path: str) -> list[Customer]:
    with connect(db_path) as conn:
        rows = conn.execute("SELECT id, name FROM customers ORDER BY id").fetchall()
    return [_row_to_customer(r) for r in rows]


def update_customer(db_path: str, customer_id: int, customer: Customer) -> Customer | None:
    with connect(db_path) as conn:
        cur = conn.execute(
            "UPDATE customers SET name = ? WHERE id = ?", (customer.name, customer_id)
        )
        if cur.rowcount == 0:
            return None
    return Customer(name=customer.name, id=customer_id)


def delete_customer(db_path: str, customer_id: int) -> bool:
    with connect(db_path) as conn:
        cur = conn.execute("DELETE FROM customers WHERE id = ?", (customer_id,))
        return cur.rowcount > 0


# --- 請求書 ---------------------------------------------------------------

def create_invoice(db_path: str, invoice: Invoice) -> Invoice:
    """請求書本体＋明細を1トランザクションで保存する。"""
    with connect(db_path) as conn:
        cur = conn.execute(
            "INSERT INTO invoices (customer_id, issue_date) VALUES (?, ?)",
            (invoice.customer_id, invoice.issue_date),
        )
        invoice_id = cur.lastrowid
        conn.executemany(
            """INSERT INTO invoice_lines
                   (invoice_id, description, quantity, unit_price, tax_rate)
               VALUES (?, ?, ?, ?, ?)""",
            [
                (invoice_id, ln.description, ln.quantity, ln.unit_price, str(ln.tax_rate))
                for ln in invoice.lines
            ],
        )
    return Invoice(
        customer_id=invoice.customer_id,
        issue_date=invoice.issue_date,
        lines=invoice.lines,
        id=invoice_id,
    )


def get_invoice(db_path: str, invoice_id: int) -> Invoice | None:
    with connect(db_path) as conn:
        head = conn.execute(
            "SELECT id, customer_id, issue_date FROM invoices WHERE id = ?",
            (invoice_id,),
        ).fetchone()
        if head is None:
            return None
        line_rows = conn.execute(
            """SELECT description, quantity, unit_price, tax_rate
                   FROM invoice_lines WHERE invoice_id = ? ORDER BY id""",
            (invoice_id,),
        ).fetchall()
    return _rows_to_invoice(head, line_rows)


def list_invoices(
    db_path: str,
    customer_id: int | None = None,
    date_from: str | None = None,
    date_to: str | None = None,
) -> list[Invoice]:
    """請求書一覧。任意で取引先・期間(発行日、両端含む)で絞り込む。無指定は全件(後方互換)。"""
    where: list[str] = []
    params: list[object] = []
    if customer_id is not None:
        where.append("customer_id = ?")
        params.append(customer_id)
    if date_from is not None:
        where.append("issue_date >= ?")
        params.append(date_from)
    if date_to is not None:
        where.append("issue_date <= ?")
        params.append(date_to)
    clause = (" WHERE " + " AND ".join(where)) if where else ""

    with connect(db_path) as conn:
        heads = conn.execute(
            f"SELECT id, customer_id, issue_date FROM invoices{clause} ORDER BY id",
            params,
        ).fetchall()
        invoices: list[Invoice] = []
        for head in heads:
            line_rows = conn.execute(
                """SELECT description, quantity, unit_price, tax_rate
                       FROM invoice_lines WHERE invoice_id = ? ORDER BY id""",
                (head["id"],),
            ).fetchall()
            invoices.append(_rows_to_invoice(head, line_rows))
    return invoices


# --- 発行者(自社情報) -----------------------------------------------------

def get_issuer(db_path: str) -> Issuer | None:
    with connect(db_path) as conn:
        row = conn.execute(
            "SELECT name, address, registration_number FROM issuer WHERE id = 1"
        ).fetchone()
    if row is None:
        return None
    return Issuer(
        name=row["name"],
        address=row["address"],
        registration_number=row["registration_number"],
    )


def upsert_issuer(db_path: str, issuer: Issuer) -> Issuer:
    """発行者情報を1レコード(id=1固定)で書き込む(INSERT OR REPLACE)。"""
    with connect(db_path) as conn:
        conn.execute(
            """INSERT OR REPLACE INTO issuer (id, name, address, registration_number)
               VALUES (1, ?, ?, ?)""",
            (issuer.name, issuer.address, issuer.registration_number),
        )
    return issuer


# --- 入金 -----------------------------------------------------------------

def create_payment(db_path: str, payment: Payment) -> Payment:
    with connect(db_path) as conn:
        cur = conn.execute(
            "INSERT INTO payments (invoice_id, amount, paid_at) VALUES (?, ?, ?)",
            (payment.invoice_id, payment.amount, payment.paid_at),
        )
        return Payment(
            invoice_id=payment.invoice_id,
            amount=payment.amount,
            paid_at=payment.paid_at,
            id=cur.lastrowid,
        )


def list_payments_for_invoice(db_path: str, invoice_id: int) -> list[Payment]:
    with connect(db_path) as conn:
        rows = conn.execute(
            "SELECT id, invoice_id, amount, paid_at FROM payments WHERE invoice_id = ? ORDER BY id",
            (invoice_id,),
        ).fetchall()
    return [
        Payment(invoice_id=r["invoice_id"], amount=r["amount"], paid_at=r["paid_at"], id=r["id"])
        for r in rows
    ]


def get_payment(db_path: str, payment_id: int) -> Payment | None:
    with connect(db_path) as conn:
        row = conn.execute(
            "SELECT id, invoice_id, amount, paid_at FROM payments WHERE id = ?", (payment_id,)
        ).fetchone()
    if row is None:
        return None
    return Payment(invoice_id=row["invoice_id"], amount=row["amount"], paid_at=row["paid_at"], id=row["id"])


def delete_payment(db_path: str, payment_id: int) -> bool:
    with connect(db_path) as conn:
        cur = conn.execute("DELETE FROM payments WHERE id = ?", (payment_id,))
        return cur.rowcount > 0


# --- 変換ヘルパ -----------------------------------------------------------

def _row_to_customer(row) -> Customer:
    return Customer(name=row["name"], id=row["id"])


def _rows_to_invoice(head, line_rows) -> Invoice:
    lines = tuple(
        LineItem(
            description=r["description"],
            quantity=r["quantity"],
            unit_price=r["unit_price"],
            tax_rate=Decimal(r["tax_rate"]),
        )
        for r in line_rows
    )
    return Invoice(
        customer_id=head["customer_id"],
        issue_date=head["issue_date"],
        lines=lines,
        id=head["id"],
    )
