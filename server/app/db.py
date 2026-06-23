"""SQLite + SQLAlchemy のエンジン/セッション構成(#0032)。

接続はオペレーション毎にセッションを開閉する方針(repository.py)。SQLite の FK 制約は
接続ごとに PRAGMA で有効化する(既定 OFF)。エンジンは db_path 単位でキャッシュして再利用。
"""

import os

from sqlalchemy import create_engine, event
from sqlalchemy.engine import Engine
from sqlalchemy.orm import Session, sessionmaker

from app.models import Base

DEFAULT_DB_FILE = "billing.db"

_engines: dict[str, Engine] = {}
_sessionmakers: dict[str, sessionmaker] = {}


def default_db_path() -> str:
    """DB ファイルパス。環境変数 BILLING_DB で差し替え可能(テストは一時ファイルを指す)。"""
    return os.environ.get("BILLING_DB", DEFAULT_DB_FILE)


def _engine_for(db_path: str) -> Engine:
    engine = _engines.get(db_path)
    if engine is None:
        # check_same_thread=False: uvicorn のリクエストスレッドを跨いでも安全に使う。
        engine = create_engine(
            f"sqlite:///{db_path}", connect_args={"check_same_thread": False}
        )

        @event.listens_for(engine, "connect")
        def _fk_on(dbapi_conn, _record):  # SQLite の FK は接続ごとに明示
            cur = dbapi_conn.cursor()
            cur.execute("PRAGMA foreign_keys = ON")
            cur.close()

        _engines[db_path] = engine
        _sessionmakers[db_path] = sessionmaker(bind=engine)
    return engine


def session_for(db_path: str) -> Session:
    """db_path に対応するセッションを返す(呼び出し側が with で閉じる)。"""
    _engine_for(db_path)
    return _sessionmakers[db_path]()


def init_db(db_path: str) -> None:
    """スキーマを用意する(存在すれば何もしない)。"""
    engine = _engine_for(db_path)
    Base.metadata.create_all(engine)
