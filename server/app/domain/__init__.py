"""会計/請求のドメイン(境界づけられた単位に分割、#0030)。

FastAPI / DB / HTTP に依存しない純粋ロジック。業務ルール(消費税の計算・端数処理・入金状況・
集計・CSV パース)を pytest で高速・確実に自己検証する — これがハーネス(自走)の土台。

モジュール: tax(計算の基盤・LineItem)/ invoice(取引先・発行者・請求書)/ payment(入金)/
report(月次・取引先サマリ)/ csv_import(CSV パース)。依存は tax ← invoice ← report/csv_import の
一方向(payment は独立)。

後方互換: 旧 `app/domain.py` 時代の `from app.domain import X` を維持するため、公開名をここで再エクスポート。
"""

from app.domain.csv_import import (
    CsvRowError,
    CustomersCsv,
    InvoiceLinesCsv,
    parse_customers_csv,
    parse_invoice_lines_csv,
)
from app.domain.invoice import Customer, Invoice, Issuer
from app.domain.payment import (
    PAYMENT_PAID,
    PAYMENT_PARTIAL,
    PAYMENT_UNPAID,
    Payment,
    PaymentSummary,
    summarize_payments,
    validate_new_payment,
)
from app.domain.report import (
    CustomerSummary,
    MonthlyReportRow,
    customer_summary,
    monthly_report,
)
from app.domain.tax import (
    TAX_REDUCED,
    TAX_STANDARD,
    InvoiceTotals,
    LineItem,
    TaxBreakdownItem,
    calculate_totals,
    tax_breakdown,
)

__all__ = [
    # tax
    "TAX_STANDARD", "TAX_REDUCED", "LineItem", "InvoiceTotals", "TaxBreakdownItem",
    "calculate_totals", "tax_breakdown",
    # invoice
    "Customer", "Issuer", "Invoice",
    # payment
    "PAYMENT_UNPAID", "PAYMENT_PARTIAL", "PAYMENT_PAID", "Payment", "PaymentSummary",
    "validate_new_payment", "summarize_payments",
    # report
    "MonthlyReportRow", "monthly_report", "CustomerSummary", "customer_summary",
    # csv_import
    "CsvRowError", "InvoiceLinesCsv", "CustomersCsv",
    "parse_invoice_lines_csv", "parse_customers_csv",
]
