"""取引先サマリ(#0029)。件数・税込合計・未収残高の集計をテストする。"""

import pytest
from fastapi.testclient import TestClient

from app.api import get_db_path
from app.db import init_db
from app.domain import Invoice, LineItem, Payment, customer_summary
from app.main import app


# --- ドメイン(純粋関数)---------------------------------------------------

def test_summary_counts_billed_and_outstanding():
    inv1 = Invoice(customer_id=1, issue_date="2026-06-01",
                   lines=(LineItem("x", 3, 1000),), id=10)  # 税込 3300
    inv2 = Invoice(customer_id=1, issue_date="2026-06-02",
                   lines=(LineItem("y", 3, 1000),), id=11)  # 税込 3300
    payments = {10: [Payment(invoice_id=10, amount=1000, paid_at="2026-06-03")]}

    s = customer_summary([inv1, inv2], payments)
    assert s.invoice_count == 2
    assert s.billed_total == 6600
    assert s.outstanding == 6600 - 1000  # 5600


def test_summary_empty():
    s = customer_summary([], {})
    assert (s.invoice_count, s.billed_total, s.outstanding) == (0, 0, 0)


# --- API ------------------------------------------------------------------

@pytest.fixture()
def client(tmp_path):
    db_path = str(tmp_path / "test.db")
    init_db(db_path)
    app.dependency_overrides[get_db_path] = lambda: db_path
    with TestClient(app) as c:
        yield c
    app.dependency_overrides.clear()


def test_summary_endpoint(client):
    cid = client.post("/customers", json={"name": "サマリ先"}).json()["id"]
    for _ in range(2):
        client.post("/invoices", json={
            "customer_id": cid, "issue_date": "2026-06-10",
            "lines": [{"description": "x", "quantity": 3, "unit_price": 1000, "tax_rate": 0.10}],
        })
    # 1件に一部入金
    iid = client.get("/invoices").json()[0]["id"]
    client.post(f"/invoices/{iid}/payments", json={"amount": 1000, "paid_at": "2026-06-11"})

    s = client.get(f"/customers/{cid}/summary").json()
    assert s["invoice_count"] == 2
    assert s["billed_total"] == 6600
    assert s["outstanding"] == 5600


def test_summary_no_invoices_is_zero(client):
    cid = client.post("/customers", json={"name": "新規先"}).json()["id"]
    s = client.get(f"/customers/{cid}/summary").json()
    assert (s["invoice_count"], s["billed_total"], s["outstanding"]) == (0, 0, 0)


def test_summary_unknown_customer_404(client):
    assert client.get("/customers/9999/summary").status_code == 404
