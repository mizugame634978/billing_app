"""集計レポート(月次・取引先サマリ)。請求/入金/税のドメインを参照して集計する。"""

from dataclasses import dataclass

from app.domain.invoice import Invoice
from app.domain.payment import Payment
from app.domain.tax import TaxBreakdownItem, tax_breakdown


@dataclass(frozen=True)
class MonthlyReportRow:
    """月次の集計1行(税率別内訳つき)。"""

    month: str  # 'YYYY-MM'
    subtotal: int
    tax: int
    total: int
    breakdown: tuple[TaxBreakdownItem, ...]


def monthly_report(
    invoices: list[Invoice], date_from: str, date_to: str
) -> list[MonthlyReportRow]:
    """請求書を月(発行日)別に集計する。期間 [date_from, date_to] は両端含む。

    集計方針(テストで固定する):
    - 基準日は請求書の発行日(issue_date)。ISO 文字列なので辞書順比較で期間判定できる。
    - **月次の税額は「各請求書の税額の合計」**(請求済みの税額を積む)。月でまとめて再度
      端数処理はしない(実際に請求した金額と一致させるため)。
    - 該当する請求書が無い月は行を出さない。
    - 並びは月の昇順、税率別内訳は標準→軽減の順。
    """
    selected = [inv for inv in invoices if date_from <= inv.issue_date <= date_to]

    months: dict[str, dict] = {}
    for inv in selected:
        month = inv.issue_date[:7]
        totals = inv.totals
        acc = months.setdefault(month, {"subtotal": 0, "tax": 0, "total": 0, "bd": {}})
        acc["subtotal"] += totals.subtotal
        acc["tax"] += totals.tax
        acc["total"] += totals.total
        for item in tax_breakdown(list(inv.lines)):
            taxable, tax = acc["bd"].get(item.tax_rate, (0, 0))
            acc["bd"][item.tax_rate] = (taxable + item.taxable, tax + item.tax)

    rows: list[MonthlyReportRow] = []
    for month in sorted(months):
        acc = months[month]
        breakdown = tuple(
            TaxBreakdownItem(tax_rate=rate, taxable=taxable, tax=tax)
            # 税率の降順 = 標準(0.10)→軽減(0.08)
            for rate, (taxable, tax) in sorted(acc["bd"].items(), reverse=True)
        )
        rows.append(
            MonthlyReportRow(
                month=month,
                subtotal=acc["subtotal"],
                tax=acc["tax"],
                total=acc["total"],
                breakdown=breakdown,
            )
        )
    return rows


@dataclass(frozen=True)
class CustomerSummary:
    """取引先の状況: 請求件数 / 税込合計 / 未収残高合計。"""

    invoice_count: int
    billed_total: int   # 税込合計
    outstanding: int    # 未収残高合計(Σ 税込 - 入金)


def customer_summary(
    invoices: list[Invoice], payments_by_invoice: dict[int, list[Payment]]
) -> CustomerSummary:
    """取引先1社の請求書群から件数・税込合計・未収残高を集計する純粋関数。"""
    billed = 0
    outstanding = 0
    for inv in invoices:
        total = inv.totals.total
        paid = sum(p.amount for p in payments_by_invoice.get(inv.id, []))
        billed += total
        outstanding += total - paid
    return CustomerSummary(
        invoice_count=len(invoices), billed_total=billed, outstanding=outstanding
    )
