"""請求書(作成 / CSV 取込 / 一覧 / 取得 / 印刷)。

route 定義順の罠: 固定パス(/invoices/import)を可変パス(/invoices/{invoice_id})より前に置く。
"""

from decimal import Decimal

from fastapi import APIRouter, Depends, File, Form, HTTPException, Query, UploadFile
from fastapi.responses import HTMLResponse

from app import repository
from app.deps import get_db_path
from app.domain import Invoice, LineItem, parse_invoice_lines_csv
from app.render import render_invoice_html
from app.schemas import InvoiceIn, InvoiceOut
from app.serializers import invoice_out

router = APIRouter()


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
    return invoice_out(saved)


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
    return invoice_out(saved)


@router.get("/invoices", response_model=list[InvoiceOut])
def list_invoices(
    customer_id: int | None = None,
    from_: str | None = Query(default=None, alias="from"),
    to: str | None = None,
    db: str = Depends(get_db_path),
) -> list[InvoiceOut]:
    invoices = repository.list_invoices(db, customer_id=customer_id, date_from=from_, date_to=to)
    return [
        invoice_out(inv, repository.list_payments_for_invoice(db, inv.id))
        for inv in invoices
    ]


@router.get("/invoices/{invoice_id}", response_model=InvoiceOut)
def get_invoice(invoice_id: int, db: str = Depends(get_db_path)) -> InvoiceOut:
    invoice = repository.get_invoice(db, invoice_id)
    if invoice is None:
        raise HTTPException(status_code=404, detail="請求書が見つからない")
    return invoice_out(invoice, repository.list_payments_for_invoice(db, invoice_id))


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
