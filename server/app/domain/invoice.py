"""請求ドメインのマスタ・集約(取引先・発行者・請求書)。

税計算は tax.py に委譲する(invoice → tax の一方向依存)。
"""

import re
from dataclasses import dataclass

from app.domain.tax import InvoiceTotals, LineItem, calculate_totals

# 適格請求書発行事業者の登録番号: 半角 'T' + ASCII 数字13桁。
# [0-9] は ASCII のみなので全角数字(str.isdigit() が True を返す)を弾ける。
_REGISTRATION_NUMBER = re.compile(r"^T[0-9]{13}$")


@dataclass(frozen=True)
class Customer:
    """取引先(請求先)。"""

    name: str
    id: int | None = None  # 永続化前は None。リポジトリが採番する。

    def __post_init__(self) -> None:
        if not self.name or not self.name.strip():
            raise ValueError("取引先名は必須")


def _is_valid_registration_number(value: str) -> bool:
    """適格請求書発行事業者の登録番号の形式検証: 半角 T + ASCII 数字13桁。

    str.isdigit() は全角数字('１'等)も True にするため、ここでは正規表現で
    ASCII の 0-9 のみを許可する(全角を弾く)。
    """
    return bool(_REGISTRATION_NUMBER.match(value))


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
