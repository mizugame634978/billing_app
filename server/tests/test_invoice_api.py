"""請求書 API の統合テスト(#0003)。TestClient + 一時 SQLite で end-to-end を検証する。"""

import pytest
from fastapi.testclient import TestClient

from app.api import get_db_path
from app.db import init_db
from app.main import app


@pytest.fixture()
def client(tmp_path):
    """一時 DB を指す TestClient。dependency_overrides で本番 DB を汚さない。"""
    db_path = str(tmp_path / "test.db")
    init_db(db_path)
    app.dependency_overrides[get_db_path] = lambda: db_path
    with TestClient(app) as c:
        yield c
    app.dependency_overrides.clear()


def test_customer_crud(client):
    created = client.post("/customers", json={"name": "株式会社テスト"})
    assert created.status_code == 201
    cid = created.json()["id"]

    assert client.get(f"/customers/{cid}").json()["name"] == "株式会社テスト"

    client.put(f"/customers/{cid}", json={"name": "改名後"})
    assert client.get(f"/customers/{cid}").json()["name"] == "改名後"

    assert client.delete(f"/customers/{cid}").status_code == 204
    assert client.get(f"/customers/{cid}").status_code == 404


def test_empty_name_rejected(client):
    assert client.post("/customers", json={"name": "  "}).status_code == 422


def test_invoice_create_get_totals(client):
    cid = client.post("/customers", json={"name": "請求先A"}).json()["id"]

    body = {
        "customer_id": cid,
        "issue_date": "2026-06-21",
        "lines": [
            {"description": "標準品", "quantity": 1, "unit_price": 1050, "tax_rate": 0.10},
            {"description": "軽減品", "quantity": 1, "unit_price": 1050, "tax_rate": 0.08},
        ],
    }
    created = client.post("/invoices", json=body)
    assert created.status_code == 201
    iid = created.json()["id"]

    got = client.get(f"/invoices/{iid}")
    assert got.status_code == 200
    totals = got.json()["totals"]
    # 税率ごとに1回端数処理: 10%→105, 8%→84
    assert totals["subtotal"] == 2100
    assert totals["tax"] == 105 + 84
    assert totals["total"] == 2100 + 189


def test_invoice_requires_lines(client):
    cid = client.post("/customers", json={"name": "請求先B"}).json()["id"]
    res = client.post(
        "/invoices", json={"customer_id": cid, "issue_date": "2026-06-21", "lines": []}
    )
    assert res.status_code == 422


def test_invoice_rejects_unknown_customer(client):
    res = client.post(
        "/invoices",
        json={
            "customer_id": 9999,
            "issue_date": "2026-06-21",
            "lines": [{"description": "x", "quantity": 1, "unit_price": 100}],
        },
    )
    assert res.status_code == 400


def test_invoice_id_route_not_shadowed(client):
    """route 定義順の罠: GET /invoices(一覧)と GET /invoices/{id} が衝突しないこと。"""
    cid = client.post("/customers", json={"name": "C"}).json()["id"]
    iid = client.post(
        "/invoices",
        json={
            "customer_id": cid,
            "issue_date": "2026-06-21",
            "lines": [{"description": "x", "quantity": 2, "unit_price": 100}],
        },
    ).json()["id"]

    listed = client.get("/invoices")
    assert listed.status_code == 200
    assert any(inv["id"] == iid for inv in listed.json())

    one = client.get(f"/invoices/{iid}")
    assert one.status_code == 200
    assert one.json()["id"] == iid
