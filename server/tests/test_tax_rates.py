"""税率設定(config 集約)のテスト(#0013)。

ドメインの許容税率・既定が config 由来であること(=設定を差し替えると変わる)を固定する。
"""

from decimal import Decimal

import pytest
from fastapi.testclient import TestClient

from app import config
from app.api import get_db_path
from app.db import init_db
from app.domain import LineItem
from app.main import app


def test_default_tax_rate_comes_from_config(monkeypatch):
    # 既定税率を 8% に差し替えると、税率未指定の明細がそれを採用する。
    monkeypatch.setattr(config, "STANDARD_RATE", Decimal("0.08"))
    monkeypatch.setattr(config, "default_tax_rate", lambda: Decimal("0.08"))
    monkeypatch.setattr(config, "available_tax_rates", lambda: (Decimal("0.08"),))

    item = LineItem("税率未指定", quantity=1, unit_price=1000)
    assert item.tax_rate == Decimal("0.08")


def test_allowed_rates_come_from_config(monkeypatch):
    # 許容集合を差し替えると、ドメインの検証もそれに従う。
    monkeypatch.setattr(config, "available_tax_rates", lambda: (Decimal("0.10"),))

    # 0.10 は許容、0.08 は(差し替え後の集合に無いので)拒否される。
    LineItem("ok", 1, 100, tax_rate=Decimal("0.10"))
    with pytest.raises(ValueError):
        LineItem("ng", 1, 100, tax_rate=Decimal("0.08"))


def test_new_allowed_rate_is_accepted(monkeypatch):
    # 将来の税率(例 12%)を config に足せば、ドメインが受け入れる。
    monkeypatch.setattr(
        config, "available_tax_rates", lambda: (Decimal("0.12"), Decimal("0.10"), Decimal("0.08"))
    )
    item = LineItem("新税率", 1, 1000, tax_rate=Decimal("0.12"))
    assert item.tax_rate == Decimal("0.12")


def test_tax_rates_endpoint():
    with TestClient(app) as c:
        res = c.get("/tax-rates")
    assert res.status_code == 200
    body = res.json()
    assert body["default"] == float(config.default_tax_rate())
    assert set(body["rates"]) == {float(r) for r in config.available_tax_rates()}
