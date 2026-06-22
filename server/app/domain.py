"""会計/請求のドメインロジック。

FastAPI / DB / HTTP に依存しない純粋関数だけを置く(import もしない)。
業務ルール(消費税の計算・端数処理など)はここに集約し、pytest で高速・確実に自己検証する。
これがハーネス(自走)の土台 — ロジックがテスト可能な層にあるほど Claude が自走できる。
"""

import csv
import io
import re
from dataclasses import dataclass, field
from decimal import Decimal, InvalidOperation, ROUND_DOWN

from app import config

# 適格請求書発行事業者の登録番号: 半角 'T' + ASCII 数字13桁。
# [0-9] は ASCII のみなので全角数字(str.isdigit() が True を返す)を弾ける。
_REGISTRATION_NUMBER = re.compile(r"^T[0-9]{13}$")

# 税率は config に集約(#0013)。後方互換のため別名を残すが、実体は config の値。
TAX_STANDARD = config.STANDARD_RATE  # 標準税率 10%
TAX_REDUCED = config.REDUCED_RATE    # 軽減税率 8%


@dataclass(frozen=True)
class LineItem:
    """請求書の明細1行。"""

    description: str
    quantity: int
    unit_price: int                       # 税抜単価(円・整数)
    tax_rate: Decimal | None = None       # None なら config の既定税率を使う

    def __post_init__(self) -> None:
        if self.tax_rate is None:
            # 既定税率は config から取得(直書きしない)。frozen なので object.__setattr__。
            object.__setattr__(self, "tax_rate", config.default_tax_rate())
        if self.quantity < 0:
            raise ValueError("数量は負にできない")
        if self.unit_price < 0:
            raise ValueError("単価は負にできない")
        if self.tax_rate not in config.available_tax_rates():
            raise ValueError(f"未対応の税率: {self.tax_rate}")

    @property
    def amount(self) -> int:
        """この明細の税抜金額(円)。"""
        return self.quantity * self.unit_price


@dataclass(frozen=True)
class InvoiceTotals:
    """請求書の集計結果(すべて円・整数)。"""

    subtotal: int  # 税抜合計
    tax: int       # 消費税合計
    total: int     # 税込合計


def _truncate_yen(value: Decimal) -> int:
    """円未満を切り捨てて整数の円にする。"""
    return int(value.to_integral_value(rounding=ROUND_DOWN))


@dataclass(frozen=True)
class TaxBreakdownItem:
    """税率ごとの課税対象額と消費税額の内訳。"""

    tax_rate: Decimal
    taxable: int
    tax: int


def tax_breakdown(items: list[LineItem]) -> list[TaxBreakdownItem]:
    """税率別の課税対象額・消費税額の内訳を返す。

    端数処理は calculate_totals と同じルール(税率ごとに1回・円未満切り捨て)。
    """
    result: list[TaxBreakdownItem] = []
    for rate in config.available_tax_rates():
        taxable = sum(item.amount for item in items if item.tax_rate == rate)
        if taxable > 0:
            tax = _truncate_yen(Decimal(taxable) * rate)
            result.append(TaxBreakdownItem(tax_rate=rate, taxable=taxable, tax=tax))
    return result


@dataclass(frozen=True)
class Issuer:
    """自社情報(発行者)。適格請求書に記載する。"""

    name: str
    address: str
    registration_number: str  # T + 13桁の数字

    def __post_init__(self) -> None:
        if not self.name or not self.name.strip():
            raise ValueError("発行者名は必須")
        if not self.address or not self.address.strip():
            raise ValueError("住所は必須")
        if not _is_valid_registration_number(self.registration_number):
            raise ValueError(
                "登録番号は 'T' で始まる13桁の数字である必要があります"
            )


def _is_valid_registration_number(value: str) -> bool:
    """適格請求書発行事業者の登録番号の形式検証: 半角 T + ASCII 数字13桁。

    str.isdigit() は全角数字('１'等)も True にするため、ここでは正規表現で
    ASCII の 0-9 のみを許可する(全角を弾く)。
    """
    return bool(_REGISTRATION_NUMBER.match(value))


def calculate_totals(items: list[LineItem]) -> InvoiceTotals:
    """請求書の合計を計算する。

    消費税は **税率ごとに課税対象額を合算してから1回だけ課税・端数処理** する。
    これは日本のインボイス制度の「税率ごとに1回の端数処理」に沿わせるため。
    明細ごとに端数処理すると合計がずれる(不変条件としてテストで固定する)。
    """
    subtotal = sum(item.amount for item in items)
    tax = 0
    for rate in config.available_tax_rates():
        taxable = sum(item.amount for item in items if item.tax_rate == rate)
        tax += _truncate_yen(Decimal(taxable) * rate)
    return InvoiceTotals(subtotal=subtotal, tax=tax, total=subtotal + tax)


@dataclass(frozen=True)
class Customer:
    """取引先(請求先)。"""

    name: str
    id: int | None = None  # 永続化前は None。リポジトリが採番する。

    def __post_init__(self) -> None:
        if not self.name or not self.name.strip():
            raise ValueError("取引先名は必須")


@dataclass(frozen=True)
class Invoice:
    """請求書。明細(LineItem)を1行以上持つ。合計はドメインで計算する。"""

    customer_id: int
    issue_date: str                       # ISO 'YYYY-MM-DD'(表示・並びの一貫性のため文字列で保持)
    lines: tuple[LineItem, ...]
    id: int | None = None

    def __post_init__(self) -> None:
        # 不変条件: 空の請求書は作らせない(合計0の請求書を誤って発行する事故を防ぐ)。
        if len(self.lines) < 1:
            raise ValueError("請求書は明細を1行以上必要とする")

    @property
    def totals(self) -> InvoiceTotals:
        """合計は明細から都度計算する(冗長保存して食い違うのを避ける)。"""
        return calculate_totals(list(self.lines))


# 入金状態(請求税込額に対する入金の充足度)
PAYMENT_UNPAID = "unpaid"    # 未収(入金0)
PAYMENT_PARTIAL = "partial"  # 一部入金
PAYMENT_PAID = "paid"        # 完済


@dataclass(frozen=True)
class Payment:
    """請求書への入金1件。"""

    invoice_id: int
    amount: int           # 入金額(円・整数・正)
    paid_at: str          # ISO 'YYYY-MM-DD'
    id: int | None = None

    def __post_init__(self) -> None:
        if self.amount <= 0:
            raise ValueError("入金額は正である必要があります")


@dataclass(frozen=True)
class PaymentSummary:
    """請求書1件の入金状況。"""

    total: int    # 請求税込額
    paid: int     # 入金済み合計
    balance: int  # 未収残高
    status: str   # PAYMENT_UNPAID / PAYMENT_PARTIAL / PAYMENT_PAID


def validate_new_payment(invoice_total: int, already_paid: int, amount: int) -> None:
    """新規入金の受け入れ可否を検証する。

    不変条件: 入金額は正、かつ **入金合計は請求税込額を超えない**(過入金は拒否)。
    """
    if amount <= 0:
        raise ValueError("入金額は正である必要があります")
    if already_paid + amount > invoice_total:
        raise ValueError("入金合計が請求額(税込)を超えています")


def summarize_payments(invoice_total: int, payments: list[Payment]) -> PaymentSummary:
    """入金一覧から請求書の入金状況(入金済み・残高・状態)を求める。

    保存済みの正当なデータを集計する純粋関数(過入金チェックは登録時に validate_new_payment で行う)。
    """
    paid = sum(p.amount for p in payments)
    balance = invoice_total - paid
    if paid <= 0:
        status = PAYMENT_UNPAID
    elif balance <= 0:
        status = PAYMENT_PAID
    else:
        status = PAYMENT_PARTIAL
    return PaymentSummary(total=invoice_total, paid=paid, balance=balance, status=status)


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


# --- CSV 取込(#0004)------------------------------------------------------

@dataclass(frozen=True)
class CsvRowError:
    """CSV 取込のエラー1件。row はファイル行番号(ヘッダ=1、最初のデータ行=2)。"""

    row: int
    message: str


@dataclass(frozen=True)
class InvoiceLinesCsv:
    """明細 CSV の解析結果。妥当行(items)とエラー行(errors)を両方返す(部分解析)。"""

    items: tuple[LineItem, ...]
    errors: tuple[CsvRowError, ...]


def parse_invoice_lines_csv(text: str) -> InvoiceLinesCsv:
    """明細 CSV を LineItem へ変換する純粋関数。

    列: description, quantity, unit_price, tax_rate(任意。空なら既定税率)。
    - BOM・前後空白は許容。余分な列は無視。
    - 行ごとに検証し、妥当行は items、不正行は errors(行番号付き)に分ける。
    - ヘッダのみ/空ファイルは items=() errors=()(取り込むデータが無いだけ)。
    取り込みの原子性(全行妥当でなければ請求書を作らない 等)は呼び出し側(API)が決める。
    """
    text = text.lstrip("﻿")  # BOM 除去
    reader = csv.DictReader(io.StringIO(text))
    if reader.fieldnames is None:
        return InvoiceLinesCsv(items=(), errors=())

    items: list[LineItem] = []
    errors: list[CsvRowError] = []
    # ヘッダがファイル1行目なので、データ行は2行目から。
    for line_no, raw in enumerate(reader, start=2):
        try:
            items.append(_row_to_line_item(raw))
        except ValueError as e:
            errors.append(CsvRowError(row=line_no, message=str(e)))
    return InvoiceLinesCsv(items=tuple(items), errors=tuple(errors))


def _row_to_line_item(raw: dict[str, str | None]) -> LineItem:
    description = (raw.get("description") or "").strip()
    if not description:
        raise ValueError("description は必須です")
    quantity = _parse_int(raw.get("quantity"), "quantity")
    unit_price = _parse_int(raw.get("unit_price"), "unit_price")

    tax_rate_raw = (raw.get("tax_rate") or "").strip()
    tax_rate: Decimal | None
    if tax_rate_raw == "":
        tax_rate = None  # LineItem が config の既定税率を使う
    else:
        try:
            tax_rate = Decimal(tax_rate_raw)
        except InvalidOperation:
            raise ValueError("tax_rate は数値で入力してください")

    # 負値・未対応税率の検証は LineItem.__post_init__ に委譲(単一の真実)。
    return LineItem(
        description=description, quantity=quantity, unit_price=unit_price, tax_rate=tax_rate
    )


def _parse_int(value: str | None, field_name: str) -> int:
    s = (value or "").strip()
    if s == "":
        raise ValueError(f"{field_name} は必須です")
    try:
        return int(s)
    except ValueError:
        raise ValueError(f"{field_name} は整数で入力してください")


@dataclass(frozen=True)
class CustomersCsv:
    """取引先 CSV の解析結果。妥当行(items)とエラー行(errors)を両方返す(部分解析)。"""

    items: tuple[Customer, ...]
    errors: tuple[CsvRowError, ...]


def parse_customers_csv(text: str) -> CustomersCsv:
    """取引先 CSV を Customer へ変換する純粋関数。

    列: name(必須)。BOM・前後空白を許容、余分な列は無視。行ごとに検証し、妥当行は items、
    不正行は errors(行番号付き)に分ける。取込の方針(部分成功)は呼び出し側(API)が決める。
    """
    text = text.lstrip("﻿")  # BOM 除去
    reader = csv.DictReader(io.StringIO(text))
    if reader.fieldnames is None:
        return CustomersCsv(items=(), errors=())

    items: list[Customer] = []
    errors: list[CsvRowError] = []
    for line_no, raw in enumerate(reader, start=2):  # ヘッダ=1、データは2行目から
        try:
            items.append(Customer(name=(raw.get("name") or "").strip()))
        except ValueError as e:
            errors.append(CsvRowError(row=line_no, message=str(e)))
    return CustomersCsv(items=tuple(items), errors=tuple(errors))


# --- 取引先サマリ(#0029)--------------------------------------------------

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
