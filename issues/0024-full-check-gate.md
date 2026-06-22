# #0024 フルチェック・ゲート(check-all)

- status: done
- created: 2026-06-22
- v0.2 テーマ: 自走ハーネスの深化

## 目的 / 背景
外側ループ(issue を連続自動処理)で安全にマージするには、速い `check`(inner)だけでなく
UI・結合まで含む**包括ゲート**が要る。3レーン(check / ui-smoke / integration)を1コマンドに束ね、
マージ前ゲートとして使えるようにする。

## スコープ
やること:
- `scripts/check-all.ps1`: `check.ps1` → `ui-smoke.ps1`(全シナリオ)→ `integration.ps1` を順に実行。
  どれかが失敗したら非0で停止理由(どのレーンか)を出す。全緑で `CHECK-ALL: OK`。
- docs(autonomy-harness §4)に「inner=`check`(常時・高速)/ outer=マージ前は `check-all`(包括)」を明記。
やらないこと: CI(リモート無し)。`check.ps1` の中身は変えない(inner は速いまま)。

## テスト内容(完了条件)
- `pwsh -File scripts/check-all.ps1` が、3レーンを順に実行し全緑で exit 0・`CHECK-ALL: OK`。
- いずれかのレーンが失敗したとき非0で、失敗したレーン名が出力される(手動で1レーンを壊して確認)。
- `pwsh -File scripts/check.ps1` は不変(高速・決定的のまま)。
- 前提(uv・デスクトップ)が無い環境では該当レーンで明確に失敗する。

## 結果(完了時に追記)
- done: 2026-06-22
- 要点:
  - `scripts/check-all.ps1`: check → ui-smoke(全シナリオ)→ integration を順に実行。失敗レーンを
    集約して `CHECK-ALL: FAILED -> <lane>` で非0、全緑で `CHECK-ALL: OK`。
  - docs(autonomy-harness §4)に inner=`check`/ マージ前=`check-all` の使い分けを明記。CLAUDE.md にも追加。
- 検証: `pwsh -File scripts/check-all.ps1` 全緑(check 31 / ui-smoke 7シナリオ / integration 6)で exit 0。
  失敗集約も模擬で確認(あるレーンが非0 → `CHECK-ALL: FAILED -> ui-smoke`, exit 1)。`check.ps1` は不変。
- commits: (マージコミット参照)
