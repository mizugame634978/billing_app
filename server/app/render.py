"""請求書の印刷用 HTML 生成(#0015)。

依存最小(標準ライブラリのみ)。ドメインの型から1枚の請求書 HTML を組み立てる純粋関数。
適格請求書の記載要件(発行者・登録番号・税率別内訳)を満たすことをテストで固定する。
"""

from decimal import Decimal
from html import escape

from app.domain import Invoice, Issuer, tax_breakdown


def _pct(rate: Decimal) -> str:
    """税率(0.10 等)を '10%' のように表示する。"""
    return f"{rate * 100:.0f}%"


def render_invoice_html(invoice: Invoice, issuer: Issuer, customer_name: str) -> str:
    """請求書1件の印刷用 HTML を返す。ユーザ入力は escape して埋め込む。"""
    totals = invoice.totals
    breakdown = tax_breakdown(list(invoice.lines))

    line_rows = "".join(
        f"<tr><td>{escape(ln.description)}</td>"
        f"<td class='num'>{ln.quantity}</td>"
        f"<td class='num'>{ln.unit_price}</td>"
        f"<td class='num'>{_pct(ln.tax_rate)}</td>"
        f"<td class='num'>{ln.amount}</td></tr>"
        for ln in invoice.lines
    )

    breakdown_rows = "".join(
        f"<tr><td>税率 {_pct(b.tax_rate)}</td>"
        f"<td class='num'>{b.taxable}</td>"
        f"<td class='num'>{b.tax}</td></tr>"
        for b in breakdown
    )

    return f"""<!DOCTYPE html>
<html lang="ja">
<head>
<meta charset="utf-8" />
<title>請求書 #{invoice.id}</title>
<style>
  body {{ font-family: sans-serif; margin: 24px; color: #222; }}
  h1 {{ font-size: 20px; }}
  .issuer {{ text-align: right; }}
  table {{ border-collapse: collapse; width: 100%; margin-top: 8px; }}
  th, td {{ border: 1px solid #999; padding: 4px 8px; }}
  .num {{ text-align: right; }}
  .totals td {{ border: none; }}
</style>
</head>
<body>
  <h1>請求書</h1>
  <div class="issuer">
    <div>{escape(issuer.name)}</div>
    <div>{escape(issuer.address)}</div>
    <div>登録番号: {escape(issuer.registration_number)}</div>
  </div>
  <p>
    請求書番号: {invoice.id}<br />
    発行日: {escape(invoice.issue_date)}<br />
    請求先: {escape(customer_name)} 御中
  </p>

  <table>
    <thead>
      <tr><th>明細</th><th>数量</th><th>単価</th><th>税率</th><th>金額</th></tr>
    </thead>
    <tbody>
      {line_rows}
    </tbody>
  </table>

  <h2>税率別内訳</h2>
  <table>
    <thead>
      <tr><th>区分</th><th>課税対象額</th><th>消費税額</th></tr>
    </thead>
    <tbody>
      {breakdown_rows}
    </tbody>
  </table>

  <table class="totals">
    <tr><td>税抜合計</td><td class="num">{totals.subtotal} 円</td></tr>
    <tr><td>消費税</td><td class="num">{totals.tax} 円</td></tr>
    <tr><td><strong>税込合計</strong></td><td class="num"><strong>{totals.total} 円</strong></td></tr>
  </table>
</body>
</html>"""
