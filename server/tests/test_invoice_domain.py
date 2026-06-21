"""請求書ドメインの不変条件テスト(#0003)。テストが実行可能な仕様書。"""

import pytest

from app.domain import (
    Customer,
    Invoice,
    LineItem,
    TAX_REDUCED,
    calculate_totals,
)


def test_customer_name_required():
    with pytest.raises(ValueError):
        Customer(name="")
    with pytest.raises(ValueError):
        Customer(name="   ")


def test_invoice_requires_at_least_one_line():
    # 明細0件の請求書は作れない(空請求書の誤発行を防ぐ不変条件)。
    with pytest.raises(ValueError):
        Invoice(customer_id=1, issue_date="2026-06-21", lines=())


def test_invoice_totals_match_calculate_totals():
    lines = (
        LineItem("標準", quantity=1, unit_price=1050),
        LineItem("軽減", quantity=1, unit_price=1050, tax_rate=TAX_REDUCED),
    )
    invoice = Invoice(customer_id=1, issue_date="2026-06-21", lines=lines)
    # ドメインの合計は calculate_totals と一致する(冗長計算の食い違いが無いこと)。
    assert invoice.totals == calculate_totals(list(lines))
    assert invoice.totals.subtotal == 2100
    assert invoice.totals.tax == 105 + 84
    assert invoice.totals.total == 2100 + 189


def test_invoice_rejects_unsupported_tax_rate():
    from decimal import Decimal

    with pytest.raises(ValueError):
        Invoice(
            customer_id=1,
            issue_date="2026-06-21",
            lines=(LineItem("不正税率", 1, 100, tax_rate=Decimal("0.05")),),
        )
