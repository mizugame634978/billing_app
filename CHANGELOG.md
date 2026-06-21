# Changelog

## [Unreleased]
### Added
- #0001 ハーネス bootstrap: inventory_poc の自走ハーネスを移植。
  - サーバ: FastAPI + uv、消費税計算ドメイン(`app/domain.py`)と pytest(5件)。
  - クライアント: `BillingClient.Core`(Prism.Core)+ サンプル VM、`BillingClient.Tests`(3件)。
  - ハーネス: `scripts/check.ps1` / `stop-check.ps1`、`.claude/settings.example.json`、docs/issues 一式。
  - 統一チェック `scripts/check.ps1` が緑。

### Backlog (open issues)
- #0002 WPF + Prism シェル(最小)
- #0003 請求書ドメイン + API + 永続化
- #0004 CSV 取込
