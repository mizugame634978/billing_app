"""会計/請求のドメインロジック。

FastAPI / DB / HTTP に依存しない純粋関数だけを置く(import もしない)。
業務ルール(消費税の計算・端数処理など)はここに集約し、pytest で高速・確実に自己検証する。
これがハーネス(自走)の土台 — ロジックがテスト可能な層にあるほど Claude が自走できる。
"""

from dataclasses import dataclass, field
from decimal import Decimal, ROUND_DOWN

# 日本の消費税率
TAX_STANDARD = Decimal("0.10")  # 標準税率 10%
TAX_REDUCED = Decimal("0.08")   # 軽減税率 8%(飲食料品・定期購読新聞など)


@dataclass(frozen=True)
class LineItem:
    """請求書の明細1行。"""

    description: str
    quantity: int
    unit_price: int                       # 税抜単価(円・整数)
    tax_rate: Decimal = TAX_STANDARD

    def __post_init__(self) -> None:
        if self.quantity < 0:
            raise ValueError("数量は負にできない")
        if self.unit_price < 0:
            raise ValueError("単価は負にできない")
        if self.tax_rate not in (TAX_STANDARD, TAX_REDUCED):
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


def calculate_totals(items: list[LineItem]) -> InvoiceTotals:
    """請求書の合計を計算する。

    消費税は **税率ごとに課税対象額を合算してから1回だけ課税・端数処理** する。
    これは日本のインボイス制度の「税率ごとに1回の端数処理」に沿わせるため。
    明細ごとに端数処理すると合計がずれる(不変条件としてテストで固定する)。
    """
    subtotal = sum(item.amount for item in items)
    tax = 0
    for rate in (TAX_STANDARD, TAX_REDUCED):
        taxable = sum(item.amount for item in items if item.tax_rate == rate)
        tax += _truncate_yen(Decimal(taxable) * rate)
    return InvoiceTotals(subtotal=subtotal, tax=tax, total=subtotal + tax)
