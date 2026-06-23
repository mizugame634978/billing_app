"""税計算の基盤(明細・合計・税率別内訳)。

LineItem は税計算の入力単位なのでここに置く(これにより invoice.py → tax.py の一方向依存になり、
循環を避けられる)。税率は config に集約(#0013)。FastAPI / DB / HTTP には依存しない。
"""

from dataclasses import dataclass
from decimal import Decimal, ROUND_DOWN

from app import config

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


@dataclass(frozen=True)
class TaxBreakdownItem:
    """税率ごとの課税対象額と消費税額の内訳。"""

    tax_rate: Decimal
    taxable: int
    tax: int


def _truncate_yen(value: Decimal) -> int:
    """円未満を切り捨てて整数の円にする。"""
    return int(value.to_integral_value(rounding=ROUND_DOWN))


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
