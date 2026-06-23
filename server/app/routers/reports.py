"""集計レポート(月次)。"""

from fastapi import APIRouter, Depends, Query

from app import repository
from app.deps import get_db_path
from app.domain import monthly_report
from app.schemas import MonthlyRowOut, TaxBreakdownItemOut

router = APIRouter()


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
