"""SQLAlchemy ORM モデル(#0032)。

スキーマの単一ソース。FK・リレーションを宣言し、構造を一元化する。
ドメイン型(dataclass)とは別物で、変換は repository に閉じる(ドメインは ORM 非依存のまま)。
"""

from sqlalchemy import ForeignKey, String
from sqlalchemy.orm import DeclarativeBase, Mapped, mapped_column, relationship


class Base(DeclarativeBase):
    pass


class CustomerRow(Base):
    __tablename__ = "customers"

    id: Mapped[int] = mapped_column(primary_key=True, autoincrement=True)
    name: Mapped[str]


class InvoiceRow(Base):
    __tablename__ = "invoices"

    id: Mapped[int] = mapped_column(primary_key=True, autoincrement=True)
    customer_id: Mapped[int] = mapped_column(ForeignKey("customers.id"))
    issue_date: Mapped[str]

    lines: Mapped[list["InvoiceLineRow"]] = relationship(
        back_populates="invoice",
        cascade="all, delete-orphan",
        order_by="InvoiceLineRow.id",
    )


class InvoiceLineRow(Base):
    __tablename__ = "invoice_lines"

    id: Mapped[int] = mapped_column(primary_key=True, autoincrement=True)
    invoice_id: Mapped[int] = mapped_column(ForeignKey("invoices.id"))
    description: Mapped[str]
    quantity: Mapped[int]
    unit_price: Mapped[int]
    tax_rate: Mapped[str] = mapped_column(String)  # Decimal を文字列で保持(round-trip)

    invoice: Mapped["InvoiceRow"] = relationship(back_populates="lines")


class IssuerRow(Base):
    __tablename__ = "issuer"

    # 単一レコード(id=1 固定)。
    id: Mapped[int] = mapped_column(primary_key=True, autoincrement=False)
    name: Mapped[str]
    address: Mapped[str]
    registration_number: Mapped[str]


class PaymentRow(Base):
    __tablename__ = "payments"

    id: Mapped[int] = mapped_column(primary_key=True, autoincrement=True)
    invoice_id: Mapped[int] = mapped_column(ForeignKey("invoices.id"))
    amount: Mapped[int]
    paid_at: Mapped[str]
