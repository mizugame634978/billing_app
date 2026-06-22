# #0025 カバレッジ計測(品質シグナル)

- status: done
- created: 2026-06-22
- v0.2 テーマ: 自走ハーネスの深化

## 目的 / 背景
外側ループに「テストが薄い箇所」を気づかせる品質シグナルとしてカバレッジを可視化する。
閾値で落とすと自走が止まりやすいので、まずは**計測・表示のみ(警告)**にする。

## スコープ
やること:
- サーバ: `pytest-cov` を dev 依存に追加。`uv run pytest --cov=app --cov-report=term-missing` を回す手段。
- クライアント: 既存 `coverlet.collector` で `dotnet test --collect:"XPlat Code Coverage"`。
- `scripts/coverage.ps1`(別レーン): 両方のカバレッジ率を出力。閾値は当面チェックしない(数値表示のみ)。
やらないこと: 閾値で fail させる、`check.ps1` を遅くする、レポートの HTML 化。

## テスト内容(完了条件)
- `pwsh -File scripts/coverage.ps1` が server / client のカバレッジ率を出力し exit 0(テスト緑前提)。
- `pwsh -File scripts/check.ps1` は不変(計測を inner に混ぜない)。
- docs に「カバレッジは警告シグナル(ゲートではない)」方針を明記。

## 結果(完了時に追記)
- done: 2026-06-22
- 要点:
  - server: `pytest-cov` を dev 依存に追加。client: 既存 `coverlet.collector` を `--collect` で使用。
  - `scripts/coverage.ps1`(別レーン): server は term-missing、client は cobertura の line-rate を %表示。
    **閾値ゲートにしない(警告のみ)**。テスト失敗時のみ非0。`.coverage` を gitignore。
  - docs(autonomy-harness)に「カバレッジは警告シグナル」を明記。
- 検証: `pwsh -File scripts/coverage.ps1` = server 97% / client(Core)76.8%、exit 0。
  `pwsh -File scripts/check.ps1` 不変(緑)。
- 補足: client の率は `BillingClient.Tests`→Core の範囲(HttpBillingApi 等は integration で別途担保)。
- commits: (マージコミット参照)
