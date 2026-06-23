"""入金ドメイン(入金・入金状況の集計)。標準ライブラリのみに依存。"""

from dataclasses import dataclass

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
