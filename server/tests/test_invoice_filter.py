"""請求書一覧の絞り込み(#0017)。取引先・期間・後方互換をテストする。"""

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


def _customer(client, name):
    return client.post("/customers", json={"name": name}).json()["id"]


def _invoice(client, cid, date):
    client.post("/invoices", json={
        "customer_id": cid, "issue_date": date,
        "lines": [{"description": "x", "quantity": 1, "unit_price": 1000}],
    })


@pytest.fixture()
def seeded(client):
    a = _customer(client, "A社")
    b = _customer(client, "B社")
    _invoice(client, a, "2026-05-10")
    _invoice(client, a, "2026-06-10")
    _invoice(client, b, "2026-06-20")
    return a, b


def test_no_params_returns_all(client, seeded):
    assert len(client.get("/invoices").json()) == 3  # 後方互換


def test_filter_by_customer(client, seeded):
    a, _ = seeded
    res = client.get("/invoices", params={"customer_id": a}).json()
    assert len(res) == 2
    assert all(inv["customer_id"] == a for inv in res)


def test_filter_by_period_inclusive(client, seeded):
    res = client.get("/invoices", params={"from": "2026-06-01", "to": "2026-06-30"}).json()
    dates = sorted(inv["issue_date"] for inv in res)
    assert dates == ["2026-06-10", "2026-06-20"]  # 5/10 は範囲外、両端含む


def test_filter_by_customer_and_period(client, seeded):
    a, _ = seeded
    res = client.get("/invoices", params={"customer_id": a, "from": "2026-06-01", "to": "2026-06-30"}).json()
    assert len(res) == 1
    assert res[0]["issue_date"] == "2026-06-10"
