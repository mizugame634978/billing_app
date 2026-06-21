"""請求書 印刷用 HTML の統合テスト(#0015)。"""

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


def _setup_issuer(client):
    client.put("/issuer", json={
        "name": "株式会社マイ会社",
        "address": "東京都港区1-2-3",
        "registration_number": "T1234567890123",
    })


def _make_invoice(client):
    cid = client.post("/customers", json={"name": "得意先ABC"}).json()["id"]
    body = {
        "customer_id": cid,
        "issue_date": "2026-06-21",
        "lines": [
            {"description": "デザイン費", "quantity": 1, "unit_price": 1050, "tax_rate": 0.10},
            {"description": "資料(軽減)", "quantity": 1, "unit_price": 1050, "tax_rate": 0.08},
        ],
    }
    return client.post("/invoices", json=body).json()["id"]


def test_print_returns_html_with_required_fields(client):
    _setup_issuer(client)
    iid = _make_invoice(client)

    res = client.get(f"/invoices/{iid}/print")
    assert res.status_code == 200
    assert res.headers["content-type"].startswith("text/html")

    body = res.text
    # 適格請求書の必須記載
    assert "株式会社マイ会社" in body          # 発行者名
    assert "T1234567890123" in body            # 登録番号
    assert "得意先ABC" in body                 # 取引先名
    assert "デザイン費" in body                # 明細
    assert "資料(軽減)" in body               # 明細(軽減)
    assert "10%" in body and "8%" in body      # 税率別内訳の税率表示
    # 税率別内訳の金額(10%→105, 8%→84)と税込合計(2100+189=2289)
    assert "105" in body
    assert "84" in body
    assert "2289" in body


def test_print_requires_issuer(client):
    iid = _make_invoice(client)  # 発行者未設定
    assert client.get(f"/invoices/{iid}/print").status_code == 400


def test_print_unknown_invoice_404(client):
    _setup_issuer(client)
    assert client.get("/invoices/9999/print").status_code == 404
