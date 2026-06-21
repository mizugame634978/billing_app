"""ドメイン(消費税計算)の不変条件テスト。テストが実行可能な仕様書になる。"""

import pytest

from app.domain import (
    InvoiceTotals,
    Issuer,
    LineItem,
    TAX_REDUCED,
    TAX_STANDARD,
    TaxBreakdownItem,
    calculate_totals,
    tax_breakdown,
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


# --- #0011 税率別内訳 -----------------------------------------------------

def test_tax_breakdown_mixed_rates():
    items = [
        LineItem("標準", quantity=1, unit_price=1050),
        LineItem("軽減", quantity=1, unit_price=1050, tax_rate=TAX_REDUCED),
    ]
    result = tax_breakdown(items)
    assert len(result) == 2
    assert TaxBreakdownItem(tax_rate=TAX_STANDARD, taxable=1050, tax=105) in result
    assert TaxBreakdownItem(tax_rate=TAX_REDUCED, taxable=1050, tax=84) in result


def test_tax_breakdown_single_rate():
    result = tax_breakdown([LineItem("A", quantity=2, unit_price=1000)])
    assert result == [TaxBreakdownItem(tax_rate=TAX_STANDARD, taxable=2000, tax=200)]


def test_tax_breakdown_omits_zero_rate():
    """該当明細が無い税率は内訳に含めない。"""
    result = tax_breakdown([LineItem("軽減のみ", 1, 1000, tax_rate=TAX_REDUCED)])
    assert len(result) == 1
    assert result[0].tax_rate == TAX_REDUCED


def test_tax_breakdown_sum_matches_totals():
    """内訳の消費税合計は calculate_totals の tax と一致する(両者のズレ防止)。"""
    items = [
        LineItem("標準", quantity=3, unit_price=333),
        LineItem("軽減", quantity=2, unit_price=333, tax_rate=TAX_REDUCED),
    ]
    assert sum(b.tax for b in tax_breakdown(items)) == calculate_totals(items).tax


# --- #0011 発行者(適格請求書登録番号) ------------------------------------

def test_valid_registration_number():
    Issuer(name="株式会社テスト", address="東京都千代田区1-1-1", registration_number="T1234567890123")


def test_registration_number_requires_t_prefix():
    with pytest.raises(ValueError, match="登録番号"):
        Issuer(name="T", address="A", registration_number="1234567890123")


def test_registration_number_requires_13_digits():
    with pytest.raises(ValueError, match="登録番号"):
        Issuer(name="T", address="A", registration_number="T123456789012")


def test_registration_number_rejects_non_digit():
    with pytest.raises(ValueError, match="登録番号"):
        Issuer(name="T", address="A", registration_number="T12345678901AB")


def test_registration_number_rejects_fullwidth_digits():
    # 全角数字は str.isdigit() が True になるため正規表現で弾く(回帰防止)。
    with pytest.raises(ValueError, match="登録番号"):
        Issuer(name="T", address="A", registration_number="T１２３４５６７８９０１２３")


def test_issuer_name_required():
    with pytest.raises(ValueError, match="発行者名"):
        Issuer(name="  ", address="A", registration_number="T1234567890123")


def test_issuer_address_required():
    with pytest.raises(ValueError, match="住所"):
        Issuer(name="T", address="", registration_number="T1234567890123")
