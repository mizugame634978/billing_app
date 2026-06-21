"""月次集計(monthly_report)のドメイン + API テスト(#0016)。"""

import pytest
from fastapi.testclient import TestClient

from app.api import get_db_path
from app.db import init_db
from app.domain import TAX_REDUCED, Invoice, LineItem, monthly_report
from app.main import app


def _inv(issue_date: str, lines, id_=None) -> Invoice:
    return Invoice(customer_id=1, issue_date=issue_date, lines=tuple(lines), id=id_)


# --- ドメイン -------------------------------------------------------------

def test_groups_by_month_and_sums():
    invoices = [
        _inv("2026-05-10", [LineItem("A", 1, 1000)]),                       # 5月 税抜1000 税100
        _inv("2026-06-03", [LineItem("B", 2, 1000)]),                       # 6月 税抜2000 税200
        _inv("2026-06-20", [LineItem("C", 1, 1000, tax_rate=TAX_REDUCED)]), # 6月 税抜1000 税80
    ]
    rows = monthly_report(invoices, "2026-01-01", "2026-12-31")

    assert [r.month for r in rows] == ["2026-05", "2026-06"]  # 昇順
    may, jun = rows
    assert (may.subtotal, may.tax, may.total) == (1000, 100, 1100)
    assert (jun.subtotal, jun.tax, jun.total) == (3000, 280, 3280)
    # 6月の税率別内訳: 標準(2000/200)→軽減(1000/80)
    assert [(float(b.tax_rate), b.taxable, b.tax) for b in jun.breakdown] == [
        (0.10, 2000, 200),
        (0.08, 1000, 80),
    ]


def test_period_bounds_are_inclusive():
    invoices = [
        _inv("2026-06-01", [LineItem("from境界", 1, 1000)]),
        _inv("2026-06-30", [LineItem("to境界", 1, 1000)]),
        _inv("2026-07-01", [LineItem("範囲外", 1, 1000)]),
    ]
    rows = monthly_report(invoices, "2026-06-01", "2026-06-30")
    assert len(rows) == 1
    assert rows[0].month == "2026-06"
    assert rows[0].subtotal == 2000  # 6/1 と 6/30 は含む、7/1 は除外


def test_month_without_invoices_is_omitted():
    invoices = [_inv("2026-06-10", [LineItem("A", 1, 1000)])]
    rows = monthly_report(invoices, "2026-01-01", "2026-12-31")
    assert [r.month for r in rows] == ["2026-06"]  # 該当なしの月は出さない


def test_monthly_tax_is_sum_of_invoice_taxes_not_rerounded():
    # 5円の請求が2件: 各 5*10%=0.5→切り捨て0。請求済み税額の合計=0。
    # (月でまとめて 10*10%=1 と再端数処理は **しない** ことを固定)
    invoices = [
        _inv("2026-06-01", [LineItem("a", 1, 5)]),
        _inv("2026-06-02", [LineItem("b", 1, 5)]),
    ]
    rows = monthly_report(invoices, "2026-06-01", "2026-06-30")
    assert rows[0].tax == 0
    assert rows[0].subtotal == 10
    assert rows[0].total == 10


# --- API ------------------------------------------------------------------

@pytest.fixture()
def client(tmp_path):
    db_path = str(tmp_path / "test.db")
    init_db(db_path)
    app.dependency_overrides[get_db_path] = lambda: db_path
    with TestClient(app) as c:
        yield c
    app.dependency_overrides.clear()


def test_monthly_report_endpoint(client):
    cid = client.post("/customers", json={"name": "得意先"}).json()["id"]

    def make(date, qty, price, rate=0.10):
        client.post("/invoices", json={
            "customer_id": cid, "issue_date": date,
            "lines": [{"description": "x", "quantity": qty, "unit_price": price, "tax_rate": rate}],
        })

    make("2026-05-10", 1, 1000)
    make("2026-06-10", 2, 1000)

    res = client.get("/reports/monthly", params={"from": "2026-01-01", "to": "2026-12-31"})
    assert res.status_code == 200
    rows = res.json()
    assert [r["month"] for r in rows] == ["2026-05", "2026-06"]
    assert rows[1]["subtotal"] == 2000
    assert rows[1]["tax"] == 200
    assert rows[1]["total"] == 2200


def test_monthly_report_filters_by_period(client):
    cid = client.post("/customers", json={"name": "得意先"}).json()["id"]
    client.post("/invoices", json={
        "customer_id": cid, "issue_date": "2026-06-10",
        "lines": [{"description": "x", "quantity": 1, "unit_price": 1000}],
    })
    # 範囲外
    res = client.get("/reports/monthly", params={"from": "2026-07-01", "to": "2026-07-31"})
    assert res.json() == []
