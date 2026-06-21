# #0001 ハーネス bootstrap(inventory_poc から移植)

- status: done
- created: 2026-06-21

## 目的 / 背景
inventory_poc の自走ハーネスを、新テーマ(小規模 会計/請求)・新スタック(WPF=Prism)へ移植し、
統一チェックが緑になる土台を作る。スタック依存なのは check の中身だけ、という再利用設計の実証。

## スコープ
やること:
- サーバ: FastAPI + uv 雛形、消費税計算のドメイン(`app/domain.py`)と pytest。
- クライアント: `BillingClient.Core`(Prism.Core)+ サンプル ViewModel、`BillingClient.Tests`(xUnit+NSubstitute)。
- ハーネス: `scripts/check.ps1` / `stop-check.ps1`、`.claude/settings.example.json`、docs 一式、issue 運用。
やらないこと: WPF シェル本体(#0002)、請求書 API/永続化(#0003)、CSV 取込(#0004)。

## テスト内容(完了条件)
- `server/tests/test_domain.py` が緑(消費税の不変条件 5 件)。
- `client/BillingClient.Tests`(`NewLineItemViewModelTests` 3 件)が緑。
- `pwsh -File scripts/check.ps1` が `CHECK: OK` で exit 0。

## 結果(完了時に追記)
- done: 2026-06-21
- 要点: server pytest 5件 / client VM 3件 緑。check.ps1 緑を確認。Prism.Core 9.0.537 を Core に採用し
  UI 非依存のまま VM テスト可能なことを実証。settings は安全のため example として配置(有効化は人間操作)。
- commits: (このコミット)
