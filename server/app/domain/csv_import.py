"""CSV 取込のパース/検証(明細・取引先)。検証は各エンティティの __post_init__ に委譲。"""

import csv
import io
from dataclasses import dataclass
from decimal import Decimal, InvalidOperation

from app.domain.invoice import Customer
from app.domain.tax import LineItem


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
