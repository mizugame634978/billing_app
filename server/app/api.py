"""HTTP 入出力(薄い api 層)。検証は pydantic、計算/不変条件はドメインに委譲する。

route 定義順の罠に注意: FastAPI は登録順にマッチするため、固定パスは可変パス
`/invoices/{invoice_id}` より **前** に定義する(在庫POC の知見)。本ファイルでは
固定パスを先に置き、テスト(test_invoice_api.py)でも担保する。
"""

from decimal import Decimal

from fastapi import APIRouter, Depends, File, Form, HTTPException, Query, UploadFile
from fastapi.responses import HTMLResponse
from pydantic import BaseModel, Field

from app import config, repository
from app.render import render_invoice_html
from app.db import default_db_path
from app.domain import (
    TAX_STANDARD,
    Customer,
    Invoice,
    Issuer,
    LineItem,
    Payment,
    customer_summary,
    monthly_report,
    parse_customers_csv,
    parse_invoice_lines_csv,
    summarize_payments,
    tax_breakdown,
    validate_new_payment,
)

router = APIRouter()


def get_db_path() -> str:
    """DB パスの依存(テストは dependency_overrides で一時ファイルに差し替える)。"""
    return default_db_path()


# --- スキーマ -------------------------------------------------------------

class CustomerIn(BaseModel):
    name: str


class CustomerOut(BaseModel):
    id: int
    name: str


class RowErrorOut(BaseModel):
    row: int
    message: str


class CustomerImportOut(BaseModel):
    imported: list[CustomerOut]
    errors: list[RowErrorOut]


class CustomerSummaryOut(BaseModel):
    invoice_count: int
    billed_total: int
    outstanding: int


class LineItemIn(BaseModel):
    description: str
    quantity: int
    unit_price: int
    # 既定税率は config の単一ソースから(#0013)。default_factory で生成時に解決する。
    tax_rate: float = Field(default_factory=lambda: float(config.default_tax_rate()))


class LineItemOut(BaseModel):
    description: str
    quantity: int
    unit_price: int
    tax_rate: float
    amount: int


class InvoiceIn(BaseModel):
    customer_id: int
    issue_date: str
    lines: list[LineItemIn] = Field(default_factory=list)


class TotalsOut(BaseModel):
    subtotal: int
    tax: int
    total: int


class TaxBreakdownItemOut(BaseModel):
    tax_rate: float
    taxable: int
    tax: int


class IssuerIn(BaseModel):
    name: str
    address: str
    registration_number: str


class IssuerOut(BaseModel):
    name: str
    address: str
    registration_number: str


class PaymentIn(BaseModel):
    amount: int
    paid_at: str


class MonthlyRowOut(BaseModel):
    month: str
    subtotal: int
    tax: int
    total: int
    tax_breakdown: list[TaxBreakdownItemOut]


class InvoiceOut(BaseModel):
    id: int
    customer_id: int
    issue_date: str
    lines: list[LineItemOut]
    totals: TotalsOut
    tax_breakdown: list[TaxBreakdownItemOut]
    # 入金状況(#0014)
    paid: int
    balance: int
    status: str


class TaxRatesOut(BaseModel):
    rates: list[float]
    default: float


# --- 税率(設定の単一ソース、#0013) ---------------------------------------

@router.get("/tax-rates", response_model=TaxRatesOut)
def get_tax_rates() -> TaxRatesOut:
    return TaxRatesOut(
        rates=[float(r) for r in config.available_tax_rates()],
        default=float(config.default_tax_rate()),
    )


# --- 発行者(自社情報) ----------------------------------------------------

@router.get("/issuer", response_model=IssuerOut)
def get_issuer(db: str = Depends(get_db_path)) -> IssuerOut:
    issuer = repository.get_issuer(db)
    if issuer is None:
        raise HTTPException(status_code=404, detail="発行者情報が未設定")
    return IssuerOut(
        name=issuer.name,
        address=issuer.address,
        registration_number=issuer.registration_number,
    )


@router.put("/issuer", response_model=IssuerOut)
def upsert_issuer(body: IssuerIn, db: str = Depends(get_db_path)) -> IssuerOut:
    try:
        issuer = Issuer(
            name=body.name,
            address=body.address,
            registration_number=body.registration_number,
        )
    except ValueError as e:
        raise HTTPException(status_code=422, detail=str(e))
    repository.upsert_issuer(db, issuer)
    return IssuerOut(
        name=issuer.name,
        address=issuer.address,
        registration_number=issuer.registration_number,
    )


# --- 取引先 CRUD ----------------------------------------------------------

@router.post("/customers", response_model=CustomerOut, status_code=201)
def create_customer(body: CustomerIn, db: str = Depends(get_db_path)) -> CustomerOut:
    try:
        customer = Customer(name=body.name)
    except ValueError as e:
        raise HTTPException(status_code=422, detail=str(e))
    saved = repository.create_customer(db, customer)
    return _customer_out(saved)


@router.post("/customers/import", response_model=CustomerImportOut)
async def import_customers(
    file: UploadFile = File(...), db: str = Depends(get_db_path)
) -> CustomerImportOut:
    """取引先 CSV を取り込む。妥当行は登録し、不正行は行番号付きで返す(部分成功)。"""
    text = (await file.read()).decode("utf-8-sig")  # BOM 除去
    result = parse_customers_csv(text)
    imported = [repository.create_customer(db, c) for c in result.items]
    return CustomerImportOut(
        imported=[_customer_out(c) for c in imported],
        errors=[RowErrorOut(row=e.row, message=e.message) for e in result.errors],
    )


@router.get("/customers", response_model=list[CustomerOut])
def list_customers(db: str = Depends(get_db_path)) -> list[CustomerOut]:
    return [_customer_out(c) for c in repository.list_customers(db)]


@router.get("/customers/{customer_id}", response_model=CustomerOut)
def get_customer(customer_id: int, db: str = Depends(get_db_path)) -> CustomerOut:
    customer = repository.get_customer(db, customer_id)
    if customer is None:
        raise HTTPException(status_code=404, detail="取引先が見つからない")
    return _customer_out(customer)


@router.get("/customers/{customer_id}/summary", response_model=CustomerSummaryOut)
def get_customer_summary(customer_id: int, db: str = Depends(get_db_path)) -> CustomerSummaryOut:
    if repository.get_customer(db, customer_id) is None:
        raise HTTPException(status_code=404, detail="取引先が見つからない")
    invoices = repository.list_invoices(db, customer_id=customer_id)
    payments_by_invoice = {
        inv.id: repository.list_payments_for_invoice(db, inv.id) for inv in invoices
    }
    s = customer_summary(invoices, payments_by_invoice)
    return CustomerSummaryOut(
        invoice_count=s.invoice_count, billed_total=s.billed_total, outstanding=s.outstanding
    )


@router.put("/customers/{customer_id}", response_model=CustomerOut)
def update_customer(
    customer_id: int, body: CustomerIn, db: str = Depends(get_db_path)
) -> CustomerOut:
    try:
        customer = Customer(name=body.name)
    except ValueError as e:
        raise HTTPException(status_code=422, detail=str(e))
    updated = repository.update_customer(db, customer_id, customer)
    if updated is None:
        raise HTTPException(status_code=404, detail="取引先が見つからない")
    return _customer_out(updated)


@router.delete("/customers/{customer_id}", status_code=204)
def delete_customer(customer_id: int, db: str = Depends(get_db_path)) -> None:
    if not repository.delete_customer(db, customer_id):
        raise HTTPException(status_code=404, detail="取引先が見つからない")


# --- 請求書 ---------------------------------------------------------------

@router.post("/invoices", response_model=InvoiceOut, status_code=201)
def create_invoice(body: InvoiceIn, db: str = Depends(get_db_path)) -> InvoiceOut:
    try:
        lines = tuple(
            LineItem(
                description=ln.description,
                quantity=ln.quantity,
                unit_price=ln.unit_price,
                tax_rate=Decimal(str(ln.tax_rate)),
            )
            for ln in body.lines
        )
        invoice = Invoice(
            customer_id=body.customer_id, issue_date=body.issue_date, lines=lines
        )
    except ValueError as e:
        # ドメインの不変条件違反(明細0件・負数・未対応税率など)は 422 で返す。
        raise HTTPException(status_code=422, detail=str(e))

    if repository.get_customer(db, body.customer_id) is None:
        raise HTTPException(status_code=400, detail="存在しない取引先")

    saved = repository.create_invoice(db, invoice)
    return _invoice_out(saved)


@router.post("/invoices/import", response_model=InvoiceOut, status_code=201)
async def import_invoice(
    customer_id: int = Form(...),
    issue_date: str = Form(...),
    file: UploadFile = File(...),
    db: str = Depends(get_db_path),
) -> InvoiceOut:
    """明細 CSV から請求書を1件作る。全行妥当でなければ作らず、エラー行を返す(原子性)。"""
    raw = await file.read()
    text = raw.decode("utf-8-sig")  # BOM を除去してデコード
    result = parse_invoice_lines_csv(text)

    if result.errors:
        raise HTTPException(
            status_code=422,
            detail={
                "message": "CSV にエラー行があります(請求書は作成していません)",
                "errors": [{"row": e.row, "message": e.message} for e in result.errors],
            },
        )
    if not result.items:
        raise HTTPException(status_code=422, detail="明細が1行もありません")
    if repository.get_customer(db, customer_id) is None:
        raise HTTPException(status_code=400, detail="存在しない取引先")

    invoice = Invoice(customer_id=customer_id, issue_date=issue_date, lines=result.items)
    saved = repository.create_invoice(db, invoice)
    return _invoice_out(saved)


@router.get("/invoices", response_model=list[InvoiceOut])
def list_invoices(
    customer_id: int | None = None,
    from_: str | None = Query(default=None, alias="from"),
    to: str | None = None,
    db: str = Depends(get_db_path),
) -> list[InvoiceOut]:
    invoices = repository.list_invoices(db, customer_id=customer_id, date_from=from_, date_to=to)
    return [
        _invoice_out(inv, repository.list_payments_for_invoice(db, inv.id))
        for inv in invoices
    ]


@router.get("/invoices/{invoice_id}", response_model=InvoiceOut)
def get_invoice(invoice_id: int, db: str = Depends(get_db_path)) -> InvoiceOut:
    invoice = repository.get_invoice(db, invoice_id)
    if invoice is None:
        raise HTTPException(status_code=404, detail="請求書が見つからない")
    return _invoice_out(invoice, repository.list_payments_for_invoice(db, invoice_id))


@router.get("/invoices/{invoice_id}/print", response_class=HTMLResponse)
def print_invoice(invoice_id: int, db: str = Depends(get_db_path)) -> HTMLResponse:
    invoice = repository.get_invoice(db, invoice_id)
    if invoice is None:
        raise HTTPException(status_code=404, detail="請求書が見つからない")
    issuer = repository.get_issuer(db)
    if issuer is None:
        # 適格請求書には発行者(登録番号)が必須。未設定なら印刷させない。
        raise HTTPException(status_code=400, detail="発行者情報が未設定(/issuer を先に設定)")
    customer = repository.get_customer(db, invoice.customer_id)
    customer_name = customer.name if customer else f"#{invoice.customer_id}"
    return HTMLResponse(content=render_invoice_html(invoice, issuer, customer_name))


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
    return _invoice_out(invoice, existing + [payment])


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
    return _invoice_out(invoice, repository.list_payments_for_invoice(db, invoice_id))


# --- レポート -------------------------------------------------------------

@router.get("/reports/monthly", response_model=list[MonthlyRowOut])
def report_monthly(
    from_: str = Query(alias="from"),
    to: str = Query(alias="to"),
    db: str = Depends(get_db_path),
) -> list[MonthlyRowOut]:
    rows = monthly_report(repository.list_invoices(db), from_, to)
    return [
        MonthlyRowOut(
            month=r.month,
            subtotal=r.subtotal,
            tax=r.tax,
            total=r.total,
            tax_breakdown=[
                TaxBreakdownItemOut(tax_rate=float(b.tax_rate), taxable=b.taxable, tax=b.tax)
                for b in r.breakdown
            ],
        )
        for r in rows
    ]


# --- 変換ヘルパ -----------------------------------------------------------

def _customer_out(c: Customer) -> CustomerOut:
    assert c.id is not None
    return CustomerOut(id=c.id, name=c.name)


def _invoice_out(inv: Invoice, payments: list[Payment] | None = None) -> InvoiceOut:
    assert inv.id is not None
    totals = inv.totals
    breakdown = tax_breakdown(list(inv.lines))
    pay = summarize_payments(totals.total, payments or [])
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
            TaxBreakdownItemOut(
                tax_rate=float(b.tax_rate),
                taxable=b.taxable,
                tax=b.tax,
            )
            for b in breakdown
        ],
        paid=pay.paid,
        balance=pay.balance,
        status=pay.status,
    )
