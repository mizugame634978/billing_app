"""税率(設定の単一ソース、#0013)と発行者(自社情報)。"""

from fastapi import APIRouter, Depends, HTTPException

from app import config, repository
from app.deps import get_db_path
from app.domain import Issuer
from app.schemas import IssuerIn, IssuerOut, TaxRatesOut

router = APIRouter()


@router.get("/tax-rates", response_model=TaxRatesOut)
def get_tax_rates() -> TaxRatesOut:
    return TaxRatesOut(
        rates=[float(r) for r in config.available_tax_rates()],
        default=float(config.default_tax_rate()),
    )


@router.get("/issuer", response_model=IssuerOut)
def get_issuer(db: str = Depends(get_db_path)) -> IssuerOut:
    issuer = repository.get_issuer(db)
    if issuer is None:
        raise HTTPException(status_code=404, detail="発行者情報が未設定")
    return IssuerOut(
        name=issuer.name,
        address=issuer.address,
        registration_number=issuer.registration_number,
    )


@router.put("/issuer", response_model=IssuerOut)
def upsert_issuer(body: IssuerIn, db: str = Depends(get_db_path)) -> IssuerOut:
    try:
        issuer = Issuer(
            name=body.name,
            address=body.address,
            registration_number=body.registration_number,
        )
    except ValueError as e:
        raise HTTPException(status_code=422, detail=str(e))
    repository.upsert_issuer(db, issuer)
    return IssuerOut(
        name=issuer.name,
        address=issuer.address,
        registration_number=issuer.registration_number,
    )
