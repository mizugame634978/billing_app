# #0021 クライアント↔実サーバ 結合スモーク(別レーン)

- status: done
- created: 2026-06-22

## 目的 / 背景
クライアントの `HttpBillingApi`(URL 組み立て・snake_case シリアライズ・`EnsureSuccessStatusCode`・
DTO デシリアライズ)が **実 FastAPI サーバと実際に通る**ことは、今は静的な JSON 契約テストでしか
担保していない。#0010 で snake_case マッピングが実機未検証だった件が示すとおり、ここは穴。

実サーバを起動して C# クライアント API を端から端まで叩く結合スモークを別レーンで用意する。
ui-smoke(UI の見た目・操作)に対して、これは**データ/HTTP 契約の end-to-end**を埋める。

## スコープ
やること:
- `BillingClient.IntegrationTests`(xUnit)を新設。フィクスチャで FastAPI を一時ポート・一時 DB
  (`BILLING_DB`)で起動 → `/health` 待ち → `HttpBillingApi` をその URL に向ける → テスト後に停止。
- 主要フローを実 HTTP で検証:
  - `GetTaxRatesAsync`(既定・集合)
  - 取引先作成 →(必要なら)取得
  - `CreateInvoiceAsync` → `GetInvoiceAsync`(合計・税率別内訳・status=unpaid/balance)
  - `AddPaymentAsync`(残高・状態の遷移)
  - `ListInvoicesAsync`
- `scripts/integration.ps1`(別レーン)。`check.ps1` には**入れない**(uv/python・プロセス起動・
  ポート依存で決定性が落ちるため)。
やらないこと: UI(ui-smoke が担当)、FlaUI、CI 連携。

## テスト内容(完了条件)
- `pwsh -File scripts/integration.ps1` が緑(実サーバ起動 → HttpBillingApi で上記フローが成功)。
  - 特に `CreateInvoiceAsync`/`GetInvoiceAsync` で snake_case 往復と合計・内訳・入金状況が一致。
  - `AddPaymentAsync` 後に balance/status が期待どおり遷移。
- 既存 `pwsh -File scripts/check.ps1` は不変(別レーンを混ぜない)。
- 前提が無い環境(uv 不在など)では明確に失敗/スキップ理由が出る。

## 結果(完了時に追記)
- done: 2026-06-22
- 要点:
  - `BillingClient.IntegrationTests`(xUnit)+ `ServerFixture`(IAsyncLifetime): 空きポート取得 →
    `uv run uvicorn app.main:app` を一時 DB(`BILLING_DB`)で起動 → `/health` 待ち → テスト後 kill。
    出力は非同期に汲み出してバッファ詰まり回避、失敗時はサーバログを診断に出す。
  - 実 HTTP テスト5件: 税率往復 / 請求書作成→取得(合計・税率別内訳・status=unpaid・balance)/
    入金(partial→paid の残高遷移)/ 一覧に含まれる / 印刷 HTML(発行者設定→登録番号・取引先・税込)。
    取引先・発行者のseed は `BillingJson.Options`(snake_case)で raw HTTP。
  - `scripts/integration.ps1`(別レーン)。slnx に追加。docs(autonomy-harness §4)/ CLAUDE.md に明記。
    `check.ps1` には入れない(決定性維持)。
- 検証: `pwsh -File scripts/integration.ps1` = 5 passed(実 FastAPI 起動)。`scripts/check.ps1` は不変
  (client 26 / server 59)。前提: uv が PATH。
- commits: (マージコミット参照)
