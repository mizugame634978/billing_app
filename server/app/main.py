"""FastAPI アプリのエントリポイント。

現時点は health チェックのみ。実機能(取引先・請求書・入金・CSV取込)は issue 駆動で足す。
ロジックは app/domain.py に寄せ、ここ(api 層)は薄く保つ。
"""

from fastapi import FastAPI

app = FastAPI(title="billing_app server")


@app.get("/health")
def health() -> dict[str, str]:
    return {"status": "ok"}
