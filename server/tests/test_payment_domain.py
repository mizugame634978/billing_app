"""入金消込ドメインの不変条件テスト(#0014)。"""

import pytest

from app.domain import (
    PAYMENT_PAID,
    PAYMENT_PARTIAL,
    PAYMENT_UNPAID,
    Payment,
    summarize_payments,
    validate_new_payment,
)


def test_payment_amount_must_be_positive():
    with pytest.raises(ValueError):
        Payment(invoice_id=1, amount=0, paid_at="2026-06-21")
    with pytest.raises(ValueError):
        Payment(invoice_id=1, amount=-100, paid_at="2026-06-21")


def test_summarize_unpaid():
    s = summarize_payments(3300, [])
    assert s.paid == 0
    assert s.balance == 3300
    assert s.status == PAYMENT_UNPAID


def test_summarize_partial():
    s = summarize_payments(3300, [Payment(1, 1000, "2026-06-21")])
    assert s.paid == 1000
    assert s.balance == 2300
    assert s.status == PAYMENT_PARTIAL


def test_summarize_paid_when_balance_zero():
    s = summarize_payments(3300, [Payment(1, 3000, "2026-06-21"), Payment(1, 300, "2026-06-22")])
    assert s.paid == 3300
    assert s.balance == 0
    assert s.status == PAYMENT_PAID


def test_validate_new_payment_rejects_overpayment():
    # 既に 3000 入金済み、税込 3300 に対し 500 追加 → 合計 3500 で超過
    with pytest.raises(ValueError, match="超え"):
        validate_new_payment(invoice_total=3300, already_paid=3000, amount=500)


def test_validate_new_payment_allows_exact_fill():
    validate_new_payment(invoice_total=3300, already_paid=3000, amount=300)  # ちょうど完済


def test_validate_new_payment_rejects_non_positive():
    with pytest.raises(ValueError):
        validate_new_payment(invoice_total=3300, already_paid=0, amount=0)
