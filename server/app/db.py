"""SQLite 接続とスキーマ。

規模が小さいうちは ORM を入れず生 sqlite3 で十分(library-choices.md)。
接続はオペレーション毎に開閉する方針(repository.py)。FK 制約を毎接続で有効化する。
"""

import os
import sqlite3

DEFAULT_DB_FILE = "billing.db"

SCHEMA = """
CREATE TABLE IF NOT EXISTS customers (
    id   INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS invoices (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    customer_id INTEGER NOT NULL REFERENCES customers(id),
    issue_date  TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS invoice_lines (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    invoice_id  INTEGER NOT NULL REFERENCES invoices(id),
    description TEXT NOT NULL,
    quantity    INTEGER NOT NULL,
    unit_price  INTEGER NOT NULL,
    tax_rate    TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS issuer (
    id                  INTEGER PRIMARY KEY CHECK (id = 1),
    name                TEXT NOT NULL,
    address             TEXT NOT NULL,
    registration_number TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS payments (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    invoice_id INTEGER NOT NULL REFERENCES invoices(id),
    amount     INTEGER NOT NULL,
    paid_at    TEXT NOT NULL
);
"""


def default_db_path() -> str:
    """DB ファイルパス。環境変数 BILLING_DB で差し替え可能(テストは一時ファイルを指す)。"""
    return os.environ.get("BILLING_DB", DEFAULT_DB_FILE)


def connect(db_path: str) -> sqlite3.Connection:
    conn = sqlite3.connect(db_path)
    conn.row_factory = sqlite3.Row
    conn.execute("PRAGMA foreign_keys = ON")  # 接続ごとに明示(SQLite の既定は OFF)
    return conn


def init_db(db_path: str) -> None:
    with connect(db_path) as conn:
        conn.executescript(SCHEMA)
