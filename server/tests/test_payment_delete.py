"""入金の取消(#0028)。削除後に残高・状態が再計算されることをテストする。"""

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


def _invoice(client):
    """税込 3300 の請求書を1件作って id を返す。"""
    cid = client.post("/customers", json={"name": "取消テスト"}).json()["id"]
    return client.post("/invoices", json={
        "customer_id": cid, "issue_date": "2026-06-22",
        "lines": [{"description": "x", "quantity": 3, "unit_price": 1000, "tax_rate": 0.10}],
    }).json()["id"]


def _pay(client, iid, amount):
    return client.post(f"/invoices/{iid}/payments", json={"amount": amount, "paid_at": "2026-06-22"})


def test_delete_partial_restores_unpaid(client):
    iid = _invoice(client)
    _pay(client, iid, 1000)
    # 入金 id を一覧から拾う(payments エンドポイントが無いので DB 順=1)
    pid = 1
    res = client.delete(f"/invoices/{iid}/payments/{pid}")
    assert res.status_code == 200
    assert res.json()["status"] == "unpaid"
    assert res.json()["balance"] == 3300


def test_invoice_includes_payments_list(client):
    # #0039: 取消 UI 用に請求書レスポンスへ入金明細(id/amount/paid_at)を含める。
    iid = _invoice(client)
    _pay(client, iid, 1000)
    _pay(client, iid, 500)
    payments = client.get(f"/invoices/{iid}").json()["payments"]
    assert [p["amount"] for p in payments] == [1000, 500]
    assert all("id" in p and "paid_at" in p for p in payments)


def test_delete_one_of_full_makes_partial(client):
    iid = _invoice(client)
    _pay(client, iid, 3000)  # payment id 1
    _pay(client, iid, 300)   # payment id 2 → 完済
    assert client.get(f"/invoices/{iid}").json()["status"] == "paid"

    res = client.delete(f"/invoices/{iid}/payments/2")
    assert res.status_code == 200
    assert res.json()["status"] == "partial"
    assert res.json()["balance"] == 300


def test_delete_unknown_payment_404(client):
    iid = _invoice(client)
    assert client.delete(f"/invoices/{iid}/payments/9999").status_code == 404


def test_delete_payment_of_other_invoice_404(client):
    iid1 = _invoice(client)
    iid2 = _invoice(client)
    _pay(client, iid1, 1000)  # payment id 1 は iid1 のもの
    # iid2 配下として id1 を消そうとすると 404(取り違え防止)
    assert client.delete(f"/invoices/{iid2}/payments/1").status_code == 404
