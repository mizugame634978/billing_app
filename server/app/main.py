"""FastAPI アプリのエントリポイント。

ロジックは app/domain(分割済み)、永続化は app/repository、HTTP 入出力は app/routers/* に分離。
ここは配線(ルータ取り込み・起動時の DB 初期化)に徹して薄く保つ。
"""

from contextlib import asynccontextmanager

from fastapi import FastAPI

from app.db import default_db_path, init_db
from app.routers import customers, invoices, misc, payments, reports


@asynccontextmanager
async def lifespan(app: FastAPI):
    init_db(default_db_path())  # 起動時にスキーマを用意(存在すれば何もしない)
    yield


app = FastAPI(title="billing_app server", lifespan=lifespan)

# ドメイン別 router を取り込む(#0031)。
app.include_router(misc.router)
app.include_router(customers.router)
app.include_router(invoices.router)
app.include_router(payments.router)
app.include_router(reports.router)


@app.get("/health")
def health() -> dict[str, str]:
    return {"status": "ok"}
