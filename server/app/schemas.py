"""API の入出力スキーマ(pydantic)。HTTP 層でのみ使う(ドメインとは別の境界)。"""

from pydantic import BaseModel, Field

from app import config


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


class PaymentOut(BaseModel):
    id: int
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
    # 入金明細(#0039、取消 UI 用)
    payments: list[PaymentOut]


class TaxRatesOut(BaseModel):
    rates: list[float]
    default: float
