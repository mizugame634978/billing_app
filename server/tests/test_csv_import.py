"""CSV 取込(#0004)のテスト。パース/検証はドメインの純粋関数で網羅、API は薄く確認。"""

import pytest
from fastapi.testclient import TestClient

from app.api import get_db_path
from app.db import init_db
from app.domain import TAX_REDUCED, parse_invoice_lines_csv
from app.main import app

HEADER = "description,quantity,unit_price,tax_rate"


# --- ドメイン(純粋関数)---------------------------------------------------

def test_all_rows_valid():
    text = f"{HEADER}\n商品A,2,1000,0.10\n商品B,1,500,0.08\n"
    result = parse_invoice_lines_csv(text)
    assert len(result.items) == 2
    assert result.errors == ()
    assert result.items[0].description == "商品A"
    assert result.items[1].tax_rate == TAX_REDUCED


def test_invalid_rows_reported_with_line_numbers():
    # 3行目=必須欠落, 4行目=負の数量, 5行目=未対応税率。妥当行(2,6行目)は通る。
    text = (
        f"{HEADER}\n"
        "良い行,1,100,0.10\n"     # row 2 OK
        ",1,100,0.10\n"           # row 3 description 欠落
        "負数,-1,100,0.10\n"      # row 4 数量が負
        "悪税率,1,100,0.05\n"     # row 5 未対応税率
        "良い行2,3,200,0.08\n"    # row 6 OK
    )
    result = parse_invoice_lines_csv(text)
    assert len(result.items) == 2
    rows = [e.row for e in result.errors]
    assert rows == [3, 4, 5]


def test_header_only_and_empty():
    assert parse_invoice_lines_csv(f"{HEADER}\n").items == ()
    assert parse_invoice_lines_csv(f"{HEADER}\n").errors == ()
    assert parse_invoice_lines_csv("").items == ()
    assert parse_invoice_lines_csv("").errors == ()


def test_bom_and_whitespace_tolerated():
    text = f"﻿{HEADER}\n  商品X , 2 , 1000 , 0.10 \n"
    result = parse_invoice_lines_csv(text)
    assert result.errors == ()
    assert len(result.items) == 1
    assert result.items[0].description == "商品X"
    assert result.items[0].quantity == 2


def test_tax_rate_optional_defaults():
    text = f"{HEADER}\n税率省略,1,1000,\n"
    result = parse_invoice_lines_csv(text)
    assert result.errors == ()
    assert result.items[0].tax_rate is not None  # config の既定税率が入る


def test_non_integer_quantity_is_error():
    result = parse_invoice_lines_csv(f"{HEADER}\nダメ,abc,1000,0.10\n")
    assert len(result.items) == 0
    assert result.errors[0].row == 2
    assert "quantity" in result.errors[0].message


# --- API(薄い確認)-------------------------------------------------------

@pytest.fixture()
def client(tmp_path):
    db_path = str(tmp_path / "test.db")
    init_db(db_path)
    app.dependency_overrides[get_db_path] = lambda: db_path
    with TestClient(app) as c:
        yield c
    app.dependency_overrides.clear()


def _csv_bytes(body: str) -> bytes:
    return body.encode("utf-8")


def test_import_creates_invoice(client):
    cid = client.post("/customers", json={"name": "取込先"}).json()["id"]
    csv_text = f"{HEADER}\n商品A,1,1050,0.10\n商品B,1,1050,0.08\n"
    res = client.post(
        "/invoices/import",
        data={"customer_id": cid, "issue_date": "2026-06-22"},
        files={"file": ("lines.csv", _csv_bytes(csv_text), "text/csv")},
    )
    assert res.status_code == 201
    totals = res.json()["totals"]
    assert totals["subtotal"] == 2100
    assert totals["tax"] == 105 + 84


def test_import_with_errors_does_not_create(client):
    cid = client.post("/customers", json={"name": "取込先"}).json()["id"]
    csv_text = f"{HEADER}\n良い,1,100,0.10\n,1,100,0.10\n"  # 2行目エラー
    res = client.post(
        "/invoices/import",
        data={"customer_id": cid, "issue_date": "2026-06-22"},
        files={"file": ("lines.csv", _csv_bytes(csv_text), "text/csv")},
    )
    assert res.status_code == 422
    assert res.json()["detail"]["errors"][0]["row"] == 3
    # 何も作られていない
    assert client.get("/invoices").json() == []


def test_import_empty_is_422(client):
    cid = client.post("/customers", json={"name": "取込先"}).json()["id"]
    res = client.post(
        "/invoices/import",
        data={"customer_id": cid, "issue_date": "2026-06-22"},
        files={"file": ("lines.csv", _csv_bytes(f"{HEADER}\n"), "text/csv")},
    )
    assert res.status_code == 422


def test_import_unknown_customer_is_400(client):
    csv_text = f"{HEADER}\n商品,1,100,0.10\n"
    res = client.post(
        "/invoices/import",
        data={"customer_id": 9999, "issue_date": "2026-06-22"},
        files={"file": ("lines.csv", _csv_bytes(csv_text), "text/csv")},
    )
    assert res.status_code == 400
