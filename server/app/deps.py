"""ルータ共通の依存(DI)。"""

from app.db import default_db_path


def get_db_path() -> str:
    """DB パスの依存(テストは dependency_overrides で一時ファイルに差し替える)。"""
    return default_db_path()
