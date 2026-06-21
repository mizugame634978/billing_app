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


def test_invoice_response_has_tax_breakdown(client):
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
    data = created.json()
    assert "tax_breakdown" in data
    assert len(data["tax_breakdown"]) == 2
    std = next(b for b in data["tax_breakdown"] if b["tax_rate"] == 0.10)
    assert std["taxable"] == 1050
    assert std["tax"] == 105
    red = next(b for b in data["tax_breakdown"] if b["tax_rate"] == 0.08)
    assert red["taxable"] == 1050
    assert red["tax"] == 84


def test_issuer_crud(client):
    body = {
        "name": "株式会社マイ会社",
        "address": "東京都港区1-2-3",
        "registration_number": "T1234567890123",
    }
    created = client.put("/issuer", json=body)
    assert created.status_code == 200
    assert created.json()["name"] == "株式会社マイ会社"

    got = client.get("/issuer")
    assert got.status_code == 200
    assert got.json() == body


def test_issuer_not_found_when_unset(client):
    assert client.get("/issuer").status_code == 404


def test_issuer_rejects_invalid_registration_number(client):
    body = {
        "name": "T",
        "address": "A",
        "registration_number": "123",
    }
    assert client.put("/issuer", json=body).status_code == 422


def test_issuer_rejects_empty_name(client):
    body = {
        "name": "  ",
        "address": "A",
        "registration_number": "T1234567890123",
    }
    assert client.put("/issuer", json=body).status_code == 422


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
