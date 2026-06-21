"""ドメイン(消費税計算)の不変条件テスト。テストが実行可能な仕様書になる。"""

import pytest

from app.domain import (
    InvoiceTotals,
    LineItem,
    TAX_REDUCED,
    calculate_totals,
)


def test_single_line_standard_tax():
    totals = calculate_totals([LineItem("商品A", quantity=2, unit_price=1000)])
    assert totals.subtotal == 2000
    assert totals.tax == 200
    assert totals.total == 2200


def test_mixed_tax_rates_rounded_per_rate():
    # 税率ごとにまとめて課税: 10%→105, 8%→84
    items = [
        LineItem("標準", quantity=1, unit_price=1050),
        LineItem("軽減", quantity=1, unit_price=1050, tax_rate=TAX_REDUCED),
    ]
    totals = calculate_totals(items)
    assert totals.subtotal == 2100
    assert totals.tax == 105 + 84
    assert totals.total == 2100 + 189


def test_tax_truncates_fraction():
    # 333 * 10% = 33.3 → 円未満切り捨て → 33
    totals = calculate_totals([LineItem("端数", quantity=1, unit_price=333)])
    assert totals.tax == 33


def test_negative_quantity_rejected():
    with pytest.raises(ValueError):
        LineItem("不正", quantity=-1, unit_price=100)


def test_empty_invoice_is_zero():
    assert calculate_totals([]) == InvoiceTotals(0, 0, 0)
