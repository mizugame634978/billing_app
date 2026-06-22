"""取引先 CSV 取込(#0027)。パース/検証はドメイン純粋関数で網羅、API は部分成功を確認。"""

import pytest
from fastapi.testclient import TestClient

from app.api import get_db_path
from app.db import init_db
from app.domain import parse_customers_csv
from app.main import app


# --- ドメイン(純粋関数)---------------------------------------------------

def test_all_rows_valid():
    result = parse_customers_csv("name\nA社\nB社\n")
    assert [c.name for c in result.items] == ["A社", "B社"]
    assert result.errors == ()


def test_blank_name_is_error_with_line_number():
    # row2 OK, row3 空(エラー), row4 OK
    result = parse_customers_csv("name\nA社\n   \nC社\n")
    assert [c.name for c in result.items] == ["A社", "C社"]
    assert len(result.errors) == 1
    assert result.errors[0].row == 3


def test_header_only_and_empty():
    assert parse_customers_csv("name\n").items == ()
    assert parse_customers_csv("name\n").errors == ()
    assert parse_customers_csv("").items == ()


def test_bom_and_whitespace_tolerated():
    result = parse_customers_csv("﻿name\n  X商事  \n")
    assert result.errors == ()
    assert result.items[0].name == "X商事"


# --- API(部分成功)-------------------------------------------------------

@pytest.fixture()
def client(tmp_path):
    db_path = str(tmp_path / "test.db")
    init_db(db_path)
    app.dependency_overrides[get_db_path] = lambda: db_path
    with TestClient(app) as c:
        yield c
    app.dependency_overrides.clear()


def test_import_partial_success(client):
    # 3行目は空白のみ(完全な空行は csv が読み飛ばすため、空白で「name 欠落」を表現)
    csv_text = "name\nA社\n   \nC社\n"
    res = client.post(
        "/customers/import",
        files={"file": ("customers.csv", csv_text.encode("utf-8"), "text/csv")},
    )
    assert res.status_code == 200
    body = res.json()
    # 妥当2件は登録、エラー1件(行番号付き)
    assert [c["name"] for c in body["imported"]] == ["A社", "C社"]
    assert body["errors"][0]["row"] == 3
    # 実際に登録されている(部分成功)
    names = [c["name"] for c in client.get("/customers").json()]
    assert names == ["A社", "C社"]
