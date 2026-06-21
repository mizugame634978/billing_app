"""入金消込 API の統合テスト(#0014)。TestClient + 一時 SQLite。"""

import pytest
from fastapi.testclient import TestClient

from app.api import get_db_path
from app.db import init_db
from app.main import app


@pytest.fixture()
def client(tmp_path):
    db_path = str(tmp_path / "test.db")
    init_db(db_path)
    app.dependency_overrides[get_db_path] = lambda: db_path
    with TestClient(app) as c:
        yield c
    app.dependency_overrides.clear()


def _make_invoice(client, total_lines=None):
    """税込 3300(税抜3000+税300)の請求書を1件作って id を返す。"""
    cid = client.post("/customers", json={"name": "請求先"}).json()["id"]
    body = {
        "customer_id": cid,
        "issue_date": "2026-06-21",
        "lines": total_lines or [{"description": "商品", "quantity": 3, "unit_price": 1000, "tax_rate": 0.10}],
    }
    return client.post("/invoices", json=body).json()["id"]


def test_new_invoice_is_unpaid(client):
    iid = _make_invoice(client)
    data = client.get(f"/invoices/{iid}").json()
    assert data["paid"] == 0
    assert data["balance"] == 3300
    assert data["status"] == "unpaid"


def test_partial_then_full_payment(client):
    iid = _make_invoice(client)

    partial = client.post(f"/invoices/{iid}/payments", json={"amount": 1000, "paid_at": "2026-06-22"})
    assert partial.status_code == 201
    assert partial.json()["balance"] == 2300
    assert partial.json()["status"] == "partial"

    full = client.post(f"/invoices/{iid}/payments", json={"amount": 2300, "paid_at": "2026-06-23"})
    assert full.status_code == 201
    assert full.json()["balance"] == 0
    assert full.json()["status"] == "paid"

    # 取得しても完済が反映されている(永続化されている)
    assert client.get(f"/invoices/{iid}").json()["status"] == "paid"


def test_overpayment_rejected(client):
    iid = _make_invoice(client)
    res = client.post(f"/invoices/{iid}/payments", json={"amount": 3301, "paid_at": "2026-06-22"})
    assert res.status_code == 422


def test_payment_to_unknown_invoice_404(client):
    res = client.post("/invoices/9999/payments", json={"amount": 100, "paid_at": "2026-06-22"})
    assert res.status_code == 404


def test_invalid_amount_rejected(client):
    iid = _make_invoice(client)
    assert client.post(f"/invoices/{iid}/payments", json={"amount": 0, "paid_at": "2026-06-22"}).status_code == 422
