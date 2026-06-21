"""請求書 HTML 生成(render_invoice_html)の単体テスト(#0015)。

API を介さず純粋関数を直接叩く。test_invoice_print.py(API 経由)より速く対象が絞れる。
手作業で確認していた「登録番号・取引先・10%/8%・税込合計が含まれる」をコード化したもの。
"""

from decimal import Decimal

from app.domain import TAX_REDUCED, Invoice, Issuer, LineItem
from app.render import render_invoice_html


def _invoice() -> Invoice:
    # 標準10%(1050)+ 軽減8%(1050) → 税 105 + 84、税込 2100 + 189 = 2289
    return Invoice(
        customer_id=1,
        issue_date="2026-06-21",
        lines=(
            LineItem("デザイン費", quantity=1, unit_price=1050),
            LineItem("資料", quantity=1, unit_price=1050, tax_rate=TAX_REDUCED),
        ),
        id=7,
    )


def _issuer() -> Issuer:
    return Issuer(name="株式会社マイ会社", address="東京都港区1-2-3", registration_number="T1234567890123")


def test_render_contains_required_invoice_fields():
    html = render_invoice_html(_invoice(), _issuer(), "得意先ABC")

    # 適格請求書の必須記載
    assert "株式会社マイ会社" in html       # 発行者名
    assert "T1234567890123" in html         # 登録番号
    assert "得意先ABC" in html              # 取引先名
    assert "2026-06-21" in html             # 発行日
    assert "デザイン費" in html             # 明細


def test_render_shows_tax_breakdown_and_totals():
    html = render_invoice_html(_invoice(), _issuer(), "得意先ABC")

    # 税率別内訳の税率表示と税額(10%→105, 8%→84)
    assert "10%" in html and "8%" in html
    assert "105" in html and "84" in html
    # 税抜 2100 / 税 189 / 税込 2289
    assert "2100" in html
    assert "189" in html
    assert "2289" in html


def test_render_escapes_user_input():
    """取引先名などのユーザ入力は HTML エスケープされる(XSS/レイアウト崩れ防止)。"""
    html = render_invoice_html(_invoice(), _issuer(), "<script>alert(1)</script>")

    assert "<script>alert(1)</script>" not in html  # 生のタグは出ない
    assert "&lt;script&gt;" in html                 # エスケープされている
