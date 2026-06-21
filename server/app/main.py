"""FastAPI アプリのエントリポイント。

ロジックは app/domain.py、永続化は app/repository.py、HTTP 入出力は app/api.py に分離。
ここは配線(ルータ取り込み・起動時の DB 初期化)に徹して薄く保つ。
"""

from contextlib import asynccontextmanager

from fastapi import FastAPI

from app.api import router
from app.db import default_db_path, init_db


@asynccontextmanager
async def lifespan(app: FastAPI):
    init_db(default_db_path())  # 起動時にスキーマを用意(存在すれば何もしない)
    yield


app = FastAPI(title="billing_app server", lifespan=lifespan)
app.include_router(router)


@app.get("/health")
def health() -> dict[str, str]:
    return {"status": "ok"}
