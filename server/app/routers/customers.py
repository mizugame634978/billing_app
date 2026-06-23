"""取引先(CRUD + CSV 取込 + サマリ)。"""

from fastapi import APIRouter, Depends, File, HTTPException, UploadFile

from app import repository
from app.deps import get_db_path
from app.domain import Customer, customer_summary, parse_customers_csv
from app.schemas import (
    CustomerImportOut,
    CustomerIn,
    CustomerOut,
    CustomerSummaryOut,
    RowErrorOut,
)
from app.serializers import customer_out

router = APIRouter()


@router.post("/customers", response_model=CustomerOut, status_code=201)
def create_customer(body: CustomerIn, db: str = Depends(get_db_path)) -> CustomerOut:
    try:
        customer = Customer(name=body.name)
    except ValueError as e:
        raise HTTPException(status_code=422, detail=str(e))
    saved = repository.create_customer(db, customer)
    return customer_out(saved)


@router.post("/customers/import", response_model=CustomerImportOut)
async def import_customers(
    file: UploadFile = File(...), db: str = Depends(get_db_path)
) -> CustomerImportOut:
    """取引先 CSV を取り込む。妥当行は登録し、不正行は行番号付きで返す(部分成功)。"""
    text = (await file.read()).decode("utf-8-sig")  # BOM 除去
    result = parse_customers_csv(text)
    imported = [repository.create_customer(db, c) for c in result.items]
    return CustomerImportOut(
        imported=[customer_out(c) for c in imported],
        errors=[RowErrorOut(row=e.row, message=e.message) for e in result.errors],
    )


@router.get("/customers", response_model=list[CustomerOut])
def list_customers(db: str = Depends(get_db_path)) -> list[CustomerOut]:
    return [customer_out(c) for c in repository.list_customers(db)]


@router.get("/customers/{customer_id}", response_model=CustomerOut)
def get_customer(customer_id: int, db: str = Depends(get_db_path)) -> CustomerOut:
    customer = repository.get_customer(db, customer_id)
    if customer is None:
        raise HTTPException(status_code=404, detail="取引先が見つからない")
    return customer_out(customer)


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
    return customer_out(updated)


@router.delete("/customers/{customer_id}", status_code=204)
def delete_customer(customer_id: int, db: str = Depends(get_db_path)) -> None:
    if not repository.delete_customer(db, customer_id):
        raise HTTPException(status_code=404, detail="取引先が見つからない")
