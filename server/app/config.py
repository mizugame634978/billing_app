"""アプリ設定の単一ソース(#0013)。

税率はここに集約する。税制改定(税率変更)時はこのファイルだけを直せばよいようにし、
ドメイン・API・クライアントは値を直書きせずここ(または /tax-rates API)から読む。

注意: 過去の請求書は発行時の税率を明細に保存済みなので、ここを変えても歴史は壊れない。
ここが変えるのは「新規作成時に使える税率の集合と既定値」。
"""

from decimal import Decimal

STANDARD_RATE = Decimal("0.10")  # 標準税率 10%
REDUCED_RATE = Decimal("0.08")   # 軽減税率 8%(飲食料品・定期購読新聞など)


def available_tax_rates() -> tuple[Decimal, ...]:
    """利用可能な税率(標準→軽減の順)。"""
    return (STANDARD_RATE, REDUCED_RATE)


def default_tax_rate() -> Decimal:
    """新規明細の既定税率。"""
    return STANDARD_RATE
