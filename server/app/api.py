"""後方互換シム(#0031)。

API は `app/routers/*` にドメイン別 router として分割した。配線は `app/main.py`。
既存テストやコードが使う `from app.api import get_db_path` を維持するため、ここで再エクスポートする
(dependency_overrides のキーは関数オブジェクトの同一性なので、各 router が使う get_db_path と一致)。
"""

from app.deps import get_db_path

__all__ = ["get_db_path"]
